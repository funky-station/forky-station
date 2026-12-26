using Content.Shared._MACRO.Announcements;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Server.StationEvents.Components;

/// <summary>
///     Defines basic data for a station event
/// </summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class StationEventComponent : Component
{
    public const float WeightVeryLow = 0.0f;
    public const float WeightLow = 5.0f;
    public const float WeightNormal = 10.0f;
    public const float WeightHigh = 15.0f;
    public const float WeightVeryHigh = 20.0f;

    [DataField]
    public float Weight = WeightNormal;

    [DataField]
    public string? StartAnnouncement;

    [DataField]
    public string? EndAnnouncement;

    [DataField]
    public Color StartAnnouncementColor = Color.FromHex("#f9a524"); // funky, SIS/TR's announcement color

    [DataField]
    public Color EndAnnouncementColor = Color.FromHex("#f9a524"); // funky, SIS/TR's announcement color

    // funky. loc id for who's speaking. override per-event in yaml if some event shouldn't be sis/tr
    [DataField]
    public LocId StartAnnouncementSender = _Funkystation.SistrCore.SistrCoreSystem.SistrLocId;

    // funky
    [DataField]
    public LocId EndAnnouncementSender = _Funkystation.SistrCore.SistrCoreSystem.SistrLocId;

    [DataField]
    public ProtoId<AnnouncementSoundPrototype>? StartAudio; // Macrocosm edit - announcement sound prototypes

    [DataField]
    public ProtoId<AnnouncementSoundPrototype>? EndAudio; // Macrocosm edit - announcement sound prototypes

    /// <summary>
    ///     In minutes, when is the first round time this event can start
    /// </summary>
    [DataField]
    public int EarliestStart = 5;

    /// <summary>
    ///     In minutes, the amount of time before the same event can occur again
    /// </summary>
    [DataField]
    public int ReoccurrenceDelay = 30;

    /// <summary>
    ///     How long the event lasts.
    /// </summary>
    [DataField]
    public TimeSpan? Duration = TimeSpan.FromSeconds(1);

    /// <summary>
    ///     The max amount of time the event lasts.
    /// </summary>
    [DataField]
    public TimeSpan? MaxDuration;

    /// <summary>
    ///     How many players need to be present on station for the event to run
    /// </summary>
    /// <remarks>
    ///     To avoid running deadly events with low-pop
    /// </remarks>
    [DataField]
    public int MinimumPlayers;

    /// <summary>
    ///     How many times this even can occur in a single round
    /// </summary>
    [DataField]
    public int? MaxOccurrences;

    /// <summary>
    /// When the station event ends.
    /// </summary>
    [DataField("endTime", customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan? EndTime;

    /// <summary>
    /// If false, the event won't trigger after the evacuation shuttle is called and cannot be recalled anymore.
    /// </summary>
    [DataField]
    public bool OccursDuringRoundEnd = true;
}
