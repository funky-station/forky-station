using Content.Shared._Funkystation.Timecards;

namespace Content.Client._Impstation.PersonalEconomy.UI;

public sealed partial class AccountInfoBox
{
    [Dependency] private IEntityManager _entMan = null!;

    // salaried people don't see any of this
    private void UpdateTimesheet()
    {
        var hourly = _entMan.TryGetComponent<TimesheetComponent>(Account.Owner, out var sheet);
        TimesheetBox.Visible = hourly;
        AutoDepositLabel.Visible = false;

        PaydayHeading.Text = Loc.GetString(hourly ? "funky-nanobank-wages-owed" : "nanobank-next-payday-label");

        if (!hourly || sheet == null)
            return;

        if (sheet.Since != null)
            ClockLabel.Text = Loc.GetString("funky-nanobank-clocked-in", ("time", sheet.LastPunch));
        else if (sheet.LastPunch.Length > 0)
            ClockLabel.Text = Loc.GetString("funky-nanobank-clocked-out", ("time", sheet.LastPunch));
        else
            ClockLabel.Text = Loc.GetString("funky-nanobank-not-clocked-in");

        RateLabel.Text = Loc.GetString("funky-nanobank-cycle-rate", ("amount", $"{Account.Comp.Salary:n0}"));
    }

    // clocking out pays you on the spot, the countdown is for people who don't
    private bool TryShowWages(TimeSpan remaining)
    {
        if (_payroll == null || _payroll.PayoutInterval <= TimeSpan.Zero || !_entMan.TryGetComponent<TimesheetComponent>(Account.Owner, out var sheet))
            return false;

        var worked = sheet.Owed;
        if (sheet.Since is { } since && _timing.CurTime > since)
            worked += _timing.CurTime - since;

        var wages = (int) (worked / _payroll.PayoutInterval * Account.Comp.Salary);
        NextPaydayLabel.Text = Loc.GetString("nanobank-balance-amount", ("balance", $"{wages:n0}"));
        AutoDepositLabel.Text = Loc.GetString("funky-nanobank-auto-deposit", ("time", $"{remaining:mm\\:ss}"));
        AutoDepositLabel.Visible = true;
        return true;
    }
}
