using Content.Server._Funkystation.Lighting; // funky
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;

namespace Content.Server.Light.EntitySystems;

/// <inheritdoc/>
public sealed partial class PoweredLightSystem : SharedPoweredLightSystem
{
    [Dependency] private StationLightingSystem _lighting = null!; // funky

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<PoweredLightComponent> ent, ref MapInitEvent args)
    {
        // TODO: Use ContainerFill dog
        if (ent.Comp.HasLampOnSpawn != null)
        {
            var entity = Spawn(ent.Comp.HasLampOnSpawn, Transform(ent).Coordinates);
            ContainerSystem.Insert(entity, ent.Comp.LightBulbContainer);
        }
        _lighting.MatchStation(ent); // funky, match the station's lighting mode
        // need this to update visualizers
        UpdateLight(ent, ent.Comp);
    }
}
