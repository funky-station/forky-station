using Robust.Shared.GameStates;

namespace Content.Shared._Funkystation.Lighting;

[RegisterComponent, NetworkedComponent]
public sealed partial class BlackedOutLightComponent : Component
{
    // who's holding it off, lit again once empty
    [ViewVariables]
    public readonly HashSet<(EntityUid Station, string Source)> Sources = [];
}
