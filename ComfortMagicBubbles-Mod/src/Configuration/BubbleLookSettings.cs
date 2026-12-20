// BubbleLookSettings.cs - The main settings (D-011): one "Appearance" section per bubble kind (weapon), the same ...

using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using KydlCore.Common;

namespace ComfortMagicBubbles.Configuration;

/// <summary>
///     The main settings (D-011): one "Appearance" section per bubble kind (weapon), the same for every wearer. Read
///     live, so a change applies at once.
/// </summary>
internal sealed class BubbleLookSettings
{
    private readonly Dictionary<BubbleKind, ConfigEntry<int>> _density = new();
    private readonly Dictionary<BubbleKind, ConfigEntry<bool>> _distortionFree = new();
    private readonly Dictionary<BubbleKind, ConfigEntry<int>> _opacity = new();
    private readonly Dictionary<BubbleKind, ConfigEntry<BubblePattern>> _pattern = new();
    private readonly Dictionary<BubbleKind, ConfigEntry<bool>> _reflection = new();
    private readonly Dictionary<BubbleKind, ConfigEntry<int>> _speed = new();
    private readonly Dictionary<BubbleKind, ConfigEntry<int>> _strength = new();

    /// <summary>True when every kind has its Appearance entries.</summary>
    internal bool Bound => _opacity.Count == Enum.GetValues(typeof(BubbleKind)).Length &&
                           _opacity.Count == _reflection.Count && _opacity.Count == _pattern.Count;

    /// <summary>
    ///     Binds the Appearance section of one kind. Called per kind right before its colour rows are bound, so the
    ///     sections of a kind follow each other in the config menus (user, 2026-11-16). Expected outcome: the kind has
    ///     its entries.
    /// </summary>
    internal bool BindKind(ConfigFile config, BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubbleLookSettings.BindKind(config={config}, kind={kind})");
        }

        {
            string section = BubbleSections.AppearanceOf(kind);
            string what = $"the {BubbleLabels.Kind(kind)} bubble";
            _opacity[kind] = config.Bind(section, "Opacity", BubbleLook.MaxOpacity, new ConfigDescription(
                $"How opaque {what} is, in percent of the game's own opacity. 100 = unchanged, 0 = invisible. " +
                $"Applies to every wearer (you, other players, tamed animals) and to every colour.",
                new AcceptableValueRange<int>(BubbleLook.MinOpacity, BubbleLook.MaxOpacity)));
            _distortionFree[kind] = config.Bind(section, "Distortion-free", false,
                $"ON: {what} no longer bends the view behind it (no refraction). OFF: the game's own appearance. " +
                $"Applies to every wearer and every colour.");
            _reflection[kind] = config.Bind(section, BubbleSections.ReflectionKey, true,
                $"ON: {what} keeps the game's own shine (the reflection of the surroundings and the light " +
                $"highlights). OFF: it is drawn as clear glass without highlights, and a pattern loses its sky " +
                $"reflection. Applies to every wearer and every colour.");
            _pattern[kind] = config.Bind(section, "Pattern", BubblePattern.GameDefault,
                $"The pattern drawn on {what}. GameDefault keeps the game's own bubble. The pattern uses your colour " +
                $"rows, opacity, reflection and distortion-free setting. Applies to every wearer.");
            _strength[kind] = config.Bind(section, "Pattern strength", BubblePatternSettings.Authored,
                new ConfigDescription(
                    "How bright the pattern is, in percent of its authored brightness. 100 = as authored, 0 = no " +
                    "pattern (rim only).",
                    new AcceptableValueRange<int>(BubblePatternSettings.MinStrength,
                        BubblePatternSettings.MaxStrength)));
            _speed[kind] = config.Bind(section, "Pattern speed", BubblePatternSettings.Authored, new ConfigDescription(
                "How fast the pattern moves, in percent of its authored speed. 100 = as authored, 0 = standing still.",
                new AcceptableValueRange<int>(BubblePatternSettings.MinSpeed, BubblePatternSettings.MaxSpeed)));
            _density[kind] = config.Bind(section, "Pattern density", BubblePatternSettings.Authored,
                new ConfigDescription(
                    "How large the pattern motifs are, in percent of the authored size. Higher = larger and fewer, " +
                    "lower = smaller and more.",
                    new AcceptableValueRange<int>(BubblePatternSettings.MinDensity, BubblePatternSettings.MaxDensity)));
        }

        {
            bool bindKind = _opacity.ContainsKey(kind) && _reflection.ContainsKey(kind) && _pattern.ContainsKey(kind);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubbleLookSettings.BindKind: returns {bindKind} (line 77)");
            }

            {
                bool bindKindResult = bindKind;
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"BubbleLookSettings.BindKind: returns {bindKindResult} (line 80)");
                }

                return bindKindResult;
            }
        }
    }

    /// <summary>The opacity entry of a kind (the hub writes it). Null for an unbound kind.</summary>
    internal ConfigEntry<int> OpacityEntry(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubbleLookSettings.OpacityEntry(kind={kind})");
        }

        {
            ConfigEntry<int> opacityEntry = _opacity.TryGetValue(kind, out ConfigEntry<int> entry) ? entry : null;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubbleLookSettings.OpacityEntry: returns {opacityEntry} (line 88)");
            }

            return opacityEntry;
        }
    }

    /// <summary>The distortion-free entry of a kind (the hub writes it). Null for an unbound kind.</summary>
    internal ConfigEntry<bool> DistortionFreeEntry(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubbleLookSettings.DistortionFreeEntry(kind={kind})");
        }

        {
            ConfigEntry<bool> distortionFreeEntry =
                _distortionFree.TryGetValue(kind, out ConfigEntry<bool> entry) ? entry : null;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubbleLookSettings.DistortionFreeEntry: returns {distortionFreeEntry} (line 95)");
            }

            return distortionFreeEntry;
        }
    }

    /// <summary>The reflection entry of a kind (the hub writes it). Null for an unbound kind.</summary>
    internal ConfigEntry<bool> ReflectionEntry(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubbleLookSettings.ReflectionEntry(kind={kind})");
        }

        {
            ConfigEntry<bool> reflectionEntry =
                _reflection.TryGetValue(kind, out ConfigEntry<bool> entry) ? entry : null;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubbleLookSettings.ReflectionEntry: returns {reflectionEntry} (line 102)");
            }

            return reflectionEntry;
        }
    }

    /// <summary>The pattern entry of a kind (the hub writes it). Null for an unbound kind.</summary>
    internal ConfigEntry<BubblePattern> PatternEntry(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubbleLookSettings.PatternEntry(kind={kind})");
        }

        {
            ConfigEntry<BubblePattern> patternEntry =
                _pattern.TryGetValue(kind, out ConfigEntry<BubblePattern> entry) ? entry : null;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubbleLookSettings.PatternEntry: returns {patternEntry} (line 109)");
            }

            return patternEntry;
        }
    }

    /// <summary>The pattern strength entry of a kind. Null for an unbound kind.</summary>
    internal ConfigEntry<int> StrengthEntry(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubbleLookSettings.StrengthEntry(kind={kind})");
        }

        {
            ConfigEntry<int> strengthEntry = _strength.TryGetValue(kind, out ConfigEntry<int> entry) ? entry : null;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubbleLookSettings.StrengthEntry: returns {strengthEntry} (line 116)");
            }

            return strengthEntry;
        }
    }

    /// <summary>The pattern speed entry of a kind. Null for an unbound kind.</summary>
    internal ConfigEntry<int> SpeedEntry(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubbleLookSettings.SpeedEntry(kind={kind})");
        }

        {
            ConfigEntry<int> speedEntry = _speed.TryGetValue(kind, out ConfigEntry<int> entry) ? entry : null;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubbleLookSettings.SpeedEntry: returns {speedEntry} (line 123)");
            }

            return speedEntry;
        }
    }

    /// <summary>The pattern density entry of a kind. Null for an unbound kind.</summary>
    internal ConfigEntry<int> DensityEntry(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubbleLookSettings.DensityEntry(kind={kind})");
        }

        {
            ConfigEntry<int> densityEntry = _density.TryGetValue(kind, out ConfigEntry<int> entry) ? entry : null;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubbleLookSettings.DensityEntry: returns {densityEntry} (line 130)");
            }

            return densityEntry;
        }
    }

    /// <summary>The look of a kind (the game's look for an unbound kind).</summary>
    internal BubbleLook Get(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleLookSettings.Get", RuleLog.StatusSeconds, $"BubbleLookSettings.Get(kind={kind})");
        }

        BubbleLook found = BubbleLook.Game;
        if (_opacity.TryGetValue(kind, out ConfigEntry<int> opacity))
        {
            int reflection = _reflection[kind].Value ? BubbleLook.MaxReflection : BubbleLook.MinReflection;
            found = new BubbleLook(opacity.Value, _distortionFree[kind].Value, reflection,
                new BubblePatternSettings(_pattern[kind].Value, _strength[kind].Value, _speed[kind].Value,
                    _density[kind].Value));
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleLookSettings.Get:return", RuleLog.StatusSeconds,
                $"BubbleLookSettings.Get: kind={kind}, returns {found}");
        }

        return found;
    }
}
