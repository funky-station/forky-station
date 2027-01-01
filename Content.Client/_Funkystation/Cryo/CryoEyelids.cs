using System.Numerics;
using Content.Client.Resources;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;
using Robust.Shared.Timing;

namespace Content.Client._Funkystation.Cryo;

// the inside of your eyelids. two clicks to open cuz mornings are hard
public sealed partial class CryoEyelids : Control
{
    [Dependency] private IResourceCache _cache = null!;

    private const string FontPath = "/Fonts/NotoSans/NotoSans-Regular.ttf";
    private static readonly Color NameColor = Color.FromHex("#dfe7ea");
    private static readonly Color TextColor = Color.FromHex("#93a0a7");
    private static readonly Color HintColor = Color.FromHex("#777f84");

    // seconds. the peek is also how long you have for the second click
    private const float PeekTime = 0.6f;
    private const float OpenTime = 0.9f;

    // how far they get on one click
    private const float PeekAmount = 0.2f;

    // how much less the corners open than the middle, flattens out as they go
    private const float Corner = 0.6f;
    private const int Segments = 48;

    private readonly Label _name;
    private readonly Label _info;
    private readonly Label _hint;
    private readonly BoxContainer _text;

    private readonly Vector2[] _upper = new Vector2[(Segments + 1) * 2];
    private readonly Vector2[] _lower = new Vector2[(Segments + 1) * 2];

    private bool _peeking;
    private bool _opening;
    private float _time;
    private float _openFrom;

    // 0 is shut, 1 is awake
    public float Openness { get; private set; }

    public event Action? OnOpened;

    public CryoEyelids()
    {
        IoCManager.InjectDependencies(this);

        Name = "CryoEyelids";
        MouseFilter = MouseFilterMode.Stop;

        _name = MakeLabel(24, NameColor);
        _info = MakeLabel(16, TextColor);

        _text = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            HorizontalAlignment = HAlignment.Center,
            VerticalAlignment = VAlignment.Center,
        };
        _text.AddChild(_name);
        _text.AddChild(_info);
        AddChild(_text);

        _hint = MakeLabel(14, HintColor);
        _hint.Text = Loc.GetString("funky-cryo-eyes-hint");
        _hint.VerticalAlignment = VAlignment.Bottom;
        _hint.Margin = new Thickness(0, 0, 0, 60);
        AddChild(_hint);
    }

    // role and date show up a tick after the name does
    public void SetText(string name, string role, string date)
    {
        _name.Text = name;
        _info.Text = role != string.Empty && date != string.Empty
            ? Loc.GetString("funky-cryo-eyes-info", ("role", role), ("date", date))
            : role + date;
    }

    public void Open()
    {
        if (_opening)
            return;

        _opening = true;
        _openFrom = Openness;
        _time = 0f;
        MouseFilter = MouseFilterMode.Ignore;
        OnOpened?.Invoke();
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);

        if (args.Function != EngineKeyFunctions.UIClick || _opening)
            return;

        args.Handle();

        if (_peeking)
        {
            Open();
            return;
        }

        _peeking = true;
        _time = 0f;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        _time += args.DeltaSeconds;

        if (_opening)
        {
            var t = Math.Clamp(_time / OpenTime, 0f, 1f);
            Openness = MathHelper.Lerp(_openFrom, 1f, t * t * (3f - 2f * t));
        }
        else if (_peeking)
        {
            // up and straight back down
            var t = Math.Clamp(_time / PeekTime, 0f, 1f);
            Openness = PeekAmount * MathF.Sin(t * MathF.PI);

            // too slow, start over
            if (t >= 1f)
            {
                _peeking = false;
                Openness = 0f;
            }
        }

        var alpha = Color.White.WithAlpha(_opening ? 0f : Math.Clamp(1f - Openness * 12f, 0f, 1f));
        _text.Modulate = alpha;
        _hint.Modulate = alpha;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var middle = PixelHeight / 2f;

        for (var i = 0; i <= Segments; i++)
        {
            var along = i / (float) Segments;
            var side = along * 2f - 1f;
            var gap = middle * Openness * (1f - Corner * (1f - Openness) * side * side);
            var x = along * PixelWidth;
            _upper[i * 2] = new Vector2(x, 0f);
            _upper[i * 2 + 1] = new Vector2(x, MathF.Max(0f, middle - gap));
            _lower[i * 2] = new Vector2(x, MathF.Min(PixelHeight, middle + gap));
            _lower[i * 2 + 1] = new Vector2(x, PixelHeight);
        }

        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleStrip, _upper, Color.Black);
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleStrip, _lower, Color.Black);
    }

    private Label MakeLabel(int size, Color color)
    {
        return new Label
        {
            FontOverride = _cache.GetFont(FontPath, size),
            FontColorOverride = color,
            HorizontalAlignment = HAlignment.Center,
        };
    }
}
