namespace Content.Server._Funkystation.Lockers;

[RegisterComponent]
public sealed partial class LockerKeyComponent : Component
{
    [ViewVariables]
    public EntityUid? Bank;

    [ViewVariables]
    public EntityUid? Compartment;
}
