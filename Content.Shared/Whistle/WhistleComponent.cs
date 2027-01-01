using Robust.Shared.GameStates;
using Content.Shared.Humanoid;
using Robust.Shared.Prototypes;

namespace Content.Shared.Whistle;

/// <summary>
/// Spawn attached entity for entities in range with <see cref="HumanoidAppearanceComponent"/>.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class WhistleComponent : Component
{
    /// <summary>
    /// Entity prototype to spawn
    /// </summary>
    [DataField]
    public EntProtoId Effect = "WhistleExclamation";

    /// <summary>
    /// Range value.
    /// </summary>
    [DataField]
    public float Distance = 0;

    /// <summary>
    ///     Funky - like <see cref="Sound.Components.EmitSoundOnUseComponent.Handle"/>.
    ///     Whether to mark the interaction as handled after triggering the whistle.
    ///     Useful if the entity has some other component with on-use functionality
    /// </summary>
    /// <remarks>
    ///     If false, you should be confident that the interaction will also be handled by some other system, as
    ///     otherwise this might enable popup spamming, as use-delays are only initiated if the interaction was
    ///     handled.
    /// </remarks>
    [DataField]
    public bool Handle = true;
}
