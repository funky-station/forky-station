using Content.Server._Funkystation.Lighting;
using Content.Server._Funkystation.SistrCore;
using Content.Server.Chat.Systems;
using Content.Server.GameTicking;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.Station.Systems;
using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.LowPower;
using Content.Shared.Access.Systems;
using Content.Shared.Administration.Logs;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Content.Shared.Light.Components;
using Content.Shared.Popups;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Funkystation.LowPower;

// keeps the station on low power until someone in engineering turns it on
public sealed partial class LowPowerSystem : EntitySystem
{
    [Dependency] private AccessReaderSystem _access = null!;
    [Dependency] private ISharedAdminLogManager _adminLog = null!;
    [Dependency] private SharedAudioSystem _audio = null!;
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private ChatSystem _chat = null!;
    [Dependency] private StationLightingSystem _lighting = null!;
    [Dependency] private SharedPopupSystem _popup = null!;
    [Dependency] private PowerReceiverSystem _power = null!;
    [Dependency] private SistrCoreSystem _sistr = null!;
    [Dependency] private StationSystem _station = null!;
    [Dependency] private IGameTiming _timing = null!;
    [Dependency] private EntityWhitelistSystem _whitelist = null!;

    private static readonly TimeSpan FlipCooldown = TimeSpan.FromSeconds(20);
    private static readonly SoundSpecifier FlipSound = new SoundPathSpecifier("/Audio/Machines/machine_switch.ogg");

    // stations in low power and what stays on there
    private readonly Dictionary<EntityUid, EntityWhitelist> _lowPower = new();
    // station -> machines we turned off
    private readonly Dictionary<EntityUid, HashSet<EntityUid>> _shed = new();
    private readonly Dictionary<EntityUid, TimeSpan> _wakeAt = new();
    private readonly Dictionary<EntityUid, TimeSpan> _nextFlip = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GameRunLevelChangedEvent>(OnRunLevelChanged);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => Reset());
        SubscribeLocalEvent<MainPowerSwitchComponent, MainPowerFlipMessage>(OnFlip);
    }

    private void Reset()
    {
        _lowPower.Clear();
        _shed.Clear();
        _wakeAt.Clear();
        _nextFlip.Clear();
    }

    // wakey
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_wakeAt.Count == 0)
            return;

        foreach (var (station, time) in _wakeAt.ToArray())
        {
            if (_timing.CurTime < time)
                continue;

            _wakeAt.Remove(station);
            Announce(station, "funky-low-power-wake-announcement");
        }
    }

    // every station with a switch starts asleepy
    private void OnRunLevelChanged(GameRunLevelChangedEvent args)
    {
        if (args.New != GameRunLevel.InRound || !_cfg.GetCVar(LowPowerCVars.Enabled))
            return;

        var stations = new HashSet<EntityUid>();
        var query = EntityQueryEnumerator<MainPowerSwitchComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var mainSwitch, out var xform))
        {
            if (!mainSwitch.IgnoreAtRoundStart && _station.GetOwningStation(uid, xform) is { } station)
                stations.Add(station);
        }

        foreach (var station in stations)
        {
            Engage(station);
            _wakeAt[station] = _timing.CurTime + TimeSpan.FromSeconds(_cfg.GetCVar(LowPowerCVars.AnnounceDelay));
        }
    }

    // everything off except what people will prolly need
    public void Engage(EntityUid station, EntityUid? origin = null)
    {
        if (_lowPower.ContainsKey(station) || GetEssential(station) is not { } essential)
            return;

        _lowPower[station] = essential;
        _lighting.Refresh(station, origin);
        UpdateSwitches(station);
    }

    // rise and shine Mr. Freeman.
    public void Restore(EntityUid station, EntityUid? origin = null)
    {
        if (!_lowPower.Remove(station))
            return;

        _wakeAt.Remove(station);
        _lighting.SetMode(station, StationLightingSystem.Day, origin);
        UpdateSwitches(station);
    }

    public bool IsLowPower(EntityUid station)
    {
        return _lowPower.ContainsKey(station);
    }

    // what we turned off and haven't turned back on
    public IEnumerable<EntityUid> GetShed(EntityUid station)
    {
        return _shed.TryGetValue(station, out var shed) ? shed : [];
    }

    // off or back on, whichever it should be. lights are StationLightingSystem's problem
    public void UpdateMachine(EntityUid station, EntityUid uid)
    {
        if (!TryComp<ApcPowerReceiverComponent>(uid, out var receiver))
            return;

        if (!_lowPower.TryGetValue(station, out var essential))
        {
            if (_shed.TryGetValue(station, out var shed) && shed.Remove(uid))
                _power.SetPowerDisabled(uid, false, receiver);

            return;
        }

        // already off or never needed it
        if (receiver.PowerDisabled || !receiver.NeedsPower)
            return;

        if (HasComp<PoweredLightComponent>(uid) || _whitelist.IsWhitelistPass(essential, uid))
            return;

        _power.SetPowerDisabled(uid, true, receiver);
        _shed.GetOrNew(station).Add(uid);
    }

    private void OnFlip(Entity<MainPowerSwitchComponent> ent, ref MainPowerFlipMessage args)
    {
        if (!_power.IsPowered(ent.Owner) || _station.GetOwningStation(ent.Owner) is not { } station)
            return;

        if (!_access.IsAllowed(args.Actor, ent))
        {
            _popup.PopupEntity(Loc.GetString("funky-low-power-denied"), ent, args.Actor);
            return;
        }

        if (_nextFlip.TryGetValue(station, out var next) && _timing.CurTime < next)
        {
            _popup.PopupEntity(Loc.GetString("funky-low-power-cooldown"), ent, args.Actor);
            return;
        }

        _nextFlip[station] = _timing.CurTime + FlipCooldown;
        _audio.PlayPvs(FlipSound, ent);

        if (_lowPower.ContainsKey(station))
        {
            Restore(station, ent);
            Announce(station, "funky-low-power-restored-announcement");
            _adminLog.Add(LogType.Action, LogImpact.Medium, $"{ToPrettyString(args.Actor):player} restored main power");
        }
        else
        {
            Engage(station, ent);
            Announce(station, "funky-low-power-engaged-announcement");
            _adminLog.Add(LogType.Action, LogImpact.High, $"{ToPrettyString(args.Actor):player} put the station in low power");
        }
    }

    // any switch will do since they're all the same prototype anyway
    private EntityWhitelist? GetEssential(EntityUid station)
    {
        var query = EntityQueryEnumerator<MainPowerSwitchComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var comp, out var xform))
        {
            if (_station.GetOwningStation(uid, xform) == station)
                return comp.Essential;
        }

        return null;
    }

    private void UpdateSwitches(EntityUid station)
    {
        var query = EntityQueryEnumerator<MainPowerSwitchComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var comp, out var xform))
        {
            if (_station.GetOwningStation(uid, xform) != station)
                continue;

            comp.LowPower = _lowPower.ContainsKey(station);
            comp.NextFlip = _nextFlip.GetValueOrDefault(station);
            Dirty(uid, comp);
        }
    }

    // no wake up call with no sis/tr
    private void Announce(EntityUid station, string locId)
    {
        if (TerminatingOrDeleted(station) || _cfg.GetCVar(SistrCVars.SistrRequired) && !_sistr.StationHasFunctionalCore(station))
            return;

        _chat.DispatchStationAnnouncement(station,
            Loc.GetString(locId),
            sender: Loc.GetString("chat-manager-sender-sistr"),
            colorOverride: Color.FromHex("#f9a524"));
    }
}
