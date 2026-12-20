// BubbleFadeRule.cs - One auto-fade rule as the player set it: switched on or off, and how far it dims ...

using System;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     One auto-fade rule as the player set it: switched on or off, and how far it dims ("fade to" in percent of the
///     configured look).
/// </summary>
internal readonly struct BubbleFadeRule : IEquatable<BubbleFadeRule>
{
    internal const int MinPercent = 0, MaxPercent = 100;

    /// <summary>The value every rule starts with (user, 2026-11-13).</summary>
    internal const int DefaultFadeToPercent = 30;

    internal bool On { get; }
    internal int FadeToPercent { get; }

    /// <summary>A percentage outside 0..100 is clamped.</summary>
    internal BubbleFadeRule(bool on, int fadeToPercent)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFadeRule.BubbleFadeRule", RuleLog.StatusSeconds,
                $"BubbleFadeRule.BubbleFadeRule(on={on}, fadeToPercent={fadeToPercent})");
        }

        On = on;
        FadeToPercent = Math.Max(MinPercent, Math.Min(MaxPercent, fadeToPercent));
    }

    /// <summary>The factor (0..1) this rule dims to.</summary>
    internal float FadeTo => (float)FadeToPercent / MaxPercent;

    /// <summary>
    ///     The factor this rule asks for: its "fade to" while it is on and its situation applies, otherwise 1 (not
    ///     dimmed).
    /// </summary>
    internal float When(bool applies)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFadeRule.When", RuleLog.StatusSeconds, $"BubbleFadeRule.When(applies={applies})");
        }

        {
            float when = On && applies ? FadeTo : BubbleFade.Full;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleFadeRule.When:44", RuleLog.StatusSeconds,
                    $"BubbleFadeRule.When: returns {when} (line 44)");
            }

            return when;
        }
    }

    private const int HashFactor = 31;

    /// <summary>The same values (every part is compared).</summary>
    public bool Equals(BubbleFadeRule other)
    {
        bool equal = On == other.On && FadeToPercent == other.FadeToPercent;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFadeRule.Equals", RuleLog.StatusSeconds,
                $"BubbleFadeRule.Equals(other={other}): returns {equal}");
        }

        return equal;
    }

    /// <summary>The same values as another object of this type.</summary>
    public override bool Equals(object obj)
    {
        bool equal = obj is BubbleFadeRule other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFadeRule.Equals", RuleLog.StatusSeconds,
                $"BubbleFadeRule.Equals(obj={obj}): returns {equal}");
        }

        return equal;
    }

    /// <summary>A hash that is the same for the same values.</summary>
    // Stryker disable all : hash mixing - any mix of the compared parts is a valid hash
    public override int GetHashCode()
    {
        unchecked
        {
            int hash = On.GetHashCode();
            hash = (hash * HashFactor) ^ FadeToPercent.GetHashCode();
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleFadeRule.GetHashCode", RuleLog.StatusSeconds,
                    $"BubbleFadeRule.GetHashCode: returns {hash}");
            }

            return hash;
        }
    }
    // Stryker restore all
}
