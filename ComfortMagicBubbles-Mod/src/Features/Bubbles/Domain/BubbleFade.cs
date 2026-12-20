// BubbleFade.cs - How much the auto-fade rules dim one bubble right now (D-019): two factors between 0 ...

using System;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     How much the auto-fade rules dim one bubble right now (D-019): two factors between 0 and 1 that multiply the
///     configured look. <see cref="Opacity" /> dims the whole bubble (shell, light, smoke); <see cref="Light" /> dims
///     the light on top of that (no rule uses it since 2026-11-16: Night dims the whole bubble). 1 = not dimmed. Stored
///     as the amount taken away, so an unset value (default) means "not dimmed", never "invisible".
/// </summary>
internal readonly struct BubbleFade : IEquatable<BubbleFade>
{
    internal const float Full = 1f, Gone = 0f;

    /// <summary>Nothing is dimmed.</summary>
    internal static readonly BubbleFade None = new(Full, Full);

    private readonly float _opacityLoss;
    private readonly float _lightLoss;

    /// <summary>Factors outside 0..1 are clamped.</summary>
    internal BubbleFade(float opacity, float light)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFade.BubbleFade", RuleLog.StatusSeconds,
                $"BubbleFade.BubbleFade(opacity={opacity}, light={light})");
        }

        _opacityLoss = Full - Clamp(opacity);
        _lightLoss = Full - Clamp(light);
    }

    /// <summary>Factor for the whole bubble: shell, light and smoke.</summary>
    internal float Opacity => Full - _opacityLoss;

    /// <summary>Extra factor for the light only.</summary>
    internal float Light => Full - _lightLoss;

    public bool Equals(BubbleFade other)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFade.Equals", RuleLog.StatusSeconds, $"BubbleFade.Equals(other={other})");
        }

        {
            bool compareTo = _opacityLoss.CompareTo(other._opacityLoss) == 0 &&
                             _lightLoss.CompareTo(other._lightLoss) == 0;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleFade.Equals:43", RuleLog.StatusSeconds,
                    $"BubbleFade.Equals: returns {compareTo} (line 43)");
            }

            return compareTo;
        }
    }

    public override bool Equals(object obj)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFade.Equals", RuleLog.StatusSeconds, $"BubbleFade.Equals(obj={obj})");
        }

        {
            bool equals = obj is BubbleFade other && Equals(other);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleFade.Equals:49", RuleLog.StatusSeconds,
                    $"BubbleFade.Equals: returns {equals} (line 49)");
            }

            return equals;
        }
    }

    // Stryker disable once all : only "equal fades hash equal" matters, not the number Stryker disable all : hash
    // mixing - any mix of the compared parts is a valid hash
    public override int GetHashCode()
    {
        {
            int getHashCode = (_opacityLoss.GetHashCode() * 397) ^ _lightLoss.GetHashCode();
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"BubbleFade.GetHashCode: returns {getHashCode} (line 56)");
            }

            return getHashCode;
        }
    }
    // Stryker restore all

    public override string ToString()
    {
        // Stryker disable once Block : equivalent - the braces only wrap the log call and the return, nothing else runs
        {
            string invariant = FormattableString.Invariant($"opacity x{Opacity:0.00}, light x{Light:0.00}");
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleFade.ToString:62", RuleLog.StatusSeconds,
                    $"BubbleFade.ToString: returns {invariant} (line 62)");
            }

            return invariant;
        }
    }

    // Stryker disable once Equality : equivalent - at the limit itself both comparisons give the same value
    internal static float Clamp(float factor)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFade.Clamp", RuleLog.StatusSeconds, $"BubbleFade.Clamp(factor={factor})");
        }

        {
            float clamp = Math.Max(Gone, Math.Min(Full, factor));
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleFade.Clamp:69", RuleLog.StatusSeconds,
                    $"BubbleFade.Clamp: returns {clamp} (line 69)");
            }

            return clamp;
        }
    }
}
