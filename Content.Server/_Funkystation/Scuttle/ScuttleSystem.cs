using System.Linq;
using System.Numerics;
using Content.Server._Funkystation.Lighting;
using Content.Server._Funkystation.SistrCore;
using Content.Server.Chat.Systems;
using Content.Server.GameTicking;
using Content.Server.Nuke;
using Content.Server.RoundEnd;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Systems;
using Content.Server.Station.Systems;
using Content.Shared._ES.Camera;
using Content.Shared._Funkystation.CCVar;
using Content.Shared.Access.Systems;
using Content.Shared.Administration.Logs;
using Content.Shared.AlertLevel;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Content.Shared.Interaction;
using Content.Shared.Nuke;
using Content.Shared.Popups;
using Robust.Shared.Configuration;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Funkystation.Scuttle;

public sealed partial class ScuttleSystem : EntitySystem
{
    [Dependency] private AccessReaderSystem _access = null!;
    [Dependency] private ISharedAdminLogManager _adminLog = null!;
    [Dependency] private AlertLevelSystem _alert = null!;
    [Dependency] private ChatSystem _chat = null!;
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private DockingSystem _docking = null!;
    [Dependency] private GameTicker _ticker = null!;
    [Dependency] private StationBlackoutSystem _blackout = null!;
    [Dependency] private SharedPhysicsSystem _physics = null!;
    [Dependency] private SharedPopupSystem _popup = null!;
    [Dependency] private ESScreenshakeSystem _shake = null!;
    [Dependency] private RoundEndSystem _roundEnd = null!;
    [Dependency] private SistrCoreSystem _sistr = null!;
    [Dependency] private StationSystem _station = null!;
    [Dependency] private ThrusterSystem _thruster = null!;
    [Dependency] private IGameTiming _timing = null!;

    private static readonly ProtoId<AlertLevelPrototype> ScuttleLevel = "DeltaNuke";
    private const string BlackoutSource = "scuttle";
    private const float StoppedSpeed = 0.1f;
    private static readonly TimeSpan MaxBrakeTime = TimeSpan.FromSeconds(30);

    public bool Active { get; private set; }

    private TimeSpan _unlockAt;
    private TimeSpan _launchAt;
    private TimeSpan _endAt;
    private bool _unlockAnnounced;
    private bool _autoLaunched;

    private readonly Dictionary<EntityUid, (ProtoId<AlertLevelPrototype> Level, bool Locked)> _previousLevels = new();
    private readonly HashSet<EntityUid> _launched = new();
    private readonly Dictionary<EntityUid, (Vector2 Direction, TimeSpan BurnUntil, TimeSpan BrakeAt)> _thrusting = new();

    // round cleanup and the button
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => Reset());
        SubscribeLocalEvent<PodLaunchButtonComponent, ActivateInWorldEvent>(OnLaunchButton);
    }

    // begins the end
    public void Start()
    {
        Reset();
        Active = true;

        var now = _timing.CurTime;
        var launch = _cfg.GetCVar(ScuttleCVars.LaunchTime);
        var unlock = Math.Min(_cfg.GetCVar(ScuttleCVars.UnlockTime), launch);

        _unlockAt = now + TimeSpan.FromSeconds(unlock);
        _launchAt = now + TimeSpan.FromSeconds(launch);
        _endAt = _launchAt + TimeSpan.FromSeconds(_cfg.GetCVar(ScuttleCVars.RoundEndDelay));

        foreach (var station in GetStations())
        {
            if (!TryComp<AlertLevelComponent>(station, out var alert))
                continue;

            _previousLevels[station] = (alert.CurrentAlertLevel, alert.IsLevelLocked);
            _alert.SetLevel(station, ScuttleLevel, force: true, locked: true);
        }

        foreach (var station in GetStations())
        {
            _blackout.Blackout(station, BlackoutSource, _sistr.GetCore(station));
        }
    }

    // shitmin mercy
    public void Cancel()
    {
        foreach (var (station, previous) in _previousLevels)
        {
            if (!HasArmedNuke(station))
                _alert.SetLevel(station, previous.Level, force: true, locked: previous.Locked);
        }

        foreach (var station in GetStations())
        {
            _blackout.Restore(station, BlackoutSource, _sistr.GetCore(station));
        }
        Announce("funky-scuttle-cancelled-announcement");
        Reset();
    }

    private void Reset()
    {
        Active = false;
        _unlockAnnounced = false;
        _autoLaunched = false;
        _previousLevels.Clear();
        _launched.Clear();
        _thrusting.Clear();
    }

    // countdown
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        UpdateThrust();

        if (!Active || _ticker.RunLevel != GameRunLevel.InRound)
            return;

        var now = _timing.CurTime;

        if (!_unlockAnnounced && now >= _unlockAt)
        {
            _unlockAnnounced = true;
            Announce("funky-scuttle-pods-unlocked-announcement");
        }

        if (!_autoLaunched && now >= _launchAt)
        {
            _autoLaunched = true;
            Announce("funky-scuttle-pods-launched-announcement");

            var pods = EntityQueryEnumerator<EscapePodComponent, ShuttleComponent>();
            var launched = false;
            while (pods.MoveNext(out var uid, out _, out _))
            {
                launched |= Launch(uid);
            }

            // big ol shake
            if (launched)
                ShakeStations(0.6f);
        }

        if (now < _endAt)
            return;
        Active = false;
        _roundEnd.EndRound();
    }

    // early launch from inside the pod
    private void OnLaunchButton(Entity<PodLaunchButtonComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        args.Handled = true;

        if (Transform(ent).GridUid is not { } pod || !HasComp<EscapePodComponent>(pod))
            return;

        if (!Active || _timing.CurTime < _unlockAt)
        {
            _popup.PopupEntity(Loc.GetString("funky-scuttle-pod-button-locked"), ent, args.User);
            return;
        }

        if (!_access.IsAllowed(args.User, ent))
        {
            _popup.PopupEntity(Loc.GetString("funky-scuttle-pod-button-denied"), ent, args.User);
            return;
        }

        if (!Launch(pod))
            return;

        ShakeStations(0.4f);

        _adminLog.Add(LogType.Action, LogImpact.High, $"{ToPrettyString(args.User):player} launched {ToPrettyString(pod):pod} early");
    }

    // undock and thrust
    private bool Launch(EntityUid pod)
    {
        if (!_launched.Add(pod))
            return false;

        var direction = GetAwayDirection(pod);
        _docking.UndockDocks(pod);

        var burnUntil = _timing.CurTime + TimeSpan.FromSeconds(_cfg.GetCVar(ScuttleCVars.PodThrustTime));
        var brakeAt = burnUntil + TimeSpan.FromSeconds(_cfg.GetCVar(ScuttleCVars.PodCoastTime));
        _thrusting[pod] = (direction, burnUntil, brakeAt);
        return true;
    }

    // cardinal direction pointing away from the dock
    private Vector2 GetAwayDirection(EntityUid pod)
    {
        var docks = EntityQueryEnumerator<DockingComponent, TransformComponent>();
        while (docks.MoveNext(out _, out var dock, out var xform))
        {
            if (xform.GridUid != pod || dock.DockedWith == null)
                continue;

            var center = CompOrNull<PhysicsComponent>(pod)?.LocalCenter ?? Vector2.Zero;
            var away = center - xform.LocalPosition;

            return MathF.Abs(away.X) > MathF.Abs(away.Y)
                ? new Vector2(MathF.Sign(away.X), 0f)
                : new Vector2(0f, MathF.Sign(away.Y));
        }

        return Vector2.UnitY; // godo
    }

    // thrust, coast, then counter-burn retrograde to a stop. I love KSP
    private void UpdateThrust()
    {
        var now = _timing.CurTime;

        foreach (var (pod, (direction, burnUntil, brakeAt)) in _thrusting.ToArray())
        {
            if (!TryComp<ShuttleComponent>(pod, out var shuttle) || !TryComp<PhysicsComponent>(pod, out var body))
            {
                _thrusting.Remove(pod);
                continue;
            }

            if (now < burnUntil)
            {
                Burn(pod, shuttle, body, direction);
                continue;
            }

            if (now < brakeAt)
            {
                _thruster.DisableLinearThrusters(shuttle);
                continue;
            }

            var away = Transform(pod).LocalRotation.RotateVec(direction);
            if (Vector2.Dot(body.LinearVelocity, away) > StoppedSpeed && now < brakeAt + MaxBrakeTime)
            {
                Burn(pod, shuttle, body, -direction);
                continue;
            }

            _thruster.DisableLinearThrusters(shuttle);
            _physics.SetLinearVelocity(pod, Vector2.Zero, body: body);
            _physics.SetAngularVelocity(pod, 0f, body: body);
            _thrusting.Remove(pod);
        }
    }

    private void Burn(EntityUid pod, ShuttleComponent shuttle, PhysicsComponent body, Vector2 direction)
    {
        var flag = direction.X > 0f ? DirectionFlag.East
            : direction.X < 0f ? DirectionFlag.West
            : direction.Y > 0f ? DirectionFlag.North
            : DirectionFlag.South;

        var thrust = shuttle.LinearThrust[(int) Math.Log2((int) flag)];
        if (thrust <= 0f)
            thrust = shuttle.LinearThrust.Max();

        _thruster.EnableLinearThrustDirection(shuttle, flag);

        var rotation = Transform(pod).LocalRotation;
        _physics.WakeBody(pod, body: body);
        _physics.ApplyForce(pod, rotation.RotateVec(direction) * thrust, body: body);
    }

    private void ShakeStations(float trauma)
    {
        var shake = new ESScreenshakeParameters { Trauma = trauma, DecayRate = 0.1f, Frequency = 0.01f };
        foreach (var station in GetStations())
        {
            _shake.Screenshake(_station.GetInOwningStation(station), shake, null);
        }
    }

    private HashSet<EntityUid> GetStations()
    {
        var stations = new HashSet<EntityUid>();
        var query = EntityQueryEnumerator<StationEmergencyShuttleComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            stations.Add(uid);
        }

        return stations;
    }

    private bool HasArmedNuke(EntityUid station)
    {
        var query = EntityQueryEnumerator<NukeComponent>();
        while (query.MoveNext(out var uid, out var nuke))
        {
            if (nuke.Status == NukeStatus.ARMED && _station.GetOwningStation(uid) == station)
                return true;
        }

        return false;
    }

    private void Announce(string locId)
    {
        _chat.DispatchGlobalAnnouncement(Loc.GetString(locId),
            sender: Loc.GetString("chat-manager-sender-sistr"),
            colorOverride: Color.FromHex("#f9a524"));
    }
}
