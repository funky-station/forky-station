using Robust.Shared.GameStates;

namespace Content.Shared._Funkystation.Lighting;

// how badly this light's power is doing
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BrownoutLightComponent : Component
{
    // 1 is fine, 0 is as dim as it gets
    [ViewVariables, AutoNetworkedField]
    public float Level = 1f;

    // 0 is steady, 1 is about to die
    [ViewVariables, AutoNetworkedField]
    public float Flicker;
}
