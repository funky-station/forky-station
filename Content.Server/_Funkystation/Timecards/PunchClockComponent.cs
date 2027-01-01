using Robust.Shared.Audio;

namespace Content.Server._Funkystation.Timecards;

[RegisterComponent]
public sealed partial class PunchClockComponent : Component
{
    [DataField]
    public TimeSpan PunchDelay = TimeSpan.FromSeconds(1);

    [DataField]
    public string CardSlot = "card";

    [DataField]
    public SoundSpecifier PunchSound = new SoundPathSpecifier("/Audio/_Funkystation/Effects/punch.ogg");

    [DataField]
    public SoundSpecifier DenySound = new SoundPathSpecifier("/Audio/Machines/custom_deny.ogg");

    [ViewVariables]
    public TimeSpan NextPunch;

    [ViewVariables]
    public bool Punching;
}
