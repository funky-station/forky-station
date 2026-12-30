using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Funkystation.Lighting;

// lets a comms console pick the time of day
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class LightingConsoleComponent : Component
{
    [ViewVariables, AutoNetworkedField]
    public ProtoId<LightingModePrototype> Mode = "FunkyLightingDay";

    // no main power no mood lighting
    [ViewVariables, AutoNetworkedField]
    public bool Locked;

    // still going round the station
    [ViewVariables, AutoNetworkedField]
    public bool Busy;
}

[Serializable, NetSerializable]
public sealed class SetLightingModeMessage(ProtoId<LightingModePrototype> mode) : BoundUserInterfaceMessage
{
    public readonly ProtoId<LightingModePrototype> Mode = mode;
}
