using System.Linq;
using Content.Server._Funkystation.Lockers;
using Content.Shared._Funkystation.StationTime.Components;
using Content.Shared._Funkystation.Timecards;
using Content.Shared._Impstation.PersonalEconomy.Components;
using Content.Shared.Access.Systems;
using Content.Shared.Administration.Logs;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Database;
using Content.Shared.Examine;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Power;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Utility;

namespace Content.Server._Funkystation.Timecards;

public sealed partial class TimecardSystem
{
    [Dependency] private AccessReaderSystem _access = null!;
    [Dependency] private ISharedAdminLogManager _adminLog = null!;
    [Dependency] private SharedAppearanceSystem _appearance = null!;
    [Dependency] private SharedAudioSystem _audio = null!;
    [Dependency] private ItemSlotsSystem _itemSlots = null!;

    private void InitializeClock()
    {
        SubscribeLocalEvent<PunchClockComponent, InteractHandEvent>(OnPunch);
        SubscribeLocalEvent<PunchClockComponent, InteractUsingEvent>(OnIdSwiped);
        SubscribeLocalEvent<PunchClockComponent, ExaminedEvent>(OnClockExamined);
        SubscribeLocalEvent<PunchClockComponent, PowerChangedEvent>(OnPowerChanged);
        SubscribeLocalEvent<PunchClockComponent, EntInsertedIntoContainerMessage>((uid, comp, _) => UpdateClock((uid, comp)));
        SubscribeLocalEvent<PunchClockComponent, EntRemovedFromContainerMessage>((uid, comp, _) => UpdateClock((uid, comp)));
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<PunchClockComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (!comp.Punching || _timing.CurTime < comp.NextPunch)
                continue;

            comp.Punching = false;
            _appearance.SetData(uid, PunchClockVisuals.Punching, false);
        }
    }

    private void OnPunch(Entity<PunchClockComponent> ent, ref InteractHandEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;

        if (!TryGetInserted(ent, args.User, out var card, out var sheet))
            return;

        Chunk(ent);

        if (sheet.Comp.Since == null)
        {
            ClockIn(sheet);
            StampIn(card, sheet.Comp.LastPunch);
            _popup.PopupEntity(Loc.GetString("funky-punch-clock-in", ("time", sheet.Comp.LastPunch)), ent, args.User);
        }
        else
        {
            ClockOut(sheet);
            StampOut(card, sheet);
            _popup.PopupEntity(Loc.GetString("funky-punch-clock-out", ("time", sheet.Comp.LastPunch)), ent, args.User);
        }

        _adminLog.Add(LogType.Action, LogImpact.Low, $"{ToPrettyString(args.User):player} punched {(sheet.Comp.Since == null ? "out" : "in")} {ToPrettyString(card):card}");
    }

    // boss clock out
    private void OnIdSwiped(Entity<PunchClockComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !_idCard.TryGetIdCard(args.Used, out var id))
            return;

        args.Handled = true;

        if (!TryGetInserted(ent, args.User, out var card, out var sheet) || !TryComp<BankAccountComponent>(sheet, out var account))
            return;

        if (sheet.Comp.Since == null)
        {
            _popup.PopupEntity(Loc.GetString("funky-punch-clock-already-out"), ent, args.User);
            return;
        }

        if (!CanSignOut(ent, args.Used, account))
        {
            _audio.PlayPvs(ent.Comp.DenySound, ent);
            _popup.PopupEntity(Loc.GetString("funky-punch-clock-denied"), ent, args.User);
            return;
        }

        // if card doesn't have a name on it, go by the job
        var name = id.Comp.FullName is { Length: > 0 } fullName ? fullName : id.Comp.LocalizedJobTitle;
        if (string.IsNullOrEmpty(name))
            name = Loc.GetString("funky-timecard-no-name");

        var boss = name == id.Comp.FullName ? LockerNames.Shorten(name) : name;
        Chunk(ent);
        ClockOut(sheet);
        StampOut(card, sheet, boss);
        _popup.PopupEntity(Loc.GetString("funky-punch-clock-signed", ("boss", boss), ("name", CompOrNull<TimecardComponent>(card)?.Name ?? string.Empty)), ent, PopupType.Medium);
        _adminLog.Add(LogType.Action, LogImpact.Medium, $"{ToPrettyString(args.User):player} signed {account.Name} out as {name}");
    }

    private bool CanSignOut(EntityUid clock, EntityUid id, BankAccountComponent account)
    {
        if (_station.GetOwningStation(clock) is not { } station || !TryComp<StationTimecardsComponent>(station, out var config))
            return false;

        var access = _access.FindAccessTags(id);
        return config.Overseers.Any(access.Contains)
               || config.Heads.TryGetValue(account.Department, out var head) && access.Contains(head);
    }

    // clock ready, there's a card in it, and it can read it
    private bool TryGetInserted(Entity<PunchClockComponent> ent, EntityUid user, out EntityUid card, out Entity<TimesheetComponent> sheet)
    {
        card = default;
        sheet = default;

        if (_timing.CurTime < ent.Comp.NextPunch)
            return false;

        if (!_power.IsPowered(ent.Owner))
        {
            _popup.PopupEntity(Loc.GetString("funky-punch-clock-no-power"), ent, user);
            return false;
        }

        if (_itemSlots.GetItemOrNull(ent.Owner, ent.Comp.CardSlot) is not { } inserted)
        {
            _popup.PopupEntity(Loc.GetString("funky-punch-clock-no-card"), ent, user);
            return false;
        }

        if (!TryRead(inserted, out sheet))
        {
            _audio.PlayPvs(ent.Comp.DenySound, ent);
            _popup.PopupEntity(Loc.GetString("funky-punch-clock-blank"), ent, user);
            return false;
        }

        card = inserted;
        return true;
    }

    private void OnClockExamined(Entity<PunchClockComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange || _itemSlots.GetItemOrNull(ent.Owner, ent.Comp.CardSlot) is not { } card)
            return;

        args.PushMarkup(TryComp<TimecardComponent>(card, out var comp) && comp.Account != null
            ? Loc.GetString("funky-punch-clock-examine-card", ("name", FormattedMessage.EscapeText(comp.Name)))
            : Loc.GetString("funky-punch-clock-examine-blank"));
    }

    private void OnPowerChanged(Entity<PunchClockComponent> ent, ref PowerChangedEvent args)
    {
        if (!TryComp<StationClockComponent>(ent, out var clock))
            return;

        clock.Enabled = args.Powered;
        Dirty(ent, clock);
    }

    private void UpdateClock(Entity<PunchClockComponent> ent)
    {
        if (!TerminatingOrDeleted(ent))
            _appearance.SetData(ent, PunchClockVisuals.Card, _itemSlots.GetItemOrNull(ent.Owner, ent.Comp.CardSlot) != null);
    }

    private void Chunk(Entity<PunchClockComponent> ent)
    {
        ent.Comp.NextPunch = _timing.CurTime + ent.Comp.PunchDelay;
        ent.Comp.Punching = true;
        _appearance.SetData(ent, PunchClockVisuals.Punching, true);
        _audio.PlayPvs(ent.Comp.PunchSound, ent);
    }
}
