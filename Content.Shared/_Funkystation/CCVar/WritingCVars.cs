using Robust.Shared.Configuration;

namespace Content.Shared._Funkystation.CCVar;

[CVarDefs]
public sealed class WritingCVars
{
    // keyboards and pens make noise while you're using them
    public static readonly CVarDef<bool> Sounds =
        CVarDef.Create("funkystation.audio.writing_sounds", true, CVar.SERVERONLY);
}
