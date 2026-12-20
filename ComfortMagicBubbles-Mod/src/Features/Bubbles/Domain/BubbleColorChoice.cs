// BubbleColorChoice.cs - One row of settings: the "Default color" checkbox and the picked colour. While is on

using System;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     One row of settings: the "Default color" checkbox and the picked colour. While <see cref="UseGameColor" /> is on
///     (priority 1, default ON, D-008) the game's own bubble colour is kept and <see cref="Color" /> is ignored.
/// </summary>
internal readonly struct BubbleColorChoice : IEquatable<BubbleColorChoice>
{
    internal bool UseGameColor { get; }
    internal BubbleRgb Color { get; }

    internal BubbleColorChoice(bool useGameColor, BubbleRgb color)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleColorChoice.BubbleColorChoice", RuleLog.StatusSeconds,
                $"BubbleColorChoice.BubbleColorChoice(useGameColor={useGameColor}, color={color})");
        }

        UseGameColor = useGameColor;
        Color = color;
    }

    /// <summary>The initial row: game colour, picked colour white.</summary>
    internal static BubbleColorChoice GameDefault => new(true, BubbleRgb.White);

    private const int HashFactor = 31;

    /// <summary>The same values (every part is compared).</summary>
    public bool Equals(BubbleColorChoice other)
    {
        bool equal = UseGameColor == other.UseGameColor && Color.Equals(other.Color);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleColorChoice.Equals", RuleLog.StatusSeconds,
                $"BubbleColorChoice.Equals(other={other}): returns {equal}");
        }

        return equal;
    }

    /// <summary>The same values as another object of this type.</summary>
    public override bool Equals(object obj)
    {
        bool equal = obj is BubbleColorChoice other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleColorChoice.Equals", RuleLog.StatusSeconds,
                $"BubbleColorChoice.Equals(obj={obj}): returns {equal}");
        }

        return equal;
    }

    /// <summary>A hash that is the same for the same values.</summary>
    // Stryker disable all : hash mixing - any mix of the compared parts is a valid hash
    public override int GetHashCode()
    {
        unchecked
        {
            int hash = UseGameColor.GetHashCode();
            hash = (hash * HashFactor) ^ Color.GetHashCode();
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleColorChoice.GetHashCode", RuleLog.StatusSeconds,
                    $"BubbleColorChoice.GetHashCode: returns {hash}");
            }

            return hash;
        }
    }
    // Stryker restore all
}
