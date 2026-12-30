using System.Linq;
using Content.Server._Funkystation.Lockers;
using Content.Server.Chat.Managers;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Systems;
using Content.Server.Spawners.Components;
using Content.Server.Spawners.EntitySystems;
using Content.Server.Station.Systems;
using Content.Shared._Funkystation.CCVar;
using Content.Shared.Bed.Cryostorage;
using Content.Shared.Body.Components;
using Content.Shared.Chat;
using Content.Shared.Clothing.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Components;
using Content.Shared.Inventory;
using Content.Shared.Inventory.VirtualItem;
using Content.Shared.Roles;
using Content.Shared.Storage.EntitySystems;
using Robust.Shared.Configuration;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Funkystation.Cryo;

// puts people in cryo and their stuff in the lockers
public sealed partial class CryoSpawnSystem : EntitySystem
{
    [Dependency] private IChatManager _chat = null!;
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private SharedContainerSystem _container = null!;
    [Dependency] private CryoEyesSystem _eyes = null!;
    [Dependency] private SharedHandsSystem _hands = null!;
    [Dependency] private InventorySystem _inventory = null!;
    [Dependency] private LockerBankSystem _lockers = null!;
    [Dependency] private IRobustRandom _random = null!;
    [Dependency] private ReservedForSystem _reserved = null!;
    [Dependency] private StationSpawningSystem _spawning = null!;
    [Dependency] private StationSystem _station = null!;
    [Dependency] private SharedStorageSystem _storage = null!;

    private static readonly EntProtoId CryoSuit = "FunkyClothingUniformJumpsuitCryo";
    private static readonly EntProtoId SlopToken = "FunkySlopToken";
    private static readonly string[] Pockets = ["pocket1", "pocket2"];

    // already have a cell to wake up in
    private static readonly ProtoId<JobPrototype>[] NoCryoJobs = ["FunkyPrisoner"];

    // go first, upstream spawning fallback
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PlayerSpawningEvent>(OnSpawning,
            before: [typeof(ContainerSpawnPointSystem), typeof(ArrivalsSystem), typeof(SpawnPointSystem)]);
    }

    // stows gear a tick late, just so records and uplinks and whatnot see your shii first
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<CryoSleeperComponent>();
        while (query.MoveNext(out var uid, out var sleeper))
        {
            if (sleeper.Stowed)
                continue;

            sleeper.Stowed = true;
            _eyes.Fill(uid, sleeper.Station, sleeper.Job);
            StowBelongings((uid, sleeper));
        }
    }

    private void OnSpawning(PlayerSpawningEvent args)
    {
        if (args.SpawnResult != null || args.Station is not { } station || !_cfg.GetCVar(CryoCVars.Enabled))
            return;

        // not automa of course
        if (ProtoMan.Resolve(args.Job, out var job) && job.JobEntity != null)
            return;

        if (args.Job is { } id && NoCryoJobs.Contains(id))
        {
            SpawnAtJob(args, station, id);
            return;
        }

        var pods = GetPods(station, args.Job);
        if (pods.Count == 0)
            return;

        var mob = _spawning.SpawnPlayerMob(Transform(pods[0].Pod).Coordinates, args.Job, args.HumanoidCharacterProfile, station);

        foreach (var (pod, container) in pods)
        {
            if (!_container.Insert(mob, container, Transform(pod)))
                continue;

            var sleeper = EnsureComp<CryoSleeperComponent>(mob);
            sleeper.Station = station;
            sleeper.Job = args.Job;
            sleeper.Comfy = HasComp<ComfyCryoPodComponent>(pod);
            _eyes.Close(mob);
            args.SpawnResult = mob;
            return;
        }

        Del(mob);
    }

    // upstream dumps latejoiners wherever the fuck, so doing it here
    private void SpawnAtJob(PlayerSpawningEvent args, EntityUid station, ProtoId<JobPrototype> job)
    {
        var spots = new List<EntityCoordinates>();

        var query = EntityQueryEnumerator<SpawnPointComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var spawn, out var xform))
        {
            if (spawn.SpawnType == SpawnPointType.Job && spawn.Job == job && _station.GetOwningStation(uid, xform) == station)
                spots.Add(xform.Coordinates);
        }

        if (spots.Count == 0)
            return;

        args.SpawnResult = _spawning.SpawnPlayerMob(_random.Pick(spots), job, args.HumanoidCharacterProfile, station);
    }

    // emptiest pods first. your own reserved ones, then spawners, then random ones
    private List<(EntityUid Pod, BaseContainer Container)> GetPods(EntityUid station, ProtoId<JobPrototype>? job)
    {
        var mine = new List<(EntityUid Pod, BaseContainer Container)>();
        var spawners = new List<(EntityUid Pod, BaseContainer Container)>();
        var others = new List<(EntityUid Pod, BaseContainer Container)>();

        var query = EntityQueryEnumerator<CryostorageComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var cryo, out var xform))
        {
            if (HasComp<EscapePodComponent>(xform.GridUid) || _station.GetOwningStation(uid, xform) != station)
                continue;

            if (!_container.TryGetContainer(uid, cryo.ContainerId, out var container))
                continue;

            if (!_reserved.CanUse(uid, job, out var reserved))
                continue;

            if (reserved)
                mine.Add((uid, container));
            else if (TryComp<ContainerSpawnPointComponent>(uid, out var spawner) && spawner.Job == null)
                spawners.Add((uid, container));
            else
                others.Add((uid, container));
        }

        var pods = mine.Count > 0 ? mine : spawners.Count > 0 ? spawners : others;
        _random.Shuffle(pods);
        return pods.OrderBy(p => p.Container.ContainedEntities.Count).ToList();
    }

    // strip, lock it up, hand over a key
    private void StowBelongings(Entity<CryoSleeperComponent> ent)
    {
        // no lockers on this map keep your stuff
        if (!_lockers.TryAssign(ent.Comp.Station, ent.Comp.Job, Name(ent), Transform(ent).Coordinates, out var compartment, out var key))
        {
            Greet(ent, Loc.GetString("funky-cryo-wake"));
            return;
        }

        var breathing = GetBreathingGear(ent);

        foreach (var item in _inventory.GetHandOrInventoryEntities(ent.Owner).ToArray())
        {
            if (TerminatingOrDeleted(item) || breathing.Contains(item))
                continue;

            if (HasComp<UnremoveableComponent>(item) || HasComp<VirtualItemComponent>(item) || HasComp<AttachedClothingComponent>(item))
                continue;

            var slot = _inventory.TryGetContainingSlot(item, out var slotDef) ? slotDef.Name : null;

            // bags mostly
            if (!_storage.Insert(compartment, item, out _, playSound: false, stackAutomatically: false))
                _lockers.StowOversized(compartment, item, slot);
        }

        if (IsSlotFree(ent, "jumpsuit"))
            _inventory.TryEquip(ent, SpawnAttachedTo(CryoSuit, Transform(ent).Coordinates), "jumpsuit", silent: true, force: true);

        Give(ent, key);
        Give(ent, SpawnAttachedTo(SlopToken, Transform(ent).Coordinates));
        Greet(ent, Loc.GetString("funky-cryo-wake-locker", ("locker", Name(compartment))));
    }

    private void Greet(EntityUid mob, string message)
    {
        if (!TryComp<ActorComponent>(mob, out var actor))
            return;

        var wrapped = Loc.GetString("funky-cryo-wake-wrap", ("message", message));
        _chat.ChatMessageToOne(ChatChannel.Server, message, wrapped, default, false, actor.PlayerSession.Channel);
    }

    // while it would be very funny if vox and the crab guys had to scramble to their locker otherwise they die, maybe lets not
    private HashSet<EntityUid> GetBreathingGear(EntityUid mob)
    {
        var gear = new HashSet<EntityUid>();
        if (!TryComp<InternalsComponent>(mob, out var internals) || internals.GasTankEntity is not { } tank)
            return gear;

        gear.Add(tank);
        gear.UnionWith(internals.BreathTools);
        return gear;
    }

    private bool IsSlotFree(EntityUid mob, string slot)
    {
        return _inventory.TryGetSlotContainer(mob, slot, out var container, out _) && container.ContainedEntity == null;
    }

    // pockets, then hands, then the floor
    private void Give(EntityUid mob, EntityUid item)
    {
        if (Pockets.Any(pocket => IsSlotFree(mob, pocket) && _inventory.TryEquip(mob, item, pocket, silent: true, force: true)))
        {
            return;
        }

        _hands.PickupOrDrop(mob, item, checkActionBlocker: false, animate: false);
    }
}
