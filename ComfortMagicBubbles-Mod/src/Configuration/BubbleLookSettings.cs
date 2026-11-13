using System.Collections.Generic;
using BepInEx.Configuration;
using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.Configuration;

/// <summary>The main look settings (D-011): one section per bubble kind (weapon), the same for every wearer. Read live, so a change applies at once.</summary>
internal sealed class BubbleLookSettings
{
    readonly Dictionary<BubbleKind, ConfigEntry<int>> _opacity = new Dictionary<BubbleKind, ConfigEntry<int>>();
    readonly Dictionary<BubbleKind, ConfigEntry<bool>> _distortionFree = new Dictionary<BubbleKind, ConfigEntry<bool>>();
    readonly Dictionary<BubbleKind, ConfigEntry<int>> _reflection = new Dictionary<BubbleKind, ConfigEntry<int>>();

    /// <summary>Binds the look section of every kind. Expected outcome: every kind has both entries.</summary>
    internal bool Bind(ConfigFile config)
    {
        foreach (BubbleKind kind in System.Enum.GetValues(typeof(BubbleKind)))
        {
            var section = $"{BubbleLabels.Kind(kind)} - Look";
            var what = $"the {BubbleLabels.Kind(kind)} bubble";
            _opacity[kind] = config.Bind(section, "Opacity", BubbleLook.MaxOpacity, new ConfigDescription(
                $"How opaque {what} is, in percent of the game's own opacity. 100 = unchanged, 0 = invisible. Applies to every wearer (you, other players, tamed animals) and to every colour.",
                new AcceptableValueRange<int>(BubbleLook.MinOpacity, BubbleLook.MaxOpacity)));
            _distortionFree[kind] = config.Bind(section, "Distortion-free", false,
                $"ON: {what} no longer bends the view behind it (no refraction). OFF: the game's own look. Applies to every wearer and every colour.");
            _reflection[kind] = config.Bind(section, "Reflection", BubbleLook.MaxReflection, new ConfigDescription(
                $"How much of the game's own shine (reflection of the surroundings) {what} keeps, in percent. 100 = unchanged, 0 = no reflection. Applies to every wearer and every colour.",
                new AcceptableValueRange<int>(BubbleLook.MinReflection, BubbleLook.MaxReflection)));
        }
        return _opacity.Count == _distortionFree.Count && _opacity.Count == _reflection.Count && _opacity.Count > 0;
    }

    /// <summary>The opacity entry of a kind (the hub writes it). Null for an unbound kind.</summary>
    internal ConfigEntry<int> OpacityEntry(BubbleKind kind) => _opacity.TryGetValue(kind, out var entry) ? entry : null;

    /// <summary>The distortion-free entry of a kind (the hub writes it). Null for an unbound kind.</summary>
    internal ConfigEntry<bool> DistortionFreeEntry(BubbleKind kind) => _distortionFree.TryGetValue(kind, out var entry) ? entry : null;

    /// <summary>The reflection entry of a kind (the hub writes it). Null for an unbound kind.</summary>
    internal ConfigEntry<int> ReflectionEntry(BubbleKind kind) => _reflection.TryGetValue(kind, out var entry) ? entry : null;

    /// <summary>The look of a kind (the game's look for an unbound kind).</summary>
    internal BubbleLook Get(BubbleKind kind) =>
        _opacity.TryGetValue(kind, out var opacity) ? new BubbleLook(opacity.Value, _distortionFree[kind].Value, _reflection[kind].Value) : BubbleLook.Game;
}
