using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Server._Funkystation.Cryo;

public sealed partial class ReservedForSystem : EntitySystem
{
    // false if it's someone else's. reserved means it's specifically yours
    public bool CanUse(EntityUid uid, ProtoId<JobPrototype>? job, out bool reserved)
    {
        reserved = TryComp<ReservedForComponent>(uid, out var comp);
        if (comp == null)
            return true;

        if (job is not { } id)
            return false;

        return comp.Jobs.Contains(id)
               || comp.Department is { } dept && ProtoMan.Resolve(dept, out var department) && department.Roles.Contains(id);
    }
}
