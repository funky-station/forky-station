using Robust.Shared.Configuration;

namespace Content.Shared._Funkystation.CCVar;

[CVarDefs]
public sealed class AudioCVars
{
    // click when someone starts and stops talking on the radio
    public static readonly CVarDef<bool> RadioKeySounds =
        CVarDef.Create("funkystation.audio.radio_key_sounds", true, CVar.SERVERONLY);
}
