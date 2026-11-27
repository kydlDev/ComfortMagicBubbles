using System.Collections.Generic;
using BepInEx.Configuration;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Core;
using KydlCore.Common;

namespace ComfortMagicBubbles.Configuration;

/// <summary>The main settings (D-011): one "Appearance" section per bubble kind (weapon), the same for every wearer. Read live, so a change applies at once.</summary>
internal sealed class BubbleLookSettings
{
    readonly Dictionary<BubbleKind, ConfigEntry<int>> _opacity = new Dictionary<BubbleKind, ConfigEntry<int>>();
    readonly Dictionary<BubbleKind, ConfigEntry<bool>> _distortionFree = new Dictionary<BubbleKind, ConfigEntry<bool>>();
    readonly Dictionary<BubbleKind, ConfigEntry<bool>> _reflection = new Dictionary<BubbleKind, ConfigEntry<bool>>();
    readonly Dictionary<BubbleKind, ConfigEntry<BubblePattern>> _pattern = new Dictionary<BubbleKind, ConfigEntry<BubblePattern>>();
    readonly Dictionary<BubbleKind, ConfigEntry<int>> _strength = new Dictionary<BubbleKind, ConfigEntry<int>>();
    readonly Dictionary<BubbleKind, ConfigEntry<int>> _speed = new Dictionary<BubbleKind, ConfigEntry<int>>();
    readonly Dictionary<BubbleKind, ConfigEntry<int>> _density = new Dictionary<BubbleKind, ConfigEntry<int>>();

    /// <summary>True when every kind has its Appearance entries.</summary>
    internal bool Bound => _opacity.Count == System.Enum.GetValues(typeof(BubbleKind)).Length && _opacity.Count == _reflection.Count && _opacity.Count == _pattern.Count;

    /// <summary>
    /// Binds the Appearance section of one kind. Called per kind right before its colour rows are bound, so the sections of a kind follow each
    /// other in the config menus (user, 2026-11-16). Expected outcome: the kind has its entries.
    /// </summary>
    internal bool BindKind(ConfigFile config, BubbleKind kind)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"BubbleLookSettings.BindKind(config={config}, kind={kind})");
        {
            var section = BubbleSections.AppearanceOf(kind);
            var what = $"the {BubbleLabels.Kind(kind)} bubble";
            _opacity[kind] = config.Bind(section, "Opacity", BubbleLook.MaxOpacity, new ConfigDescription(
                $"How opaque {what} is, in percent of the game's own opacity. 100 = unchanged, 0 = invisible. Applies to every wearer (you, other players, tamed animals) and to every colour.",
                new AcceptableValueRange<int>(BubbleLook.MinOpacity, BubbleLook.MaxOpacity)));
            _distortionFree[kind] = config.Bind(section, "Distortion-free", false,
                $"ON: {what} no longer bends the view behind it (no refraction). OFF: the game's own appearance. Applies to every wearer and every colour.");
            _reflection[kind] = config.Bind(section, BubbleSections.ReflectionKey, true,
                $"ON: {what} keeps the game's own shine (the reflection of the surroundings and the light highlights). OFF: it is drawn as clear glass without highlights, and a pattern loses its sky reflection. Applies to every wearer and every colour.");
            _pattern[kind] = config.Bind(section, "Pattern", BubblePattern.GameDefault,
                $"The pattern drawn on {what}. GameDefault keeps the game's own bubble. The pattern uses your colour rows, opacity, reflection and distortion-free setting. Applies to every wearer.");
            _strength[kind] = config.Bind(section, "Pattern strength", BubblePatternSettings.Authored, new ConfigDescription(
                "How bright the pattern is, in percent of its authored brightness. 100 = as authored, 0 = no pattern (rim only).",
                new AcceptableValueRange<int>(BubblePatternSettings.MinStrength, BubblePatternSettings.MaxStrength)));
            _speed[kind] = config.Bind(section, "Pattern speed", BubblePatternSettings.Authored, new ConfigDescription(
                "How fast the pattern moves, in percent of its authored speed. 100 = as authored, 0 = standing still.",
                new AcceptableValueRange<int>(BubblePatternSettings.MinSpeed, BubblePatternSettings.MaxSpeed)));
            _density[kind] = config.Bind(section, "Pattern density", BubblePatternSettings.Authored, new ConfigDescription(
                "How large the pattern motifs are, in percent of the authored size. Higher = larger and fewer, lower = smaller and more.",
                new AcceptableValueRange<int>(BubblePatternSettings.MinDensity, BubblePatternSettings.MaxDensity)));
        }

        { var returnedAt53 = _opacity.ContainsKey(kind) && _reflection.ContainsKey(kind) && _pattern.ContainsKey(kind); if (RuleLog.IsOn()) ModLog.Verbose($"BubbleLookSettings.BindKind: returns {returnedAt53} (line 53)"); return returnedAt53; }
    }

    /// <summary>The opacity entry of a kind (the hub writes it). Null for an unbound kind.</summary>
    internal ConfigEntry<int> OpacityEntry(BubbleKind kind) => _opacity.TryGetValue(kind, out var entry) ? entry : null;

    /// <summary>The distortion-free entry of a kind (the hub writes it). Null for an unbound kind.</summary>
    internal ConfigEntry<bool> DistortionFreeEntry(BubbleKind kind) => _distortionFree.TryGetValue(kind, out var entry) ? entry : null;

    /// <summary>The reflection entry of a kind (the hub writes it). Null for an unbound kind.</summary>
    internal ConfigEntry<bool> ReflectionEntry(BubbleKind kind) => _reflection.TryGetValue(kind, out var entry) ? entry : null;

    /// <summary>The pattern entry of a kind (the hub writes it). Null for an unbound kind.</summary>
    internal ConfigEntry<BubblePattern> PatternEntry(BubbleKind kind) => _pattern.TryGetValue(kind, out var entry) ? entry : null;

    /// <summary>The pattern strength entry of a kind. Null for an unbound kind.</summary>
    internal ConfigEntry<int> StrengthEntry(BubbleKind kind) => _strength.TryGetValue(kind, out var entry) ? entry : null;

    /// <summary>The pattern speed entry of a kind. Null for an unbound kind.</summary>
    internal ConfigEntry<int> SpeedEntry(BubbleKind kind) => _speed.TryGetValue(kind, out var entry) ? entry : null;

    /// <summary>The pattern density entry of a kind. Null for an unbound kind.</summary>
    internal ConfigEntry<int> DensityEntry(BubbleKind kind) => _density.TryGetValue(kind, out var entry) ? entry : null;

    /// <summary>The look of a kind (the game's look for an unbound kind).</summary>
    internal BubbleLook Get(BubbleKind kind) =>
        _opacity.TryGetValue(kind, out var opacity)
            ? new BubbleLook(opacity.Value, _distortionFree[kind].Value, _reflection[kind].Value ? BubbleLook.MaxReflection : BubbleLook.MinReflection,
                new BubblePatternSettings(_pattern[kind].Value, _strength[kind].Value, _speed[kind].Value, _density[kind].Value))
            : BubbleLook.Game;
}
