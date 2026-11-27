using System;
using System.Globalization;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>A colour as three ints 0..255 (user rule: colours are R / G / B 0..255). Out-of-range input is clamped.</summary>
internal readonly struct BubbleRgb : IEquatable<BubbleRgb>
{
    internal const int Min = 0, Max = 255;
    const int HexDigits = 6;
    internal static readonly BubbleRgb White = new BubbleRgb(Max, Max, Max);

    internal int R { get; }
    internal int G { get; }
    internal int B { get; }

    internal BubbleRgb(int r, int g, int b)
    {
        if (RuleLog.IsOn()) RuleLog.Every("BubbleRgb.BubbleRgb", 2d, $"BubbleRgb.BubbleRgb(r={r}, g={g}, b={b})");
        R = Clamp(r);
        G = Clamp(g);
        B = Clamp(b);
    }

    /// <summary>Parses "#RRGGBB" or "RRGGBB". Expected outcome: true and <paramref name="color"/> set; false (white) for anything else.</summary>
    internal static bool TryParseHex(string text, out BubbleRgb color)
    {
        if (RuleLog.IsOn()) RuleLog.Every("BubbleRgb.TryParseHex", 2d, $"BubbleRgb.TryParseHex(text={text})");
        color = White;
        var digits = text?.Trim().TrimStart('#');
        var value = 0;
        var parsed = digits != null && digits.Length == HexDigits
            && int.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out value);
        if (parsed)
        {
            // Stryker disable once Bitwise : equivalent - value has at most 24 bits and is never negative, so >> and >>> give the same
            color = new BubbleRgb((value >> 16) & 0xFF, (value >> 8) & 0xFF, value & 0xFF);
        }

        { var returnedAt41 = parsed; if (RuleLog.IsOn()) RuleLog.Every("BubbleRgb.TryParseHex:41", 2d, $"BubbleRgb.TryParseHex: returns {returnedAt41} (line 41)"); return returnedAt41; }
    }

    /// <summary>The colour as "#RRGGBB" (upper case).</summary>
    internal string ToHex() => $"#{R:X2}{G:X2}{B:X2}";

    public bool Equals(BubbleRgb other) => R == other.R && G == other.G && B == other.B;

    public override bool Equals(object obj) => obj is BubbleRgb other && Equals(other);

    public override int GetHashCode() => (R << 16) | (G << 8) | B;

    public override string ToString() => ToHex();

    // Stryker disable once Equality : equivalent - at the limit itself both comparisons give the same value
    static int Clamp(int value) => value < Min ? Min : value > Max ? Max : value;
}
