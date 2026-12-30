using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._Funkystation.Cryo;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, UnsavedComponent]
public sealed partial class CryoEyesComponent : Component
{
    // job title off their id
    [AutoNetworkedField]
    public string Role = string.Empty;

    // station date
    [AutoNetworkedField]
    public string Date = string.Empty;
}

// client saying they're up
[Serializable, NetSerializable]
public sealed class CryoEyesOpenedEvent : EntityEventArgs;
