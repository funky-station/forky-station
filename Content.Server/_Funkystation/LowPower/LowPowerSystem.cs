using System.Linq;
using Content.Server._Funkystation.Lighting;
using Content.Server._Funkystation.SistrCore;
using Content.Server.Chat.Systems;
using Content.Server.GameTicking;
using Content.Server.Light.EntitySystems;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.Shuttles.Components;
using Content.Server.Station.Systems;
using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.LowPower;
using Content.Shared.Access.Systems;
using Content.Shared.Administration.Logs;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Content.Shared.Light.Components;
using Content.Shared.Popups;
using Content.Shared.Station.Components;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Server._Funkystation.LowPower;

// keeps the station on low power until someone in engineering turns it on
public sealed partial class LowPowerSystem : EntitySystem
{
    [Dependency] private AccessReaderSystem _access = null!;
    [Dependency] private ISharedAdminLogManager _adminLog = null!;
    [Dependency] private SharedAudioSystem _audio = null!;
    [Dependency] private StationBlackoutSystem _blackout = null!;
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private ChatSystem _chat = null!;
    [Dependency] private EmergencyLightSystem _emergency = null!;
    [Dependency] private SharedPopupSystem _popup = null!;
    [Dependency] private PowerReceiverSystem _power = null!;
    [Dependency] private SistrCoreSystem _sistr = null!;
    [Dependency] private StationSystem _station = null!;
    [Dependency] private IGameTiming _timing = null!;
    [Dependency] private EntityWhitelistSystem _whitelist = null!;

    private const string BlackoutSource = "low-power";
    private static readonly TimeSpan FlipCooldown = TimeSpan.FromSeconds(10);
    private static readonly SoundSpecifier FlipSound = new SoundPathSpecifier("/Audio/Machines/machine_switch.ogg");

    // station -> machines we turned off. in here means low power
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

    // everything off except what keeps people will prolly need
    public void Engage(EntityUid station)
    {
        if (_shed.ContainsKey(station) || GetEssential(station) is not { } essential)
            return;

        var shed = new HashSet<EntityUid>();
        var query = EntityQueryEnumerator<ApcPowerReceiverComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var receiver, out var xform))
        {
            if (xform.GridUid is not { } grid || HasComp<EscapePodComponent>(grid))
                continue;

            if (CompOrNull<StationMemberComponent>(grid)?.Station != station)
                continue;

            // already off or never needed it
            if (receiver.PowerDisabled || !receiver.NeedsPower)
                continue;

            // blackout deals with lights
            if (HasComp<PoweredLightComponent>(uid) || _whitelist.IsWhitelistPass(essential, uid))
                continue;

            _power.SetPowerDisabled(uid, true, receiver);
            shed.Add(uid);
        }

        _shed[station] = shed;
        _blackout.Blackout(station, BlackoutSource);
        _emergency.SetStationGlow(station, true);
        UpdateSwitches(station);
    }

    // rise and shine Mr. Freeman.
    public void Restore(EntityUid station)
    {
        if (!_shed.Remove(station, out var shed))
            return;

        foreach (var uid in shed)
        {
            if (!TerminatingOrDeleted(uid))
                _power.SetPowerDisabled(uid, false);
        }

        _wakeAt.Remove(station);
        _blackout.Restore(station, BlackoutSource);
        _emergency.SetStationGlow(station, false);
        UpdateSwitches(station);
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

        if (_shed.ContainsKey(station))
        {
            Restore(station);
            Announce(station, "funky-low-power-restored-announcement");
            _adminLog.Add(LogType.Action, LogImpact.Medium, $"{ToPrettyString(args.Actor):player} restored main power");
        }
        else
        {
            Engage(station);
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

            comp.LowPower = _shed.ContainsKey(station);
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
