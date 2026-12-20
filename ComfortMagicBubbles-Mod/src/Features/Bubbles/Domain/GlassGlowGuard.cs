// GlassGlowGuard.cs - The rules that keep the clear glass (the game's bubble below 100 % reflection) from ...

using System;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     The rules that keep the clear glass (the game's bubble below 100 % reflection) from looking milky (user,
///     2026-11-30). The "rise" is how much whiter the glass looks on screen than the game's own bubble in the same
///     scene (mean of min(R,G,B) inside the bubble, 0..1). The glass starts at its normal glow; when the rise reaches
///     <see cref="Early" /> the glow is lowered one small step, at <see cref="Limit" /> or more it is lowered to the
///     hard level at least, and further steps follow until the rise is back under <see cref="Target" />. Levels only go
///     down while the bubble stays (measured 2026-11-30 in the arena: glow 0.3 = -0.05 whiteness and 0.003 dimming, 0.2
///     = -0.065 and 0.030, 0.1
///     = -0.12 and 0.034;
///     the colour stays within 8 to 25 of the game's red).
/// </summary>
internal static class GlassGlowGuard
{
    private const int Number2 = 2;

    /// <summary>The rise the adjustments aim for (less is fine).</summary>
    internal const float Target = 0.02f;

    /// <summary>The rise that triggers the first, small adjustment.</summary>
    internal const float Early = 0.025f;

    /// <summary>The rise that is too much (the test's error value): hard adjustments.</summary>
    internal const float Limit = 0.03f;

    /// <summary>The last level (the lowest glow).</summary>
    internal const int MaxLevel = 3;

    /// <summary>Seconds between two checks while the rise is above the target and a lower level is left.</summary>
    internal const float FastSeconds = 0.5f;

    /// <summary>Seconds between two checks otherwise.</summary>
    internal const float SlowSeconds = 2f;

    private static readonly float[] Glows = { 0.4f, 0.3f, 0.2f, 0.1f };

    /// <summary>
    ///     The shader's _GlassGlow of a level (0 = normal). Expected outcome: 0.4 at level 0 down to 0.1 at
    ///     <see cref="MaxLevel" />.
    /// </summary>
    internal static float GlowOf(int level)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("GlassGlowGuard.GlowOf", RuleLog.StatusSeconds, $"GlassGlowGuard.GlowOf(level={level})");
        }

        {
            float glowOf = Glows[Math.Max(0, Math.Min(MaxLevel, level))];
            if (RuleLog.IsOn())
            {
                RuleLog.Every("GlassGlowGuard.GlowOf:46", RuleLog.StatusSeconds,
                    $"GlassGlowGuard.GlowOf: returns {glowOf} (line 46)");
            }

            return glowOf;
        }
    }

    /// <summary>
    ///     The level to use after a rise was measured at <paramref name="level" />. Expected outcome: the same or a
    ///     higher level, never above <see cref="MaxLevel" />.
    /// </summary>
    internal static int NextLevel(float rise, int level)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("GlassGlowGuard.NextLevel", RuleLog.StatusSeconds,
                $"GlassGlowGuard.NextLevel(rise={rise}, level={level})");
        }

        {
            int nextLevelFrom = NextLevelFrom(rise, Math.Max(0, Math.Min(MaxLevel, level)));
            if (RuleLog.IsOn())
            {
                RuleLog.Every("GlassGlowGuard.NextLevel:56", RuleLog.StatusSeconds,
                    $"GlassGlowGuard.NextLevel: returns {nextLevelFrom} (line 56)");
            }

            return nextLevelFrom;
        }
    }

    private static int NextLevelFrom(float rise, int level)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("GlassGlowGuard.NextLevelFrom", RuleLog.StatusSeconds,
                $"GlassGlowGuard.NextLevelFrom(rise={rise}, level={level})");
        }

        int next = level;
        if (rise >= Early)
        {
            next = Math.Min(Number2, level + 1);
        }

        if (rise >= Limit)
        {
            next = Math.Min(MaxLevel, Math.Max(level + 1, Number2));
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Every("GlassGlowGuard.NextLevelFrom:return", RuleLog.StatusSeconds,
                $"GlassGlowGuard.NextLevelFrom: rise={rise}, level={level}, returns {next}");
        }

        return next;
    }

    /// <summary>
    ///     Seconds until the next check. Expected outcome: <see cref="FastSeconds" /> while the rise is above the
    ///     target and a lower level is left, else <see cref="SlowSeconds" />.
    /// </summary>
    internal static float CheckSeconds(float rise, int level)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("GlassGlowGuard.CheckSeconds", RuleLog.StatusSeconds,
                $"GlassGlowGuard.CheckSeconds(rise={rise}, level={level})");
        }

        {
            float checkSeconds = rise >= Target && level < MaxLevel ? FastSeconds : SlowSeconds;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("GlassGlowGuard.CheckSeconds:73", RuleLog.StatusSeconds,
                    $"GlassGlowGuard.CheckSeconds: returns {checkSeconds} (line 73)");
            }

            return checkSeconds;
        }
    }
}
