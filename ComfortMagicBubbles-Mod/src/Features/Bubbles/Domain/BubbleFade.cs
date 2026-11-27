using System;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
/// How much the auto-fade rules dim one bubble right now (D-019): two factors between 0 and 1 that multiply the configured look.
/// <see cref="Opacity"/> dims the whole bubble (shell, light, smoke); <see cref="Light"/> dims the light on top of that (no rule uses it since 2026-11-16: Night dims the whole bubble).
/// 1 = not dimmed. Stored as the amount taken away, so an unset value (default) means "not dimmed", never "invisible".
/// </summary>
internal readonly struct BubbleFade : IEquatable<BubbleFade>
{
    internal const float Full = 1f, Gone = 0f;

    /// <summary>Nothing is dimmed.</summary>
    internal static readonly BubbleFade None = new BubbleFade(Full, Full);

    readonly float _opacityLoss;
    readonly float _lightLoss;

    /// <summary>Factors outside 0..1 are clamped.</summary>
    internal BubbleFade(float opacity, float light)
    {
        if (RuleLog.IsOn()) RuleLog.Every("BubbleFade.BubbleFade", 2d, $"BubbleFade.BubbleFade(opacity={opacity}, light={light})");
        _opacityLoss = Full - Clamp(opacity);
        _lightLoss = Full - Clamp(light);
    }

    /// <summary>Factor for the whole bubble: shell, light and smoke.</summary>
    internal float Opacity => Full - _opacityLoss;

    /// <summary>Extra factor for the light only.</summary>
    internal float Light => Full - _lightLoss;

    public bool Equals(BubbleFade other) => _opacityLoss.CompareTo(other._opacityLoss) == 0 && _lightLoss.CompareTo(other._lightLoss) == 0;

    public override bool Equals(object obj) => obj is BubbleFade other && Equals(other);

    // Stryker disable once all : only "equal fades hash equal" matters, not the number
    public override int GetHashCode() => (_opacityLoss.GetHashCode() * 397) ^ _lightLoss.GetHashCode();

    public override string ToString() => FormattableString.Invariant($"opacity x{Opacity:0.00}, light x{Light:0.00}");

    // Stryker disable once Equality : equivalent - at the limit itself both comparisons give the same value
    internal static float Clamp(float factor) => factor < Gone ? Gone : factor > Full ? Full : factor;
}
