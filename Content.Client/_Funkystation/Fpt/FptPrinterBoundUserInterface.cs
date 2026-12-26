using Content.Client._Funkystation.Fpt.UI;
using Content.Shared._Funkystation.Fpt;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Funkystation.Fpt;

[UsedImplicitly]
public sealed class FptPrinterBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [ViewVariables]
    private FptPrinterMenu? _menu;

    protected override void Open()
    {
        base.Open();

        _menu = this.CreateWindow<FptPrinterMenu>();
        _menu.OnPrintTicket += (name, amount, reason) => SendMessage(new FptPrintTicketMessage(name, amount, reason));
        _menu.OnPrintEarnings += () => SendMessage(new FptPrintEarningsMessage());
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is FptPrinterState msg)
            _menu?.UpdateState(msg);
    }
}
