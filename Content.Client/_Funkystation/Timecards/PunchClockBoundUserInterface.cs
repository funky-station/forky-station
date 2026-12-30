using Content.Shared._Funkystation.Timecards;
using Robust.Client.UserInterface;

namespace Content.Client._Funkystation.Timecards;

public sealed class PunchClockBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private PunchClockWindow? _window;

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<PunchClockWindow>();
        _window.Title = EntMan.GetComponent<MetaDataComponent>(Owner).EntityName;
        _window.OnSlot += slot => SendMessage(new PunchClockSlotMessage(slot));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is PunchClockState rack)
            _window?.UpdateState(rack);
    }
}
