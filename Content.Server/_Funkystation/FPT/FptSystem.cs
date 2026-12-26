using System.Linq;
using Content.Server._Impstation.PersonalEconomy;
using Content.Server.Administration.Logs;
using Content.Server.Popups;
using Content.Shared._Funkystation.Fpt;
using Content.Shared._Funkystation.SerialNumber;
using Content.Shared._Funkystation.StationTime.Components;
using Content.Shared._Funkystation.StationTime.EntitySystems;
using Content.Shared._Impstation.PersonalEconomy.Components;
using Content.Shared.Access.Systems;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Database;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Paper;
using Content.Shared.Power.EntitySystems;
using Content.Shared.Station;
using Robust.Server.GameObjects;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Funkystation.Fpt;

/// <summary>
/// issuing, paying and cancelling financial penalty tickets
/// </summary>
public sealed partial class FptSystem : EntitySystem
{
    [Dependency] private AccessReaderSystem _access = null!;
    [Dependency] private IAdminLogManager _adminLog = null!;
    [Dependency] private SharedAppearanceSystem _appearance = null!;
    [Dependency] private SharedAudioSystem _audio = null!;
    [Dependency] private ServerBankingSystem _banking = null!;
    [Dependency] private SharedHandsSystem _hands = null!;
    [Dependency] private ItemSlotsSystem _itemSlots = null!;
    [Dependency] private PaperSystem _paper = null!;
    [Dependency] private PopupSystem _popup = null!;
    [Dependency] private SharedPowerReceiverSystem _power = null!;
    [Dependency] private SharedStationSystem _station = null!;
    [Dependency] private StationTimeSystem _stationTime = null!;
    [Dependency] private IGameTiming _timing = null!;
    [Dependency] private UserInterfaceSystem _ui = null!;

    private const int MaxName = 64;
    private const int MaxReason = 256;

    private TimeSpan _nextCheck;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<FptPrinterComponent, BoundUIOpenedEvent>(OnPrinterOpened);
        SubscribeLocalEvent<FptPrinterComponent, FptPrintTicketMessage>(OnPrintTicket);
        SubscribeLocalEvent<FptPrinterComponent, FptPrintEarningsMessage>(OnPrintEarnings);
        SubscribeLocalEvent<FptComputerComponent, BoundUIOpenedEvent>(OnComputerOpened);
        SubscribeLocalEvent<FptComputerComponent, FptCancelMessage>(OnCancel);
        SubscribeLocalEvent<FptTicketComponent, AfterInteractEvent>(OnTicketUsed);
        SubscribeLocalEvent<FptReceiptComponent, AfterInteractEvent>(OnReceiptUsed);
    }

    // notices the server dying or coming back
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.CurTime < _nextCheck)
            return;

        _nextCheck = _timing.CurTime + TimeSpan.FromSeconds(1);

        var query = EntityQueryEnumerator<StationFptComponent>();
        while (query.MoveNext(out var uid, out var ledger))
        {
            if (IsOnline(uid) != ledger.Online)
                RefreshStation((uid, ledger));
        }
    }

    private void OnPrinterOpened(Entity<FptPrinterComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdatePrinter(ent);
    }

    private void OnComputerOpened(Entity<FptComputerComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateComputer(ent);
    }

    // files a fine and spits out the ticket
    private void OnPrintTicket(Entity<FptPrinterComponent> ent, ref FptPrintTicketMessage args)
    {
        var name = Clean(args.Name, MaxName);
        var reason = Clean(args.Reason, MaxReason);

        if (name.Length == 0 || reason.Length == 0 || args.Amount <= 0 || !TryPrint(ent, args.Actor, out var ledger))
            return;

        var entry = new FptEntry(ledger.Comp.NextId++, name, args.Amount, reason, _timing.CurTime, Serial(ent));
        ledger.Comp.Entries.Add(entry);

        var content = Loc.GetString("funky-fpt-ticket-content",
            ("name", FormattedMessage.EscapeText(name)),
            ("amount", args.Amount),
            ("reason", FormattedMessage.EscapeText(reason)),
            ("minutes", (int) ledger.Comp.OverdueAfter.TotalMinutes),
            ("time", Time(ledger)),
            ("serial", Serial(ent)));

        var ticket = Print(ent, args.Actor, ent.Comp.TicketProto, content);
        var comp = EnsureComp<FptTicketComponent>(ticket);
        comp.Station = ledger;
        comp.Printer = ent;
        comp.Id = entry.Id;

        _adminLog.Add(LogType.Action,
            LogImpact.Low,
            $"{ToPrettyString(args.Actor):player} fined {name} {args.Amount} scrip with {ToPrettyString(ent):entity}: {reason}");
        RefreshStation(ledger);
    }

    // cashes the printer out onto a receipt
    private void OnPrintEarnings(Entity<FptPrinterComponent> ent, ref FptPrintEarningsMessage args)
    {
        if (ent.Comp.Stored <= 0 || !TryPrint(ent, args.Actor, out var ledger))
            return;

        var content = Loc.GetString("funky-fpt-receipt-content",
            ("amount", ent.Comp.Stored),
            ("time", Time(ledger)),
            ("serial", Serial(ent)));

        var receipt = Print(ent, args.Actor, ent.Comp.ReceiptProto, content);
        var comp = EnsureComp<FptReceiptComponent>(receipt);
        comp.Station = ledger;
        comp.Value = ent.Comp.Stored;
        ent.Comp.Stored = 0;

        RefreshStation(ledger);
    }

    // appeals, or metafriending :godo:
    private void OnCancel(Entity<FptComputerComponent> ent, ref FptCancelMessage args)
    {
        if (!_access.IsAllowed(args.Actor, ent) || !TryGetLedger(ent, out var ledger) || !IsOnline(ledger))
            return;

        var id = args.Id;
        var entry = ledger.Comp.Entries.FirstOrDefault(e => e.Id == id);
        if (entry is not { Status: FptStatus.Unpaid })
            return;

        entry.Status = FptStatus.Cancelled;
        _adminLog.Add(LogType.Action,
            LogImpact.Low,
            $"{ToPrettyString(args.Actor):player} cancelled the {entry.Amount} scrip fine on {entry.Name}");
        RefreshStation(ledger);
    }

    // half to the printer, half to the station
    private void OnTicketUsed(Entity<FptTicketComponent> ent, ref AfterInteractEvent args)
    {
        if (!TryUseAtm(ref args, ent.Comp.Station, out var atm, out var account))
            return;

        var id = ent.Comp.Id;
        if (!TryComp<StationFptComponent>(ent.Comp.Station, out var ledger)
            || ledger.Entries.FirstOrDefault(e => e.Id == id) is not { } entry)
            return;

        if (entry.Status != FptStatus.Unpaid)
        {
            _popup.PopupEntity(Loc.GetString("funky-fpt-atm-closed"), atm, args.User);
            return;
        }

        if (account.Comp.Balance < entry.Amount)
        {
            _popup.PopupEntity(Loc.GetString("funky-fpt-atm-poor"), atm, args.User);
            return;
        }

        var reason = Loc.GetString("funky-fpt-transaction-fine", ("serial", entry.Serial));
        _banking.AdjustBalanceWithLog(account.Comp.AccountNumber, -entry.Amount, Loc.GetString("funky-fpt-transaction-name"), reason);
        entry.Status = FptStatus.Paid;

        var rest = entry.Amount;
        if (TryComp<FptPrinterComponent>(ent.Comp.Printer, out var printer))
        {
            printer.Stored += entry.Amount / 2;
            rest -= entry.Amount / 2;
        }

        if (TryComp<StationPayrollComponent>(ent.Comp.Station, out var payroll))
            _banking.AdjustBalanceWithLog(payroll.StationAccount, rest, Loc.GetString("funky-fpt-transaction-name"), reason);

        _popup.PopupEntity(Loc.GetString("funky-fpt-atm-paid", ("amount", entry.Amount)), atm, args.User);
        QueueDel(ent);
        RefreshStation((ent.Comp.Station, ledger));
    }

    private void OnReceiptUsed(Entity<FptReceiptComponent> ent, ref AfterInteractEvent args)
    {
        if (!TryUseAtm(ref args, ent.Comp.Station, out var atm, out var account) || ent.Comp.Value <= 0)
            return;

        _banking.AdjustBalanceWithLog(account.Comp.AccountNumber,
            ent.Comp.Value,
            Loc.GetString("funky-fpt-transaction-name"),
            Loc.GetString("funky-fpt-transaction-earnings"));
        _popup.PopupEntity(Loc.GetString("funky-fpt-atm-redeemed", ("amount", ent.Comp.Value)), atm, args.User);

        ent.Comp.Value = 0;
        QueueDel(ent);
    }

    // checks shared by both kinds of paper
    private bool TryUseAtm(ref AfterInteractEvent args, EntityUid station, out EntityUid atm, out Entity<BankAccountComponent> account)
    {
        atm = default;
        account = default;

        if (args.Handled || !args.CanReach || args.Target is not { } target || !TryComp<ATMComponent>(target, out var atmComp))
            return false;

        args.Handled = true;
        atm = target;

        if (!_power.IsPowered(target))
            return false;

        if (!IsOnline(station))
        {
            _popup.PopupEntity(Loc.GetString("funky-fpt-offline"), atm, args.User);
            return false;
        }

        if (_itemSlots.GetItemOrNull(target, atmComp.CardSlotId) is not { } card
            || !TryComp<BankCardComponent>(card, out var cardComp)
            || !_banking.TryGetAccount(cardComp.AccountNumber, out var found))
        {
            _popup.PopupEntity(Loc.GetString("funky-fpt-atm-no-account"), atm, args.User);
            return false;
        }

        account = found.Value;
        return true;
    }

    // server check and cooldown before anything comes out of the printer
    private bool TryPrint(Entity<FptPrinterComponent> ent, EntityUid actor, out Entity<StationFptComponent> ledger)
    {
        if (!TryGetLedger(ent, out ledger) || !IsOnline(ledger))
        {
            _popup.PopupEntity(Loc.GetString("funky-fpt-offline"), ent, actor);
            return false;
        }

        if (_timing.CurTime < ent.Comp.NextPrint)
            return false;

        ent.Comp.NextPrint = _timing.CurTime + ent.Comp.PrintDelay;
        return true;
    }

    // goes to the other hand, or the floor
    private EntityUid Print(Entity<FptPrinterComponent> ent, EntityUid actor, string proto, string content)
    {
        var paper = SpawnAtPosition(proto, Transform(actor).Coordinates);
        if (TryComp<PaperComponent>(paper, out var paperComp))
            _paper.SetContent((paper, paperComp), content);

        _audio.PlayPvs(ent.Comp.PrintSound, ent);
        _appearance.SetData(ent, FPTPrinterVisuals.Printing, true);

        Timer.Spawn(ent.Comp.PrintDelay,
            () =>
            {
                if (!Exists(ent) || Deleted(ent))
                    return;

                _appearance.SetData(ent, FPTPrinterVisuals.Printing,  false);
                _hands.PickupOrDrop(actor, paper);
            });
        return paper;
    }

    private bool TryGetLedger(EntityUid uid, out Entity<StationFptComponent> ledger)
    {
        ledger = default;
        if (_station.GetOwningStation(uid) is not { } station)
            return false;

        ledger = (station, EnsureComp<StationFptComponent>(station));
        return true;
    }

    private bool IsOnline(EntityUid station)
    {
        var query = EntityQueryEnumerator<FptServerComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            if (_station.GetOwningStation(uid) == station && _power.IsPowered(uid))
                return true;
        }

        return false;
    }

    // pushes new state to every open fpt window on this station
    private void RefreshStation(Entity<StationFptComponent> ledger)
    {
        ledger.Comp.Online = IsOnline(ledger);

        var printers = EntityQueryEnumerator<FptPrinterComponent>();
        while (printers.MoveNext(out var uid, out var comp))
        {
            if (_ui.IsUiOpen(uid, FptPrinterUiKey.Key))
                UpdatePrinter((uid, comp));
        }

        var computers = EntityQueryEnumerator<FptComputerComponent>();
        while (computers.MoveNext(out var uid, out var comp))
        {
            if (_ui.IsUiOpen(uid, FptComputerUiKey.Key))
                UpdateComputer((uid, comp));
        }
    }

    // offline means no ledger and no balance
    private void UpdatePrinter(Entity<FptPrinterComponent> ent)
    {
        var online = TryGetLedger(ent, out var ledger) && IsOnline(ledger);
        var serial = Serial(ent);
        var entries = online
            ? ledger.Comp.Entries.Where(e => e.Serial == serial).Reverse().ToList()
            : new List<FptEntry>();

        _ui.SetUiState(ent.Owner,
            FptPrinterUiKey.Key,
            new FptPrinterState(online,
                serial,
                online ? ent.Comp.Stored : 0,
                online ? ledger.Comp.OverdueAfter : TimeSpan.Zero,
                entries));
    }

    private void UpdateComputer(Entity<FptComputerComponent> ent)
    {
        var online = TryGetLedger(ent, out var ledger) && IsOnline(ledger);
        var entries = online
            ? Enumerable.Reverse(ledger.Comp.Entries).ToList()
            : new List<FptEntry>();

        _ui.SetUiState(ent.Owner,
            FptComputerUiKey.Key,
            new FptComputerState(online, online ? ledger.Comp.OverdueAfter : TimeSpan.Zero, entries));
    }

    // same number you get from examining it
    private string Serial(EntityUid uid)
    {
        return Comp<SerialNumberComponent>(uid).SerialNumber;
    }

    private string Time(EntityUid station)
    {
        return TryComp<StationTimeComponent>(station, out var time)
            ? _stationTime.FormatTime(_stationTime.GetStationTime((station, time)))
            : "??:??";
    }

    private static string Clean(string text, int max)
    {
        text = text.Trim();
        return text.Length > max ? text[..max] : text;
    }
}
