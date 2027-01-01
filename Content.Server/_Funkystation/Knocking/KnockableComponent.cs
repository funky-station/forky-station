using Robust.Shared.Audio;

namespace Content.Server._Funkystation.Knocking;

// alt click to knock, or pound on it if you're in combat mode
[RegisterComponent, Access(typeof(KnockingSystem))]
public sealed partial class KnockableComponent : Component
{
    [DataField]
    public SoundSpecifier KnockSound = new SoundCollectionSpecifier("FunkyDoorKnock");

    [DataField]
    public SoundSpecifier PoundSound = new SoundCollectionSpecifier("FunkyDoorPound");

    [DataField]
    public TimeSpan Delay = TimeSpan.FromSeconds(0.2);

    [ViewVariables]
    public TimeSpan NextKnock;
}
