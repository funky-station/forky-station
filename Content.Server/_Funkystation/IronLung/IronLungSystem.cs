using System.Numerics;
using Content.Shared.Buckle.Components;
using Content.Shared.Cuffs.Components;
using Content.Shared.Interaction;
using Robust.Shared.Map;

namespace Content.Server._Funkystation.IronLung;

public sealed partial class IronLungSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transformSystem = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<IronLungComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<IronLungComponent, ActivateInWorldEvent>(OnActivate);
        SubscribeLocalEvent<IronLungBedComponent, UnbuckleAttemptEvent>(OnUnbuckle);
    }

    private void OnUnbuckle(Entity<IronLungBedComponent> ent, ref UnbuckleAttemptEvent args)
    {
        args.Cancelled = true;
    }

    private void OnStartup(EntityUid uid, IronLungComponent component, ComponentStartup args)
    {
        EnsureBed(ref component.Bed, uid);
    }

    private void EnsureBed(ref EntityUid? bed, EntityUid ironLungUid)
    {
        if (bed is null || !TryComp<IronLungBedComponent>(bed, out _))
        {
            bed = SpawnAttachedTo("FunkyIronLungBed", new EntityCoordinates(ironLungUid, 0, 0));
        }
    }

    private void OnActivate(Entity<IronLungComponent> ent, ref ActivateInWorldEvent args)
    {
        EnsureBed(ref ent.Comp.Bed, ent);

        if (!args.Complex || args.Handled || ent.Comp.Bed is null)
        {
            return;
        }

        args.Handled = true;

        TryComp<StrapComponent>(ent.Comp.Bed.Value, out var strapComponent);

        if (ent.Comp.BedState == BedState.Out)
        {
            _transformSystem.SetLocalPosition(ent.Comp.Bed.Value, new Vector2(0, 0), Transform(ent.Comp.Bed.Value));
            ent.Comp.BedState = BedState.In;
            if (strapComponent is not null)
            {
                foreach (var strappedEntity in strapComponent.BuckledEntities)
                {

                }
            }
        }
        else
        {
            _transformSystem.SetLocalPosition(ent.Comp.Bed.Value, new Vector2(-1, 0), Transform(ent.Comp.Bed.Value));
            ent.Comp.BedState = BedState.Out;
        }
    }
}
