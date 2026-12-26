using Content.Shared._Funkystation.Supermatter.Components;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Robust.Shared.Serialization;

namespace Content.Shared._Funkystation.Supermatter;



[Serializable, NetSerializable]

public enum SupermatterConsoleUiKey : byte

{

    Key,

}



/// <summary>

/// Server-built state for the supermatter monitoring console: one "active" crystal on the same grid.

/// </summary>

[Serializable, NetSerializable]

public sealed class SupermatterConsoleBoundUserInterfaceState : BoundUserInterfaceState

{

    public bool HasActiveCrystal;

    public bool Attached;

    public NetEntity Crystal;

    public float IntegrityPercent;

    public float Integrity;

    public float MaxIntegrity;

    /// <summary>TG wiki internal energy (MeV/cm³); same stored value as server <c>SupermatterComponent.Power</c>.</summary>

    public float InternalEnergyMeV;

    public float Temperature;

    public bool Delamming;

    /// <summary>Total moles in last absorbed mix (wiki singularity / cascade predicates).</summary>

    public GasMixture AbsorbedGasMixture;

    public GasMixEntry GasMixEntry;

    public float RadOutput;

    public float HeatOutput;

    public float Stability;

    public GasCharacteristicsType DominantCharacteristics;

    /// <summary><see cref="DelamType"/> that would win if the crystal delaminated now (wiki priority).</summary>

    public byte PredictedDelamType;

    /// <summary>Seconds remaining if <see cref="Delamming"/>; otherwise 0.</summary>

    public float DelamCountdown;



    public SupermatterConsoleBoundUserInterfaceState(

        bool hasActiveCrystal,

        bool attached,

        NetEntity crystal,

        float integrityPercent,

        float integrity,

        float maxIntegrity,

        float internalEnergyMeV,

        float temperature,

        bool delamming,

        GasMixture absorbedGasMixture,
        GasMixEntry gasMixEntry,

        float radOutput,

        float heatOutput,

        float stability,

        GasCharacteristicsType dominantCharacteristics,

        byte predictedDelamType,

        float delamCountdown)

    {

        HasActiveCrystal = hasActiveCrystal;

        Attached = attached;

        Crystal = crystal;

        IntegrityPercent = integrityPercent;

        Integrity = integrity;

        MaxIntegrity = maxIntegrity;

        InternalEnergyMeV = internalEnergyMeV;

        Temperature = temperature;

        Delamming = delamming;

        AbsorbedGasMixture = absorbedGasMixture;

        GasMixEntry = gasMixEntry;

        RadOutput = radOutput;

        HeatOutput = heatOutput;

        Stability = stability;

        DominantCharacteristics = dominantCharacteristics;

        PredictedDelamType = predictedDelamType;

        DelamCountdown = delamCountdown;



    }

}
