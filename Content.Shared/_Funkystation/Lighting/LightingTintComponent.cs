using Robust.Shared.GameStates;

namespace Content.Shared._Funkystation.Lighting;

// what the current lighting mode does to this light
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class LightingTintComponent : Component
{
    [ViewVariables, AutoNetworkedField]
    public Color Tint = Color.White;

    [ViewVariables, AutoNetworkedField]
    public float Energy = 1f;

    [ViewVariables, AutoNetworkedField]
    public float Radius = 1f;

    [ViewVariables, AutoNetworkedField]
    public float PowerUse = 1f;
}
