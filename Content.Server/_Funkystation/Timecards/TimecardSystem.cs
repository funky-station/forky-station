using System.Linq;
using System.Text.RegularExpressions;
using Content.Server._Funkystation.Lockers;
using Content.Server._Impstation.PersonalEconomy;
using Content.Server.Bed.Cryostorage;
using Content.Server.Power.EntitySystems;
using Content.Server.Traits;
using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.Handwriting;
using Content.Shared._Funkystation.StationTime.Components;
using Content.Shared._Funkystation.StationTime.EntitySystems;
using Content.Shared._Funkystation.Timecards;
using Content.Shared._Impstation.PersonalEconomy.Components;
using Content.Shared.Access.Systems;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Paper;
using Content.Shared.Popups;
using Content.Shared.Roles;
using Content.Shared.Station;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Funkystation.Timecards;

// who has a card, who's on the clock and what they're owed
public sealed partial class TimecardSystem : EntitySystem
{
    [Dependency] private ServerBankingSystem _banking = null!;
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private CryostorageSystem _cryo = null!;
    [Dependency] private SharedHandsSystem _hands = null!;
    [Dependency] private SharedIdCardSystem _idCard = null!;
    [Dependency] private InventorySystem _inventory = null!;
    [Dependency] private PaperSystem _paper = null!;
    [Dependency] private PayrollSystem _payroll = null!;
    [Dependency] private SharedPopupSystem _popup = null!;
    [Dependency] private PowerReceiverSystem _power = null!;
    [Dependency] private SharedStationSystem _station = null!;
    [Dependency] private StationTimeSystem _stationTime = null!;
    [Dependency] private IGameTiming _timing = null!;

    private static readonly string[] Pockets = ["pocket1", "pocket2"];
    private static readonly Regex WrittenNumber = new(@"\b\d{6}\b", RegexOptions.Compiled);
    private static readonly Regex WrittenName = new(@"Name:[ \t]*(.+)", RegexOptions.Compiled);

    public override void Initialize()
    {
        base.Initialize();
        InitializeClock();
        InitializeRack();
        InitializeConsole();

        // after banking so there's an account to put on the card
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnSpawned, after: [typeof(ServerBankingSystem), typeof(TraitSystem)]);
        SubscribeLocalEvent<TimesheetOwnerComponent, EntParentChangedMessage>(OnOwnerMoved);
    }

    // cryo puts the card in your locker with everything else
    private void OnSpawned(PlayerSpawnCompleteEvent args)
    {
        if (!_cfg.GetCVar(TimecardCVars.Enabled) || !TryComp<StationTimecardsComponent>(args.Station, out var config))
            return;

        if (!_banking.TryGetIdBankCard(args.Mob, out var bankCard) || !_banking.TryGetAccount(bankCard.Comp.AccountNumber, out var account))
            return;

        EnsureComp<TimesheetOwnerComponent>(args.Mob).Account = account.Value;

        if (args.JobId is not { } job || config.ExemptJobs.Contains(job) || config.Exempt.Any(d => ProtoMan.Resolve(d, out var dept) && dept.Roles.Contains(job)))
            return;

        if (account.Value.Comp.Salary <= 0)
            return;

        EnsureComp<TimesheetComponent>(account.Value);

        var card = SpawnAttachedTo(config.Card, Transform(args.Mob).Coordinates);
        Print((card, EnsureComp<TimecardComponent>(card)), account.Value, args.Mob);

        if (Pockets.Any(pocket => _inventory.TryEquip(args.Mob, card, pocket, silent: true, force: true)))
            return;

        _hands.PickupOrDrop(args.Mob, card, checkActionBlocker: false, animate: false);
    }

    private void OnOwnerMoved(Entity<TimesheetOwnerComponent> ent, ref EntParentChangedMessage args)
    {
        if (!_cryo.IsInPausedMap(ent.Owner))
            return;

        if (TryComp<TimesheetComponent>(ent.Comp.Account, out var sheet) && sheet.Since != null)
            ClockOut((ent.Comp.Account, sheet));
    }

    // filled in by whoever's getting it
    private void Print(Entity<TimecardComponent> card, Entity<BankAccountComponent> account, EntityUid writer)
    {
        var department = ProtoMan.TryIndex<DepartmentPrototype>(account.Comp.Department, out var dept)
            ? Loc.GetString(dept.Name)
            : Loc.GetString("funky-timecard-no-department");

        _paper.SetContent(card,
            Loc.GetString("funky-timecard-content",
            ("name", Handwrite(FormattedMessage.EscapeText(account.Comp.Name))),
            ("number", Handwrite($"{account.Comp.AccountNumber.Number:000000}")),
            ("department", Handwrite(department))));
        Lock(card, account, account.Comp.Name);
        return;

        string Handwrite(string text) => HandwritingFontHelper.WrapIfHandwritten(EntityManager, writer, text);
    }

    // goes by whatever account number is written on it
    private bool TryRead(EntityUid uid, out Entity<TimesheetComponent> sheet)
    {
        sheet = default;

        if (!TryComp<TimecardComponent>(uid, out var card))
            return false;

        if (card.Account == null && TryComp<PaperComponent>(uid, out var paper))
        {
            var text = FormattedMessage.RemoveMarkupPermissive(paper.Content);
            var name = WrittenName.Match(text).Groups[1].Value.Trim();

            foreach (Match match in WrittenNumber.Matches(text))
            {
                if (!_banking.TryGetAccount(int.Parse(match.Value), out var account) || !HasComp<TimesheetComponent>(account.Value))
                    continue;

                _paper.SetContent((uid, paper), paper.Content.Replace("[form]", string.Empty).TrimEnd());
                Lock((uid, card), account.Value, name.Length > 0 ? name : Loc.GetString("funky-timecard-no-name"));
                break;
            }
        }

        if (!TryComp<TimesheetComponent>(card.Account, out var comp))
            return false;

        sheet = (card.Account.Value, comp);
        return true;
    }

    // no scribbling on it
    private void Lock(Entity<TimecardComponent> card, EntityUid account, string name)
    {
        card.Comp.Account = account;
        card.Comp.Name = LockerNames.Shorten(name);

        if (!TryComp<PaperComponent>(card, out var paper))
            return;

        paper.EditingDisabled = true;
        Dirty(card, paper);
    }

    // starts a new row
    private void StampIn(Entity<TimecardComponent?> card, string time)
    {
        if (!Resolve(card, ref card.Comp) || !TryComp<PaperComponent>(card, out var paper))
            return;

        card.Comp.RowOpen = true;
        _paper.SetContent((card, paper), $"{paper.Content}\n{Loc.GetString("funky-timecard-row-in", ("time", time))}");
    }

    // finishes the row
    private void StampOut(Entity<TimecardComponent?> card, Entity<TimesheetComponent> sheet, string? boss = null)
    {
        if (!Resolve(card, ref card.Comp))
            return;

        if (!card.Comp.RowOpen)
            StampIn(card, "--:--");

        if (!TryComp<PaperComponent>(card, out var paper))
            return;

        var hours = _timing.CurTime - sheet.Comp.PunchedIn;
        var content = paper.Content + Loc.GetString("funky-timecard-row-out", ("time", sheet.Comp.LastPunch), ("hours", $"{(int) hours.TotalHours}:{hours.Minutes:D2}"));

        if (boss != null)
            content += $"\n{Loc.GetString("funky-timecard-row-signed", ("boss", FormattedMessage.EscapeText(boss)))}";

        card.Comp.RowOpen = false;
        _paper.SetContent((card, paper), content);
    }

    public bool IsHourly(EntityUid account)
    {
        return _cfg.GetCVar(TimecardCVars.Enabled) && HasComp<TimesheetComponent>(account);
    }

    // turns hours into scrip
    public int CollectPay(Entity<BankAccountComponent> account, TimeSpan interval)
    {
        if (!TryComp<TimesheetComponent>(account, out var sheet))
            return 0;

        if (sheet.Since is { } since)
        {
            sheet.Owed += _timing.CurTime - since;
            sheet.Since = _timing.CurTime;
        }

        Dirty(account.Owner, sheet);

        if (account.Comp.Salary <= 0 || interval <= TimeSpan.Zero)
        {
            sheet.Owed = TimeSpan.Zero;
            return 0;
        }

        var pay = (int) (sheet.Owed / interval * account.Comp.Salary);
        sheet.Owed -= interval * ((double) pay / account.Comp.Salary);
        return pay;
    }

    private void ClockIn(Entity<TimesheetComponent> sheet)
    {
        sheet.Comp.Since = _timing.CurTime;
        sheet.Comp.PunchedIn = _timing.CurTime;
        sheet.Comp.LastPunch = GetTime(sheet);
        Dirty(sheet);
    }

    private void ClockOut(Entity<TimesheetComponent> sheet)
    {
        if (sheet.Comp.Since is { } since)
            sheet.Comp.Owed += _timing.CurTime - since;

        sheet.Comp.Since = null;
        sheet.Comp.LastPunch = GetTime(sheet);
        Dirty(sheet);

        if (TryComp<BankAccountComponent>(sheet, out var account))
            _payroll.SettleUp((sheet.Owner, account));
    }

    // accounts live on the station
    private string GetTime(EntityUid account)
    {
        var station = Transform(account).ParentUid;
        return TryComp<StationTimeComponent>(station, out var time)
            ? _stationTime.FormatTime(_stationTime.GetStationTime((station, time)))
            : "??:??";
    }
}
