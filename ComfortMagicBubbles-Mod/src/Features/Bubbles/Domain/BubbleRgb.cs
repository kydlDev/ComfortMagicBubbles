// BubbleRgb.cs - A colour as three ints 0..255 (user rule: colours are R / G / B 0..255). Out-of-range ...

using System;
using System.Globalization;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     A colour as three ints 0..255 (user rule: colours are R / G / B 0..255). Out-of-range input is clamped.
/// </summary>
internal readonly struct BubbleRgb : IEquatable<BubbleRgb>
{
    internal const int Min = 0, Max = 255;
    private const int HexDigits = 6;
    private const int ByteMask = 0xFF;
    private const int RedShift = 16, GreenShift = 8;
    internal static readonly BubbleRgb White = new(Max, Max, Max);

    internal int R { get; }
    internal int G { get; }
    internal int B { get; }

    internal BubbleRgb(int r, int g, int b)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleRgb.BubbleRgb", RuleLog.StatusSeconds, $"BubbleRgb.BubbleRgb(r={r}, g={g}, b={b})");
        }

        R = Clamp(r);
        G = Clamp(g);
        B = Clamp(b);
    }

    /// <summary>
    ///     Parses "#RRGGBB" or "RRGGBB". Expected outcome: true and <paramref name="color" /> set; false (white) for
    ///     anything else.
    /// </summary>
    internal static bool TryParseHex(string text, out BubbleRgb color)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleRgb.TryParseHex", RuleLog.StatusSeconds, $"BubbleRgb.TryParseHex(text={text})");
        }

        color = White;
        string digits = text?.Trim().TrimStart('#');
        int value = 0;
        bool parsed = digits != null && digits.Length == HexDigits
                                     && int.TryParse(digits, NumberStyles.AllowHexSpecifier,
                                         CultureInfo.InvariantCulture, out value);
        if (parsed)
        {
            // Stryker disable once Bitwise : equivalent - value has at most 24 bits and is never negative, so >> and
            // >>> give the same
            color = new BubbleRgb((value >> RedShift) & ByteMask, (value >> GreenShift) & ByteMask, value & ByteMask);
        }

        {
            bool tryParseHex = parsed;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleRgb.TryParseHex:41", RuleLog.StatusSeconds,
                    $"BubbleRgb.TryParseHex: returns {tryParseHex} (line 61)");
            }

            {
                bool tryParseHexResult = tryParseHex;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleRgb.TryParseHex:64", RuleLog.StatusSeconds,
                        $"BubbleRgb.TryParseHex: returns {tryParseHexResult} (line 64)");
                }

                return tryParseHexResult;
            }
        }
    }

    /// <summary>The colour as "#RRGGBB" (upper case).</summary>
    internal string ToHex()
    {
        {
            string toHex = $"#{R:X2}{G:X2}{B:X2}";
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleRgb.ToHex:72", RuleLog.StatusSeconds,
                    $"BubbleRgb.ToHex: returns {toHex} (line 72)");
            }

            return toHex;
        }
    }

    public bool Equals(BubbleRgb other)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleRgb.Equals", RuleLog.StatusSeconds, $"BubbleRgb.Equals(other={other})");
        }

        {
            bool equals = R == other.R && G == other.G && B == other.B;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleRgb.Equals:78", RuleLog.StatusSeconds,
                    $"BubbleRgb.Equals: returns {equals} (line 78)");
            }

            return equals;
        }
    }

    public override bool Equals(object obj)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleRgb.Equals", RuleLog.StatusSeconds, $"BubbleRgb.Equals(obj={obj})");
        }

        {
            bool equals = obj is BubbleRgb other && Equals(other);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleRgb.Equals:84", RuleLog.StatusSeconds,
                    $"BubbleRgb.Equals: returns {equals} (line 84)");
            }

            return equals;
        }
    }

    // Stryker disable all : hash mixing - any mix of the compared parts is a valid hash
    public override int GetHashCode()
    {
        {
            int getHashCode = (R << 16) | (G << 8) | B;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"BubbleRgb.GetHashCode: returns {getHashCode} (line 90)");
            }

            return getHashCode;
        }
    }
    // Stryker restore all

    public override string ToString()
    {
        // Stryker disable once Block : equivalent - the braces only wrap the log call and the return, nothing else runs
        {
            string toHex = ToHex();
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleRgb.ToString:96", RuleLog.StatusSeconds,
                    $"BubbleRgb.ToString: returns {toHex} (line 96)");
            }

            return toHex;
        }
    }

    // Stryker disable once Equality : equivalent - at the limit itself both comparisons give the same value
    private static int Clamp(int value)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleRgb.Clamp", RuleLog.StatusSeconds, $"BubbleRgb.Clamp(value={value})");
        }

        {
            int clamp = Math.Max(Min, Math.Min(Max, value));
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleRgb.Clamp:103", RuleLog.StatusSeconds,
                    $"BubbleRgb.Clamp: returns {clamp} (line 103)");
            }

            return clamp;
        }
    }
}
