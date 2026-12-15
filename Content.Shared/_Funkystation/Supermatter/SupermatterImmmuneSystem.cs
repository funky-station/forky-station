using Content.Shared._Funkystation.Supermatter.Components;
using Content.Shared.Armor;

namespace Content.Shared._Funkystation.Supermatter;
/// <summary>
/// Handles armor examine for supermatter immunity.
/// </summary>
public abstract class SupermatterImmmuneSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<SupermatterImmuneComponent, ArmorExamineEvent>(OnArmorExamine);
    }

    private void OnArmorExamine(Entity<SupermatterImmuneComponent> ent, ref ArmorExamineEvent args)
    {
        args.Msg.PushNewline();
        args.Msg.AddMarkupOrThrow(Loc.GetString("supermatter-immune-examine"));
    }
}
