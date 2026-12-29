using Robust.Shared.Configuration;

namespace Content.Shared._Funkystation.CCVar;

[CVarDefs]
public sealed class DeathBlackoutCVars
{
    /// <summary>
    /// toggle, when off there is no blackout
    /// </summary>
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("funkystation.death_blackout.enabled", true, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// whether hard crit darkens the screen and fades the audio towards death
    /// </summary>
    public static readonly CVarDef<bool> CritFade =
        CVarDef.Create("funkystation.death_blackout.crit_fade", true, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// seconds of black screen after death, ghosting is blocked for this long
    /// </summary>
    public static readonly CVarDef<float> Duration =
        CVarDef.Create("funkystation.death_blackout.duration", 5f, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// lets the in loving memory screen show up in place of the black one
    /// </summary>
    public static readonly CVarDef<bool> Memorial =
        CVarDef.Create("funkystation.death_blackout.memorial", true, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// how often it does, 0 to 1.
    /// </summary>
    public static readonly CVarDef<float> MemorialChance =
        CVarDef.Create("funkystation.death_blackout.memorial_chance", 0.01f, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    /// replaces the duration when you get the memorial, 5 seconds isn't enough to grieve the expie removal
    /// </summary>
    public static readonly CVarDef<float> MemorialDuration =
        CVarDef.Create("funkystation.death_blackout.memorial_duration", 12f, CVar.SERVER | CVar.REPLICATED);
}
