using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Server._Funkystation.Slop;

[RegisterComponent]
public sealed partial class SlopDispenserComponent : Component
{
    [DataField]
    public EntProtoId Cup = "FunkyDrinkSlopCup";

    [DataField]
    public SoundSpecifier Sound = new SoundPathSpecifier("/Audio/Machines/machine_vend_hot_drink.ogg");
}
