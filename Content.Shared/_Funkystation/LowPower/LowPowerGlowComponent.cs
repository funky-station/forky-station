using Robust.Shared.GameStates;

namespace Content.Shared._Funkystation.LowPower;

// emergency light, but cozy :yum:
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class LowPowerGlowComponent : Component
{
    [DataField]
    public Color Color = Color.FromHex("#ffb066");

    [DataField]
    public float Energy = 0.5f;

    [DataField]
    public float Radius = 7f;

    // station's in low power
    [ViewVariables]
    public bool Engaged;

    // actually glowing, alerts and dead apcs taking priority of course
    [ViewVariables, AutoNetworkedField]
    public bool Glowing;

    // what to put back after
    [ViewVariables]
    public float OldEnergy;

    [ViewVariables]
    public float OldRadius;
}
