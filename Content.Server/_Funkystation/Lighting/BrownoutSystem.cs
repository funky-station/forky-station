using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.Power.NodeGroups;
using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.Lighting;
using Content.Shared.Light.Components;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Server._Funkystation.Lighting;

// lights get worse as their power runs out
public sealed partial class BrownoutSystem : EntitySystem
{
    [Dependency] private BatterySystem _battery = null!;
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private IGameTiming _timing = null!;

    private static readonly TimeSpan UpdateDelay = TimeSpan.FromSeconds(1);

    // charging slower than this doesn't count as charging
    private const float ChargingWatts = 100f;

    // where it starts to show
    private const float SubstationThreshold = 0.4f;
    private const float ApcThreshold = 0.8f;

    private const float Steps = 20f;

    private readonly Dictionary<IApcNet, (float Level, float Flicker)> _nets = new();
    private readonly Dictionary<IPowerNet, (int Count, float Charge, float Supply, float Receiving)> _feeds = new();
    private TimeSpan _nextUpdate;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.CurTime < _nextUpdate)
            return;

        _nextUpdate = _timing.CurTime + UpdateDelay;
        _nets.Clear();
        _feeds.Clear();

        if (_cfg.GetCVar(LightingCVars.Brownouts))
        {
            CheckFeeds();
            CheckApcs();
        }

        var query = EntityQueryEnumerator<PoweredLightComponent, ApcPowerReceiverComponent>();
        while (query.MoveNext(out var uid, out _, out var receiver))
        {
            var (level, flicker) = receiver.Provider?.Net is { } net && _nets.TryGetValue(net, out var state)
                ? state
                : (1f, 0f);

            SetBrownout(uid, level, flicker);
        }
    }

    // add up the substations on each net
    private void CheckFeeds()
    {
        var query = EntityQueryEnumerator<BatteryDischargerComponent, PowerNetworkBatteryComponent>();
        while (query.MoveNext(out var uid, out var discharger, out var battery))
        {
            if (discharger.Net is not { } net)
                continue;

            var feed = _feeds.GetValueOrDefault(net);
            feed.Count++;
            feed.Charge += _battery.GetChargeLevel(uid);
            feed.Supply += battery.CurrentSupply;
            feed.Receiving += battery.CurrentReceiving;
            _feeds[net] = feed;
        }
    }

    private void CheckApcs()
    {
        var query = EntityQueryEnumerator<ApcComponent, PowerNetworkBatteryComponent>();
        while (query.MoveNext(out var uid, out var apc, out var battery))
        {
            if (apc.Net is not { } net)
                continue;

            var charge = GetHealth(_battery.GetChargeLevel(uid), battery.CurrentSupply, battery.CurrentReceiving, ApcThreshold);
            var level = Math.Min(charge, GetSubstations(uid));
            var flicker = 1f - charge;

            // two apcs on one room, go with whichever's doing better
            if (_nets.TryGetValue(net, out var other))
            {
                level = Math.Max(level, other.Level);
                flicker = Math.Min(flicker, other.Flicker);
            }

            _nets[net] = (level, flicker);
        }
    }

    // everything feeding the apc, taken together
    private float GetSubstations(EntityUid apc)
    {
        if (!TryComp<BatteryChargerComponent>(apc, out var charger) || charger.Net is not { } net || !_feeds.TryGetValue(net, out var feed))
            return 1f;

        return GetHealth(feed.Charge / feed.Count, feed.Supply, feed.Receiving, SubstationThreshold);
    }

    // nearly empty is fine as long as it's on its way back up
    private static float GetHealth(float charge, float supply, float receiving, float threshold)
    {
        return receiving - supply > ChargingWatts ? 1f : Math.Clamp(charge / threshold, 0f, 1f);
    }

    private void SetBrownout(EntityUid uid, float level, float flicker)
    {
        // rounded so we're not sending every light every second
        level = MathF.Round(level * Steps) / Steps;
        flicker = MathF.Round(flicker * Steps) / Steps;

        if (!TryComp<BrownoutLightComponent>(uid, out var comp))
        {
            if (level >= 1f && flicker <= 0f)
                return;

            comp = AddComp<BrownoutLightComponent>(uid);
        }

        if (MathHelper.CloseTo(comp.Level, level) && MathHelper.CloseTo(comp.Flicker, flicker))
            return;

        comp.Level = level;
        comp.Flicker = flicker;
        Dirty(uid, comp);
    }
}
