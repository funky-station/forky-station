using Content.Shared._Funkystation.Supermatter.Prototypes;

namespace Content.Shared._Funkystation.Supermatter.Events;

[ByRefEvent]
public readonly record struct SupermatterAlertLevelChangedEvent(EntityUid supermatterUid, SupermatterAlertLevelPrototype oldLevel, SupermatterAlertLevelPrototype newLevel, bool stabilityIncreasing)
{
    public readonly EntityUid SupermatterUid = supermatterUid;
    public readonly SupermatterAlertLevelPrototype OldLevel = oldLevel;
    public readonly SupermatterAlertLevelPrototype NewLevel = newLevel;
    public readonly bool StabilityIncreasing = stabilityIncreasing;
}
