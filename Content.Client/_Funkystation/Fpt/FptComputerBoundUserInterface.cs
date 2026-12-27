using Content.Client._Funkystation.Fpt.UI;
using Content.Shared._Funkystation.Fpt;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Funkystation.Fpt;

[UsedImplicitly]
public sealed class FptComputerBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [ViewVariables]
    private FptComputerMenu? _menu;

    protected override void Open()
    {
        base.Open();

        _menu = this.CreateWindow<FptComputerMenu>();
        _menu.OnCancel += id => SendMessage(new FptCancelMessage(id));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is FptComputerState msg)
            _menu?.UpdateState(msg);
    }
}
