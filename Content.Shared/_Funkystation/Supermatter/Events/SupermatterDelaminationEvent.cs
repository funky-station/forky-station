using Content.Shared._Funkystation.Supermatter.Components;

namespace Content.Shared._Funkystation.Supermatter.Events;
[ByRefEvent]
public readonly record struct SupermatterDelaminationEvent(
    EntityUid SupermatterUid,
    GasCharacteristicsType DominantCharacteristic,
    DelamType DelamType);

