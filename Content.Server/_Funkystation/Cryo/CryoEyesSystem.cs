using System.Globalization;
using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.Cryo;
using Content.Shared._Funkystation.StationTime.Components;
using Content.Shared._Funkystation.StationTime.EntitySystems;
using Content.Shared.Access.Systems;
using Content.Shared.Damage.Systems;
using Content.Shared.Roles;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;

namespace Content.Server._Funkystation.Cryo;

// eyes shut till clicks
public sealed partial class CryoEyesSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private SharedIdCardSystem _idCard = null!;
    [Dependency] private StationTimeSystem _time = null!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CryoEyesComponent, DamageDealtEvent>(OnDamaged);
        SubscribeNetworkEvent<CryoEyesOpenedEvent>(OnOpened);
    }

    // has to happen before the player is attached or they see the room for a frame :cattthink:
    public void Close(EntityUid uid)
    {
        if (_cfg.GetCVar(CryoCVars.WakeEyes))
            EnsureComp<CryoEyesComponent>(uid);
    }

    // who you are and what day it is
    public void Fill(EntityUid uid, EntityUid station, ProtoId<JobPrototype>? job)
    {
        if (!TryComp<CryoEyesComponent>(uid, out var eyes))
            return;

        if (_idCard.TryFindIdCard(uid, out var id) && !string.IsNullOrEmpty(id.Comp.LocalizedJobTitle))
            eyes.Role = id.Comp.LocalizedJobTitle;
        else if (ProtoMan.Resolve(job, out var proto))
            eyes.Role = proto.LocalizedName;

        if (TryComp<StationTimeComponent>(station, out var time))
            eyes.Date = _time.GetStationTime((station, time)).ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

        Dirty(uid, eyes);
    }

    // getting stabbed is a pretty good alarm clock as it were
    private void OnDamaged(Entity<CryoEyesComponent> ent, ref DamageDealtEvent args)
    {
        if (args.Damage.AnyPositive())
            RemCompDeferred<CryoEyesComponent>(ent);
    }

    private void OnOpened(CryoEyesOpenedEvent ev, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is { } uid)
            RemCompDeferred<CryoEyesComponent>(uid);
    }
}
