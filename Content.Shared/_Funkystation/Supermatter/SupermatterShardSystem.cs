using Content.Shared._Funkystation.Supermatter.Components;
using Content.Shared.Stacks;

namespace Content.Shared._Funkystation.Supermatter;

/// <summary>
/// Handels the shards of the supermatter
/// </summary>
public sealed partial class SupermatterShardSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<SupermatterShardComponent, StackCountChangedEvent>(OnStackChanged);

    }

    /// <summary>
    /// Spawns a supermatter when the stack of shards becomes 100
    /// at the position of the stack
    /// </summary>
    /// <param name="uid"></param>
    /// <param name="shard"></param>
    /// <param name="args"></param>
    private void OnStackChanged(EntityUid uid, SupermatterShardComponent shard, StackCountChangedEvent args)
    {
        if (args.NewCount < 100)
            return;
        var coords = Transform(uid).Coordinates;

        SpawnAtPosition("Supermatter", coords);

        QueueDel(uid);

    }
}
