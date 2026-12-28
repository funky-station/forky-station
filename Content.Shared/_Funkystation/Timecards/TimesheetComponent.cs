using Robust.Shared.GameStates;

namespace Content.Shared._Funkystation.Timecards;

// goes on bank accounts that get paid by the hour
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class TimesheetComponent : Component
{
    // counting hours from here, null is off the clock
    [ViewVariables, AutoNetworkedField]
    public TimeSpan? Since;

    // when they actually punched in, payday moves the one above
    [ViewVariables]
    public TimeSpan PunchedIn;

    // worked but not paid yet
    [ViewVariables, AutoNetworkedField]
    public TimeSpan Owed;

    // last punch in station time
    [ViewVariables, AutoNetworkedField]
    public string LastPunch = string.Empty;
}
