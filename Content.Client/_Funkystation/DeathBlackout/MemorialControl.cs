using System.Numerics;
using Content.Client.Resources;
using Content.Shared.Humanoid;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._Funkystation.DeathBlackout;

// gone but not forgotten #RIP ASHLEY TICKUM
public sealed partial class MemorialControl : Control
{
    [Dependency] private IEntityManager _entMan = null!;
    [Dependency] private IPrototypeManager _proto = null!;
    [Dependency] private IResourceCache _cache = null!;

    private const string FontPath = "/Fonts/_Funkystation/Tangerine/Tangerine_Bold.ttf";
    private const int Year = 2984;

    // same black to dark gray as every one of these ever made
    private const int GradientSteps = 32;
    private static readonly Color GradientTop = Color.FromHex("#262626");
    private static readonly Color TextColor = Color.FromHex("#e8e6d0");

    // seconds
    private const float TextFade = 2f;
    private const float PortraitDelay = 1.5f;
    private const float PortraitFade = 3f;

    private readonly BoxContainer _text;
    private readonly MemorialPortrait _portrait;
    private float _time;

    public MemorialControl(EntityUid uid)
    {
        IoCManager.InjectDependencies(this);

        MouseFilter = MouseFilterMode.Ignore;
        RectClipContent = true;

        _text = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Margin = new Thickness(0, 30, 0, 10),
        };

        _text.AddChild(MakeLabel(Loc.GetString("funky-memorial-title"), 110));
        _text.AddChild(MakeLabel(_entMan.GetComponent<MetaDataComponent>(uid).EntityName, 56));
        _text.AddChild(MakeLabel(Loc.GetString("funky-memorial-years", ("born", GetBorn(uid)), ("died", Year.ToString())), 48));

        _portrait = new MemorialPortrait(uid, _entMan, _proto) { VerticalExpand = true };

        var box = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical };
        box.AddChild(_text);
        box.AddChild(_portrait);
        AddChild(box);

        UpdateFade();
    }

    private Label MakeLabel(string text, int size)
    {
        return new Label
        {
            Text = text,
            FontOverride = _cache.GetFont(FontPath, size),
            FontColorOverride = TextColor,
            HorizontalAlignment = HAlignment.Center,
        };
    }

    private string GetBorn(EntityUid uid)
    {
        return _entMan.TryGetComponent<HumanoidProfileComponent>(uid, out var profile)
            ? (Year - profile.Age).ToString()
            : Loc.GetString("funky-memorial-born-unknown");
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        _time += args.DeltaSeconds;
        UpdateFade();
    }

    private void UpdateFade()
    {
        _text.Modulate = Color.White.WithAlpha(Math.Clamp(_time / TextFade, 0f, 1f));
        _portrait.Modulate = Color.White.WithAlpha(Math.Clamp((_time - PortraitDelay) / PortraitFade, 0f, 1f));
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var step = PixelHeight / 2f / GradientSteps;
        for (var i = 0; i < GradientSteps; i++)
        {
            var color = Color.InterpolateBetween(GradientTop, Color.Black, i / (float) GradientSteps);
            handle.DrawRect(new UIBox2(0f, i * step, PixelWidth, (i + 1) * step), color);
        }
    }
}

// black and white, facing camera
public sealed class MemorialPortrait : Control
{
    // pixels around the middle of the sprite
    private const int Resolution = 48;

    // not holding shift :godo:
    private const float Stretch = 1.35f;

    private static readonly ProtoId<ShaderPrototype> Greyscale = "Greyscale";

    private readonly EntityUid _uid;
    private readonly IEntityManager _entMan;
    private readonly ShaderInstance _shader;
    private IRenderTexture? _target;

    public MemorialPortrait(EntityUid uid, IEntityManager entMan, IPrototypeManager proto)
    {
        _uid = uid;
        _entMan = entMan;
        _shader = proto.Index(Greyscale).Instance();
    }

    protected override void Draw(IRenderHandle renderHandle)
    {
        if (!_entMan.TryGetComponent<SpriteComponent>(_uid, out var sprite))
            return;

        _target ??= IoCManager.Resolve<IClyde>().CreateRenderTarget(new Vector2i(Resolution, Resolution),
            new RenderTargetFormatParameters(RenderTargetColorFormat.Rgba8Srgb),
            name: "memorial");

        var system = _entMan.System<SpriteSystem>();
        var rotation = sprite.Rotation;
        system.SetRotation((_uid, sprite), Angle.Zero);

        var target = _target;
        renderHandle.RenderInRenderTarget(target, () =>
        {
            renderHandle.DrawEntity(_uid, target.Size / 2, Vector2.One, Angle.Zero, overrideDirection: Direction.South);
        }, Color.Transparent);

        system.SetRotation((_uid, sprite), rotation);

        // feet go off the bottom of the screen a bit
        var height = PixelHeight * 1.55f;
        var width = height * Stretch;
        var left = (PixelWidth - width) / 2f;

        var handle = renderHandle.DrawingHandleScreen;
        handle.UseShader(_shader);
        handle.DrawTextureRect(target.Texture, UIBox2.FromDimensions(new Vector2(left, PixelHeight - height * 0.8f), new Vector2(width, height)));
        handle.UseShader(null);
    }

    protected override void ExitedTree()
    {
        base.ExitedTree();
        _target?.Dispose();
        _target = null;
    }
}
