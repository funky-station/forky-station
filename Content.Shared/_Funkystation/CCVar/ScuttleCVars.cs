using Robust.Shared.Configuration;

namespace Content.Shared._Funkystation.CCVar;

[CVarDefs]
public sealed class ScuttleCVars
{
    // scuttling replaces the evac shuttle
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("funkystation.scuttle.enabled", true, CVar.SERVER | CVar.REPLICATED);

    // times in seconds, counted from authorization
    public static readonly CVarDef<int> UnlockTime =
        CVarDef.Create("funkystation.scuttle.unlock_time", 600, CVar.SERVERONLY);

    public static readonly CVarDef<int> LaunchTime =
        CVarDef.Create("funkystation.scuttle.launch_time", 900, CVar.SERVERONLY);

    // counted from auto-launch
    public static readonly CVarDef<int> RoundEndDelay =
        CVarDef.Create("funkystation.scuttle.round_end_delay", 300, CVar.SERVERONLY);

    public static readonly CVarDef<float> PodThrustTime =
        CVarDef.Create("funkystation.scuttle.pod_thrust_time", 3f, CVar.SERVERONLY);

    // drift between the shoveoff and the counter-burn
    public static readonly CVarDef<float> PodCoastTime =
        CVarDef.Create("funkystation.scuttle.pod_coast_time", 3f, CVar.SERVERONLY);

    // time after the end of work announcement before roundend popup (pup)
    public static readonly CVarDef<int> ShiftEndTime =
        CVarDef.Create("funkystation.scuttle.shift_end_time", 600, CVar.SERVERONLY);
}
