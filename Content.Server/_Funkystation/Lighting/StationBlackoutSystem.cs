using Content.Server.Shuttles.Components;
using Content.Shared._Funkystation.Lighting;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Content.Shared.Station.Components;

namespace Content.Server._Funkystation.Lighting;

// station-wide lights out
public sealed partial class StationBlackoutSystem : EntitySystem
{
    [Dependency] private SharedPoweredLightSystem _light = null!;

    // kill the station's lights
    public void Blackout(EntityUid station, string source)
    {
        var query = EntityQueryEnumerator<PoweredLightComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var light, out var xform))
        {
            if (xform.GridUid is not { } grid || HasComp<EscapePodComponent>(grid))
                continue;

            if (CompOrNull<StationMemberComponent>(grid)?.Station != station)
                continue;

            SetSource(uid, station, source, true);
            _light.SetState(uid, light.On, light);
        }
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

    public void Restore(EntityUid station, string source)
    {
        var done = new List<(EntityUid, PoweredLightComponent)>();
        var query = EntityQueryEnumerator<BlackedOutLightComponent, PoweredLightComponent>();
        while (query.MoveNext(out var uid, out var blackout, out var light))
        {
            if (blackout.Sources.Remove((station, source)) && blackout.Sources.Count == 0)
                done.Add((uid, light));
        }

        foreach (var (uid, light) in done)
        {
            RemComp<BlackedOutLightComponent>(uid);
            _light.SetState(uid, light.On, light);
        }
    }
}
