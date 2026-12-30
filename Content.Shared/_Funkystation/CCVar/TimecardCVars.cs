using Robust.Shared.Configuration;

namespace Content.Shared._Funkystation.CCVar;

[CVarDefs]
public sealed class TimecardCVars
{
    // crew only get paid while clocked in, false is a normal salary for everyone
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("funkystation.timecards.enabled", true, CVar.SERVER | CVar.REPLICATED);
}
