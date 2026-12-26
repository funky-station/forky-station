using Robust.Shared.Serialization;

namespace Content.Shared._Funkystation.Command;

[Serializable, NetSerializable]
public enum ExecutiveOrdersConsoleUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class ExecutiveOrdersConsoleState(bool canScuttle, bool canPacify, bool lightsOut, bool scuttling, bool pacified) : BoundUserInterfaceState
{
    public readonly bool CanScuttle = canScuttle;
    public readonly bool CanPacify = canPacify;
    public readonly bool LightsOut = lightsOut;
    public readonly bool Scuttling = scuttling;
    public readonly bool Pacified = pacified;
}

[Serializable, NetSerializable]
public sealed class ExecutiveOrdersConsoleScuttleMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class ExecutiveOrdersConsolePacifyMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class ExecutiveOrdersConsoleLightsMessage : BoundUserInterfaceMessage;
