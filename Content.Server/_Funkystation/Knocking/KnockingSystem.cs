using Content.Shared.CombatMode;
using Content.Shared.Doors.Components;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Funkystation.Knocking;

// who's there :godo:
public sealed partial class KnockingSystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = null!;
    [Dependency] private SharedCombatModeSystem _combat = null!;
    [Dependency] private SharedPopupSystem _popup = null!;
    [Dependency] private IGameTiming _timing = null!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<KnockableComponent, GetVerbsEvent<AlternativeVerb>>(OnGetVerbs);
    }

    private void OnGetVerbs(Entity<KnockableComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanInteract || !args.CanAccess || args.Hands == null || !IsShut(ent))
            return;

        var user = args.User;
        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString(_combat.IsInCombatMode(user) ? "funky-knocking-verb-pound" : "funky-knocking-verb-knock"),
            Priority = -1, // anything else goes first
            Act = () => Knock(ent, user),
        });
    }

    private void Knock(Entity<KnockableComponent> ent, EntityUid user)
    {
        if (_timing.CurTime < ent.Comp.NextKnock)
            return;

        ent.Comp.NextKnock = _timing.CurTime + ent.Comp.Delay;

        var angry = _combat.IsInCombatMode(user);
        _audio.PlayPvs(angry ? ent.Comp.PoundSound : ent.Comp.KnockSound, ent);

        if (angry)
            _popup.PopupEntity(Loc.GetString("funky-knocking-pound"), ent, PopupType.MediumCaution);
        else
            _popup.PopupEntity(Loc.GetString("funky-knocking-knock"), ent);
    }

    private bool IsShut(EntityUid uid)
    {
        return !TryComp<DoorComponent>(uid, out var door) || door.State is DoorState.Closed or DoorState.Welded or DoorState.Denying;
    }
}
