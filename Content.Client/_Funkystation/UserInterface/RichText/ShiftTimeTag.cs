using Content.Shared.GameTicking;
using JetBrains.Annotations;
using Robust.Client.UserInterface.RichText;
using Robust.Shared.Utility;

namespace Content.Client._Funkystation.UserInterface.RichText;

// [shifttime/], gets redrawn every frame so it ticks by itself
[UsedImplicitly]
public sealed partial class ShiftTimeTag : IMarkupTagHandler
{
    [Dependency] private IEntityManager _entity = null!;

    public string Name => "shifttime";

    public string TextBefore(MarkupNode node)
    {
        return _entity.System<SharedGameTicker>().RoundDuration().ToString(@"hh\:mm\:ss");
    }
}
