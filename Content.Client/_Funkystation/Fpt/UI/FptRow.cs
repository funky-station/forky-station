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
    private readonly TextureRect _led;
    private readonly Label _status;
    private readonly Label _issued;

    public FptRow(FptEntry entry, TimeSpan overdueAfter, Control? cancel = null)
    {
        _entry = entry;
        _overdueAfter = overdueAfter;

        var closed = entry.Status != FptStatus.Unpaid;
        var color = closed ? Color.FromHex("#666666") : Color.White;

        PanelOverride = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#15151a"),
            BorderColor = Color.FromHex("#222228"),
            BorderThickness = new Thickness(1),
        };

        var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, Margin = new Thickness(10, 6) };
        AddChild(row);

        _led = new TextureRect
        {
            TexturePath = "/Textures/Interface/NavMap/beveled_circle.png",
            SetSize = new Vector2(8, 8),
            Stretch = TextureRect.StretchMode.KeepAspectCentered,
            VerticalAlignment = VAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0),
        };
        row.AddChild(_led);

        var body = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, HorizontalExpand = true, VerticalAlignment = VAlignment.Center };
        row.AddChild(body);

        var header = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal };
        header.AddChild(new Label { Text = entry.Name, StyleClasses = { "LabelBig" }, FontColorOverride = color, HorizontalExpand = true, ClipText = true });
        header.AddChild(MakeAmount(entry.Amount, color, closed));
        body.AddChild(header);

        var reason = new RichTextLabel { Modulate = closed ? color : Color.FromHex("#aaaaaa"), HorizontalExpand = true };
        reason.SetMessage(entry.Reason);
        body.AddChild(reason);

        var footer = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal };
        _issued = new Label { StyleClasses = { "LabelSubText" }, FontColorOverride = Color.FromHex("#666666"), HorizontalExpand = true };
        _status = new Label { StyleClasses = { "LabelSubText" } };
        footer.AddChild(_issued);
        footer.AddChild(_status);
        body.AddChild(footer);

        if (cancel != null && !closed)
        {
            cancel.Margin = new Thickness(10, 0, 0, 0);
            row.AddChild(cancel);
        }

        Tick();
    }

    // no strikethrough markup??????????
    private static Control MakeAmount(int amount, Color color, bool struck)
    {
        var holder = new Control { Margin = new Thickness(8, 0, 0, 0) };
        holder.AddChild(new Label
        {
            Text = Loc.GetString("funky-fpt-ui-amount", ("amount", amount)),
            StyleClasses = { "LabelBig" },
            FontColorOverride = color,
        });

        if (struck)
        {
            holder.AddChild(new PanelContainer
            {
                PanelOverride = new StyleBoxFlat { BackgroundColor = color },
                MinSize = new Vector2(0, 1),
                VerticalAlignment = VAlignment.Center,
            });
        }

        return holder;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        Tick();
    }

    private void Tick()
    {
        var age = _timing.CurTime - _entry.IssuedAt;
        SetText(_issued, Loc.GetString("funky-fpt-ui-issued", ("minutes", (int) age.TotalMinutes)));

        var (status, color) = _entry.Status switch
        {
            FptStatus.Paid => ("funky-fpt-ui-paid", FptUiStyle.Muted),
            FptStatus.Cancelled => ("funky-fpt-ui-cancelled", FptUiStyle.Muted),
            _ when age >= _overdueAfter => ("funky-fpt-ui-overdue", FptUiStyle.Red),
            _ => ("funky-fpt-ui-unpaid", FptUiStyle.Amber),
        };

        SetText(_status, Loc.GetString(status));
        _status.FontColorOverride = color;
        _led.Modulate = _entry.Status switch
        {
            FptStatus.Paid => FptUiStyle.Green,
            FptStatus.Cancelled => FptUiStyle.LedOff,
            _ => color,
        };
    }

    private static void SetText(Label label, string text)
    {
        if (label.Text != text)
            label.Text = text;
    }
}
