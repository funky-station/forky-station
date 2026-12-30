using Robust.Shared.Prototypes;

namespace Content.Shared._Funkystation.Lighting;

// morning, day, evening, night
[Prototype]
public sealed partial class LightingModePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = null!;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public LocId Key;

    [DataField]
    public int Order;

    // main lights off, emergency lights glow instead
    [DataField]
    public bool EmergencyOnly;

    // goes on top of whatever color the bulb is
    [DataField]
    public Color Tint = Color.White;

    // these all multiply the bulb's own
    [DataField]
    public float Energy = 1f;

    [DataField]
    public float Radius = 1f;

    [DataField]
    public float PowerUse = 1f;

    // for the console
    [DataField]
    public Color KeyColor = Color.White;
}
