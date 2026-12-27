using Content.Client._Funkystation.VendingMachines.UI;
using Robust.Client.UserInterface;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;

namespace Content.Client._Funkystation.Fpt.UI;

// colours, keys and beeps shared by the fpt windows
public static class FptUiStyle
{
    public static readonly Color Green = Color.FromHex("#33ff33");
    public static readonly Color Red = Color.FromHex("#ff3333");
    public static readonly Color Amber = Color.FromHex("#ffaa33");
    public static readonly Color LedOff = Color.FromHex("#333338");
    public static readonly Color Muted = Color.FromHex("#777777");

    // beeps if you're allowed, buzzes at you if you're not
    public static VendingMachineKeypadKey AddKey(Control slot, string locId, Func<bool> allowed, Action pressed)
    {
        var key = new VendingMachineKeypadKey(Loc.GetString(locId));
        Tint(key, true);
        key.OnKeyPressed += () =>
        {
            if (!allowed())
            {
                Play("/Audio/Machines/buzz-two.ogg");
                return;
            }

            Play("/Audio/Machines/Nuke/general_beep.ogg");
            pressed();
        };

        slot.AddChild(key);
        return key;
    }

    public static void Tint(VendingMachineKeypadKey key, bool usable, bool armed = false)
    {
        if (armed)
            key.SetTint(Color.FromHex("#ff8080"), Color.FromHex("#ffa0a0"), Color.FromHex("#400000"));
        else if (usable)
            key.SetTint(Color.White, new Color(1.2f, 1.2f, 1.2f), Color.FromHex("#3a3a3a"));
        else
            key.SetTint(Color.FromHex("#555555"), Color.FromHex("#555555"), Color.FromHex("#222222"));
    }

    private static void Play(string path)
    {
        IoCManager.Resolve<IEntityManager>()
            .System<SharedAudioSystem>()
            .PlayGlobal(new SoundPathSpecifier(path), Filter.Local(), false, AudioParams.Default.WithVolume(-4f));
    }
}
