namespace Content.Server._Funkystation.Radio;

[RegisterComponent, Access(typeof(RadioKeySystem))]
public sealed partial class RadioKeyComponent : Component
{
    [ViewVariables]
    public bool Keyed;

    [ViewVariables]
    public TimeSpan NextKey;
}
