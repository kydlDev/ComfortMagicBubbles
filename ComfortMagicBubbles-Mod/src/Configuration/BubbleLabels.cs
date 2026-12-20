// BubbleLabels.cs - The names the player sees in the config file and the hub for bubble kinds and targets

using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using KydlCore.Common;

namespace ComfortMagicBubbles.Configuration;

/// <summary>The names the player sees in the config file and the hub for bubble kinds and targets.</summary>
internal static class BubbleLabels
{
    internal static string Kind(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleLabels.Kind", 2d, $"BubbleLabels.Kind(kind={kind})");
        }

        {
            string kindResult = BubbleSections.Kind(kind);
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleLabels.Kind:21", 2d, $"BubbleLabels.Kind: returns {kindResult} (line 21)");
            }

            {
                string kindValue = kindResult;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleLabels.Kind:24", 2d, $"BubbleLabels.Kind: returns {kindValue} (line 24)");
                }

                return kindValue;
            }
        }
    }

    internal static string Target(BubbleTarget target)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleLabels.Target", 2d, $"BubbleLabels.Target(target={target})");
        }

        switch (target)
        {
            case BubbleTarget.Self:
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleLabels.Target:21", 2d,
                        $"BubbleLabels.Target: returns \"Yourself\" (line 42) - inputs (target={target})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("BubbleLabels.Target:45", 2d,
                            $"BubbleLabels.Target: returns \"Yourself\" (line 45) - inputs (target={target})");
                    }

                    return "Yourself";
                }
            }
            case BubbleTarget.OtherPlayer:
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleLabels.Target:22", 2d,
                        $"BubbleLabels.Target: returns \"Other players\" (line 52) - inputs (target={target})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("BubbleLabels.Target:55", 2d,
                            $"BubbleLabels.Target: returns \"Other players\" (line 55) - inputs (target={target})");
                    }

                    return "Other players";
                }
            }
            case BubbleTarget.Tame:
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleLabels.Target:23", 2d,
                        $"BubbleLabels.Target: returns \"Tamed animals\" (line 62) - inputs (target={target})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("BubbleLabels.Target:65", 2d,
                            $"BubbleLabels.Target: returns \"Tamed animals\" (line 65) - inputs (target={target})");
                    }

                    return "Tamed animals";
                }
            }
            default:
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleLabels.Target:24", 2d,
                        $"BubbleLabels.Target: returns \"Other creatures\" (line 72) - inputs (target={target})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("BubbleLabels.Target:75", 2d,
                            $"BubbleLabels.Target: returns \"Other creatures\" (line 75) - inputs (target={target})");
                    }

                    return "Other creatures";
                }
            }
        }
    }
}
