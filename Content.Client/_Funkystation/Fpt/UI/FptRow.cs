using System.Numerics;
using Content.Shared._Funkystation.Fpt;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Timing;

namespace Content.Client._Funkystation.Fpt.UI;

// shared by the printer and the computer
public sealed class FptRow : PanelContainer
{
    private readonly IGameTiming _timing = IoCManager.Resolve<IGameTiming>();
    private readonly FptEntry _entry;
    private readonly TimeSpan _overdueAfter;
    private readonly Label _overdue;
    private readonly Label _issued;

    public FptRow(FptEntry entry, TimeSpan overdueAfter, Button? cancel = null)
    {
        _entry = entry;
        _overdueAfter = overdueAfter;

        var closed = entry.Status != FptStatus.Unpaid;
        var color = closed ? Color.Gray : Color.White;

        PanelOverride = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#2a2a33"),
            ContentMarginLeftOverride = 8,
            ContentMarginRightOverride = 8,
            ContentMarginTopOverride = 4,
            ContentMarginBottomOverride = 4,
        };
        Margin = new Thickness(0, 0, 0, 4);

        var header = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal };
        header.AddChild(new Label { Text = entry.Name, FontColorOverride = color, HorizontalExpand = true, ClipText = true });

        _overdue = new Label
        {
            Text = Loc.GetString("funky-fpt-ui-overdue"),
            FontColorOverride = Color.Red,
            Margin = new Thickness(0, 0, 6, 0),
            Visible = false,
        };
        header.AddChild(_overdue);

        if (closed)
        {
            var status = entry.Status == FptStatus.Paid ? "funky-fpt-ui-paid" : "funky-fpt-ui-cancelled";
            header.AddChild(new Label { Text = Loc.GetString(status), FontColorOverride = color, Margin = new Thickness(0, 0, 6, 0) });
        }

        var amount = new Control();
        amount.AddChild(new Label { Text = Loc.GetString("funky-fpt-ui-amount", ("amount", entry.Amount)), FontColorOverride = color });

        // no strikethrough markup??????????
        if (closed)
        {
            amount.AddChild(new PanelContainer
            {
                PanelOverride = new StyleBoxFlat { BackgroundColor = color },
                MinSize = new Vector2(0, 1),
                VerticalAlignment = VAlignment.Center,
            });
        }

        header.AddChild(amount);

        var body = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical };
        body.AddChild(header);

        var reason = new RichTextLabel { Modulate = color };
        reason.SetMessage(entry.Reason);
        body.AddChild(reason);

        var footer = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal };
        _issued = new Label { FontColorOverride = Color.Gray, HorizontalExpand = true };
        footer.AddChild(_issued);
        if (cancel != null && !closed)
            footer.AddChild(cancel);

        body.AddChild(footer);
        AddChild(body);
        Tick();
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        Tick();
    }

    private void Tick()
    {
        var age = _timing.CurTime - _entry.IssuedAt;
        var text = Loc.GetString("funky-fpt-ui-issued", ("minutes", (int) age.TotalMinutes));
        if (_issued.Text != text)
            _issued.Text = text;

        _overdue.Visible = _entry.Status == FptStatus.Unpaid && age >= _overdueAfter;
    }
}
