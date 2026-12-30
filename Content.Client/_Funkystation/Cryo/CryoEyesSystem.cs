using Content.Shared._Funkystation.Cryo;
using Content.Shared._Funkystation.DeathBlackout;
using Robust.Client.Audio;
using Robust.Client.Player;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared;
using Robust.Shared.Configuration;

namespace Content.Client._Funkystation.Cryo;

public sealed partial class CryoEyesSystem : EntitySystem
{
    [Dependency] private IAudioManager _audio = null!;
    [Dependency] private IConfigurationManager _cfg = null!;
    [Dependency] private IPlayerManager _player = null!;
    [Dependency] private IUserInterfaceManager _ui = null!;

    [Dependency] private EntityQuery<CryoEyesComponent> _eyesQuery;
    [Dependency] private EntityQuery<DeathBlackoutComponent> _blackoutQuery;

    // how loud the world is with your eyes shut
    private const float ShutGain = 0.15f;

    private CryoEyelids? _lids;
    private EntityUid? _owner;
    private bool _awake;

    public override void Shutdown()
    {
        base.Shutdown();
        RemoveLids();
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        // new body, new eyes
        if (_player.LocalEntity != _owner)
        {
            RemoveLids();
            _owner = _player.LocalEntity;
            _awake = false;
        }

        if (_owner is not { } owner)
            return;

        var asleep = _eyesQuery.TryComp(owner, out var eyes);

        // _awake covers the bit where the server hasn't heard yet
        if (eyes != null && _lids == null && !_awake)
            AddLids();

        if (_lids == null)
            return;

        if (eyes != null)
            _lids.SetText(Name(owner), eyes.Role, eyes.Date);

        // climbed out, got hurt, died, whatever
        if (!asleep || _blackoutQuery.HasComp(owner))
            _lids.Open();

        if (_lids.Openness >= 1f)
        {
            RemoveLids();
            return;
        }

        SetGain(MathHelper.Lerp(ShutGain, 1f, _lids.Openness));
    }

    private void AddLids()
    {
        _lids = new CryoEyelids();
        _lids.OnOpened += OnOpened;
        LayoutContainer.SetAnchorAndMarginPreset(_lids, LayoutContainer.LayoutPreset.Wide);
        _ui.WindowRoot.AddChild(_lids);
    }

    private void OnOpened()
    {
        _awake = true;

        if (_owner is { } owner && _eyesQuery.HasComp(owner))
            RaiseNetworkEvent(new CryoEyesOpenedEvent());
    }

    private void RemoveLids()
    {
        if (_lids == null)
            return;

        _lids.OnOpened -= OnOpened;
        _lids.Orphan();
        _lids = null;
        SetGain(1f);
    }

    private void SetGain(float gain)
    {
        if (_owner is { } owner && _blackoutQuery.HasComp(owner))
            return;

        _audio.SetMasterGain(_cfg.GetCVar(CVars.AudioMasterVolume) * gain);
    }
}
