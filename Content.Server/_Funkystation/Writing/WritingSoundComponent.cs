using Robust.Shared.Audio;

namespace Content.Server._Funkystation.Writing;

// makes noise while someone's busy with it
[RegisterComponent, Access(typeof(WritingSoundSystem))]
public sealed partial class WritingSoundComponent : Component
{
    // paper uses its own
    [DataField]
    public SoundSpecifier? Sound;

    [DataField]
    public TimeSpan Delay = TimeSpan.FromSeconds(0.8);

    [ViewVariables]
    public TimeSpan NextSound;
}
