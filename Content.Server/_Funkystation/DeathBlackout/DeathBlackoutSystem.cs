using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.DeathBlackout;
using Content.Shared.Body;
using Content.Shared.Body.Components;
using Content.Shared.Ghost.Systems;
using Content.Shared.Gibbing;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Robust.Shared.Configuration;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Funkystation.DeathBlackout;

public sealed partial class DeathBlackoutSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private IRobustRandom _random = null!;
    [Dependency] private IGameTiming _timing = null!;

    /// <summary>
    /// starts the blackout when a mob with a mind dies
    /// </summary>
    [SubscribeLocalEvent]
    private void OnMobStateChanged(MobStateChangedEvent args)
    {
        var ent = args.Target;

        if (args.NewMobState != MobState.Dead)
        {
            if (args.OldMobState == MobState.Dead)
                RemComp<DeathBlackoutComponent>(ent);

            return;
        }

        if (!TryComp<MindContainerComponent>(ent, out var mindContainer) || !mindContainer.HasMind)
            return;

        ApplyDeathBlackout(ent);
    }

    [SubscribeLocalEvent]
    private void OnBeingGibbed(Entity<BrainComponent> ent, ref BodyRelayedEvent<BeingGibbedEvent> relayedEvent)
    {
        if (!TryComp<MindContainerComponent>(relayedEvent.Body, out var mindContainer) || !mindContainer.HasMind)
            return;

        if (TryComp<MobStateComponent>(relayedEvent.Body, out var mobStateComponent) &&
            mobStateComponent.CurrentState == MobState.Dead)
            return;

        ApplyDeathBlackout(ent);
    }

    private void ApplyDeathBlackout(EntityUid ent)
    {
        if (!_cfg.GetCVar(DeathBlackoutCVars.Enabled))
            return;

        var blackout = EnsureComp<DeathBlackoutComponent>(ent);
        blackout.Memorial = _cfg.GetCVar(DeathBlackoutCVars.Memorial)
            && _random.Prob(Math.Clamp(_cfg.GetCVar(DeathBlackoutCVars.MemorialChance), 0f, 1f));

        var duration = blackout.Memorial ? DeathBlackoutCVars.MemorialDuration : DeathBlackoutCVars.Duration;
        blackout.EndTime = _timing.CurTime + TimeSpan.FromSeconds(_cfg.GetCVar(duration));
        Dirty(ent, blackout);
    }

    // no ghosting until the blackout is over. you're COMPROMISING my CINEMATIC VISION
    [SubscribeLocalEvent]
    private void OnGhostAttempt(Entity<DeathBlackoutComponent> ent, ref GhostAttemptEvent args)
    {
        if (!_cfg.GetCVar(DeathBlackoutCVars.Enabled))
            return;

        if (_timing.CurTime < ent.Comp.EndTime)
            args.Cancelled = true;
    }
}
