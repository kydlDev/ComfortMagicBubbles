// BubbleColorChoice.cs - One row of settings: the "Default color" checkbox and the picked colour. While  is on

using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     One row of settings: the "Default color" checkbox and the picked colour. While <see cref="UseGameColor" /> is on
///     (priority 1, default ON, D-008) the game's own bubble colour is kept and <see cref="Color" /> is ignored.
/// </summary>
internal readonly struct BubbleColorChoice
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
}
