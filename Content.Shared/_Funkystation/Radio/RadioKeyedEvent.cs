using Robust.Shared.Serialization;

namespace Content.Shared._Funkystation.Radio;

// someone's holding the button down, or let go of it
[Serializable, NetSerializable]
public sealed class RadioKeyedEvent(bool keyed) : EntityEventArgs
{
    public readonly bool Keyed = keyed;
}
