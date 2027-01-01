namespace Content.Server._Funkystation.Timecards;

[RegisterComponent]
public sealed partial class PunchCardRackComponent : Component
{
    [DataField]
    public string CardContainer = "cards";

    [DataField]
    public int SlotCount = 12;

    // how many cards each fill sprite takes
    [DataField]
    public List<int> FillLevels = [1, 3, 6, 9];

    // which card is in which hole
    [ViewVariables]
    public Dictionary<int, EntityUid> Slots = new();
}
