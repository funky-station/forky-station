using Content.Shared._Funkystation.Lighting;
using Robust.Shared.Prototypes;

namespace Content.Server._Funkystation.Lighting;

// what time of day the station thinks it is
[RegisterComponent, Access(typeof(StationLightingSystem), typeof(StationBlackoutSystem))]
public sealed partial class StationLightingComponent : Component
{
    [ViewVariables]
    public ProtoId<LightingModePrototype> Mode = "FunkyLightingDay";

    // whoever wants the lights off right now
    [ViewVariables]
    public HashSet<string> Blackouts = [];

    // rooms still waiting for their turn
    [ViewVariables]
    public List<LightingGroup> Wave = [];
}

// everything on one apc
public sealed class LightingGroup
{
    public readonly List<EntityUid> Entities = [];

    public EntityUid? Speaker;

    public TimeSpan Time;

    // lights went off, about to come back
    public bool Flicked;
}
