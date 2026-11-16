using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.Configuration;

/// <summary>The names the player sees in the config file and the hub for bubble kinds and targets.</summary>
internal static class BubbleLabels
{
    internal static string Kind(BubbleKind kind)
    {
        return BubbleSections.Kind(kind);
    }

    internal static string Target(BubbleTarget target)
    {
        switch (target)
        {
            case BubbleTarget.Self: return "Yourself";
            case BubbleTarget.OtherPlayer: return "Other players";
            case BubbleTarget.Tame: return "Tamed animals";
            default: return "Other creatures";
        }
    }
}
