// BubbleTarget.cs - Who wears a bubble, as the local player sees it (D-007). Only  has per-player rows

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     Who wears a bubble, as the local player sees it (D-007). Only <see cref="OtherPlayer" /> has per-player rows.
/// </summary>
public enum BubbleTarget
{
    Self,
    OtherPlayer,
    Tame,
    Creature
}
