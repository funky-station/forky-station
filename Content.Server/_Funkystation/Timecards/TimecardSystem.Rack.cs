using System.Linq;
using Content.Shared._Funkystation.Timecards;
using Content.Shared.Interaction;
using Robust.Server.GameObjects;
using Robust.Shared.Containers;

namespace Content.Server._Funkystation.Timecards;

public sealed partial class TimecardSystem
{
    [Dependency] private SharedContainerSystem _container = null!;
    [Dependency] private UserInterfaceSystem _ui = null!;

    private void InitializeRack()
    {
        SubscribeLocalEvent<PunchCardRackComponent, InteractUsingEvent>(OnRackUsing);
        SubscribeLocalEvent<PunchCardRackComponent, BoundUIOpenedEvent>((uid, comp, _) => UpdateUi((uid, comp)));
        SubscribeLocalEvent<PunchCardRackComponent, EntInsertedIntoContainerMessage>((uid, comp, _) => UpdateRack((uid, comp)));
        SubscribeLocalEvent<PunchCardRackComponent, EntRemovedFromContainerMessage>(OnCardRemoved);
        SubscribeLocalEvent<PunchCardRackComponent, PunchClockSlotMessage>(OnSlot);
    }

    // first empty slot
    private void OnRackUsing(Entity<PunchCardRackComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !HasComp<TimecardComponent>(args.Used))
            return;

        args.Handled = true;

        for (var slot = 0; slot < ent.Comp.SlotCount; slot++)
        {
            if (ent.Comp.Slots.ContainsKey(slot))
                continue;

            PutCard(ent, args.User, args.Used, slot);
            return;
        }

        _popup.PopupEntity(Loc.GetString("funky-punch-card-rack-full"), ent, args.User);
    }

    // picky.
    private void OnSlot(Entity<PunchCardRackComponent> ent, ref PunchClockSlotMessage args)
    {
        if (args.Slot < 0 || args.Slot >= ent.Comp.SlotCount)
            return;

        if (ent.Comp.Slots.TryGetValue(args.Slot, out var card))
        {
            if (_container.TryGetContainer(ent, ent.Comp.CardContainer, out var cards)
                && _container.Remove(card, cards, destination: Transform(args.Actor).Coordinates))
                _hands.PickupOrDrop(args.Actor, card);

            return;
        }

        if (_hands.GetActiveItem(args.Actor) is { } held && HasComp<TimecardComponent>(held))
            PutCard(ent, args.Actor, held, args.Slot);
    }

    private void PutCard(Entity<PunchCardRackComponent> ent, EntityUid user, EntityUid card, int slot)
    {
        if (!TryRead(card, out _))
        {
            _popup.PopupEntity(Loc.GetString("funky-punch-card-rack-blank"), ent, user);
            return;
        }

        if (!_container.TryGetContainer(ent, ent.Comp.CardContainer, out var cards))
            return;

        ent.Comp.Slots[slot] = card;
        if (!_hands.TryDropIntoContainer(user, card, cards))
            ent.Comp.Slots.Remove(slot);
    }

    private void OnCardRemoved(Entity<PunchCardRackComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        foreach (var (slot, card) in ent.Comp.Slots)
        {
            if (card != args.Entity)
                continue;

            ent.Comp.Slots.Remove(slot);
            break;
        }

        UpdateRack(ent);
    }

    private void UpdateRack(Entity<PunchCardRackComponent> ent)
    {
        if (TerminatingOrDeleted(ent))
            return;

        _appearance.SetData(ent, PunchClockVisuals.Fill, ent.Comp.FillLevels.Count(level => ent.Comp.Slots.Count >= level));
        UpdateUi(ent);
    }

    private void UpdateUi(Entity<PunchCardRackComponent> ent)
    {
        if (!_ui.IsUiOpen(ent.Owner, PunchClockUiKey.Key))
            return;

        var entries = new List<PunchClockEntry>();

        foreach (var (slot, card) in ent.Comp.Slots)
        {
            if (!TryComp<TimecardComponent>(card, out var comp))
                continue;

            // no sheet if they got moved to salary, card's still there though
            TryComp<TimesheetComponent>(comp.Account, out var sheet);
            entries.Add(new PunchClockEntry(slot, comp.Name, sheet?.LastPunch ?? "--:--", sheet?.Since != null));
        }

        _ui.SetUiState(ent.Owner, PunchClockUiKey.Key, new PunchClockState(ent.Comp.SlotCount, entries));
    }
}
