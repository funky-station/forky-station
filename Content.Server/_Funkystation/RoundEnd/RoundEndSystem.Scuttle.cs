using System.Threading;
using Content.Server._Funkystation.Scuttle;
using Content.Shared._Funkystation.CCVar;
using Timer = Robust.Shared.Timing.Timer;

namespace Content.Server.RoundEnd;

public sealed partial class RoundEndSystem
{
    [Dependency] private ScuttleSystem _scuttle = null!;

    private void StartScuttle()
    {
        LastCountdownStart = _gameTiming.CurTime;
        ExpectedCountdownEnd = _gameTiming.CurTime + TimeSpan.FromSeconds(_cfg.GetCVar(ScuttleCVars.LaunchTime));
        ActivateCooldown();
        _scuttle.Start();
        RaiseLocalEvent(RoundEndSystemChangedEvent.Default);
    }

    // admin recall only
    private void StopScuttle()
    {
        _countdownTokenSource?.Cancel();
        _countdownTokenSource = null;
        CantRecall = false;
        LastCountdownStart = null;
        ExpectedCountdownEnd = null;
        ActivateCooldown();
        _scuttle.Cancel();
        RaiseLocalEvent(RoundEndSystemChangedEvent.Default);
    }

    // clock out time
    private void StartShiftEnd()
    {
        if (_countdownTokenSource != null)
            return;

        var time = TimeSpan.FromSeconds(_cfg.GetCVar(ScuttleCVars.ShiftEndTime));
        _countdownTokenSource = new CancellationTokenSource();
        CantRecall = true;
        LastCountdownStart = _gameTiming.CurTime;
        ExpectedCountdownEnd = _gameTiming.CurTime + time;

        _chatSystem.DispatchGlobalAnnouncement(
            Loc.GetString("funky-scuttle-shift-end-announcement", ("minutes", (int) time.TotalMinutes)),
            sender: Loc.GetString("chat-manager-sender-sistr"),
            colorOverride: Color.FromHex("#f9a524"));

        Timer.Spawn(time, () => EndRound(), _countdownTokenSource.Token);
        RaiseLocalEvent(RoundEndSystemChangedEvent.Default);
    }
}
