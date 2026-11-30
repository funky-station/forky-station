using System.Linq;
using Content.Client.UserInterface.Systems.Chat;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server._Funkystation.SistrCore;
using Content.Server.Administration.Managers;
using Content.Server.Chat.Systems;
using Content.Server.GameTicking;
using Content.Server.Power.Components;
using Content.Server.Station.Systems;
using Content.Shared._Funkystation.CCVar;
using Content.Shared.Chat;
using Content.Shared.Maps;
using Content.Shared.Power.EntitySystems;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Funkystation.Chat;

[TestFixture]
[TestOf(typeof(ChatAnnouncement))]
public sealed class AnnouncementTests : InteractionTest // inherits from interaction test because im too lazy to do player setup myself
{
    public override PoolSettings PoolSettings => new()
    {
        DummyTicker = false,
        InLobby = true,
    };

    [SidedDependency(Side.Client)] private IUserInterfaceManager _userInterfaceManager = null!;
    private ChatUIController _playerChatController;

    private static readonly CVarDef<bool> PAEnabledCvar = PAAnnouncementCVars.PAEnabled;
    private static readonly CVarDef<bool> SistrRequiredCvar = SistrCVars.SistrRequired;

    // dependencies / constants for basic announcement test
    [SidedDependency(Side.Server)] private ChatSystem _chatSystem = null!;
    private const string AnnouncementText = "Test";

    // dependencies / constants for SISTR test
    [SidedDependency(Side.Server)] private GameTicker _ticker = null!;
    [SidedDependency(Side.Server)] private SharedPowerReceiverSystem _powerReceiverSystem = null!;
    private static readonly EntProtoId SistrCore = "SistrCore";
    private static readonly ProtoId<GameMapPrototype> MapProto = "StationTest";
    private const int EventDuration = 1;
    private const string EventStartAnnouncement = "Started";
    private const string EventEndAnnouncement = "Ended";

    [TestPrototypes]
    private static readonly string Prototypes = $@"
- type: entity
  id: TestStationEvent
  components:
  - type: GameRule
  - type: StationEvent
    duration: {EventDuration}
    startAnnouncement: {EventStartAnnouncement}
    endAnnouncement: {EventEndAnnouncement}
  - type: IonStormRule

- type: gameMap
  id: {MapProto}
  mapName: {MapProto}
  mapPath: /Maps/Test/empty.yml
  minPlayers: 0
  stations:
    Station:
      stationProto: TestStation
      components:
        - type: StationEventEligible
";
    private const string TestStationEvent = "TestStationEvent";

    public override async Task DoSetup()
    {
        await base.DoSetup();

        _playerChatController = _userInterfaceManager.GetUIController<ChatUIController>();
    }

    // HOW THE FUCK DO YOU WRITE THESE FUCKING THINGS???
    /// <summary>
    /// A basic test of the announcement system, with the cvars for the PA system and SISTR core requirement disabled.
    /// (i.e., base upstream behavior)
    /// </summary>
    [Test, TestOf(typeof(SharedChatSystem))]
    public async Task BasicGlobalAnnouncementTest()
    {
        // disable both cvars
        await OverrideCVar(Side.Server, PAEnabledCvar, false);
        await OverrideCVar(Side.Server, SistrRequiredCvar, false);

        var announcement = new ChatAnnouncement(AnnouncementText);

        await Client.WaitPost(() => _playerChatController.History.Clear());

        await Server.WaitPost(() =>
        {
            _chatSystem.DispatchGlobalAnnouncement(announcement);
        });

        await Pair.RunUntilSynced();

        // make sure there is only one message in the player's chat and it is the announcement
        Assert.That(_playerChatController.History, Has.Count.EqualTo(1));
        Assert.That(_playerChatController.History.Last().Msg.Message, Is.EqualTo(AnnouncementText));
    }


    /// <summary>
    /// Tests that when the SISTR core is required, station event announcements are not made when it is not present,
    /// and then tests that station event announcements are made when it is present.
    /// </summary>
    [Test, TestOf(typeof(SistrCoreSystem))]
    public async Task StationEventAnnouncementSistrTest()
    {
        await Server.WaitPost(() =>
        {
            _ticker.ToggleReadyAll(true);
            _ticker.StartRound();
            var stationSystem = Server.System<StationSystem>();
            var stationProto = ProtoMan.Index(MapProto);
            stationSystem.InitializeNewStation(stationProto.Stations["Station"], [TestMap!.Grid], gameMap: stationProto);
        });

        // disable PA, make sure SISTR is enabled
        await OverrideCVar(Side.Server, PAEnabledCvar, false);
        await OverrideCVar(Side.Server, SistrRequiredCvar, true);

        await Client.WaitPost(() => _playerChatController.History.Clear());

        await Server.WaitAssertion(() =>
        {
            var rule = _ticker.AddGameRule(TestStationEvent);
            Assert.That(_ticker.StartGameRule(rule));
        });

        await Pair.RunUntilSynced();

        // make sure that without SISTR, the announcement is not made
        Assert.That(_playerChatController.History, Has.Count.EqualTo(1)); // an admin alert still pops up so this is 1

        await Pair.RunSeconds(EventDuration + 1); // wait for event to end

        // make sure the ended announcement is not audible either
        Assert.That(_playerChatController.History, Has.Count.EqualTo(1));

        // spawn SISTR core
        var core = await Spawn(SistrCore);

        // make sure that with SISTR, announcement is made
        await Server.WaitAssertion(() =>
        {
            _powerReceiverSystem.SetNeedsPower(SEntMan.GetEntity(core), false);

            Assert.Multiple(() =>
            {
                Assert.That(TryComp<ApcPowerReceiverComponent>(core, out var comp));
                Assert.That(!comp!.NeedsPower);
            });
        });
        await RunTicks(1); // give the power system a tick to update

        await Server.WaitAssertion(() =>
        {
            Assert.That(_powerReceiverSystem.IsPowered(SEntMan.GetEntity(core)));
            var rule = _ticker.AddGameRule(TestStationEvent);
            Assert.That(_ticker.StartGameRule(rule));
        });

        await Pair.RunUntilSynced();

        Assert.That(_playerChatController.History, Has.Count.EqualTo(3));
        Assert.That(_playerChatController.History.Last().Msg.Message, Is.EqualTo(EventStartAnnouncement));

        await Pair.RunSeconds(EventDuration + 1); // wait for event to end

        Assert.That(_playerChatController.History, Has.Count.EqualTo(4));
        Assert.That(_playerChatController.History.Last().Msg.Message, Is.EqualTo(EventEndAnnouncement));
    }

    // todo: pa system test
}
