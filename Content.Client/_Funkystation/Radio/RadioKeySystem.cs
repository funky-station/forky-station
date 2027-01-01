using Content.Shared._Funkystation.Radio;

namespace Content.Client._Funkystation.Radio;

// tells the server when we start and stop writing on the radio, chat box calls this
public sealed partial class RadioKeySystem : EntitySystem
{
    private bool _keyed;

    public void SetKeyed(bool keyed)
    {
        if (_keyed == keyed)
            return;

        _keyed = keyed;
        RaiseNetworkEvent(new RadioKeyedEvent(keyed));
    }
}
