using Robust.Shared.GameStates;

namespace Content.Shared._Funkystation.StationTime.Components;

// station clock you can't switch off by clicking it
[RegisterComponent, NetworkedComponent]
public sealed partial class UntoggleableClockComponent : Component;
