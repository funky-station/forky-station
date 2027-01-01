using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._Funkystation.Supermatter.Components;

/// <summary>
/// Component of the supermatter console,
/// stores the supermatter the console is currently monitoring
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class SupermatterConsoleComponent : Component
{
    [ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public EntityUid? MonitoredSupermatter;

}
[Serializable, NetSerializable]
public sealed class ConsoleSearchDetachMessage() : BoundUserInterfaceMessage;
