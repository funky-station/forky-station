using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Shared._Funkystation.Fpt;

// ticket printer
[RegisterComponent]
public sealed partial class FptPrinterComponent : Component
{
    [DataField]
    public int Stored;

    [DataField]
    public EntProtoId TicketProto = "FunkyPaperFPTTicket";

    [DataField]
    public EntProtoId ReceiptProto = "FunkyPaperFPTReceipt";

    [DataField]
    public SoundSpecifier PrintSound = new SoundPathSpecifier("/Audio/Machines/printer.ogg");

    [DataField]
    public TimeSpan PrintDelay = TimeSpan.FromSeconds(2);

    public TimeSpan NextPrint;
}

// the XO and magistrate console
[RegisterComponent]
public sealed partial class FptComputerComponent : Component;

// no server, no fines :godo:
[RegisterComponent]
public sealed partial class FptServerComponent : Component;

// blowing up the server doesn't wipe the ledger
[RegisterComponent]
public sealed partial class StationFptComponent : Component
{
    [DataField]
    public TimeSpan OverdueAfter = TimeSpan.FromMinutes(10);

    public readonly List<FptEntry> Entries = [];

    public int NextId = 1;

    // last seen server state, so open uis only update on a change
    public bool Online;
}

// paper that knows which fine it is
[RegisterComponent]
public sealed partial class FptTicketComponent : Component
{
    public EntityUid Station;
    public EntityUid Printer;
    public int Id;
}

// paper worth actual money
[RegisterComponent]
public sealed partial class FptReceiptComponent : Component
{
    public EntityUid Station;
    public int Value;
}
