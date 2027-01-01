namespace Content.Server._Funkystation.Lockers;

// one person's locker
[RegisterComponent]
public sealed partial class LockerCompartmentComponent : Component
{
    // name on the door
    [ViewVariables]
    public string Tenant = string.Empty;

    // pried open
    [ViewVariables]
    public bool Broken;

    // what didn't fit in the grid, and the slot it came off of
    [ViewVariables]
    public Dictionary<EntityUid, string?> Oversized = new();
}
