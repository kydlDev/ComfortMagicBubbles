// FadeRuleEntries.cs - A number setting of an auto-fade rule (crowd size, radius, camera start distance) as ...

using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ComfortMagicBubbles.Core;
using KydlCore.Common;

namespace ComfortMagicBubbles.Configuration;

/// <summary>
///     A number setting of an auto-fade rule (crowd size, radius, camera start distance) as the hub shows it: a label,
///     a range and read / write access to the config entry.
/// </summary>
internal sealed class FadeNumberEntry
{
    internal FadeNumberEntry(string label, float min, float max, bool wholeNumbers, Func<float> get, Action<float> set)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose(
                $"FadeNumberEntry.FadeNumberEntry(label={label}, min={min}, max={max}, wholeNumbers={wholeNumbers}, " +
                $"get={get}, set={set})");
        }

        Label = label;
        Min = min;
        Max = max;
        WholeNumbers = wholeNumbers;
        Get = get;
        Set = set;
    }

    internal string Label { get; }
    internal float Min { get; }
    internal float Max { get; }
    internal bool WholeNumbers { get; }
    internal Func<float> Get { get; }
    internal Action<float> Set { get; }

    internal static FadeNumberEntry Of(string label, ConfigEntry<int> entry, int min, int max)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("FadeNumberEntry.Of", RuleLog.StatusSeconds,
                $"FadeNumberEntry.Of(label={label}, entry={entry}, min={min}, max={max})");
        }

        return new FadeNumberEntry(label, min, max, true, () => entry.Value, v => entry.Value = (int)Math.Round(v));
    }

    internal static FadeNumberEntry Of(string label, ConfigEntry<float> entry, float min, float max)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("FadeNumberEntry.Of", RuleLog.StatusSeconds,
                $"FadeNumberEntry.Of(label={label}, entry={entry}, min={min}, max={max})");
        }

        return new FadeNumberEntry(label, min, max, false, () => entry.Value, v => entry.Value = v);
    }
}

/// <summary>
///     One auto-fade rule as the hub shows it: its switch, its "fade to" and its number settings - all of them the
///     config entries themselves.
/// </summary>
internal sealed class FadeRuleEntries
{
    internal FadeRuleEntries(string title, string note, ConfigEntry<bool> on, ConfigEntry<int> fadeTo,
        params FadeNumberEntry[] numbers)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("FadeRuleEntries.FadeRuleEntries", RuleLog.StatusSeconds,
                $"FadeRuleEntries.FadeRuleEntries(title={title}, note={note}, on={on}, fadeTo={fadeTo})");
        }

        Title = title;
        Note = note;
        On = on;
        FadeTo = fadeTo;
        Numbers = numbers;
    }

    internal string Title { get; }
    internal string Note { get; }
    internal ConfigEntry<bool> On { get; }
    internal ConfigEntry<int> FadeTo { get; }
    internal IList<FadeNumberEntry> Numbers { get; }
}
