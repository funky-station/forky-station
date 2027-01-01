using Robust.Shared.Configuration;

namespace Content.Shared._Funkystation.CCVar;

[CVarDefs]
public sealed class LightingCVars
{
    // seconds for a light change to reach the far end of the station, 0 is all at once
    public static readonly CVarDef<float> WaveTime =
        CVarDef.Create("funkystation.lighting.wave_time", 15f, CVar.SERVERONLY);

    // lights dim and flicker when their power is running out
    public static readonly CVarDef<bool> Brownouts =
        CVarDef.Create("funkystation.lighting.brownouts", true, CVar.SERVERONLY);

    // accessibility option, no light ever flickers for you. they still dim tho
    public static readonly CVarDef<bool> DisableFlicker =
        CVarDef.Create("funkystation.lighting.disable_flicker", false, CVar.CLIENTONLY | CVar.ARCHIVE);
}
