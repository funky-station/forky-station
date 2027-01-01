using Content.Server._Funkystation.Timecards;
using Content.Shared._Impstation.PersonalEconomy.Components;

namespace Content.Server._Impstation.PersonalEconomy;

public sealed partial class PayrollSystem
{
    [Dependency] private TimecardSystem _timecards = null!;

    // payday for people with timecards
    private bool TryPayHourly(Entity<StationPayrollComponent> station, Entity<BankAccountComponent> account)
    {
        if (!_timecards.IsHourly(account))
            return false;

        PayHours(station, account, true);
        return true;
    }

    // what youre owed
    public void SettleUp(Entity<BankAccountComponent> account)
    {
        var station = _xform.GetParentUid(account);
        if (TryComp<StationPayrollComponent>(station, out var payroll) && _timecards.IsHourly(account))
            PayHours((station, payroll), account, false);
    }

    private void PayHours(Entity<StationPayrollComponent> station, Entity<BankAccountComponent> account, bool payday)
    {
        var pay = _timecards.CollectPay(account, station.Comp.PayoutInterval);

        if (ShouldWithhold(station, account.Comp, out var reason))
        {
            _banking.LogWithheld(account.Comp.AccountNumber, reason);
            return;
        }

        if (pay > 0)
            _banking.TryMakeTransaction(station.Comp.StationAccount, account.Comp.AccountNumber, pay, Loc.GetString("funky-timecard-pay-reason"));
        else if (payday)
            _banking.LogWithheld(account.Comp.AccountNumber, Loc.GetString("funky-timecard-no-hours"));
    }

    // what shows up on a salaried payslip
    private string GetSalaryReason(EntityUid station, BankAccountComponent account)
    {
        return TryComp<StationTimecardsComponent>(station, out var timecards) && timecards.PayReasons.TryGetValue(account.Department, out var reason)
            ? Loc.GetString(reason)
            : Loc.GetString("nanobank-salary-reason");
    }
}
