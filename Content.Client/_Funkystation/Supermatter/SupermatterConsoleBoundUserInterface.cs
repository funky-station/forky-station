using Content.Shared._Funkystation.Supermatter;
using Content.Shared._Funkystation.Supermatter.Components;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Funkystation.Supermatter;

[UsedImplicitly]
public sealed class SupermatterConsoleBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private SupermatterConsoleWindow? _window;

    public SupermatterConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<SupermatterConsoleWindow>();
        _window.OnClose += Close;

        if (State is SupermatterConsoleBoundUserInterfaceState s)
            _window.UpdateState(s);
        _window.SearchDetachButtonPressed += OnSearchDetachButtonPressed;
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is not SupermatterConsoleBoundUserInterfaceState smState)
            return;

        _window?.UpdateState(smState);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _window = null;
    }

    private void OnSearchDetachButtonPressed()
    {
        if (_window is null)
            return;

        SendPredictedMessage(new ConsoleSearchDetachMessage());
    }
}
