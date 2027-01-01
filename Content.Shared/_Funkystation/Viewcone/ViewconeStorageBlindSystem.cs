using Content.Shared.Storage.Components;
using Robust.Shared.Containers;

namespace Content.Shared._Funkystation.Viewcone;

/// <summary>
/// Handles client-side predictions
/// </summary>
public sealed partial class ViewconeStorageBlindSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<EntityStorageComponent, StorageAfterCloseEvent>(OnStorageClosed);
        SubscribeLocalEvent<EntityStorageComponent, StorageBeforeOpenEvent>(OnStorageOpened);
        SubscribeLocalEvent<EntityStorageComponent, EntInsertedIntoContainerMessage>(OnInserted);
        SubscribeLocalEvent<EntityStorageComponent, EntRemovedFromContainerMessage>(OnRemoved);
    }

    // mark as blind when closed
    private void OnStorageClosed(Entity<EntityStorageComponent> ent, ref StorageAfterCloseEvent _)
    {
        MarkBlindByContainer(ent);
    }

    // unmark
    private void OnStorageOpened(Entity<EntityStorageComponent> ent, ref StorageBeforeOpenEvent _)
    {
        UnmarkBlindByContainer(ent);
    }

    // in case something is somehow inserted while still closed
    private void OnInserted(Entity<EntityStorageComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        MarkBlind(args.Entity);
    }

    // and removes marker when something leaves storage
    private void OnRemoved(Entity<EntityStorageComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        UnmarkBlind(args.Entity);
    }

    /// <summary>
    /// Marks all entities inside the container `ent`
    /// as blinded by a storage
    /// </summary>
    private void MarkBlindByContainer(Entity<EntityStorageComponent> ent)
    {
        if (ent.Comp.Contents is not { } contents)
            return;

        foreach (var contained in contents.ContainedEntities)
        {
            MarkBlind(contained);
        }
    }

    /// <summary>
    /// Unmark all entities inside the container `ent`
    /// as blinded by a storage
    /// </summary>
    private void UnmarkBlindByContainer(Entity<EntityStorageComponent> ent)
    {
        if (ent.Comp.Contents is not { } contents)
            return;

        foreach (var contained in contents.ContainedEntities)
        {
            UnmarkBlind(contained);
        }
    }

    private void MarkBlind(EntityUid ent)
    {
        // Ignore all entities that do not possess a ViewconeBlindnessComponent
        if (!TryComp<ViewconeBlindnessComponent>(ent, out var comp))
            return;

        // Client side prediction
        RaiseLocalEvent(ent, new ViewconeStorageClosedEvent());

        comp.Reason |= ViewconeBlindnessReason.Storage;
        comp.IsBlind = comp.Reason != ViewconeBlindnessReason.None;

        // Dirty the component so AfterAutoHandleStateEvent is raised
        // when its state is applied on the client.
        // See ViewconeBlindSystem
        Dirty(ent, comp);
    }

    private void UnmarkBlind(EntityUid ent)
    {
        if (!TryComp<ViewconeBlindnessComponent>(ent, out var comp))
            return;

        // Client side prediction see above
        RaiseLocalEvent(ent, new ViewconeStorageOpenedEvent());

        comp.Reason &= ~ViewconeBlindnessReason.Storage;
        comp.IsBlind = comp.Reason != ViewconeBlindnessReason.None;

        Dirty(ent, comp);
    }
}
