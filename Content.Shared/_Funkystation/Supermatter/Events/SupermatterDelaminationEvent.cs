using Content.Shared._Funkystation.Supermatter.Components;

namespace Content.Shared._Funkystation.Supermatter.Events;
/// <summary>
/// Event to signal that a suppermater is delaminating
/// </summary>
/// <param name="SupermatterUid"></param>
/// <param name="DominantCharacteristic"></param>
/// <param name="DelamType"></param>
[ByRefEvent]
public readonly record struct SupermatterDelaminationEvent(
    EntityUid SupermatterUid,
    GasCharacteristicsType DominantCharacteristic,
    DelamType DelamType);

