using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Numerics;
using Content.Server._Funkystation.Cryo;
using Content.Server.Station.Systems;
using Content.Shared._Funkystation.Lockers;
using Content.Shared.Administration.Logs;
using Content.Shared.Database;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.IdentityManagement;
using Content.Shared.Interaction;
using Content.Shared.Inventory;
using Content.Shared.Popups;
using Content.Shared.Roles;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Content.Shared.Tools;
using Content.Shared.Tools.Systems;
using Robust.Server.GameObjects;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._Funkystation.Lockers;

public sealed partial class LockerBankSystem : EntitySystem
{
    [Dependency] private ISharedAdminLogManager _adminLog = null!;
    [Dependency] private SharedAudioSystem _audio = null!;
    [Dependency] private SharedContainerSystem _container = null!;
    [Dependency] private SharedHandsSystem _hands = null!;
    [Dependency] private InventorySystem _inventory = null!;
    [Dependency] private MetaDataSystem _meta = null!;
    [Dependency] private SharedPopupSystem _popup = null!;
    [Dependency] private ReservedForSystem _reserved = null!;
    [Dependency] private StationSystem _station = null!;
    [Dependency] private SharedStorageSystem _storage = null!;
    [Dependency] private SharedToolSystem _tool = null!;
    [Dependency] private SharedTransformSystem _transform = null!;
    [Dependency] private UserInterfaceSystem _ui = null!;

    private static readonly ProtoId<ToolQualityPrototype> Prying = "Prying";
    private const string OversizedContainer = "oversized";

    // rows this close together count as the same room
    private const float RoomRange = 6f;

    // key, master key, or pry tool
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<LockerBankComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<LockerBankComponent, InteractUsingEvent>(OnInteractUsing);
        SubscribeLocalEvent<LockerBankComponent, ActivateInWorldEvent>(OnActivate);
        SubscribeLocalEvent<LockerBankComponent, LockerBankTryDoorMessage>(OnTryDoor);
        SubscribeLocalEvent<LockerBankComponent, LockerPryDoAfterEvent>(OnPried);
    }

    // picks a row letter nobody on this map is using
    private void OnMapInit(Entity<LockerBankComponent> ent, ref MapInitEvent args)
    {
        var map = Transform(ent).MapID;
        var taken = new HashSet<char>();

        var query = AllEntityQuery<LockerBankComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var comp, out var xform))
        {
            if (uid != ent.Owner && xform.MapID == map)
                taken.Add(comp.Row);
        }

        var row = 'A';
        while (row < 'Z' && taken.Contains(row))
        {
            row++;
        }

        ent.Comp.Row = row;
        _meta.SetEntityName(ent, Loc.GetString("funky-locker-bank-name", ("name", Name(ent)), ("row", row.ToString())));
    }

    // hands out a fresh locker and its key, from the closest room
    public bool TryAssign(EntityUid station, ProtoId<JobPrototype>? job, string owner, EntityCoordinates coords, out EntityUid compartment, out EntityUid key)
    {
        compartment = default;
        key = default;

        if (!TryFindBank(station, job, coords, out var bank))
            return false;

        var comp = bank.Value.Comp;
        var number = $"{comp.Row}-{comp.Lockers.Count + 1:D3}";

        compartment = SpawnAttachedTo(comp.Compartment, new EntityCoordinates(bank.Value, Vector2.Zero));
        _meta.SetEntityName(compartment, Loc.GetString("funky-locker-compartment-name", ("number", number)));
        EnsureComp<LockerCompartmentComponent>(compartment).Tenant = LockerNames.Shorten(owner);
        comp.Lockers.Add(compartment);

        key = SpawnAttachedTo(comp.Key, coords);
        _meta.SetEntityName(key, Loc.GetString("funky-locker-key-name", ("number", number)));

        var keyComp = EnsureComp<LockerKeyComponent>(key);
        keyComp.Bank = bank.Value;
        keyComp.Compartment = compartment;
        UpdateUi(bank.Value);
        return true;
    }

    // mostly for bags and whatnot
    public void StowOversized(EntityUid compartment, EntityUid item, string? slot)
    {
        if (!TryComp<LockerCompartmentComponent>(compartment, out var comp))
            return;

        if (_container.Insert(item, _container.EnsureContainer<Container>(compartment, OversizedContainer)))
            comp.Oversized[item] = slot;
    }

    private bool TryFindBank(EntityUid station, ProtoId<JobPrototype>? job, EntityCoordinates coords, [NotNullWhen(true)] out Entity<LockerBankComponent>? bank)
    {
        bank = null;
        var mine = new List<(Entity<LockerBankComponent> Bank, EntityCoordinates Coords)>();
        var others = new List<(Entity<LockerBankComponent> Bank, EntityCoordinates Coords)>();

        var query = EntityQueryEnumerator<LockerBankComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var comp, out var xform))
        {
            if (_station.GetOwningStation(uid, xform) != station || !_reserved.CanUse(uid, job, out var reserved))
                continue;

            (reserved ? mine : others).Add(((uid, comp), xform.Coordinates));
        }

        var banks = mine.Count > 0 ? mine : others;
        if (banks.Count == 0)
            return false;

        // closest row picks the room, emptiest row in it
        var closest = banks.MinBy(b => Distance(coords, b.Coords)).Coords;
        bank = banks.Where(b => Distance(closest, b.Coords) <= RoomRange)
            .MinBy(b => b.Bank.Comp.Lockers.Count)
            .Bank;
        return true;
    }

    // other maps are very far away
    private float Distance(EntityCoordinates a, EntityCoordinates b)
    {
        return a.TryDistance(EntityManager, _transform, b, out var distance) ? distance : float.MaxValue;
    }

    // skip ui if using a key
    private void OnInteractUsing(Entity<LockerBankComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        if (TryComp<LockerKeyComponent>(args.Used, out var key))
        {
            args.Handled = true;

            if (key.Bank == ent.Owner && key.Compartment is { } mine && !TerminatingOrDeleted(mine))
                OpenWithKey(ent, mine, args.User, true);
            else
                Rattle(ent, args.User, "funky-locker-wrong-row");

            return;
        }

        if (!HasComp<LockerMasterKeyComponent>(args.Used) && !_tool.HasQuality(args.Used, Prying))
            return;

        args.Handled = true;
        OpenDirectory(ent, args.User);
    }

    private void OnActivate(Entity<LockerBankComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        args.Handled = true;
        OpenDirectory(ent, args.User);
    }

    private void OpenDirectory(Entity<LockerBankComponent> ent, EntityUid user)
    {
        _ui.OpenUi(ent.Owner, LockerBankUiKey.Key, user);
        UpdateUi(ent);
    }

    private void UpdateUi(Entity<LockerBankComponent> ent)
    {
        if (!_ui.IsUiOpen(ent.Owner, LockerBankUiKey.Key))
            return;

        var doors = new List<LockerDoor>();
        foreach (var locker in ent.Comp.Lockers)
        {
            var comp = CompOrNull<LockerCompartmentComponent>(locker);
            doors.Add(new LockerDoor(comp?.Tenant ?? string.Empty, comp?.Broken ?? true));
        }

        _ui.SetUiState(ent.Owner, LockerBankUiKey.Key, new LockerBankState(ent.Comp.Row.ToString(), doors));
    }

    // uses whatever you're holding on the door you picked
    private void OnTryDoor(Entity<LockerBankComponent> ent, ref LockerBankTryDoorMessage args)
    {
        if (!TryGetLocker(ent, args.Number, out var locker))
            return;

        var user = args.Actor;
        var held = _hands.GetActiveItem(user);

        if (held != null && CompOrNull<LockerKeyComponent>(held)?.Compartment == locker.Value.Owner)
        {
            OpenWithKey(ent, locker.Value, user, true);
            return;
        }

        if (locker.Value.Comp.Broken)
        {
            Open(ent, locker.Value, user, false);
            return;
        }

        if (HasComp<LockerMasterKeyComponent>(held))
        {
            _adminLog.Add(LogType.Action, LogImpact.Medium, $"{ToPrettyString(user):player} opened {ToPrettyString(locker.Value):locker} with a master key");
            OpenWithKey(ent, locker.Value, user, false);
            return;
        }

        if (held is { } tool && _tool.HasQuality(tool, Prying))
        {
            StartPrying(ent, tool, user, args.Number);
            return;
        }

        Rattle(ent, user, "funky-locker-locked");
    }

    private void Rattle(Entity<LockerBankComponent> ent, EntityUid user, string locId)
    {
        _audio.PlayPvs(ent.Comp.LockedSound, ent);
        _popup.PopupEntity(Loc.GetString(locId), ent, user);
    }

    private void StartPrying(Entity<LockerBankComponent> ent, EntityUid tool, EntityUid user, int number)
    {
        if (!_tool.UseTool(tool, user, ent, ent.Comp.PryTime, Prying, new LockerPryDoAfterEvent(number)))
            return;

        _ui.CloseUi(ent.Owner, LockerBankUiKey.Key, user);
        _audio.PlayPvs(ent.Comp.PryStartSound, ent);
        _popup.PopupEntity(Loc.GetString("funky-locker-prying",
                ("user", Identity.Entity(user, EntityManager)),
                ("number", $"{ent.Comp.Row}-{number:D3}")),
            ent,
            PopupType.MediumCaution);
    }

    // that's not going to close again :godo:
    private void OnPried(Entity<LockerBankComponent> ent, ref LockerPryDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || !TryGetLocker(ent, args.Number, out var locker))
            return;

        args.Handled = true;
        locker.Value.Comp.Broken = true;

        _audio.PlayPvs(ent.Comp.PryDoneSound, ent);
        _adminLog.Add(LogType.Action, LogImpact.Medium, $"{ToPrettyString(args.User):player} pried open {ToPrettyString(locker.Value):locker}");
        UpdateUi(ent);
        Open(ent, locker.Value, args.User, false);
    }

    private bool TryGetLocker(Entity<LockerBankComponent> ent, int number, [NotNullWhen(true)] out Entity<LockerCompartmentComponent>? locker)
    {
        locker = null;

        if (number < 1 || number > ent.Comp.Lockers.Count)
            return false;

        var uid = ent.Comp.Lockers[number - 1];
        if (!TryComp<LockerCompartmentComponent>(uid, out var comp))
            return false;

        locker = (uid, comp);
        return true;
    }

    private void OpenWithKey(Entity<LockerBankComponent> ent, EntityUid compartment, EntityUid user, bool owner)
    {
        if (!_ui.IsUiOpen(compartment, StorageComponent.StorageUiKey.Key, user))
            _audio.PlayPvs(ent.Comp.KeySound, ent);

        Open(ent, compartment, user, owner);
    }

    private void Open(EntityUid bank, EntityUid compartment, EntityUid user, bool owner)
    {
        _ui.CloseUi(bank, LockerBankUiKey.Key, user);
        DispenseOversized(compartment, user, owner);

        if (_ui.IsUiOpen(compartment, StorageComponent.StorageUiKey.Key, user))
            return;

        _storage.OpenStorageUI(compartment, user);

        _audio.PlayPvs(CompOrNull<StorageComponent>(compartment)?.StorageOpenSound, bank);
    }

    private void DispenseOversized(EntityUid compartment, EntityUid user, bool owner)
    {
        if (!TryComp<LockerCompartmentComponent>(compartment, out var comp) || comp.Oversized.Count == 0)
            return;

        var container = _container.EnsureContainer<Container>(compartment, OversizedContainer);
        foreach (var item in container.ContainedEntities.ToArray())
        {
            if (!_container.Remove(item, container, destination: Transform(user).Coordinates))
                continue;

            if (owner && comp.Oversized.GetValueOrDefault(item) is { } slot && _inventory.TryEquip(user, item, slot, silent: true))
                continue;

            _hands.PickupOrDrop(user, item);
        }

        comp.Oversized.Clear();
    }
}
