using Content.Shared._Funkystation.StationTime.Components;
using Content.Shared.Interaction;

namespace Content.Shared._Funkystation.StationTime.EntitySystems;

public sealed partial class UntoggleableClockSystem : EntitySystem
{
    // eats the click before the clock gets it I GUESS BRO
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<UntoggleableClockComponent, ActivateInWorldEvent>((_, _, args) => args.Handled = true, before: [typeof(StationClockSystem)]);
    }
}
