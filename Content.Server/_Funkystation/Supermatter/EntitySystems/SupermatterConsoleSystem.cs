using Content.Server.Atmos.EntitySystems;
using Content.Server.Radio.EntitySystems;
using Content.Shared._Funkystation.Supermatter;
using Content.Shared._Funkystation.Supermatter.Components;
using Content.Shared._Funkystation.Supermatter.Events;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Content.Shared.Chat;
using Content.Shared.Popups;
using Content.Shared.Station;
using Content.Shared.UserInterface;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Server._Funkystation.Supermatter.EntitySystems;

/// <summary>
/// Supermatter monitoring console: picks an active crystal on the same grid and pushes read-only BUI state.
/// </summary>
public sealed partial class SupermatterConsoleSystem : SharedSupermatterConsoleSystem
{
    [Dependency] private GasAnalyzerSystem _gasAnalyzerSystem = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private INetManager _netManager = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedChatSystem _chat = default!;
    [Dependency] private SharedStationSystem _station = default!;
    [Dependency] private RadioSystem _radio = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;

    private float _updateAccumulator;

    /// <summary>
    ///
    /// </summary>
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<SupermatterConsoleComponent, BeforeActivatableUIOpenEvent>(OnBeforeUiOpen);
        SubscribeLocalEvent<SupermatterConsoleComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<SupermatterConsoleComponent, AnchorStateChangedEvent>(OnAnchorChanged);
        SubscribeLocalEvent<SupermatterConsoleComponent, ConsoleSearchDetachMessage>(OnSearchDetachMessage);
        SubscribeLocalEvent<SharedSupermatterComponent,SupermatterAlertLevelChangedEvent>(OnAleartLevelChanged);

    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="frameTime"></param>
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _updateAccumulator += frameTime;
        if (_updateAccumulator < 0.5f)
            return;

        _updateAccumulator = 0f;

        var query = EntityQueryEnumerator<SupermatterConsoleComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out _))
        {
            if (!_ui.IsUiOpen(uid, SupermatterConsoleUiKey.Key))
                continue;
            UpdateBuiState(uid);
        }
    }
    /// <summary>
    ///
    /// </summary>
    /// <param name="uid"></param>
    /// <param name="_"></param>
    /// <param name="args"></param>
    private void OnBeforeUiOpen(EntityUid uid, SupermatterConsoleComponent _, BeforeActivatableUIOpenEvent args)
    {
        UpdateBuiState(uid);
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="uid"></param>
    /// <param name="comp"></param>
    /// <param name="args"></param>
    private void OnMapInit(EntityUid uid, SupermatterConsoleComponent comp, MapInitEvent args)
    {
        TryAssignNearestSupermatter(uid, comp);
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="uid"></param>
    /// <param name="comp"></param>
    /// <param name="args"></param>
    private void OnAnchorChanged(EntityUid uid, SupermatterConsoleComponent comp, AnchorStateChangedEvent args)
    {
        if (args.Anchored)
            return;
        DetachSupermatter(uid, comp);
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="args"></param>
    private void OnAleartLevelChanged(EntityUid smUid, SharedSupermatterComponent smComp,  SupermatterAlertLevelChangedEvent args)
    {
        if(_netManager.IsClient)
            return;

        var query = EntityQueryEnumerator<SupermatterConsoleComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.MonitoredSupermatter != args.SupermatterUid)
                continue;

            SendSupermatterAlerts(uid, args);
        }
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="consoleUid"></param>
    /// <param name="args"></param>
    private void SendSupermatterAlerts(EntityUid consoleUid, SupermatterAlertLevelChangedEvent args)
    {
        var level = args.NewLevel;
        var announce = args.StabilityIncreasing ? level.AnnounceIncreaseToStation : level.AnnounceDecreaseToStation;
        var announcement = args.StabilityIncreasing
            ? level.IncreasingAnnouncementMessage
            : level.DecreasingAnnouncementMessage;


        if (announce && !string.IsNullOrEmpty(announcement))
        {
            var station = _station.GetOwningStation(consoleUid);

            if (station != null)
            {
                _chat.DispatchStationAnnouncement(station.Value,
                    Loc.GetString(announcement),
                    playDefaultSound: true);
            }
        }

        var radioMessage = args.StabilityIncreasing ? level.IncreasingRadioMessage : level.DecreasingRadioMessage;
        if (!string.IsNullOrEmpty(radioMessage))
        {
            var message = Loc.GetString(radioMessage);
            foreach (var channelId in level.RadioChannels)
            {
                if (!_prototypes.TryIndex(channelId, out var channel))
                    continue;

                _radio.SendRadioMessage(consoleUid,
                    message,
                    channel,
                    consoleUid);
            }
        }
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="consoleUid"></param>
    /// <param name="consoleComp"></param>
    /// <returns></returns>
    private bool TryAssignNearestSupermatter(EntityUid consoleUid, SupermatterConsoleComponent consoleComp)
    {

        var consoleXform = Transform(consoleUid);

        if (consoleXform.GridUid is not { } gridUid)
            return false;

        EntityUid? bestSm = null;
        var bestDistance = float.MaxValue;

        var query = EntityQueryEnumerator<SharedSupermatterComponent, TransformComponent>();

        while (query.MoveNext(out var smUid, out var sm, out var smXform))
        {
            if (smXform.GridUid != gridUid)
                continue;

            if (HasComp<SupermatterShardComponent>(smUid))
                continue;

            if (sm.Delaminated)
                continue;

            if (sm.MonitoringConsole != null)
                continue;

            var distance =
                (consoleXform.Coordinates.Position -
                 smXform.Coordinates.Position).LengthSquared();

            if (distance >= bestDistance)
                continue;

            bestDistance = distance;
            bestSm = smUid;
        }

        if (bestSm is not { } target)
            return false;

        consoleComp.MonitoredSupermatter = target;

        if (TryComp<SharedSupermatterComponent>(target, out var targetSm))
            targetSm.MonitoringConsole = consoleUid;

        Dirty(consoleUid, consoleComp);

        return true;
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="consoleUid"></param>
    /// <param name="consoleComp"></param>
    private void DetachSupermatter(EntityUid consoleUid, SupermatterConsoleComponent consoleComp)
    {

        if (consoleComp.MonitoredSupermatter is not { } smUid)
            return;

        if (TryComp<SharedSupermatterComponent>(smUid, out var sm))
        {
            if (sm.MonitoringConsole == consoleUid)
                sm.MonitoringConsole = null;
        }

        consoleComp.MonitoredSupermatter = null;

        Dirty(consoleUid, consoleComp);
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="uid"></param>
    /// <param name="component"></param>
    /// <param name="args"></param>
    private void OnSearchDetachMessage(EntityUid uid, SupermatterConsoleComponent component, ConsoleSearchDetachMessage args)
    {
        if (component.MonitoredSupermatter is null)
        {
            if (!TryAssignNearestSupermatter(uid, component))
            {
                _popup.PopupCursor(
                    Loc.GetString("supermatter-console-no-crystal-found"),
                    args.Actor,
                    PopupType.SmallCaution);
            }
        }
        else
        {
            DetachSupermatter(uid, component);
        }
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="consoleUid"></param>
    private void SetDisconnectedState(EntityUid consoleUid)
    {
        _ui.SetUiState(consoleUid,
            SupermatterConsoleUiKey.Key,
            new SupermatterConsoleBoundUserInterfaceState(
                false,
                false,
                default,
                0,
                0,
                0,
                0,
                0,
                false,
                new GasMixture(),
                new GasMixEntry(),
                0,
                0,
                0,
                0,
                0,
                0));
    }

    /// <summary>
    /// Sever authoritative UI Data Update of the BUI State
    /// </summary>
    /// <param name="consoleUid"></param>
    private void UpdateBuiState(EntityUid consoleUid)
    {
        if (!_netManager.IsServer)
            return;
        if (!TryComp<SupermatterConsoleComponent>(consoleUid, out var console))
            return;

        if (console.MonitoredSupermatter is not { } crystal || Deleted(crystal) || !TryComp<SharedSupermatterComponent>(crystal, out var sm))
        {
            SetDisconnectedState(consoleUid);
            return;
        }
        var net = GetNetEntity(crystal);

        var gasMix = _gasAnalyzerSystem.GenerateGasMixEntry("Supermatter", sm.LastAbsorbedGas);
        _ui.SetUiState(consoleUid,
            SupermatterConsoleUiKey.Key,
            new SupermatterConsoleBoundUserInterfaceState(
                true,
                true,
                net,
                sm.IntegrityPercent,
                sm.Integrity,
                sm.MaxIntegrity,
                sm.Power,
                sm.LastTemperature,
                sm.Delamming,
                sm.LastAbsorbedGas,
                gasMix,
                sm.CurrentRadiation,
                sm.Enthalpy * sm.JoulesPerEnthalpy,
                sm.Stability,
                sm.DominantCharacteristic,
                (byte)sm.PreferredDelamType,
                sm.Delamming ? sm.DelamCountdown : 0f));
    }


}
