using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.Radio;
using Content.Shared.ActionBlocker;
using Content.Shared.Radio.Components;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Server._Funkystation.Radio;

// this is for tacticool secoff larping
public sealed partial class RadioKeySystem : EntitySystem
{
    [Dependency] private ActionBlockerSystem _blocker = null!;
    [Dependency] private SharedAudioSystem _audio = null!;
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private IGameTiming _timing = null!;

    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(1);

    private static readonly SoundSpecifier KeySound = new SoundCollectionSpecifier("FunkyRadioKey",
        AudioParams.Default.WithVolume(3f).WithVariation(0.03f).WithMaxDistance(6f));
    private static readonly SoundSpecifier UnkeySound = new SoundCollectionSpecifier("FunkyRadioUnkey",
        AudioParams.Default.WithVolume(-6f).WithVariation(0.03f).WithMaxDistance(6f));

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<RadioKeyedEvent>(OnKeyed);
        SubscribeLocalEvent<RadioKeyComponent, PlayerDetachedEvent>(OnDetached);
    }

    private void OnKeyed(RadioKeyedEvent msg, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { } uid)
            return;

        if (!msg.Keyed)
        {
            // only if they heard it start
            if (!TryComp<RadioKeyComponent>(uid, out var old) || !old.Keyed)
                return;

            old.Keyed = false;
            _audio.PlayPvs(UnkeySound, uid);
            return;
        }

        if (!_cfg.GetCVar(AudioCVars.RadioKeySounds) || !HasRadio(uid) || !_blocker.CanSpeak(uid))
            return;

        var comp = EnsureComp<RadioKeyComponent>(uid);
        if (comp.Keyed || _timing.CurTime < comp.NextKey)
            return;

        comp.Keyed = true;
        comp.NextKey = _timing.CurTime + Cooldown;
        _audio.PlayPvs(KeySound, uid);
    }

    private void OnDetached(Entity<RadioKeyComponent> ent, ref PlayerDetachedEvent args)
    {
        ent.Comp.Keyed = false;
    }

    private bool HasRadio(EntityUid uid)
    {
        return HasComp<WearingHeadsetComponent>(uid) || HasComp<IntrinsicRadioTransmitterComponent>(uid);
    }
}
