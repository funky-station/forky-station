using Content.Server.Power.EntitySystems;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Robust.Shared.Audio.Systems;

namespace Content.Server._Funkystation.Slop;

public sealed partial class SlopDispenserSystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = null!;
    [Dependency] private SharedHandsSystem _hands = null!;
    [Dependency] private SharedPopupSystem _popup = null!;
    [Dependency] private PowerReceiverSystem _power = null!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<SlopDispenserComponent, InteractUsingEvent>(OnInteractUsing);
        SubscribeLocalEvent<SlopDispenserComponent, ActivateInWorldEvent>(OnActivate);
    }

    // eats the token, glorps out a cup
    private void OnInteractUsing(Entity<SlopDispenserComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !HasComp<SlopTokenComponent>(args.Used))
            return;

        args.Handled = true;

        if (!_power.IsPowered(ent.Owner))
        {
            _popup.PopupEntity(Loc.GetString("funky-slop-no-power"), ent, args.User);
            return;
        }

        Del(args.Used);
        _audio.PlayPvs(ent.Comp.Sound, ent);
        _hands.PickupOrDrop(args.User, SpawnAttachedTo(ent.Comp.Cup, Transform(args.User).Coordinates));
    }

    private void OnActivate(Entity<SlopDispenserComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        args.Handled = true;
        _popup.PopupEntity(Loc.GetString("funky-slop-needs-token"), ent, args.User);
    }
}
