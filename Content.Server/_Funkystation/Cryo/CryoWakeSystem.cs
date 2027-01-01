using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.Cryo;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.FixedPoint;
using Content.Shared.Medical;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Popups;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Funkystation.Cryo;

// 25+ year old waking up experience
public sealed partial class CryoWakeSystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = null!;
    [Dependency] private BloodstreamSystem _bloodstream = null!;
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private SharedContainerSystem _container = null!;
    [Dependency] private SharedPopupSystem _popup = null!;
    [Dependency] private IRobustRandom _random = null!;
    [Dependency] private SatiationSystem _satiation = null!;
    [Dependency] private IGameTiming _timing = null!;
    [Dependency] private VomitSystem _vomit = null!;

    private static readonly ProtoId<ReagentPrototype>[] WakeDrugs = ["Leporazine", "Epinephrine"];
    private static readonly SoundSpecifier HissSound = new SoundPathSpecifier("/Audio/_Funkystation/Effects/cryohiss.ogg", AudioParams.Default.WithVolume(-4f));
    private static readonly TimeSpan WarnDelay = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan VomitDelay = TimeSpan.FromSeconds(6);

    private const float Famished = 1f;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var sleepers = EntityQueryEnumerator<CryoSleeperComponent>();
        while (sleepers.MoveNext(out var uid, out var sleeper))
        {
            if (sleeper.Stowed && !_container.IsEntityInContainer(uid))
                Wake(uid, sleeper.Comfy);
        }

        var now = _timing.CurTime;
        var sick = EntityQueryEnumerator<CryoSicknessComponent>();
        while (sick.MoveNext(out var uid, out var comp))
        {
            if (!comp.Warned && now >= comp.WarnAt)
            {
                comp.Warned = true;
                _popup.PopupEntity(Loc.GetString("funky-cryo-nausea"), uid, uid, PopupType.MediumCaution);
            }

            if (now < comp.VomitAt)
                continue;

            RemCompDeferred<CryoSicknessComponent>(uid);
            _vomit.Vomit(uid);
        }
    }

    // starving, doped up on a combat cocktail, and maybeeee a little sick
    private void Wake(EntityUid uid, bool comfy)
    {
        RemCompDeferred<CryoSleeperComponent>(uid);
        RemCompDeferred<CryoEyesComponent>(uid);
        _audio.PlayPvs(HissSound, uid);

        if (!comfy && TryComp<SatiationComponent>(uid, out var satiation))
        {
            _satiation.SetValue((uid, satiation), SatiationSystem.Hunger, Famished);
            _satiation.SetValue((uid, satiation), SatiationSystem.Thirst, Famished);
        }

        var dose = new Solution();
        foreach (var drug in WakeDrugs)
        {
            dose.AddReagent(drug, FixedPoint2.New(_cfg.GetCVar(CryoCVars.WakeDose)));
        }

        _bloodstream.TryAddToBloodstream(uid, dose);

        if (!_random.Prob(_cfg.GetCVar(CryoCVars.VomitChance)))
            return;

        var sick = EnsureComp<CryoSicknessComponent>(uid);
        sick.WarnAt = _timing.CurTime + WarnDelay;
        sick.VomitAt = _timing.CurTime + VomitDelay;
    }
}
