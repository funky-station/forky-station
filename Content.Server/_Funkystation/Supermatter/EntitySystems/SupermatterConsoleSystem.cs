using Content.Server.Atmos.EntitySystems;
using Content.Shared._Funkystation.Supermatter;
using Content.Shared._Funkystation.Supermatter.Components;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Content.Shared.Popups;
using Content.Shared.UserInterface;
using Robust.Shared.Network;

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

    private float _updateAccumulator;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<SupermatterConsoleComponent, BeforeActivatableUIOpenEvent>(OnBeforeUiOpen);
        SubscribeLocalEvent<SupermatterConsoleComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<SupermatterConsoleComponent, AnchorStateChangedEvent>(OnAnchorChanged);
        SubscribeLocalEvent<SupermatterConsoleComponent, ConsoleSearchDetachMessage>(OnSearchDetachMessage);

    }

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
    private void OnBeforeUiOpen(EntityUid uid, SupermatterConsoleComponent _, BeforeActivatableUIOpenEvent args)
    {
        UpdateBuiState(uid);
    }

    private void OnMapInit(EntityUid uid, SupermatterConsoleComponent comp, MapInitEvent args)
    {
        TryAssignNearestSupermatter(uid, comp);
    }

    private void OnAnchorChanged(EntityUid uid, SupermatterConsoleComponent comp, AnchorStateChangedEvent args)
    {
        if (args.Anchored)
            return;
        DetachSupermatter(uid, comp);
    }

    /// <summary>
    ///
    /// </summary>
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

                return;
            }
        }
        else
        {
            DetachSupermatter(uid, component);
        }
    }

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
