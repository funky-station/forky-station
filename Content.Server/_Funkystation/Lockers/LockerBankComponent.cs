using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Server._Funkystation.Lockers;

// a wall of lockers
[RegisterComponent]
public sealed partial class LockerBankComponent : Component
{
    [DataField]
    public EntProtoId Compartment = "FunkyLockerCompartment";

    [DataField]
    public EntProtoId Key = "FunkyLockerKey";

    // letter for this row, first free one on the map
    [ViewVariables]
    public char Row;

    // in order, locker 001 first
    [ViewVariables]
    public List<EntityUid> Lockers = [];

    // seconds to pry
    [DataField]
    public float PryTime = 25f;

    [DataField]
    public SoundSpecifier KeySound = new SoundCollectionSpecifier("FunkyKeys");

    [DataField]
    public SoundSpecifier LockedSound = new SoundPathSpecifier("/Audio/_Funkystation/Effects/Locker/locker-bang.ogg");

    [DataField]
    public SoundSpecifier PryStartSound = new SoundPathSpecifier("/Audio/Effects/metal_scrape1.ogg");

    [DataField]
    public SoundSpecifier PryDoneSound = new SoundPathSpecifier("/Audio/Effects/metal_crunch.ogg");
}
