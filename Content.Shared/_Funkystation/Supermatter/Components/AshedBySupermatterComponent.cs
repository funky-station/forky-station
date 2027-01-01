namespace Content.Shared._Funkystation.Supermatter.Components;
/// <summary>
/// Component used to indicate something is being processed by the ashing system
/// </summary>
[RegisterComponent]
public sealed partial class AshedBySupermatterComponent: Component
{
    [ViewVariables]
    public EntityUid UnfortunateSoulId;
}
