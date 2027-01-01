namespace Content.Server._Funkystation.Timecards;

[RegisterComponent]
public sealed partial class TimecardComponent : Component
{
    // null until a clock reads the number off it
    [ViewVariables]
    public EntityUid? Account;

    // name on the card
    [ViewVariables]
    public string Name = string.Empty;

    [ViewVariables]
    public bool RowOpen;
}
