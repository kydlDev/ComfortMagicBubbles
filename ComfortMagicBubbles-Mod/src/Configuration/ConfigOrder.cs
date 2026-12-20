// ConfigOrder.cs - Descriptions that carry the F1 order tag. = top of its category, =

using BepInEx.Configuration;
using ComfortMagicBubbles.Core;
using KydlCore.Common;

namespace ComfortMagicBubbles.Configuration;

/// <summary>
///     Descriptions that carry the F1 order tag. <see cref="First" /> = top of its category, <see cref="Last" /> =
///     bottom of it.
/// </summary>
internal static class ConfigOrder
{
    internal const int FirstOrder = 1000, LastOrder = -1000;

    internal static ConfigDescription First(string description)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("ConfigOrder.First", RuleLog.StatusSeconds, $"ConfigOrder.First(description={description})");
        }

        {
            var first = new ConfigDescription(description, null,
                new ConfigurationManagerAttributes { Order = FirstOrder });
            if (RuleLog.IsOn())
            {
                ModLog.Every("ConfigOrder.First:27", RuleLog.StatusSeconds,
                    $"ConfigOrder.First: returns {first} (line 27)");
            }

            {
                ConfigDescription firstResult = first;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("ConfigOrder.First:30", RuleLog.StatusSeconds,
                        $"ConfigOrder.First: returns {firstResult} (line 30)");
                }

                return firstResult;
            }
        }
    }

    internal static ConfigDescription Last(string description)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ConfigOrder.Last(description={description})");
        }

        {
            var last = new ConfigDescription(description, null,
                new ConfigurationManagerAttributes { Order = LastOrder });
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ConfigOrder.Last: returns {last} (line 46)");
            }

            {
                ConfigDescription lastResult = last;
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"ConfigOrder.Last: returns {lastResult} (line 49)");
                }

                return lastResult;
            }
        }
    }
}
