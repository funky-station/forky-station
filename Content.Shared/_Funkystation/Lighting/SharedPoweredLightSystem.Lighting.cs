using Content.Shared._Funkystation.Lighting;
using Content.Shared.Light.Components;

namespace Content.Shared.Light.EntitySystems;

public abstract partial class SharedPoweredLightSystem
{
    // bulb's own light with the lighting mode on top
    private void TurnOnTinted(EntityUid uid, PoweredLightComponent light, LightBulbComponent bulb)
    {
        var tint = CompOrNull<LightingTintComponent>(uid);
        SetLight(uid, true, GetTinted(bulb, tint), light, bulb.LightRadius * (tint?.Radius ?? 1f), bulb.LightEnergy * (tint?.Energy ?? 1f), bulb.LightSoftness);
    }

    // what it should look like right now if the power's fine
    public bool TryGetGlow(EntityUid uid, out Color color, out float energy, PoweredLightComponent? light = null)
    {
        color = Color.White;
        energy = 0f;

        if (!Resolve(uid, ref light, false) || !TryComp<LightBulbComponent>(GetBulb(uid, light), out var bulb))
            return false;

        var tint = CompOrNull<LightingTintComponent>(uid);
        color = GetTinted(bulb, tint);
        energy = bulb.LightEnergy * (tint?.Energy ?? 1f);
        return true;
    }

    private static Color GetTinted(LightBulbComponent bulb, LightingTintComponent? tint)
    {
        return tint == null
            ? bulb.Color
            : new Color(bulb.Color.R * tint.Tint.R, bulb.Color.G * tint.Tint.G, bulb.Color.B * tint.Tint.B);
    }

    private int GetPowerUse(EntityUid uid, LightBulbComponent bulb)
    {
        return TryComp<LightingTintComponent>(uid, out var tint)
            ? (int) (bulb.PowerUse * tint.PowerUse)
            : bulb.PowerUse;
    }
}
