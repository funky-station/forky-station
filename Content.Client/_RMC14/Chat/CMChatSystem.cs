// Persistence: Chat stacking from RMC14 - pull/7587
using Content.Client.UserInterface.Systems.Chat.Widgets;
using Content.Shared._RMC14.CCVar;
using Content.Shared.Chat;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.Utility;

namespace Content.Client._RMC14.Chat;

public sealed partial class CMChatSystem : EntitySystem // Persistence: SharedCMChatSystem < EntitySystem
{
    [Dependency] private IConfigurationManager _config = default!;

    private int _repeatHistory;

    public bool TryRepetition(ChatBox chat, OutputPanel contents, FormattedMessage message, NetEntity sender, int? senderKey, string unwrapped, ChatChannel channel, bool repeatCheckSender)
    {
        if (ChatChannel.AdminRelated.HasFlag(channel)) // Persistence: don't stack anything that's admin-chat related
            return false;

        var repeated = false;
        foreach (var old in chat.RepeatQueue)
        {
            if (!old.Message.Equals(unwrapped) ||
                old.Channel != channel)
            {
                continue;
            }

            // to prevent OOC messages with different authors from stacking, we needed to pass the SenderKey all the way down here
            if (repeatCheckSender && (old.SenderEntity.IsValid() ? !old.SenderEntity.Equals(sender) : !old.SenderKey.Equals(senderKey)))
            {
                continue;
            }

            var copy = new FormattedMessage(old.FormattedMessage);
            old.Count++;
            copy.AddMarkupPermissive($" [color=red]x{old.Count}[/color]");
            contents.SetMessage(old.Index, copy, tagsAllowed: null);
            repeated = true;
            break;
        }

        if (!repeated)
        {
            chat.RepeatQueue.Enqueue(new RepeatedMessage(contents.EntryCount, message, sender, senderKey, unwrapped, channel));
            if (_repeatHistory > 0)
            {
                while (chat.RepeatQueue.Count > _repeatHistory)
                {
                    chat.RepeatQueue.Dequeue();
                }
            }
        }

        return repeated;
    }

    protected override void PostInject()
    {
        base.PostInject();
        _config.OnValueChanged(RMCCVars.RMCChatRepeatHistory, v => _repeatHistory = v, true);
    }
}
