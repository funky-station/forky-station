using Content.Server.Light.EntitySystems;
using Content.Shared._Funkystation.Lighting;
using Content.Shared.Light.Components;

namespace Content.Server._Funkystation.Lighting;

// passes the wear on to the bulb, so jani can fix it
public sealed partial class WornLightSystem : EntitySystem
{
    [Dependency] private PoweredLightSystem _light = null!;

    public override void Initialize()
    {
        base.Initialize();

        // after it's got its bulb
        SubscribeLocalEvent<WornLightComponent, MapInitEvent>(OnMapInit, after: [typeof(PoweredLightSystem)]);
    }

    private void OnMapInit(Entity<WornLightComponent> ent, ref MapInitEvent args)
    {
        if (!TryComp<PoweredLightComponent>(ent, out var light) || _light.GetBulb(ent, light) is not { } bulb)
            return;

        var worn = EnsureComp<WornBulbComponent>(bulb);
        worn.Wear = ent.Comp.Wear;
        Dirty(bulb, worn);
    }
}
