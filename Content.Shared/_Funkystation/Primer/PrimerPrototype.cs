using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Funkystation.Primer;

[Prototype]
public sealed partial class PrimerPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public ResPath ContentWarning;

    [DataField]
    public List<ResPath> Pages = [];
}
