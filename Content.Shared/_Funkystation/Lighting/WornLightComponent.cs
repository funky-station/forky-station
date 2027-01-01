namespace Content.Shared._Funkystation.Lighting;

// goes on a light fixture, whatever bulb it starts with gets the wear
[RegisterComponent]
public sealed partial class WornLightComponent : Component
{
    // 0 is nearly new, 1 is on its last legs
    [DataField]
    public float Wear = 0.5f;
}
