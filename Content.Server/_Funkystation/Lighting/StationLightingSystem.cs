using System.Linq;
using System.Numerics;
using Content.Server._Funkystation.LowPower;
using Content.Server.Light.Components;
using Content.Server.Light.EntitySystems;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.Shuttles.Components;
using Content.Server.Station.Systems;
using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.Lighting;
using Content.Shared.Access.Systems;
using Content.Shared.Administration.Logs;
using Content.Shared.Database;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Content.Shared.Popups;
using Content.Shared.Station.Components;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Funkystation.Lighting;

// time of day, and switching the station over one room at a time
public sealed partial class StationLightingSystem : EntitySystem
{
    [Dependency] private AccessReaderSystem _access = null!;
    [Dependency] private ISharedAdminLogManager _adminLog = null!;
    [Dependency] private SharedAudioSystem _audio = null!;
    [Dependency] private StationBlackoutSystem _blackout = null!;
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private EmergencyLightSystem _emergency = null!;
    [Dependency] private SharedPoweredLightSystem _light = null!;
    [Dependency] private LowPowerSystem _lowPower = null!;
    [Dependency] private SharedPopupSystem _popup = null!;
    [Dependency] private PowerReceiverSystem _power = null!;
    [Dependency] private StationSystem _station = null!;
    [Dependency] private IGameTiming _timing = null!;
    [Dependency] private SharedTransformSystem _transform = null!;

    public static readonly ProtoId<LightingModePrototype> Day = "FunkyLightingDay";

    private const string ModeSource = "lighting";
    private const string FlickSource = "lighting-flick";
    private const float ChunkSize = 10f;
    private static readonly TimeSpan FlickTime = TimeSpan.FromSeconds(0.35);
    private static readonly SoundSpecifier SwitchSound = new SoundPathSpecifier("/Audio/Machines/machine_switch.ogg");
    private static readonly AudioParams WaveParams = AudioParams.Default.WithVolume(3f).WithVariation(0.08f).WithMaxDistance(12f);
    private static readonly SoundSpecifier ClunkSound = new SoundCollectionSpecifier("FunkyLightClunk", WaveParams);
    private static readonly SoundSpecifier CutSound = new SoundCollectionSpecifier("FunkyLightCut", WaveParams);

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<LightingConsoleComponent, SetLightingModeMessage>(OnSetMode);
        SubscribeLocalEvent<LightingConsoleComponent, MapInitEvent>(OnConsoleInit);
    }

    // kachunk
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<StationLightingComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            for (var i = comp.Wave.Count - 1; i >= 0; i--)
            {
                var group = comp.Wave[i];
                if (_timing.CurTime < group.Time)
                    continue;

                if (!group.Flicked)
                {
                    Flick((uid, comp), group);
                    continue;
                }

                comp.Wave.RemoveAt(i);
                foreach (var thing in group.Entities)
                {
                    Apply((uid, comp), thing);
                }

                if (comp.Wave.Count == 0)
                    UpdateConsoles(uid);
            }
        }
    }

    private void OnSetMode(Entity<LightingConsoleComponent> ent, ref SetLightingModeMessage args)
    {
        if (!_power.IsPowered(ent.Owner) || _station.GetOwningStation(ent.Owner) is not { } station)
            return;

        if (!ProtoMan.HasIndex(args.Mode) || ent.Comp.Mode == args.Mode)
            return;

        if (!_access.IsAllowed(args.Actor, ent))
        {
            _popup.PopupEntity(Loc.GetString("funky-lighting-denied"), ent, args.Actor);
            return;
        }

        if (_lowPower.IsLowPower(station))
        {
            _popup.PopupEntity(Loc.GetString("funky-lighting-locked"), ent, args.Actor);
            return;
        }

        // let the last one finish
        if (IsSwitching(station))
        {
            _popup.PopupEntity(Loc.GetString("funky-lighting-busy"), ent, args.Actor);
            return;
        }

        _audio.PlayPvs(SwitchSound, ent);
        SetMode(station, args.Mode, ent);
        _adminLog.Add(LogType.Action, LogImpact.Medium, $"{ToPrettyString(args.Actor):player} set the station lighting to {args.Mode}");
    }

    public bool IsSwitching(EntityUid station)
    {
        return TryComp<StationLightingComponent>(station, out var lighting) && lighting.Wave.Count > 0;
    }

    private void OnConsoleInit(Entity<LightingConsoleComponent> ent, ref MapInitEvent args)
    {
        if (_station.GetOwningStation(ent.Owner) is { } station)
            UpdateConsole(ent, station);
    }

    // new lights match the rest, PoweredLightSystem calls this
    public void MatchStation(Entity<PoweredLightComponent> ent)
    {
        if (_station.GetOwningStation(ent.Owner) is { } station && TryComp<StationLightingComponent>(station, out var lighting))
            ApplyLight((station, lighting), ent);
    }

    public void SetMode(EntityUid station, ProtoId<LightingModePrototype> mode, EntityUid? origin)
    {
        EnsureComp<StationLightingComponent>(station).Mode = mode;
        Refresh(station, origin);
    }

    // brings everything in line, spreading out from the origin. no origin is instant
    public void Refresh(EntityUid station, EntityUid? origin)
    {
        var comp = EnsureComp<StationLightingComponent>(station);
        comp.Wave.Clear();

        var things = GetEverything(station);

        if (origin is { } start)
        {
            comp.Wave = GetWave(things, start);
        }
        else
        {
            foreach (var thing in things)
            {
                Apply((station, comp), thing);
            }
        }

        UpdateConsoles(station);
    }

    private HashSet<EntityUid> GetEverything(EntityUid station)
    {
        var things = new HashSet<EntityUid>(_lowPower.GetShed(station));

        var query = EntityQueryEnumerator<ApcPowerReceiverComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.GridUid is not { } grid || CompOrNull<StationMemberComponent>(grid)?.Station != station)
                continue;

            if (HasComp<EscapePodComponent>(grid) && !HasComp<EmergencyLightComponent>(uid))
                continue;

            things.Add(uid);
        }

        return things;
    }

    private List<LightingGroup> GetWave(HashSet<EntityUid> things, EntityUid origin)
    {
        var groups = new Dictionary<object, LightingGroup>();
        var start = _transform.GetMapCoordinates(origin);

        foreach (var uid in things)
        {
            if (TerminatingOrDeleted(uid))
                continue;

            // no apc means you get lumped in with your neighbors
            object key = CompOrNull<ApcPowerReceiverComponent>(uid)?.Provider?.Net is { } net
                ? net
                : (_transform.GetMapCoordinates(uid).Position / ChunkSize).Floored();

            groups.GetOrNew(key).Entities.Add(uid);
        }

        var distances = new Dictionary<LightingGroup, float>();
        foreach (var group in groups.Values)
        {
            distances[group] = Measure(group, start);
        }

        var furthest = Math.Max(1f, distances.Values.DefaultIfEmpty().Max());
        var duration = Math.Max(0f, _cfg.GetCVar(LightingCVars.WaveTime));

        foreach (var (group, distance) in distances)
        {
            group.Time = _timing.CurTime + TimeSpan.FromSeconds(distance / furthest * duration);
        }

        return distances.Keys.ToList();
    }

    // how far the middle of the room is, and which light should do the clunking
    private float Measure(LightingGroup group, MapCoordinates start)
    {
        var center = group.Entities.Aggregate(Vector2.Zero, (current, uid) => current + _transform.GetMapCoordinates(uid).Position);
        center /= group.Entities.Count;

        var closest = float.MaxValue;
        foreach (var uid in group.Entities)
        {
            if (!HasComp<PoweredLightComponent>(uid))
                continue;

            var distance = (_transform.GetMapCoordinates(uid).Position - center).LengthSquared();
            if (distance >= closest)
                continue;

            closest = distance;
            group.Speaker = uid;
        }

        return (center - start.Position).Length();
    }

    private void Flick(Entity<StationLightingComponent> station, LightingGroup group)
    {
        group.Flicked = true;
        group.Time = _timing.CurTime + FlickTime;

        // dark and staying dark
        var dark = IsDark(station);
        var clunk = !dark;

        foreach (var uid in group.Entities)
        {
            if (!TryComp<PoweredLightComponent>(uid, out var light) || !light.CurrentLit)
                continue;

            clunk = true;
            _blackout.SetSource(uid, station, FlickSource, true);
            _light.SetState(uid, light.On, light);
        }

        if (clunk && group.Speaker is { } speaker && !TerminatingOrDeleted(speaker))
            _audio.PlayPvs(dark ? CutSound : ClunkSound, speaker);
    }

    private void Apply(Entity<StationLightingComponent> station, EntityUid uid)
    {
        if (TerminatingOrDeleted(uid))
            return;

        _lowPower.UpdateMachine(station, uid);

        if (TryComp<PoweredLightComponent>(uid, out var light))
            ApplyLight(station, (uid, light));

        if (TryComp<EmergencyLightComponent>(uid, out var emergency))
            _emergency.SetGlow((uid, emergency), IsEmergencyOnly(station));
    }

    private void ApplyLight(Entity<StationLightingComponent> station, Entity<PoweredLightComponent> light)
    {
        var off = IsDark(station);
        _blackout.SetSource(light, station, ModeSource, off);
        _blackout.SetSource(light, station, FlickSource, false);

        if (off || station.Comp.Mode == Day || !ProtoMan.Resolve(station.Comp.Mode, out var mode))
        {
            RemComp<LightingTintComponent>(light);
        }
        else
        {
            var tint = EnsureComp<LightingTintComponent>(light);
            tint.Tint = mode.Tint;
            tint.Energy = mode.Energy;
            tint.Radius = mode.Radius;
            tint.PowerUse = mode.PowerUse;
            Dirty(light.Owner, tint);
        }

        _light.SetState(light, light.Comp.On, light.Comp);
    }

    private bool IsDark(Entity<StationLightingComponent> station)
    {
        return station.Comp.Blackouts.Count > 0 || IsEmergencyOnly(station);
    }

    // low power beats whatever the mode is
    private bool IsEmergencyOnly(Entity<StationLightingComponent> station)
    {
        return _lowPower.IsLowPower(station) || ProtoMan.Resolve(station.Comp.Mode, out var mode) && mode.EmergencyOnly;
    }

    private void UpdateConsoles(EntityUid station)
    {
        var query = EntityQueryEnumerator<LightingConsoleComponent>();
        while (query.MoveNext(out var uid, out var console))
        {
            if (_station.GetOwningStation(uid) == station)
                UpdateConsole((uid, console), station);
        }
    }

    private void UpdateConsole(Entity<LightingConsoleComponent> ent, EntityUid station)
    {
        ent.Comp.Mode = CompOrNull<StationLightingComponent>(station)?.Mode ?? Day;
        ent.Comp.Locked = _lowPower.IsLowPower(station);
        ent.Comp.Busy = IsSwitching(station);
        Dirty(ent);
    }
}
