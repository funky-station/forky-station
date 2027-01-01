using Content.Client.Light.EntitySystems;
using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.Lighting;
using Content.Shared.CCVar;
using Content.Shared.Light;
using Content.Shared.Light.Components;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Client._Funkystation.Lighting;

// dims and flickers lights that are running out of power
public sealed partial class BrownoutLightSystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = null!;
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private IEyeManager _eye = null!;
    [Dependency] private PoweredLightSystem _light = null!;
    [Dependency] private PointLightSystem _pointLight = null!;
    [Dependency] private IRobustRandom _random = null!;
    [Dependency] private SpriteSystem _sprite = null!;
    [Dependency] private IGameTiming _timing = null!;
    [Dependency] private SharedTransformSystem _transform = null!;

    // how much of a light is left at its worst
    private const float LowestEnergy = 0.4f;
    private const float WornEnergy = 0.7f;
    private const float EaseSpeed = 0.3f;
    private static readonly Color DimTint = Color.FromHex("#ffc878");
    private static readonly Color WornTint = Color.FromHex("#ffdfa8");

    // plays over the usual hum
    private const float SoundRange = 6f;
    private const float SoundVolume = -8f;
    private const int MaxSounds = 6;
    private static readonly SoundSpecifier FlickerSound = new SoundCollectionSpecifier("FunkyLightFlicker");

    // power goes back and forth a lot when it's nearly out, don't cut the sound every time
    private static readonly TimeSpan SoundLinger = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan SoundDelay = TimeSpan.FromSeconds(0.2);
    private TimeSpan _nextSounds;

    private readonly Dictionary<EntityUid, BadLight> _lights = new();
    private readonly List<EntityUid> _done = [];
    private readonly List<(float Distance, EntityUid Uid, BadLight Bad)> _audible = [];

    private sealed class BadLight
    {
        public float Level = 1f;
        public float Flicker;
        public float Wear;

        // eases towards the level so it doesn't jump
        public float Shown = 1f;

        public TimeSpan NextFlicker;
        public TimeSpan FlickerEnd;
        public float FlickerEnergy = 1f;

        // worn ones stutter a few times in a row
        public int Stutters;

        public EntityUid? Sound;
        public TimeSpan LingerEnd;
        public bool Lit;
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        Collect();

        var steady = _cfg.GetCVar(LightingCVars.DisableFlicker);
        _done.Clear();

        foreach (var (uid, bad) in _lights)
        {
            if (!TryComp<PoweredLightComponent>(uid, out var light) || !TryComp<PointLightComponent>(uid, out var pointLight))
            {
                _done.Add(uid);
                continue;
            }

            bad.Shown = bad.Shown < bad.Level
                ? Math.Min(bad.Level, bad.Shown + EaseSpeed * frameTime)
                : Math.Max(bad.Level, bad.Shown - EaseSpeed * frameTime);

            // all better
            var healthy = bad.Shown >= 1f && bad.Flicker <= 0f && bad.Wear <= 0f;
            bad.Lit = light.CurrentLit;
            if (bad.Flicker > 0f)
                bad.LingerEnd = _timing.RealTime + SoundLinger;

            if (healthy && _timing.RealTime > bad.LingerEnd)
                _done.Add(uid);

            if (!light.CurrentLit || !_light.TryGetGlow(uid, out var color, out var energy, light))
                continue;

            var strength = MathHelper.Lerp(LowestEnergy, 1f, bad.Shown) * MathHelper.Lerp(1f, WornEnergy, bad.Wear);
            if (!steady && !healthy)
                strength *= GetFlicker(bad);

            color = Multiply(color, Color.InterpolateBetween(DimTint, Color.White, bad.Shown));
            color = Multiply(color, Color.InterpolateBetween(Color.White, WornTint, bad.Wear));

            _pointLight.SetColor(uid, color, pointLight);
            _pointLight.SetEnergy(uid, energy * strength, pointLight);

            if (TryComp<SpriteComponent>(uid, out var sprite) && _sprite.LayerExists((uid, sprite), PoweredLightLayers.Glow))
                _sprite.LayerSetColor((uid, sprite), PoweredLightLayers.Glow, color.WithAlpha(Math.Min(strength, 1f)));
        }

        foreach (var uid in _done)
        {
            if (_lights.Remove(uid, out var bad))
                StopSound(bad);
        }

        UpdateSounds(steady);
    }

    // who's having a bad time sans undertale
    private void Collect()
    {
        foreach (var bad in _lights.Values)
        {
            bad.Level = 1f;
            bad.Flicker = 0f;
            bad.Wear = 0f;
        }

        var brownouts = EntityQueryEnumerator<BrownoutLightComponent>();
        while (brownouts.MoveNext(out var uid, out var comp))
        {
            if (comp.Level >= 1f && comp.Flicker <= 0f)
                continue;

            var bad = GetOrNew(uid);
            bad.Level = comp.Level;
            bad.Flicker = comp.Flicker;
        }

        var bulbs = EntityQueryEnumerator<WornBulbComponent, TransformComponent>();
        while (bulbs.MoveNext(out _, out var comp, out var xform))
        {
            if (comp.Wear > 0f && HasComp<PoweredLightComponent>(xform.ParentUid))
                GetOrNew(xform.ParentUid).Wear = comp.Wear;
        }
    }

    private BadLight GetOrNew(EntityUid uid)
    {
        if (!_lights.TryGetValue(uid, out var bad))
            _lights[uid] = bad = new BadLight();

        return bad;
    }

    // every light does its own thing, looks way worse in sync
    private float GetFlicker(BadLight bad)
    {
        var now = _timing.RealTime;
        if (now < bad.FlickerEnd)
            return bad.FlickerEnergy;

        if (now < bad.NextFlicker)
            return 1f;

        // first one, don't have the whole room go at once
        var first = bad.NextFlicker == TimeSpan.Zero;

        if (bad.Stutters > 0)
        {
            bad.Stutters--;
            bad.NextFlicker = now + TimeSpan.FromSeconds(_random.NextFloat(0.15f, 0.35f));
        }
        else
        {
            var wait = bad.Flicker > 0f
                ? MathHelper.Lerp(4f, 0.4f, bad.Flicker)
                : MathHelper.Lerp(40f, 5f, bad.Wear);

            // stutters for the next time around
            bad.NextFlicker = now + TimeSpan.FromSeconds(wait * _random.NextFloat(first ? 0f : 0.4f, 1.6f));
            bad.Stutters = bad.Wear > 0f ? _random.Next(1, 4) : 0;
        }

        if (first)
            return 1f;

        bad.FlickerEnd = now + TimeSpan.FromSeconds(_random.NextFloat(0.04f, 0.15f));
        bad.FlickerEnergy = _random.NextFloat(0.1f, 0.5f);
        return bad.FlickerEnergy;
    }

    // loops on the closest few for as long as they could flicker
    private void UpdateSounds(bool steady)
    {
        var now = _timing.RealTime;
        if (now < _nextSounds)
            return;

        _nextSounds = now + SoundDelay;
        _audible.Clear();

        var eye = _eye.CurrentEye.Position;
        foreach (var (uid, bad) in _lights)
        {
            var coords = _transform.GetMapCoordinates(uid);
            var distance = (coords.Position - eye.Position).Length();

            if (steady || !bad.Lit || bad.Wear <= 0f && now > bad.LingerEnd || coords.MapId != eye.MapId || distance > SoundRange)
                StopSound(bad);
            else
                _audible.Add((distance, uid, bad));
        }

        _audible.Sort((a, b) => a.Distance.CompareTo(b.Distance));

        for (var i = 0; i < _audible.Count; i++)
        {
            var (_, uid, bad) = _audible[i];
            if (i >= MaxSounds)
            {
                StopSound(bad);
                continue;
            }

            if (Exists(bad.Sound))
                continue;

            // different start on each so they don't sync up
            var volume = SoundVolume + SharedAudioSystem.GainToVolume(_cfg.GetCVar(CCVars.AmbienceVolume));
            var audioParams = AudioParams.Default
                .WithLoop(true)
                .WithVolume(volume)
                .WithMaxDistance(SoundRange)
                .WithPlayOffset(_random.NextFloat(0f, 100f));

            bad.Sound = _audio.PlayEntity(FlickerSound, Filter.Local(), uid, false, audioParams)?.Entity;
        }
    }

    private void StopSound(BadLight bad)
    {
        bad.Sound = _audio.Stop(bad.Sound);
    }

    private static Color Multiply(Color a, Color b)
    {
        return new Color(a.R * b.R, a.G * b.G, a.B * b.B);
    }
}
