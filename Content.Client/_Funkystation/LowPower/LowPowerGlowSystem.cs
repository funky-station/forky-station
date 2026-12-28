using Content.Shared._Funkystation.LowPower;
using Robust.Client.GameObjects;

namespace Content.Client._Funkystation.LowPower;

public sealed partial class LowPowerGlowSystem : EntitySystem
{
    [Dependency] private PointLightSystem _light = null!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<LowPowerGlowComponent, ComponentStartup>((uid, comp, _) => UpdateMask(uid, comp));
        SubscribeLocalEvent<LowPowerGlowComponent, AfterAutoHandleStateEvent>(OnState);
    }

    private void OnState(Entity<LowPowerGlowComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        UpdateMask(ent, ent.Comp);
    }

    private void UpdateMask(EntityUid uid, LowPowerGlowComponent comp)
    {
        if (!TryComp<PointLightComponent>(uid, out var light))
            return;

        _light.SetMask(comp.Glowing ? null : light.LightMask, light);
    }
}
