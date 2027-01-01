using System.Linq;
using Content.Server._MACRO.Announcements;
using Content.Server.Chat.Managers;
using Content.Server.Chat.Systems;
using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.Communications;
using Content.Shared.Chat;
using Content.Shared.Ghost.Components;
using Content.Shared.Popups;
using Content.Shared.Power;
using Content.Shared.Power.EntitySystems;
using Robust.Server.Audio;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Configuration;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Server._Funkystation.Communications;

/// <summary>
/// Handles PA announcers, i.e. the things that actually
/// receive announcements, like speakers.
/// </summary>
/// <remarks>
/// This is for the actual PA speaker entities.
/// For dispatching PA announcements, use <see cref="PASystem"/>.
/// </remarks>
public sealed partial class PAAnnouncerSystem : EntitySystem
{
    [Dependency] private ChatSystem _chat = null!;
    [Dependency] private IChatManager _chatManager = null!;
    [Dependency] private IGameTiming _timing = null!;
    [Dependency] private AudioSystem _audio = null!;
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private AnnouncerManager _announcer = null!;
    [Dependency] private TransformSystem _xform = null!;
    [Dependency] private SharedPowerReceiverSystem _power = null!;
    [Dependency] private SharedPopupSystem _popup = null!;

    [Dependency] private EntityQuery<GhostHearingComponent> _ghostHearingQuery;

    private const double MessageDelay = 3;
    private const double LongMessageDelay = 5;
    private const float VolumeModifier = -4f;
    // alert sounds can sound kinda weird when there are multiple playing in vicinity of each other and you're walking around
    // this only really matters for the longer ones, like delta alert
    private const float MaxAudioDistance = SharedChatSystem.VoiceRange;
    private const float ChatMessageRange = SharedChatSystem.VoiceRange;

    private bool _paEnabled;
    private bool _paExclusive;
    private bool _paSpeechBubbles;

    public override void Initialize()
    {
        base.Initialize();
        Subs.CVar(_cfg, PAAnnouncementCVars.PAEnabled, OnEnabledCvarChanged, true);
        Subs.CVar(_cfg, PAAnnouncementCVars.PAExclusiveAnnouncements, v => _paExclusive = v, true);
        Subs.CVar(_cfg, PAAnnouncementCVars.PASpeechBubbles, v => _paSpeechBubbles = v, true);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // if the PA speakers aren't set to emit announcements OR speak at all, there's nothing to be done
        // (in this state, the PA speakers are just for emitting the sound and popup indicating an announcement)
        if (!_paEnabled || (!_paExclusive && !_paSpeechBubbles))
            return;

        var alreadyReceived = Filter.Empty();
        var recipients = Filter.Empty();

        // make sure all ghosts hear the announcement (only once, though)
        if (_paExclusive)
            recipients = Filter.Broadcast().RemoveWhereAttachedEntity(uid => !_ghostHearingQuery.HasComp(uid));

        var announcers = EntityQueryEnumerator<PAAnnouncerComponent>();
        while (announcers.MoveNext(out var uid, out var comp))
        {
            if (!comp.Enabled)
                continue;
            if (comp.QueuedMessages.Count < 1 || comp.QueuedMessages.Peek().announceTime > _timing.CurTime)
                continue;

            var (line, author, color, _) = comp.QueuedMessages.Dequeue();
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var wrappedLine = Loc.GetString("pa-announcement-message-wrap", ("message", line), ("author", author));

            // we wanna make sure that if someone hears multiple PA speakers, the chat window only displays one message
            // so we get recipients near the PA and then remove any that have already heard the message
            if (_paExclusive)
            {
                var coords = _xform.GetMapCoordinates(Transform(uid));
                recipients = recipients.AddInRange(coords, ChatMessageRange)
                    .RemoveWhere(session => alreadyReceived.Recipients.Contains(session));
                alreadyReceived.Merge(recipients);
            }


            if (_paSpeechBubbles)
                _chat.TrySendInGameICMessage(uid, line, InGameICChatType.Speak, ChatTransmitRange.HideChat, nameOverride: author, checkRadioPrefix: false);

            if (_paExclusive)
                _chatManager.ChatMessageToManyFiltered(recipients, ChatChannel.Radio, line, wrappedLine, uid, false, true, color);
        }
    }

    [SubscribeLocalEvent]
    private void OnAnnouncementReceived(Entity<PAAnnouncerComponent> ent, ref PAAnnouncementEvent args)
    {
        if (!_timing.IsFirstTimePredicted || !_paEnabled || !ent.Comp.Enabled) // is cvar check redundant
            return;

        if (!_paSpeechBubbles)
        {
            _popup.PopupEntity(Loc.GetString("pa-announcement-popup", ("entity", ent)), ent);
            if (!_paExclusive) // if the PA speaker shouldn't be emitting announcements, there is nothing left to be done
                return;
        }

        if (args.Source != null)
        {
            var nameEv = new TransformSpeakerNameEvent(args.Source.Value, Name(args.Source.Value));
            RaiseLocalEvent(args.Source.Value, nameEv);
        }

        var name = Loc.GetString("pa-announcement-name", ("author", args.Sender));

        // space out multiple announcements coming simultaneously
        if (ent.Comp.QueuedMessages.Count == 0)
            ent.Comp.NextAnnounceTime = _timing.CurTime;
        else
            ent.Comp.NextAnnounceTime += TimeSpan.FromSeconds(LongMessageDelay);

        // queue PA system preamble (this is attributed to the PA system instead of the sender of the announcement)
        if (args.Preamble)
        {
            ent.Comp.QueuedMessages.Enqueue((args.Messages[0], Loc.GetString("pa-system-name"), args.ColorOverride, ent.Comp.NextAnnounceTime));
            ent.Comp.NextAnnounceTime += TimeSpan.FromSeconds(MessageDelay);
        }

        foreach (var line in args.Preamble ? args.Messages[1..] : args.Messages)
        {
            ent.Comp.QueuedMessages.Enqueue((line, name, args.ColorOverride, ent.Comp.NextAnnounceTime));
            ent.Comp.NextAnnounceTime += TimeSpan.FromSeconds(MessageDelay);
        }

        // note that if multiple announcements come in quick succession, the announcement sound will play without waiting
        // for the next announcement or anything like that.
        if (args.PlaySound && !ent.Comp.Quiet)
        {
            var sound = args.AnnouncementSound ?? ent.Comp.AnnouncementSound;
            if (sound == null)
                _announcer.TryGetAnnouncerSound(SharedChatSystem.DefaultAnnouncementSound, out sound);
            _audio.PlayPvs(sound, ent, AudioParams.Default.WithVolume(VolumeModifier).WithMaxDistance(MaxAudioDistance));
        }
    }

    // if pa announcements get disabled in the middle of an announcement being broadcast, we don't want the unsent
    // messages to remain banked up
    private void OnEnabledCvarChanged(bool value)
    {
        _paEnabled = value;
        if (!value)
        {
            var announcers = EntityQueryEnumerator<PAAnnouncerComponent>();
            while (announcers.MoveNext(out var comp))
            {
                comp.QueuedMessages.Clear();
            }
        }
    }

    [SubscribeLocalEvent]
    private static void OnPowerChanged(Entity<PAAnnouncerComponent> ent, ref PowerChangedEvent args)
    {
        if (ent.Comp.PowerRequired)
        {
            ent.Comp.Enabled = args.Powered;
            ent.Comp.QueuedMessages.Clear();
        }
    }

    [SubscribeLocalEvent]
    private void OnComponentStartup(Entity<PAAnnouncerComponent> ent, ref ComponentStartup args)
    {
        if (ent.Comp.PowerRequired)
        {
            ent.Comp.Enabled = _power.IsPowered(ent.Owner);
        }
    }
}
