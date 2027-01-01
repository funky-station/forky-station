using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.Timecards;
using Content.Shared._Impstation.PersonalEconomy.Components;
using Content.Shared.Access.Components;
using Content.Shared.Database;

namespace Content.Server._Funkystation.Timecards;

public sealed partial class TimecardSystem
{
    private void InitializeConsole()
    {
        SubscribeLocalEvent<AccountManagementConsoleComponent, SetAccountHourlyMessage>(OnSetHourly);
    }

    private void OnSetHourly(Entity<AccountManagementConsoleComponent> ent, ref SetAccountHourlyMessage args)
    {
        if (!_cfg.GetCVar(TimecardCVars.Enabled))
            return;

        if (TryComp<AccessReaderComponent>(ent, out var reader) && !_access.IsAllowed(args.Actor, ent, reader))
        {
            _popup.PopupEntity(Loc.GetString("account-management-access-denied"), ent, args.Actor);
            return;
        }

        if (!_banking.TryGetAccount(args.Account, out var account) || account.Value.Comp.IsStationAccount)
            return;

        if (!SetHourly(account.Value, args.Hourly))
            return;

        _adminLog.Add(LogType.Action, LogImpact.Medium, $"{ToPrettyString(args.Actor):player} moved {account.Value.Comp.Name} to {(args.Hourly ? "timecard pay" : "salary")}");
    }

    // doesn't come with a card, XO has to go give them one
    private bool SetHourly(Entity<BankAccountComponent> account, bool hourly)
    {
        if (HasComp<TimesheetComponent>(account) == hourly)
            return false;

        if (hourly)
        {
            EnsureComp<TimesheetComponent>(account);
        }
        else
        {
            // pay them for what they did first
            if (TryComp<TimesheetComponent>(account, out var sheet) && sheet.Since != null)
                ClockOut((account.Owner, sheet));

            RemComp<TimesheetComponent>(account);
        }

        // N$ 0 but at least they'll know :godo:
        _banking.LogWithheld(account.Comp.AccountNumber, Loc.GetString(hourly ? "funky-timecard-moved-hourly" : "funky-timecard-moved-salary"));
        return true;
    }
}
