using Robust.Shared.Configuration;

namespace Content.Shared._Funkystation.CCVar;

[CVarDefs]
public sealed class CryoCVars
{
    // everyone spawns in cryo, false is upstream spawning
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("funkystation.cryo.enabled", true, CVar.SERVERONLY);

    // chance to lose your 30 year old lunch
    public static readonly CVarDef<float> VomitChance =
        CVarDef.Create("funkystation.cryo.vomit_chance", 0.05f, CVar.SERVERONLY);

    // how many u of the delicious combat cocktail
    public static readonly CVarDef<float> WakeDose =
        CVarDef.Create("funkystation.cryo.wake_dose", 5f, CVar.SERVERONLY);
}
