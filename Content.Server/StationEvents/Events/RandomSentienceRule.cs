using System.Linq;
using Content.Shared.Dataset;
using Content.Server.Ghost.Roles.Components;
using Content.Server.StationEvents.Components;
using Content.Shared.Chat;
using Content.Shared._Funkystation.CCVar;
using Content.Shared.GameTicking.Components;
using Content.Shared.Random.Helpers;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server.StationEvents.Events;

public sealed partial class RandomSentienceRule : StationEventSystem<RandomSentienceRuleComponent>
{
    private static readonly ProtoId<LocalizedDatasetPrototype> DataSourceNames = "RandomSentienceEventData";
    private static readonly ProtoId<LocalizedDatasetPrototype> IntelligenceLevelNames = "RandomSentienceEventStrength";

    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IConfigurationManager _cfg = null!; // funky - sis/tr toggle

    protected override void Started(EntityUid uid, RandomSentienceRuleComponent component, GameRuleComponent gameRule, GameRuleStartedEvent args)
    {
        if (!TryGetRandomStation(out var station))
            return;

        var targetList = new List<Entity<SentienceTargetComponent>>();
        var query = EntityQueryEnumerator<SentienceTargetComponent, TransformComponent>();
        while (query.MoveNext(out var targetUid, out var target, out var xform))
        {
            if (StationSystem.GetOwningStation(targetUid, xform) != station)
                continue;

            targetList.Add((targetUid, target));
        }

        var toMakeSentient = _random.Next(component.MinSentiences, component.MaxSentiences);

        var groups = new HashSet<string>();

        for (var i = 0; i < toMakeSentient && targetList.Count > 0; i++)
        {
            // weighted random to pick a sentience target
            var totalWeight = targetList.Sum(x => x.Comp.Weight);
            // This initial target should never be picked.
            // It's just so that target doesn't need to be nullable and as a safety fallback for id floating point errors ever mess up the comparison in the foreach.
            var target = targetList[0];
            var chosenWeight = _random.NextFloat(totalWeight);
            var currentWeight = 0.0;
            foreach (var potentialTarget in targetList)
            {
                currentWeight += potentialTarget.Comp.Weight;
                if (currentWeight > chosenWeight)
                {
                    target = potentialTarget;
                    break;
                }
            }
            targetList.Remove(target);

            RemComp<SentienceTargetComponent>(target);
            var ghostRole = EnsureComp<GhostRoleComponent>(target);
            EnsureComp<GhostTakeoverAvailableComponent>(target);
            ghostRole.RoleName = MetaData(target).EntityName;
            ghostRole.RoleDescription = Loc.GetString("station-event-random-sentience-role-description", ("name", ghostRole.RoleName));
            groups.Add(Loc.GetString(target.Comp.FlavorKind));
        }

        if (groups.Count == 0)
            return;

        var groupList = groups.ToList();
        var kind1 = groupList.Count > 0 ? groupList[0] : "???";
        var kind2 = groupList.Count > 1 ? groupList[1] : "???";
        var kind3 = groupList.Count > 2 ? groupList[2] : "???";

        // funky start
        if (_cfg.GetCVar(SistrCVars.SistrRequired))
        {
            var isSistr = Comp<StationEventComponent>(uid).StartAnnouncementSender == _Funkystation.SistrCore.SistrCoreSystem.SistrLocId;
            if (isSistr && !SistrCore.StationHasFunctionalCore(station.Value)) // funky, no working sis/tr core on the station means no announcement
                return;
        }
        // funky end

        // funky start - announcement refactor
        var announcement = new ChatAnnouncement(
            Message: Loc.GetString("station-event-random-sentience-announcement",
                ("kind1", kind1),
                ("kind2", kind2),
                ("kind3", kind3),
                ("amount", groupList.Count),
                ("data", _random.Pick(ProtoMan.Index(DataSourceNames))),
                ("strength", _random.Pick(ProtoMan.Index(IntelligenceLevelNames)))
            ),
            Source: station.Value,
            SenderName: Loc.GetString(Comp<StationEventComponent>(uid).StartAnnouncementSender),
            ShouldPlaySound: false,
            ColorOverride: Comp<StationEventComponent>(uid).StartAnnouncementColor);

        ChatSystem.DispatchStationAnnouncement(announcement, station);
        // funky end
    }
}
