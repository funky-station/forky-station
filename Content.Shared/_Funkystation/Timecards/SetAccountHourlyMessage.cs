using Content.Shared._Impstation.PersonalEconomy.Components;
using Robust.Shared.Serialization;

namespace Content.Shared._Funkystation.Timecards;

// account management console, puts someone on hourly or back on salary
[Serializable, NetSerializable]
public sealed class SetAccountHourlyMessage(AccountNumber account, bool hourly) : BoundUserInterfaceMessage
{
    public readonly AccountNumber Account = account;
    public readonly bool Hourly = hourly;
}
