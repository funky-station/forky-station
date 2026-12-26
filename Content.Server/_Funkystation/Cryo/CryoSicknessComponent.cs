namespace Content.Server._Funkystation.Cryo;

// vomit poop pee hehehe
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class CryoSicknessComponent : Component
{
    [ViewVariables, AutoPausedField]
    public TimeSpan WarnAt;

    [ViewVariables, AutoPausedField]
    public TimeSpan VomitAt;

    [ViewVariables]
    public bool Warned;
}
