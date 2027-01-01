using Content.Shared.Whitelist;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._Funkystation.LowPower;

// a station without this never goes into low power
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class MainPowerSwitchComponent : Component
{
    // what stays on in low power
    [DataField(required: true)]
    public EntityWhitelist Essential = new();

    [ViewVariables, AutoNetworkedField]
    public bool LowPower;

    // cooldown
    [ViewVariables, AutoNetworkedField]
    public TimeSpan NextFlip;

    // for dev map
    [DataField]
    public bool IgnoreAtRoundStart;
}

[Serializable, NetSerializable]
public sealed class MainPowerFlipMessage : BoundUserInterfaceMessage;
