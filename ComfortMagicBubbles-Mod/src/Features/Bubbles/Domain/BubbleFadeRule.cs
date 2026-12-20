// BubbleFadeRule.cs - One auto-fade rule as the player set it: switched on or off, and how far it dims ...

using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     One auto-fade rule as the player set it: switched on or off, and how far it dims ("fade to" in percent of the
///     configured look).
/// </summary>
internal readonly struct BubbleFadeRule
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
        // Stryker disable once Equality : equivalent - at the limit itself both comparisons give the same value
        FadeToPercent = fadeToPercent < MinPercent ? MinPercent :
            fadeToPercent > MaxPercent ? MaxPercent : fadeToPercent;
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
}
