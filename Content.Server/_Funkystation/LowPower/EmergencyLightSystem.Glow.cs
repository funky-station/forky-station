using Content.Server.Light.Components;
using Content.Server.Power.Components;
using Content.Shared._Funkystation.LowPower;
using Content.Shared.Station.Components;
using Robust.Server.GameObjects;

namespace Content.Server.Light.EntitySystems;

public sealed partial class EmergencyLightSystem
{
    [Dependency] private RotatingLightSystem _rotating = null!;

    // warm and still instead of red and spinning
    public void SetStationGlow(EntityUid station, bool engaged)
    {
        var query = EntityQueryEnumerator<LowPowerGlowComponent, EmergencyLightComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var glow, out var light, out var xform))
        {
            if (CompOrNull<StationMemberComponent>(xform.GridUid)?.Station != station)
                continue;

            glow.Engaged = engaged;
            UpdateState((uid, light));
        }
    }

    // true if we handled it, false if the light should do its usual thing
    private bool TryGlow(Entity<EmergencyLightComponent> ent, ApcPowerReceiverComponent receiver)
    {
        if (!TryComp<LowPowerGlowComponent>(ent, out var glow))
            return false;

        if (!glow.Engaged || !receiver.Powered || ent.Comp.ForciblyEnabled)
        {
            StopGlow((ent.Owner, glow));
            return false;
        }

        if (!glow.Glowing && TryComp<PointLightComponent>(ent, out var light))
        {
            glow.OldEnergy = light.Energy;
            glow.OldRadius = light.Radius;
            glow.Glowing = true;
            Dirty(ent.Owner, glow);
        }

        TurnOn(ent, glow.Color);
        _pointLight.SetEnergy(ent, glow.Energy);
        _pointLight.SetRadius(ent, glow.Radius);
        _rotating.SetRotating(ent, false);
        _ambient.SetAmbience(ent, false);

        // running off the grih
        receiver.Load = (int) Math.Abs(ent.Comp.Wattage);
        SetState(ent, ent.Comp, EmergencyLightState.Charging);
        return true;
    }

    private void StopGlow(Entity<LowPowerGlowComponent> ent)
    {
        if (!ent.Comp.Glowing)
            return;

        ent.Comp.Glowing = false;
        Dirty(ent);

        _pointLight.SetEnergy(ent, ent.Comp.OldEnergy);
        _pointLight.SetRadius(ent, ent.Comp.OldRadius);
        _rotating.SetRotating(ent, true);
    }
}
