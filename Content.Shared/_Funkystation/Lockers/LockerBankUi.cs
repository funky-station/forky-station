using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._Funkystation.Lockers;

[Serializable, NetSerializable]
public enum LockerBankUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public readonly record struct LockerDoor(string Owner, bool Broken);

[Serializable, NetSerializable]
public sealed class LockerBankState(string row, List<LockerDoor> doors) : BoundUserInterfaceState
{
    public readonly string Row = row;
    public readonly List<LockerDoor> Doors = doors;
}

[Serializable, NetSerializable]
public sealed class LockerBankTryDoorMessage(int number) : BoundUserInterfaceMessage
{
    public readonly int Number = number;
}

[Serializable, NetSerializable]
public sealed partial class LockerPryDoAfterEvent : DoAfterEvent
{
    [DataField]
    public int Number;

    public LockerPryDoAfterEvent(int number)
    {
        Number = number;
    }

    private LockerPryDoAfterEvent()
    {
    }

    public override DoAfterEvent Clone()
    {
        return this;
    }
}
