using Content.Shared._Funkystation.Supermatter.Prototypes;

namespace Content.Shared._Funkystation.Supermatter.Events;
/// <summary>
/// Event to indicate the supermatter has crossed certain thresholds
/// when it comes to integrity
/// </summary>
/// <param name="supermatterUid"></param>
/// <param name="oldLevel"></param>
/// <param name="newLevel"></param>
/// <param name="stabilityIncreasing"></param>
[ByRefEvent]
public readonly record struct SupermatterAlertLevelChangedEvent(EntityUid supermatterUid, SupermatterAlertLevelPrototype oldLevel, SupermatterAlertLevelPrototype newLevel, bool stabilityIncreasing)
{
    public readonly EntityUid SupermatterUid = supermatterUid;
    public readonly SupermatterAlertLevelPrototype OldLevel = oldLevel;
    public readonly SupermatterAlertLevelPrototype NewLevel = newLevel;
    public readonly bool StabilityIncreasing = stabilityIncreasing;
}
