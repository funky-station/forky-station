using Robust.Shared.GameStates;

namespace Content.Server._Funkystation.IronLung;

[RegisterComponent, Access(typeof(IronLungSystem))]
public sealed partial class IronLungComponent: Component
{
    internal BedState BedState = BedState.In;
    internal EntityUid? Bed = null;
}

public enum BedState
{
    In,
    Out,
}
