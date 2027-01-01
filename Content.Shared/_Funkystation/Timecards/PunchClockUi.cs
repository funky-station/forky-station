using Robust.Shared.Serialization;

namespace Content.Shared._Funkystation.Timecards;

[Serializable, NetSerializable]
public enum PunchClockUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum PunchClockVisuals : byte
{
    Fill,
    Card,
    Punching,
}

[Serializable, NetSerializable]
public readonly record struct PunchClockEntry(int Slot, string Name, string Time, bool ClockedIn);

[Serializable, NetSerializable]
public sealed class PunchClockState(int slots, List<PunchClockEntry> entries) : BoundUserInterfaceState
{
    public readonly int Slots = slots;
    public readonly List<PunchClockEntry> Entries = entries;
}

[Serializable, NetSerializable]
public sealed class PunchClockSlotMessage(int slot) : BoundUserInterfaceMessage
{
    public readonly int Slot = slot;
}
