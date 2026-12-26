using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Server._Funkystation.Cryo;

// still in the freezer
[RegisterComponent]
public sealed partial class CryoSleeperComponent : Component
{
    [ViewVariables]
    public EntityUid Station;

    [ViewVariables]
    public ProtoId<JobPrototype>? Job;

    // slept in a nice one, wakes up fed
    [ViewVariables]
    public bool Comfy;

    // belongings went to the lockers
    [ViewVariables]
    public bool Stowed;
}
