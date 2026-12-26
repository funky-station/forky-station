using Content.Client.Gameplay;
using Content.Client.Lobby;
using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.Primer;
using Robust.Client.Console;
using Robust.Client.UserInterface.Controllers;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;

namespace Content.Client._Funkystation.Primer;

public sealed partial class PrimerUIController : UIController, IOnStateEntered<LobbyState>, IOnStateEntered<GameplayState>
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IClientConsoleHost _consoleHost = default!;
    [Dependency] private IPrototypeManager _prototype = default!;

    private static readonly ProtoId<PrimerPrototype> DefaultPrimer = "Default";

    private PrimerPopup? _window;

    private void AttemptOpenPrimer()
    {
        if (_window != null || !_cfg.GetCVar(PrimerCVars.Display))
            return;

        if (!_prototype.Resolve(DefaultPrimer, out var primer))
            return;

        var showContentWarning = !_cfg.GetCVar(PrimerCVars.ContentWarningAcknowledged);
        var showPages = !_cfg.GetCVar(PrimerCVars.PrimerCompleted) && primer.Pages.Count > 0;

        if (!showContentWarning && !showPages)
            return;

        OpenPrimer(primer, showContentWarning, showPages);
    }

    public void OnStateEntered(LobbyState _)
    {
        AttemptOpenPrimer();
    }

    public void OnStateEntered(GameplayState _)
    {
        AttemptOpenPrimer();
    }

    private void OpenPrimer(PrimerPrototype primer, bool showContentWarning, bool showPages)
    {
        var window = new PrimerPopup(primer, showContentWarning, showPages);
        _window = window;

        window.OnClose += () =>
        {
            if (_window == window)
                _window = null;
        };
        window.OnContentWarningRejected += () =>
        {
            if (_cfg.GetCVar(PrimerCVars.KickOnIgnore))
                _consoleHost.ExecuteCommand("quit");
        };
        window.OnContentWarningAccepted += () =>
        {
            _cfg.SetCVar(PrimerCVars.ContentWarningAcknowledged, true);
            _cfg.SaveToFile();
        };
        window.OnPrimerCompleted += () =>
        {
            _cfg.SetCVar(PrimerCVars.PrimerCompleted, true);
            _cfg.SaveToFile();
        };

        window.OpenCentered();
    }
}
