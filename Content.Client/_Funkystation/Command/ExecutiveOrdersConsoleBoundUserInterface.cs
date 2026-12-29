using Content.Shared._Funkystation.Command;
using Robust.Client.UserInterface;

namespace Content.Client._Funkystation.Command;

public sealed class ExecutiveOrdersConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private ExecutiveOrdersConsoleWindow? _window;

    // buttons
    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<ExecutiveOrdersConsoleWindow>();
        _window.OnScuttle += () => SendMessage(new ExecutiveOrdersConsoleScuttleMessage());
        _window.OnPacify += () => SendMessage(new ExecutiveOrdersConsolePacifyMessage());
        _window.OnLights += () => SendMessage(new ExecutiveOrdersConsoleLightsMessage());
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is ExecutiveOrdersConsoleState console)
            _window?.UpdateState(console);
    }
}
