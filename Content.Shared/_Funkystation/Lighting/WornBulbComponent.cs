using Robust.Shared.GameStates;

namespace Content.Shared._Funkystation.Lighting;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class WornBulbComponent : Component
{
    [DataField, AutoNetworkedField]
    public float Wear = 0.5f;
}
