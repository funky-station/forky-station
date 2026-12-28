using Content.Server._Funkystation.Lighting;
using Content.Server._Funkystation.Scuttle;
using Content.Server.Power.EntitySystems;
using Content.Server.RoundEnd;
using Content.Server.Station.Systems;
using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.Command;
using Content.Shared.Access.Systems;
using Content.Shared.Administration.Logs;
using Content.Shared.AlertLevel;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Paper;
using Content.Shared.Popups;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Funkystation.Command;

public sealed partial class ExecutiveOrdersConsoleSystem : EntitySystem
{
    [Dependency] private AccessReaderSystem _access = null!;
    [Dependency] private ISharedAdminLogManager _adminLog = null!;
    [Dependency] private AlertLevelSystem _alert = null!;
    [Dependency] private SharedAudioSystem _audio = null!;
    [Dependency] private StationBlackoutSystem _blackout = null!;
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private SharedHandsSystem _hands = null!;
    [Dependency] private StationLightingSystem _lighting = null!;
    [Dependency] private SharedPopupSystem _popup = null!;
    [Dependency] private PowerReceiverSystem _power = null!;
    [Dependency] private RoundEndSystem _roundEnd = null!;
    [Dependency] private ScuttleSystem _scuttle = null!;
    [Dependency] private StationSystem _station = null!;
    [Dependency] private IGameTiming _timing = null!;
    [Dependency] private UserInterfaceSystem _ui = null!;

    private static readonly ProtoId<AlertLevelPrototype> PacificationLevel = "Red";
    private static readonly ProtoId<AlertLevelPrototype> DeltaLevel = "DeltaNuke";
    private static readonly EntProtoId CodePaper = "NukeCodePaperStation";
    private static readonly SoundSpecifier PrintSound = new SoundPathSpecifier("/Audio/Machines/printer.ogg");
    private const string LightsSource = "executive-orders";

    private readonly HashSet<EntityUid> _pacified = new();
    private readonly HashSet<EntityUid> _darkened = new();
    private TimeSpan _nextRefresh;
    private TimeSpan _nextLightToggle;

    // cleanup and buttons
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => Reset());
        SubscribeLocalEvent<AlertLevelChangedEvent>(OnAlertChanged);
        SubscribeLocalEvent<ExecutiveOrdersConsoleComponent, BoundUIOpenedEvent>((uid, _, _) => UpdateConsole(uid));
        SubscribeLocalEvent<ExecutiveOrdersConsoleComponent, ExecutiveOrdersConsoleScuttleMessage>(OnScuttle);
        SubscribeLocalEvent<ExecutiveOrdersConsoleComponent, ExecutiveOrdersConsolePacifyMessage>(OnPacify);
        SubscribeLocalEvent<ExecutiveOrdersConsoleComponent, ExecutiveOrdersConsoleLightsMessage>(OnLights);
    }

    private void Reset()
    {
        _pacified.Clear();
        _darkened.Clear();
        _nextRefresh = TimeSpan.Zero;
        _nextLightToggle = TimeSpan.Zero;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.CurTime < _nextRefresh)
            return;

        _nextRefresh = _timing.CurTime + TimeSpan.FromSeconds(1);

        var query = EntityQueryEnumerator<ExecutiveOrdersConsoleComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            if (_ui.IsUiOpen(uid, ExecutiveOrdersConsoleUiKey.Key))
                UpdateConsole(uid);
        }
    }

    private void UpdateConsole(EntityUid console)
    {
        var station = _station.GetOwningStation(console);

        var canScuttle = station != null
            && _cfg.GetCVar(ScuttleCVars.Enabled)
            && !_scuttle.Active
            && !_roundEnd.IsRoundEndRequested();

        var canPacify = station is { } uid && CanDeclarePacification(uid);
        var lightsOut = station is { } dark && _darkened.Contains(dark);
        var pacified = station is { } law && _pacified.Contains(law);

        _ui.SetUiState(console, ExecutiveOrdersConsoleUiKey.Key, new ExecutiveOrdersConsoleState(canScuttle, canPacify, lightsOut, _scuttle.Active, pacified));
    }

    // you can't go back, Captain.
    private bool CanDeclarePacification(EntityUid station)
    {
        return !_pacified.Contains(station)
            && !_scuttle.Active
            && TryComp<AlertLevelComponent>(station, out var alert)
            && alert.CurrentAlertLevel != DeltaLevel;
    }

    private bool TryUse(EntityUid console, EntityUid user, out EntityUid station)
    {
        station = default;

        if (!_power.IsPowered(console))
            return false;

        if (!_access.IsAllowed(user, console))
        {
            _popup.PopupEntity(Loc.GetString("funky-executive-orders-denied"), console, user);
            return false;
        }

        if (_station.GetOwningStation(console) is not { } owner)
            return false;

        station = owner;
        return true;
    }

    private void OnScuttle(Entity<ExecutiveOrdersConsoleComponent> ent, ref ExecutiveOrdersConsoleScuttleMessage args)
    {
        if (!TryUse(ent, args.Actor, out _))
            return;

        if (!_cfg.GetCVar(ScuttleCVars.Enabled) || _scuttle.Active)
            return;

        _roundEnd.RequestRoundEnd(args.Actor, ent, checkCooldown: false, cantRecall: true);

        if (!_scuttle.Active)
        {
            _popup.PopupEntity(Loc.GetString("funky-executive-orders-unavailable"), ent, args.Actor);
            return;
        }

        _adminLog.Add(LogType.Action, LogImpact.Extreme, $"{ToPrettyString(args.Actor):player} authorized a scuttle");
        PrintNukeCode(ent, args.Actor);
        UpdateConsole(ent);
    }

    // parting gift :godo:
    private void PrintNukeCode(EntityUid console, EntityUid user)
    {
        var paper = SpawnAtPosition(CodePaper, Transform(console).Coordinates);
        if (!TryComp<PaperComponent>(paper, out var comp) || comp.Content.Length == 0)
        {
            QueueDel(paper);
            _popup.PopupEntity(Loc.GetString("funky-executive-orders-no-nuke"), console, user);
            return;
        }

        _hands.PickupOrDrop(user, paper);
        _audio.PlayPvs(PrintSound, console);
    }

    private void OnPacify(Entity<ExecutiveOrdersConsoleComponent> ent, ref ExecutiveOrdersConsolePacifyMessage args)
    {
        if (!TryUse(ent, args.Actor, out var station) || !CanDeclarePacification(station))
            return;

        _pacified.Add(station);
        _alert.SetLevel(station, PacificationLevel, force: true, locked: true);

        _darkened.Add(station);
        _blackout.Blackout(station, LightsSource, ent);
        _adminLog.Add(LogType.Action, LogImpact.Extreme, $"{ToPrettyString(args.Actor):player} declared pacification");
        UpdateConsole(ent);
    }

    // the one button on this console that won't kill literally everyone
    private void OnLights(Entity<ExecutiveOrdersConsoleComponent> ent, ref ExecutiveOrdersConsoleLightsMessage args)
    {
        if (!TryUse(ent, args.Actor, out var station) || _timing.CurTime < _nextLightToggle)
            return;

        if (_lighting.IsSwitching(station))
        {
            _popup.PopupEntity(Loc.GetString("funky-lighting-busy"), ent, args.Actor);
            return;
        }

        _nextLightToggle = _timing.CurTime + TimeSpan.FromSeconds(3);

        if (_darkened.Remove(station))
            _blackout.Restore(station, LightsSource, ent);
        else
        {
            _darkened.Add(station);
            _blackout.Blackout(station, LightsSource, ent);
        }

        _adminLog.Add(LogType.Action, LogImpact.High, $"{ToPrettyString(args.Actor):player} toggled the station blackout");
        UpdateConsole(ent);
    }

    // admins can still call off pacification from the alert command :yum:
    private void OnAlertChanged(ref AlertLevelChangedEvent args)
    {
        if (args.AlertLevel == PacificationLevel || args.AlertLevel == DeltaLevel)
            return;

        _pacified.Remove(args.Station);
    }

    // disarmed nuke drops back to pacification
    public bool TryRestorePacification(EntityUid station)
    {
        if (!_pacified.Contains(station))
            return false;

        _alert.SetLevel(station, PacificationLevel, force: true, locked: true);
        return true;
    }
}
