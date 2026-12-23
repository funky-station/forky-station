using Robust.Shared.Configuration;

namespace Content.Shared._Funkystation.CCVar;

[CVarDefs]
public sealed class PrimerCVars
{
    public static readonly CVarDef<bool> Display =
        CVarDef.Create("funkystation.content_warning.display", true, CVar.SERVER | CVar.REPLICATED);

    public static readonly CVarDef<bool> KickOnIgnore =
        CVarDef.Create("funkystation.content_warning.kick_on_ignore", true, CVar.SERVER | CVar.REPLICATED);

    public static readonly CVarDef<bool> ContentWarningAcknowledged =
        CVarDef.Create("funkystation.content_warning.acknowledged", false, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<bool> PrimerCompleted =
        CVarDef.Create("funkystation.primer.completed", false, CVar.CLIENTONLY | CVar.ARCHIVE);
}
