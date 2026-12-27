using Robust.Shared.Serialization;

namespace Content.Shared._Funkystation.Fpt;

[Serializable, NetSerializable]
public enum FptPrinterUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum FptComputerUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum FptStatus : byte
{
    Unpaid,
    Paid,
    Cancelled,
}

// one fine on the station ledger
[Serializable, NetSerializable]
public sealed class FptEntry(int id, string name, int amount, string reason, TimeSpan issuedAt, string serial)
{
    public readonly int Id = id;
    public readonly string Name = name;
    public readonly int Amount = amount;
    public readonly string Reason = reason;
    public readonly TimeSpan IssuedAt = issuedAt;
    public readonly string Serial = serial;
    public FptStatus Status = FptStatus.Unpaid;
}

[Serializable, NetSerializable]
public sealed class FptPrinterState(bool online, string serial, int stored, TimeSpan overdueAfter, List<FptEntry> entries)
    : BoundUserInterfaceState
{
    public readonly bool Online = online;
    public readonly string Serial = serial;
    public readonly int Stored = stored;
    public readonly TimeSpan OverdueAfter = overdueAfter;
    public readonly List<FptEntry> Entries = entries;
}

[Serializable, NetSerializable]
public sealed class FptComputerState(bool online, TimeSpan overdueAfter, List<FptEntry> entries)
    : BoundUserInterfaceState
{
    public readonly bool Online = online;
    public readonly TimeSpan OverdueAfter = overdueAfter;
    public readonly List<FptEntry> Entries = entries;
}

[Serializable, NetSerializable]
public sealed class FptPrintTicketMessage(string name, int amount, string reason) : BoundUserInterfaceMessage
{
    public readonly string Name = name;
    public readonly int Amount = amount;
    public readonly string Reason = reason;
}

[Serializable, NetSerializable]
public sealed class FptPrintEarningsMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class FptCancelMessage(int id) : BoundUserInterfaceMessage
{
    public readonly int Id = id;
}
