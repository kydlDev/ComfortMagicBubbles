// BubblePattern.cs - The bubble patterns a player can choose per weapon (D-028). keeps the game's own

using System;
using System.Collections.Generic;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     The bubble patterns a player can choose per weapon (D-028). <see cref="GameDefault" /> keeps the game's own
///     bubble material.
/// </summary>
public enum BubblePattern
{
    GameDefault,
    StardustBlue,
    StardustGold,
    StardustViolet,
    ClearSky,
    Hex,
    Comb,
    Cage,

    /// <summary>Nothing on the surface, only the glowing outline (rim) of the sphere.</summary>
    Outline,

    /// <summary>No bubble at all: no sphere, no light, no smoke.</summary>
    Invisible
}

/// <summary>
///     What one pattern is made of: its name, which pattern the shader draws, its starting density and its starting
///     colour (the player's colour rows override the colour).
/// </summary>
internal readonly struct BubblePatternInfo : IEquatable<BubblePatternInfo>
{
    internal string Label { get; }

    /// <summary>
    ///     The shader's _Pattern value (0 Stardust, 1 Stardust Dense, 2 Clear Sky, 3 Hex, 4 Cage, 5 Comb).
    /// </summary>
    internal int ShaderId { get; }

    /// <summary>The shader's _Density at 100 % pattern density.</summary>
    internal float Density { get; }

    internal BubbleRgb Colour { get; }

    internal BubblePatternInfo(string label, int shaderId, float density, BubbleRgb colour)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"BubblePatternInfo.BubblePatternInfo(label={label}, shaderId={shaderId}, density={density}, " +
                $"colour={colour})");
        }

        Label = label;
        ShaderId = shaderId;
        Density = density;
        Colour = colour;
    }

    private const int HashFactor = 31;

    /// <summary>The same values (every part is compared).</summary>
    public bool Equals(BubblePatternInfo other)
    {
        bool equal = Label == other.Label && ShaderId == other.ShaderId && Density.CompareTo(other.Density) == 0 &&
                     Colour.Equals(other.Colour);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubblePatternInfo.Equals", RuleLog.StatusSeconds,
                $"BubblePatternInfo.Equals(other={other}): returns {equal}");
        }

        return equal;
    }

    /// <summary>The same values as another object of this type.</summary>
    public override bool Equals(object obj)
    {
        bool equal = obj is BubblePatternInfo other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubblePatternInfo.Equals", RuleLog.StatusSeconds,
                $"BubblePatternInfo.Equals(obj={obj}): returns {equal}");
        }

        return equal;
    }

    /// <summary>A hash that is the same for the same values.</summary>
    // Stryker disable all : hash mixing - any mix of the compared parts is a valid hash
    public override int GetHashCode()
    {
        unchecked
        {
            int hash = Label.GetHashCode();
            hash = (hash * HashFactor) ^ ShaderId.GetHashCode();
            hash = (hash * HashFactor) ^ Density.GetHashCode();
            hash = (hash * HashFactor) ^ Colour.GetHashCode();
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubblePatternInfo.GetHashCode", RuleLog.StatusSeconds,
                    $"BubblePatternInfo.GetHashCode: returns {hash}");
            }

            return hash;
        }
    }
    // Stryker restore all
}

/// <summary>The pattern catalogue: names for the config and the hub, and the shader values of each pattern.</summary>
internal static class BubblePatterns
{
    /// <summary>
    ///     The shader's _Pattern value of the clear glass that replaces the game's bubble below 100 % reflection (see
    ///     BubbleLook.UsesClearGlass).
    /// </summary>
    internal const int GlassShaderId = 7;

    private static readonly Dictionary<BubblePattern, BubblePatternInfo> Table = new()
    {
        { BubblePattern.GameDefault, new BubblePatternInfo("Game's default", -1, 1f, BubbleRgb.White) },
        { BubblePattern.StardustBlue, new BubblePatternInfo("Stardust - blue", 0, 1f, new BubbleRgb(128, 191, 255)) },
        { BubblePattern.StardustGold, new BubblePatternInfo("Stardust - gold", 0, 0.6f, new BubbleRgb(255, 204, 128)) },
        {
            BubblePattern.StardustViolet,
            new BubblePatternInfo("Stardust - violet", 1, 2f, new BubbleRgb(204, 153, 255))
        },
        { BubblePattern.ClearSky, new BubblePatternInfo("Stardust - clear sky", 2, 1f, new BubbleRgb(191, 230, 255)) },
        { BubblePattern.Hex, new BubblePatternInfo("Hex", 3, 1f, new BubbleRgb(255, 128, 230)) },
        { BubblePattern.Comb, new BubblePatternInfo("Comb", 5, 1f, new BubbleRgb(255, 166, 64)) },
        { BubblePattern.Cage, new BubblePatternInfo("Cage", 4, 1f, new BubbleRgb(102, 255, 204)) },
        { BubblePattern.Outline, new BubblePatternInfo("Outline only", 6, 1f, new BubbleRgb(191, 230, 255)) },
        { BubblePattern.Invisible, new BubblePatternInfo("Invisible - no bubble", -1, 1f, BubbleRgb.White) }
    };

    /// <summary>The info of a pattern (the game's default for an unknown value).</summary>
    internal static BubblePatternInfo Info(BubblePattern pattern)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubblePatterns.Info", RuleLog.StatusSeconds, $"BubblePatterns.Info(pattern={pattern})");
        }

        {
            BubblePatternInfo infoResult = Table.TryGetValue(pattern, out BubblePatternInfo info)
                ? info
                : Table[BubblePattern.GameDefault];
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubblePatterns.Info:93", RuleLog.StatusSeconds,
                    $"BubblePatterns.Info: returns {infoResult} (line 93)");
            }

            return infoResult;
        }
    }

    /// <summary>The pattern names in the order the hub lists them.</summary>
    internal static IList<string> Labels()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"BubblePatterns.Labels: {Enum.GetValues(typeof(BubblePattern)).Length} pattern(s)");
        }

        var labels = new List<string>();
        foreach (BubblePattern pattern in Enum.GetValues(typeof(BubblePattern)))
        {
            labels.Add(Info(pattern).Label);
        }

        {
            List<string> labelsResult = labels;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"BubblePatterns.Labels: returns {labelsResult} (line 114)");
            }

            {
                List<string> labelsValue = labelsResult;
                if (RuleLog.IsOn())
                {
                    RuleLog.Verbose($"BubblePatterns.Labels: returns {labelsValue} (line 117)");
                }

                return labelsValue;
            }
        }
    }

    /// <summary>
    ///     The pattern with this name (the game's default for an unknown name). Expected outcome: the pattern whose
    ///     label it is.
    /// </summary>
    internal static BubblePattern FromLabel(string label)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"BubblePatterns.FromLabel(label={label})");
        }

        foreach (BubblePattern pattern in Enum.GetValues(typeof(BubblePattern)))
        {
            if (Info(pattern).Label == label)
            {
                BubblePattern fromLabel = pattern;
                if (RuleLog.IsOn())
                {
                    RuleLog.Verbose($"BubblePatterns.FromLabel: returns {fromLabel} (line 139)");
                }

                {
                    BubblePattern fromLabelValue = fromLabel;
                    if (RuleLog.IsOn())
                    {
                        RuleLog.Verbose($"BubblePatterns.FromLabel: returns {fromLabelValue} (line 142)");
                    }

                    return fromLabelValue;
                }
            }
        }

        // Stryker disable once Block : equivalent - the braces only wrap the log call and the return, nothing else runs
        {
            const BubblePattern fromLabelResult = BubblePattern.GameDefault;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"BubblePatterns.FromLabel: returns {fromLabelResult} (line 150)");
            }

            {
                const BubblePattern fromLabel2 = fromLabelResult;
                if (RuleLog.IsOn())
                {
                    RuleLog.Verbose($"BubblePatterns.FromLabel: returns {fromLabel2} (line 153)");
                }

                return fromLabel2;
            }
        }
    }
}

/// <summary>
///     The pattern choice and its three sliders of one bubble kind (percent of the pattern's own value; 100 = as
///     authored).
/// </summary>
internal readonly struct BubblePatternSettings : IEquatable<BubblePatternSettings>
{
    internal const int MinStrength = 0,
        MaxStrength = 200,
        MinSpeed = 0,
        MaxSpeed = 400,
        MinDensity = 25,
        MaxDensity = 400,
        Authored = 100;

    internal BubblePattern Pattern { get; }
    internal int StrengthPercent { get; }
    internal int SpeedPercent { get; }
    internal int DensityPercent { get; }

    internal BubblePatternSettings(BubblePattern pattern, int strengthPercent, int speedPercent, int densityPercent)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose(
                $"BubblePatternSettings.BubblePatternSettings(pattern={pattern}, strengthPercent={strengthPercent}, " +
                $"speedPercent={speedPercent}, densityPercent={densityPercent})");
        }

        Pattern = pattern;
        StrengthPercent = Math.Max(MinStrength, Math.Min(MaxStrength, strengthPercent));
        SpeedPercent = Math.Max(MinSpeed, Math.Min(MaxSpeed, speedPercent));
        DensityPercent = Math.Max(MinDensity, Math.Min(MaxDensity, densityPercent));
    }

    /// <summary>The game's own bubble: no pattern.</summary>
    internal static BubblePatternSettings Game => new(BubblePattern.GameDefault, Authored, Authored, Authored);

    /// <summary>True when the game's bubble material stays (no pattern chosen).</summary>
    internal bool IsGame => Pattern == BubblePattern.GameDefault;

    /// <summary>True when the bubble is hidden completely (sphere, light and smoke).</summary>
    internal bool IsInvisible => Pattern == BubblePattern.Invisible;

    private const int HashFactor = 31;

    /// <summary>The same values (every part is compared).</summary>
    public bool Equals(BubblePatternSettings other)
    {
        bool equal = Pattern == other.Pattern && StrengthPercent == other.StrengthPercent &&
                     SpeedPercent == other.SpeedPercent && DensityPercent == other.DensityPercent;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubblePatternSettings.Equals", RuleLog.StatusSeconds,
                $"BubblePatternSettings.Equals(other={other}): returns {equal}");
        }

        return equal;
    }

    /// <summary>The same values as another object of this type.</summary>
    public override bool Equals(object obj)
    {
        bool equal = obj is BubblePatternSettings other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubblePatternSettings.Equals", RuleLog.StatusSeconds,
                $"BubblePatternSettings.Equals(obj={obj}): returns {equal}");
        }

        return equal;
    }

    /// <summary>A hash that is the same for the same values.</summary>
    // Stryker disable all : hash mixing - any mix of the compared parts is a valid hash
    public override int GetHashCode()
    {
        unchecked
        {
            int hash = Pattern.GetHashCode();
            hash = (hash * HashFactor) ^ StrengthPercent.GetHashCode();
            hash = (hash * HashFactor) ^ SpeedPercent.GetHashCode();
            hash = (hash * HashFactor) ^ DensityPercent.GetHashCode();
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubblePatternSettings.GetHashCode", RuleLog.StatusSeconds,
                    $"BubblePatternSettings.GetHashCode: returns {hash}");
            }

            return hash;
        }
    }
    // Stryker restore all
}
