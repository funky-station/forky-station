using System.Linq;
using Content.Client.UserInterface.Systems.Chat;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._Funkystation.Communications;
using Content.Server._Funkystation.SistrCore;
using Content.Server.Chat.Systems;
using Content.Server.GameTicking;
using Content.Server.Power.Components;
using Content.Server.Station.Systems;
using Content.Shared._Funkystation.CCVar;
using Content.Shared._Funkystation.Communications;
using Content.Shared.Chat;
using Content.Shared.Power.EntitySystems;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Funkystation.Chat;

[TestFixture]
[TestOf(typeof(ChatAnnouncement))]
public sealed class AnnouncementTests : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        DummyTicker = false,
        InLobby = true,
        Connected = true,
    };

    [SidedDependency(Side.Client)] private IUserInterfaceManager _userInterfaceManager = null!;
    private ChatUIController _playerChatController;

    private static readonly CVarDef<bool> PAEnabledCvar = PAAnnouncementCVars.PAEnabled;
    private static readonly CVarDef<bool> PAExclusiveCvar = PAAnnouncementCVars.PAExclusiveAnnouncements;
    private static readonly CVarDef<bool> SistrRequiredCvar = SistrCVars.SistrRequired;

    // dependencies / constants for basic announcement test
    [SidedDependency(Side.Server)] private ChatSystem _chatSystem = null!;
    private const string AnnouncementText = "Test";

    // dependencies / constants for SISTR test
    [SidedDependency(Side.Server)] private GameTicker _ticker = null!;
    [SidedDependency(Side.Server)] private SharedPowerReceiverSystem _powerReceiverSystem = null!;
    [SidedDependency(Side.Server)] private Robust.Server.GameObjects.TransformSystem _xform = null!;
    private static readonly EntProtoId SistrCore = "SistrCore";
    private const int EventDuration = 1;
    private const string EventStartAnnouncement = "Started";
    private const string EventEndAnnouncement = "Ended";

    private static readonly EntProtoId PASpeaker = "PASpeaker";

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
";
    private const string TestStationEvent = "TestStationEvent";

    public override async Task DoSetup()
    {
        await base.DoSetup();

        _playerChatController = _userInterfaceManager.GetUIController<ChatUIController>();

        await Server.WaitPost(() =>
        {
            _ticker.ToggleReadyAll(true);
            _ticker.StartRound(true);
        });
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

        var coreUid = EntityUid.Invalid;

        // make sure that with SISTR, announcement is made
        await Server.WaitAssertion(() =>
        {
            // spawn SISTR core
            coreUid = SSpawn(SistrCore);
            _xform.SetMapCoordinates(coreUid, _xform.GetMapCoordinates(Pair.Player!.AttachedEntity!.Value)); // been trying to get the core on the station without relying on the player's position, cant figure it out :/

            _powerReceiverSystem.SetNeedsPower(coreUid, false);
            Assert.Multiple(() =>
            {
                Assert.That(SEntMan.TryGetComponent<ApcPowerReceiverComponent>(coreUid, out var comp));
                Assert.That(!comp!.NeedsPower);
            });
        });
        await Pair.RunTicksSync(1); // give the power system a tick to update

        await Server.WaitAssertion(() =>
        {
            Assert.That(_powerReceiverSystem.IsPowered(coreUid));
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

    [Test, TestOf(typeof(PASystem))]
    public async Task PASystemExclusiveAnnouncementTest()
    {
        // disable SISTR, make sure PA is enabled
        await OverrideCVar(Side.Server, PAEnabledCvar, true);
        await OverrideCVar(Side.Server, PAExclusiveCvar, true);
        await OverrideCVar(Side.Server, SistrRequiredCvar, false);

        await Client.WaitPost(() => _playerChatController.History.Clear());

        var announcement = new ChatAnnouncement(AnnouncementText);

        var stationUid = Server.System<StationSystem>().GetStations().Single();

        await Server.WaitPost(() =>
        {
            _chatSystem.DispatchStationAnnouncement(announcement, stationUid);
        });

        await Pair.RunUntilSynced();

        Assert.That(_playerChatController.History, Has.Count.EqualTo(0));

        var speakerUid = EntityUid.Invalid;

        // make sure that with PA speaker, announcement is heard
        await Server.WaitAssertion(() =>
        {
            // spawn PA speaker
            speakerUid = SSpawn(PASpeaker);
            _xform.SetMapCoordinates(speakerUid, _xform.GetMapCoordinates(Pair.Player!.AttachedEntity!.Value));

            _powerReceiverSystem.SetNeedsPower(speakerUid, false);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(SEntMan.TryGetComponent<ApcPowerReceiverComponent>(speakerUid, out var comp));
                Assert.That(!comp!.NeedsPower);
            }
        });
        await Pair.RunTicksSync(1); // give the power system a tick to update

        await Server.WaitAssertion(() =>
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(_powerReceiverSystem.IsPowered(speakerUid));
                Assert.That(SEntMan.TryGetComponent<PAAnnouncerComponent>(speakerUid, out var comp));
                Assert.That(comp!.Enabled);
            }
            _chatSystem.DispatchStationAnnouncement(announcement, stationUid);
        });

        await Pair.RunUntilSynced();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_playerChatController.History, Has.Count.EqualTo(1));
            Assert.That(_playerChatController.History.Last().Msg.Message, Is.EqualTo(AnnouncementText));
        }
    }
}
