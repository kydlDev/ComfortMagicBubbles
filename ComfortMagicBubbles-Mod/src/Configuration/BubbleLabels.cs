// BubbleLabels.cs - The names the player sees in the config file and the hub for bubble kinds and targets

using System.Collections.Generic;
using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using KydlCore.Common;

namespace ComfortMagicBubbles.Configuration;

/// <summary>The names the player sees in the config file and the hub for bubble kinds and targets.</summary>
internal static class BubbleLabels
{
    private static readonly Dictionary<BubbleTarget, string> TargetNames = new()
    {
        { BubbleTarget.Self, "Yourself" },
        { BubbleTarget.OtherPlayer, "Other players" },
        { BubbleTarget.Tame, "Tamed animals" }
    };

    internal static string Kind(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleLabels.Kind", RuleLog.StatusSeconds, $"BubbleLabels.Kind(kind={kind})");
        }

        {
            string kindResult = BubbleSections.Kind(kind);
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleLabels.Kind:21", RuleLog.StatusSeconds,
                    $"BubbleLabels.Kind: returns {kindResult} (line 21)");
            }

            {
                string kindValue = kindResult;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleLabels.Kind:24", RuleLog.StatusSeconds,
                        $"BubbleLabels.Kind: returns {kindValue} (line 24)");
                }

                return kindValue;
            }
        }
    }

    internal static string Target(BubbleTarget target)
    {
        string label = TargetNames.TryGetValue(target, out string known) ? known : "Other creatures";
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleLabels.Target", RuleLog.StatusSeconds,
                $"BubbleLabels.Target(target={target}): returns {label}");
        }

        return label;
    }
}
