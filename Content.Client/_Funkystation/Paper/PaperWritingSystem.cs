using Robust.Shared.Timing;

namespace Content.Client._Funkystation.Paper;

// so we don't tell the server about every single letter
public sealed partial class PaperWritingSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = null!;

    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(0.5);
    private TimeSpan _next;

    public bool TryWrite()
    {
        if (_timing.RealTime < _next)
            return false;

        _next = _timing.RealTime + Delay;
        return true;
    }
}
