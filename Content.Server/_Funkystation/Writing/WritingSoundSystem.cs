using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.Paper;
using Content.Shared.Interaction;
using Content.Shared.Paper;
using Content.Shared.Tag;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Funkystation.Writing;

public sealed partial class WritingSoundSystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = null!;
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private TagSystem _tag = null!;
    [Dependency] private IGameTiming _timing = null!;

    // the one when you're done should be the loudest
    private const float PaperVolume = -4f;
    private const float PaperRange = 6f;

    private static readonly ProtoId<TagPrototype> Silent = "NoConsoleSound";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<WritingSoundComponent, BoundUserInterfaceMessageAttempt>(OnUiMessage, after: [typeof(SharedInteractionSystem)]);
        SubscribeLocalEvent<PaperComponent, PaperWritingMessage>(OnPaperWriting);
    }

    // any button on a computer
    private void OnUiMessage(Entity<WritingSoundComponent> ent, ref BoundUserInterfaceMessageAttempt args)
    {
        if (args.Cancelled || args.Message is OpenBoundInterfaceMessage || ent.Comp.Sound == null || _tag.HasTag(args.Actor, Silent))
            return;

        TryPlay(ent, ent.Comp.Sound, ent.Comp.Sound.Params);
    }

    private void OnPaperWriting(Entity<PaperComponent> ent, ref PaperWritingMessage args)
    {
        if (ent.Comp.Sound is not { } sound)
            return;

        // can't check the mode, forms get filled in without it
        var ev = new PaperWriteAttemptEvent(ent);
        RaiseLocalEvent(args.Actor, ref ev);
        if (ev.Cancelled)
            return;

        var comp = EnsureComp<WritingSoundComponent>(ent);
        TryPlay((ent.Owner, comp), sound, sound.Params.AddVolume(PaperVolume).WithMaxDistance(PaperRange));
    }

    private void TryPlay(Entity<WritingSoundComponent> ent, SoundSpecifier sound, AudioParams audioParams)
    {
        if (_timing.CurTime < ent.Comp.NextSound || !_cfg.GetCVar(WritingCVars.Sounds))
            return;

        ent.Comp.NextSound = _timing.CurTime + ent.Comp.Delay;
        _audio.PlayPvs(sound, ent, audioParams);
    }
}
