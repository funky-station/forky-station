using Content.Shared._Funkystation.Lighting;

namespace Content.Server._Funkystation.Lighting;

// station-wide lights out
public sealed partial class StationBlackoutSystem : EntitySystem
{
    [Dependency] private StationLightingSystem _lighting = null!;

    // kill the station's lights
    public void Blackout(EntityUid station, string source, EntityUid? origin = null)
    {
        if (EnsureComp<StationLightingComponent>(station).Blackouts.Add(source))
            _lighting.Refresh(station, origin);
    }

    // lights stay off if something else still wants them off
    public void Restore(EntityUid station, string source, EntityUid? origin = null)
    {
        if (TryComp<StationLightingComponent>(station, out var lighting) && lighting.Blackouts.Remove(source))
            _lighting.Refresh(station, origin);
    }

    // just the one, update light after
    public void SetSource(EntityUid uid, EntityUid station, string source, bool off)
    {
        if (off)
        {
            EnsureComp<BlackedOutLightComponent>(uid).Sources.Add((station, source));
            return;
        }

        if (TryComp<BlackedOutLightComponent>(uid, out var blackout) && blackout.Sources.Remove((station, source)) && blackout.Sources.Count == 0)
            RemComp<BlackedOutLightComponent>(uid);
    }
}
