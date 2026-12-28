using System.Numerics;
using Content.Client.Audio;
using Robust.Client.Audio;
using Robust.Shared.Audio;
using Robust.Shared.Map;
using Robust.Shared.Player;

namespace Content.Client._Funkystation.DeathBlackout;

// the same thing but funny
public sealed partial class DeathBlackoutSystem
{
    [Dependency] private AudioSystem _audioSystem = null!;
    [Dependency] private ContentAudioSystem _contentAudio = null!;

    private static readonly SoundSpecifier MemorialMusic = new SoundCollectionSpecifier("FunkyMemorial");

    // seconds
    private const float MusicFadeIn = 1.5f;
    private const float MusicFadeOut = 3f;

    // plenty
    private const float SilentOcclusion = 60f;

    private MemorialControl? _memorial;
    private EntityUid? _memorialMusic;
    private TimeSpan _memorialStart;

    private void UpdateMemorial(bool blackout)
    {
        if (!blackout || _player.LocalEntity is not { } player || !_blackoutQuery.TryComp(player, out var comp) || !comp.Memorial)
        {
            StopMemorial();
            return;
        }

        if (_memorial != null)
            return;

        _memorial = new MemorialControl(player);
        _memorialStart = _timing.RealTime;

        // master volume has to stay up for the piano, so shut everyone else up one by one
        _contentAudio.DisableAmbientMusic();
        _audioSystem.GetOcclusionOverride += Silence;
        _memorialMusic = _audioSystem.PlayGlobal(MemorialMusic, Filter.Local(), false, AudioParams.Default)?.Entity;
    }

    private void StopMemorial()
    {
        if (_memorial == null)
            return;

        _memorial.Orphan();
        _memorial = null;

        // piano follows you out
        _audioSystem.GetOcclusionOverride -= Silence;
        _contentAudio.FadeOut(_memorialMusic, duration: MusicFadeOut);
        _memorialMusic = null;
    }

    // you were fading out a second ago, don't blast everything back at once
    private float GetMemorialGain()
    {
        return Math.Clamp((float) (_timing.RealTime - _memorialStart).TotalSeconds / MusicFadeIn, 0f, 1f);
    }

    private static float Silence(MapCoordinates listener, Vector2 delta, float distance, EntityUid? ignored)
    {
        return SilentOcclusion;
    }
}
