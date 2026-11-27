using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Core;
using KydlCore.Common;

namespace ComfortMagicBubbles.Configuration;

/// <summary>The names the player sees in the config file and the hub for bubble kinds and targets.</summary>
internal static class BubbleLabels
{
    internal static string Kind(BubbleKind kind)
    {
        if (RuleLog.IsOn()) ModLog.Every("BubbleLabels.Kind", 2d, $"BubbleLabels.Kind(kind={kind})");
        { var returnedAt13 = BubbleSections.Kind(kind); if (RuleLog.IsOn()) ModLog.Every("BubbleLabels.Kind:13", 2d, $"BubbleLabels.Kind: returns {returnedAt13} (line 13)"); return returnedAt13; }
    }

    internal static string Target(BubbleTarget target)
    {
        if (RuleLog.IsOn()) ModLog.Every("BubbleLabels.Target", 2d, $"BubbleLabels.Target(target={target})");
        switch (target)
        {
            case BubbleTarget.Self: { if (RuleLog.IsOn()) ModLog.Every("BubbleLabels.Target:21", 2d, $"BubbleLabels.Target: returns \"Yourself\" (line 21) - inputs (target={target})"); return "Yourself"; }
            case BubbleTarget.OtherPlayer: { if (RuleLog.IsOn()) ModLog.Every("BubbleLabels.Target:22", 2d, $"BubbleLabels.Target: returns \"Other players\" (line 22) - inputs (target={target})"); return "Other players"; }
            case BubbleTarget.Tame: { if (RuleLog.IsOn()) ModLog.Every("BubbleLabels.Target:23", 2d, $"BubbleLabels.Target: returns \"Tamed animals\" (line 23) - inputs (target={target})"); return "Tamed animals"; }
            default: { if (RuleLog.IsOn()) ModLog.Every("BubbleLabels.Target:24", 2d, $"BubbleLabels.Target: returns \"Other creatures\" (line 24) - inputs (target={target})"); return "Other creatures"; }
        }
    }
}
