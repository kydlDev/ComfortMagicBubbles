using BepInEx.Configuration;
using ComfortMagicBubbles.Core;
using KydlCore.Common;

namespace ComfortMagicBubbles.Configuration;
/// <summary>Descriptions that carry the F1 order tag. <see cref="First"/> = top of its category, <see cref="Last"/> = bottom of it.</summary>
internal static class ConfigOrder
{
    public const int FirstOrder = 1000, LastOrder = -1000;

    public static ConfigDescription First(string description)
    {
        if (RuleLog.IsOn()) ModLog.Every("ConfigOrder.First", 2d, $"ConfigOrder.First(description={description})");
        { var first = new ConfigDescription(description, null, new ConfigurationManagerAttributes { Order = FirstOrder }); if (RuleLog.IsOn()) ModLog.Every("ConfigOrder.First:14", 2d, $"ConfigOrder.First: returns {first} (line 14)"); return first; }
    }

    public static ConfigDescription Last(string description)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"ConfigOrder.Last(description={description})");
        { var last = new ConfigDescription(description, null, new ConfigurationManagerAttributes { Order = LastOrder }); if (RuleLog.IsOn()) ModLog.Verbose($"ConfigOrder.Last: returns {last} (line 20)"); return last; }
    }
}