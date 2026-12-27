using Robust.Shared.Configuration;

namespace Content.Shared._Funkystation.CCVar;

[CVarDefs]
public sealed class LowPowerCVars
{
    // station starts in low power mode
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("funkystation.low_power.enabled", true, CVar.SERVERONLY);

    // seconds into the round before sis/tr annoucement
    public static readonly CVarDef<float> AnnounceDelay =
        CVarDef.Create("funkystation.low_power.announce_delay", 15f, CVar.SERVERONLY);
}
