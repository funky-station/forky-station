using System.Numerics;
using Content.Shared._Funkystation.Lighting;
using Robust.Shared.Prototypes;

namespace Content.Client.Communications.UI;

public sealed partial class CommunicationsConsoleMenu
{
    private const float LightingHeight = 80f;

    public event Action<ProtoId<LightingModePrototype>>? OnLightingMode;

    // only shows up on consoles that have it
    public void SetConsole(EntityUid console)
    {
        Lighting.SetConsole(console);
        if (!Lighting.Visible)
            return;

        Lighting.OnMode += mode => OnLightingMode?.Invoke(mode);
        MinSize = SetSize = new Vector2(MinSize.X, MinSize.Y + LightingHeight);
    }
}
