using Content.Shared._Funkystation.Supermatter.Events;
using Content.Shared._Funkystation.Supermatter.Prototypes;
using Content.Shared.Atmos;
using Content.Shared.Explosion;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Funkystation.Supermatter.Components;

[RegisterComponent]
[NetworkedComponent]
[AutoGenerateComponentState]
[Access( typeof(SharedSupermatterSystem), typeof(SharedSupermatterLightningSystem), typeof(SharedSupermatterAnomalySystem), typeof(SharedSupermatterConsoleSystem))]
public sealed partial class SharedSupermatterComponent : Component
{
    // --- Core State ---

    /// <summary>
    /// TG wiki: the crystal is inert until struck or fed matter. Until activated, internal energy does not accumulate from gas processing and vacuum/charge hazards treat power as zero.
    /// </summary>
    [DataField("activated"), AutoNetworkedField]
    public bool Activated;
    /// <summary>
    /// Internal energy drive for lightning, tesla delam branch (wiki-style MeV thresholds from server CVars), radiation, and console telemetry. Runtime still uses the gas characteristic pipeline; this field is the authoritative scalar for wiki energy predicates.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public float Power;
    [DataField("minPower")]
    public float MinPower;
    [DataField("maxPower")]
    public float MaxPower;
    [DataField("integrity"),AutoNetworkedField]
    public float Integrity = 1000f;
    [DataField("integrityStabilityScalar")]
    public float IntegrityStabilityScalar = 50f;
    [DataField("powerStabilityScalar")]
    public float PowerStabilityScalar = 3000f;
    [DataField("VulnerableDamageTypes")]
    public List<string> VulnerableDamageTypes= [];
    [DataField("maxIntegrity"),AutoNetworkedField]
    public float MaxIntegrity = 1000f;
    [DataField("maxCharacteristic")]
    public float MaxCharacteristic = 45f;
    [DataField("vacuumDamagePerTile")]
    public float VacuumDamagePerTile = 1.2f;
    /// <summary>
    /// Integrity vacuum stress only applies when stored power exceeds this (after per-tick stability injection).
    /// </summary>
    [DataField("vacuumDamageMinPower")]
    public float VacuumDamageMinPower = 50f;
    [DataField("absorptionHealing")]
    public float AbsorptionHealing = 1f;
    [DataField("ratioPerTile")]
    public float RatioPerTile = 0.05f;
    [DataField("vacuumThreshold")]
    public float VacuumThreshold = 10f;
    [DataField("currentRadiation"), AutoNetworkedField]
    public float CurrentRadiation;
    [ViewVariables(VVAccess.ReadOnly), AutoNetworkedField]
    public bool Delaminated = false;

    [DataField("tieTolerance")]
    public float TieTolerance = 0.001f;

    [DataField("delamLockTime")]
    public float DelamLockTime = 5f;

    [ViewVariables(VVAccess.ReadOnly), AutoNetworkedField]
    public bool DelamLocked;

    /// <summary>
    /// Crystal is counting down to final delamination outcome.
    /// </summary>
    [ViewVariables(VVAccess.ReadOnly), AutoNetworkedField]
    public bool Delamming;

    /// <summary>
    /// Outcome chosen when <see cref="Delamming"/> began (before timer elapses).
    /// </summary>
    [ViewVariables(VVAccess.ReadOnly), AutoNetworkedField]
    public DelamType PreferredDelamType;

    /// <summary>
    /// True for the rest of the atmos tick that started delamination so passive healing cannot cancel countdown instantly.
    /// </summary>
    public bool DelamBeganThisAtmos;

    /// <summary>
    /// Seconds remaining until <see cref="SupermatterDelaminationEvent"/> fires.
    /// </summary>
    [ViewVariables(VVAccess.ReadOnly), AutoNetworkedField]
    public float DelamCountdown;

    /// <summary>
    /// Countdown duration when integrity first hits zero. Test protos may set small values.
    /// </summary>
    [DataField("delamTimer")]
    public float DelamTimerDuration = 30f;
    [DataField("neutralEnthalpyTemperature")]
    public float NeutralEnthalpyTemperature = 293.15f;
    [DataField("maxGravRange")]
    public float MaxGravRange = 6f;
    [DataField("minGravRange")]
    public float MinGravRange = 0.5f;
    [DataField("gravAcceleration")]
    public float GravAcceleration = 1f;

    [DataField("MinLightningInterval")]
    public float MinLightningInterval = 0.5f;

    // --- Process values ---
    [DataField("gasCharacteristicScalar")]
    public float GasCharacteristicScalar = 100f;
    [DataField("absorptionHealingCost")]
    public float AbsorptionHealingCost = 10f;
    [DataField("baseGrowth")]
    public float BaseGrowth;
    [DataField("baseStability")]
    public float BaseStability;
    [DataField("integrityDivisor")]
    public float IntegrityDivisor = 10f;
    [DataField("vulnerableDamageMultiplier")]
    public float VulnerableDamageMultiplier = 10f; // For PA/emitters
    [DataField("reproductionThreshold")]
    public float ReproductionThreshold = 1000f;
    [DataField("reproductionDecay")]
    public float ReproductionDecay = 0.9f;
    [DataField("powerDamageScale")]
    public float PowerDamageScale = 500f;
    [DataField("temperatureDamageScale")]
    public float TemperatureDamageScale = 100f;
    [DataField("growthAbsorptionScale")]
    public float GrowthAbsorptionScale = 45f;
    [DataField("powerPerGasPacket")]
    public float PowerPerGasPacket = 3000f;
    [DataField("powerStabilityDecayScalar")]
    public float PowerStabilityDecayScalar = 0.01f;
    [DataField("neutralStability")]
    public float NeutralStability = 10f;
    [DataField("baseConductivity")]
    public float BaseConductivity;
    [DataField("baseEnthalpy")]
    public float BaseEnthalpy;
    [DataField("joulesPerEnthalpy")]
    public float JoulesPerEnthalpy;
    [DataField("maxSafeTemp")]
    public float MaxSafeTemp = 1000f;
    [DataField("minSafeTemp")]
    public float MinSafeTemp = 25f;
    [DataField("integrityChangeCap")]
    public float IntegrityChangeCap = 2f;
    [DataField("powerScalingFactor")]
    public float PowerScalingFactor = 1000f;
    [DataField("baseRadiation")]
    public float BaseRadiation = 3f;
    [DataField("powerRadsPercentage")]
    public float PowerRadsPercentage = 0.005f;
    [DataField("minimumRadsOutputPercentage")]
    public float MinimumRadsOutputPercentage = 0.5f;

    // --- Gas Characteristics (calculated each tick) ---
    [DataField("stability"), AutoNetworkedField]
    public float Stability = 10f;
    [DataField("conductivity"), AutoNetworkedField]
    public float Conductivity;
    [DataField("currentConductivity"), AutoNetworkedField]
    public float CurrentConductivity;
    [DataField("enthalpy"), AutoNetworkedField]
    public float Enthalpy;
    [DataField("growth"), AutoNetworkedField]
    public float Growth;

    // --- Internal Buffers ---
    [DataField("absorbedGas")]
    public GasMixture AbsorbedGas = new();
    [ViewVariables(VVAccess.ReadOnly), AutoNetworkedField]
    public GasMixture LastAbsorbedGas = new();
    [DataField("absorptionHealingPool"), AutoNetworkedField]
    public float AbsorptionHealingPool;
    [ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public float PowerPool;
    [ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public float Reproduction;
    [ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public float ReproductionProgress;
    [DataField("countVacuumTiles")]
    public int CountVacuumTiles;

    // --- Lightning ---
    [DataField("lightningTiers"), AutoNetworkedField]
    public List<LightningTier> LightningTiers = new();
    [DataField("lightningTimer")]
    public float LightningTimer = 0.5f;
    [DataField("lightningMaxInterval")]
    public float LightningMaxInterval = 10f;
    [DataField("lightningMinInterval")]
    public float LightningMinInterval = 0.5f;
    [DataField("conductivityScalar")]
    public float ConductivityScalar = 2f;
    [DataField("lightningRange")]
    public float LightningRange = 10;
    [DataField("powerPerBolt")]
    public float PowerPerBolt;
    [DataField("maxBolts")]
    public float MaxBolts = 1;


    // --- Cached Values for Visuals ---
    [DataField("lastTemperature"), AutoNetworkedField]
    public float LastTemperature = 293.15f;
    [DataField("lastMaxCharacteristic"), AutoNetworkedField]
    public float LastMaxCharacteristic;
    [DataField("visualState"), AutoNetworkedField]
    public SupermatterState VisualState = SupermatterState.Inactive;
    /// <summary>
    /// Whether the entity this supermatter is attached to is being absorbed by another supermatter.
    /// </summary>
    [ViewVariables(VVAccess.ReadOnly), AutoNetworkedField]
    public bool BeingAbsorbedByAnotherSupermatter = false;

    public Dictionary<Gas, GasCharacteristics> GasTable = new();

    // --- Sound effects ---
    [ViewVariables, AutoNetworkedField]
    public EntityUid? AudioProcess;
    [ViewVariables, AutoNetworkedField]
    public EntityUid? MobAudioProcess;
    /// <summary>
    /// Ashing sound
    /// </summary>
    [DataField("soundAsh"), AutoNetworkedField]
    public SoundPathSpecifier SoundAsh = new("/Audio/_Funkystation/Supermatter/supermatter.ogg");
    [DataField("soundAshVolume"), AutoNetworkedField]
    public float SoundAshVolume = -10f;
    [DataField("screamCutOffTimer"), AutoNetworkedField]
    public float ScreamCutOffTimer = 0.25f;
    /// <summary>
    /// Delamming sound
    /// </summary>
    [DataField("ambientSoundDelamming")]
    public SoundPathSpecifier AmbientSoundDelamming = new("/Audio/_Funkystation/Supermatter/delamming.ogg");
    /// <summary>
    /// Spawned when delamination resolves as a singularity-style outcome.
    /// </summary>
    [DataField("delamSingularityPrototype")]
    public EntProtoId DelamSingularityPrototype = "Singularity";

    /// <summary>
    /// Spawned for tesloose delamination.
    /// </summary>
    [DataField("delamTeslaPrototype")]
    public EntProtoId DelamTeslaPrototype = "TeslaEnergyBall";

    [DataField("delamExplosionPrototype")]
    public ProtoId<ExplosionPrototype> DelamExplosionPrototype = "Default";

    [DataField("delamExplosionTotalIntensity")]
    public float DelamExplosionTotalIntensity = 200f;

    [DataField("delamExplosionSlope")]
    public float DelamExplosionSlope = 5f;

    [DataField("delamExplosionMaxTileIntensity")]
    public float DelamExplosionMaxTileIntensity = 20f;

    /// <summary>
    /// Stronger explosion used for cascade-style delamination.
    /// </summary>
    [DataField("delamCascadeIntensityMultiplier")]
    public float DelamCascadeIntensityMultiplier = 2f;

    // --- Anomalies (optional SM-driven spawns) ---
    /// <summary>TG wiki: anomalies become a concern above ~5000 MeV internal energy.</summary>
    [DataField("anomalyMinPower")]
    public float AnomalyMinPower = 5000f;

    /// <summary>When 0, anomaly spawns are not gated by conductivity (wiki emphasizes energy/integrity).</summary>
    [DataField("anomalyMinConductivity")]
    public float AnomalyMinConductivity;

    [DataField("anomalySpawnInterval")]
    public float AnomalySpawnInterval = 120f;

    [DataField("anomalySpawnPrototype")]
    public EntProtoId AnomalySpawnPrototype = "RandomAnomalySpawner";

    [DataField("anomalySpawnMinRadius")]
    public float AnomalySpawnMinRadius = 2f;

    [DataField("anomalySpawnMaxRadius")]
    public float AnomalySpawnMaxRadius = 8f;

    /// <summary>Count-up to next spawn attempt; starts high so maps do not spawn on first tick.</summary>
    [DataField("anomalyCooldown")]
    public float AnomalyCooldown = 120f;

    [ViewVariables(VVAccess.ReadWrite)]
    public SupermatterAlertLevelPrototype CurrentAlertLevel;

    [ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public ProtoId<SupermatterAlertLevelPrototype> CurrentAlertLevelId;
    [ViewVariables(VVAccess.ReadOnly), AutoNetworkedField]
    public float LastIntegrity;

    [DataField("baseAlertState"), AutoNetworkedField]
    public ProtoId<SupermatterAlertLevelPrototype> BaseAlertState = "Stable";

    [ViewVariables(VVAccess.ReadOnly), AutoNetworkedField]
    public EntityUid? MonitoringConsole;

    [ViewVariables(VVAccess.ReadOnly)]
    public float IntegrityPercent => MaxIntegrity <= 0f ? 0f : Integrity / MaxIntegrity * 100f;

    [ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public GasCharacteristicsType DominantCharacteristic;
}
[Serializable, NetSerializable]
public enum SupermatterState : byte
{
    Inactive,
    Stable,
    Unstable,
    Critical,
    Delaminating
}
[Serializable, NetSerializable]
public readonly record struct GasCharacteristics(
    float Stability,
    float Growth,
    float Conductivity,
    float Enthalpy
);
[Serializable, NetSerializable]
public enum GasCharacteristicsType
{
    Stability,
    Growth,
    Conductivity,
    Enthalpy,
}
[Serializable, NetSerializable]
public enum SupermatterVisualKeys : byte
{
    State
}
