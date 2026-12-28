using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.Timecards;
using Content.Shared._Impstation.PersonalEconomy.Components;

namespace Content.Client._Impstation.PersonalEconomy.UI.AccountManagement;

public sealed partial class AccountManagementMenu
{
    public Action<AccountNumber, bool>? OnSetHourly;

    private TimesheetComponent? GetTimesheet(AccountNumber number)
    {
        return _banking.TryGetAccount(number, out var account) && _entMan.TryGetComponent<TimesheetComponent>(account.Value.Owner, out var sheet)
            ? sheet
            : null;
    }

    private void UpdateHourly(BankAccountComponent? account)
    {
        var sheet = account == null ? null : GetTimesheet(account.AccountNumber);

        HourlyButton.Visible = _cfg.GetCVar(TimecardCVars.Enabled);
        HourlyButton.Disabled = account == null;
        HourlyButton.Text = Loc.GetString(sheet == null ? "funky-nanobank-switch-hourly" : "funky-nanobank-switch-salary");

        HourlyLabel.Visible = sheet != null;
        HourlyLabel.Text = Loc.GetString(sheet?.Since != null ? "funky-nanobank-hourly-in" : "funky-nanobank-hourly-out");
    }

    private void ToggleHourly()
    {
        if (_selected != null)
            OnSetHourly?.Invoke(_selected.Value, GetTimesheet(_selected.Value) == null);
    }
}
