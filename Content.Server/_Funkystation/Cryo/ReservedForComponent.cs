using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Server._Funkystation.Cryo;

// pods and lockers the rabble can't have
[RegisterComponent]
public sealed partial class ReservedForComponent : Component
{
    [DataField]
    public ProtoId<DepartmentPrototype>? Department;

    // extra jobs on top of the department
    [DataField]
    public List<ProtoId<JobPrototype>> Jobs = [];
}
