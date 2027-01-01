using Content.Shared.Access;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Server._Funkystation.Timecards;

[RegisterComponent]
public sealed partial class StationTimecardsComponent : Component
{
    [DataField]
    public EntProtoId Card = "FunkyTimecard";

    // just normal salary
    [DataField]
    public List<ProtoId<DepartmentPrototype>> Exempt = [];

    // same but one job at a time
    [DataField]
    public List<ProtoId<JobPrototype>> ExemptJobs = [];

    // can punch out anyone
    [DataField]
    public List<ProtoId<AccessLevelPrototype>> Overseers = [];

    // can punch out their own department
    [DataField]
    public Dictionary<ProtoId<DepartmentPrototype>, ProtoId<AccessLevelPrototype>> Heads = new();

    // payslip text for salaried departments
    [DataField]
    public Dictionary<ProtoId<DepartmentPrototype>, LocId> PayReasons = new();
}
