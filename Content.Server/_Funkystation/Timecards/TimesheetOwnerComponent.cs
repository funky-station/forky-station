namespace Content.Server._Funkystation.Timecards;

[RegisterComponent]
public sealed partial class TimesheetOwnerComponent : Component
{
    [ViewVariables]
    public EntityUid Account;
}
