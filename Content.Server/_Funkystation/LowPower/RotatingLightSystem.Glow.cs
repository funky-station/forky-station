using Content.Shared.Light.Components;

namespace Content.Server.Light.EntitySystems;

public sealed partial class RotatingLightSystem
{
    // stop spinning without turning off
    public void SetRotating(EntityUid uid, bool rotating)
    {
        if (!TryComp<RotatingLightComponent>(uid, out var comp) || comp.Enabled == rotating)
            return;

        comp.Enabled = rotating;
        Dirty(uid, comp);
    }
}
