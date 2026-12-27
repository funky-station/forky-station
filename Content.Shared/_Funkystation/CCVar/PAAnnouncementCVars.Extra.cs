using Robust.Shared.Configuration;

namespace Content.Shared._Funkystation.CCVar;

public sealed partial class PAAnnouncementCVars
{
    /// <summary>
    /// Disables "{$character} ({$job}) has entered cryogenic storage!" announcements.
    /// </summary>
    public static readonly CVarDef<bool> DisableCryoLeaveAnnouncements =
        CVarDef.Create("funkystation.disable_cryo_leave_announcements", false, CVar.SERVER);
}
