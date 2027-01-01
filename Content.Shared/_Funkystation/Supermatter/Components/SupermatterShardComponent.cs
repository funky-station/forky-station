using Robust.Shared.GameStates;

namespace Content.Shared._Funkystation.Supermatter.Components;

/// <summary>
/// Shard component, stores how much power a shard has and used for ashing logic path determination
/// </summary>
[NetworkedComponent, RegisterComponent]
public sealed partial class SupermatterShardComponent : Component
{
    [DataField("shardPower")]
    public float ShardPower = 1000f;
}
