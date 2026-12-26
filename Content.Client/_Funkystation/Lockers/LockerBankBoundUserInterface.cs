using Content.Shared._Funkystation.Lockers;
using Robust.Client.UserInterface;

namespace Content.Client._Funkystation.Lockers;

public sealed class LockerBankBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private LockerBankWindow? _window;

    // knock knock
    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<LockerBankWindow>();
        _window.Title = EntMan.GetComponent<MetaDataComponent>(Owner).EntityName;
        _window.OnTryDoor += number => SendMessage(new LockerBankTryDoorMessage(number));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is LockerBankState bank)
            _window?.UpdateState(bank);
    }
}
