using System;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
/// The main look settings of one bubble kind (D-011): global per weapon, never per receiving target. Opacity is a percentage of the game's own
/// opacity (100 = unchanged); distortion-free removes the refraction of the bubble; reflection is a percentage of the game's own reflection (the shader's Glossiness, 100 = unchanged, 0 = no light points; Metallic stays the game's, 2026-11-13).
/// </summary>
internal readonly struct BubbleLook
{
    internal const int MinOpacity = 0, MaxOpacity = 100;
    internal const int MinReflection = 0, MaxReflection = 100;

    internal int OpacityPercent { get; }
    internal bool DistortionFree { get; }

    /// <summary>How much of the game's own reflection stays, in percent (100 = unchanged).</summary>
    internal int ReflectionPercent { get; }

    /// <summary>What the auto-fade rules add on top of the settings right now (D-019); <see cref="BubbleFade.None"/> without them.</summary>
    internal BubbleFade Fade { get; }

    /// <summary>The pattern the bubble shows (D-028); <see cref="BubblePatternSettings.Game"/> keeps the game's own bubble.</summary>
    internal BubblePatternSettings Pattern { get; }

    internal BubbleLook(int opacityPercent, bool distortionFree, int reflectionPercent = MaxReflection, BubblePatternSettings? pattern = null)
        : this(opacityPercent, distortionFree, reflectionPercent, BubbleFade.None, pattern ?? BubblePatternSettings.Game)
    {
    }

    BubbleLook(int opacityPercent, bool distortionFree, int reflectionPercent, BubbleFade fade, BubblePatternSettings pattern)
    {
        Pattern = pattern;
        ReflectionPercent = Math.Max(MinReflection, Math.Min(MaxReflection, reflectionPercent));
        OpacityPercent = Math.Max(MinOpacity, Math.Min(MaxOpacity, opacityPercent));
        DistortionFree = distortionFree;
        Fade = fade;
    }

    /// <summary>The game's own look: full opacity, refraction kept.</summary>
    internal static BubbleLook Game => new BubbleLook(MaxOpacity, false);

    /// <summary>The same settings, dimmed by the auto-fade factors (D-019). Expected outcome: a look whose alpha and light are scaled by them too.</summary>
    internal BubbleLook WithFade(BubbleFade fade) => new BubbleLook(OpacityPercent, DistortionFree, ReflectionPercent, fade, Pattern);

    /// <summary>The same look at opacity 0: lights and smoke follow it to nothing (the "Invisible" pattern).</summary>
    internal BubbleLook Hidden() => new BubbleLook(MinOpacity, DistortionFree, ReflectionPercent, Fade, Pattern);

    /// <summary>The alpha the bubble gets, from the game's own alpha (0..1). Expected outcome: a value between 0 and the original.</summary>
    internal float ScaleAlpha(float originalAlpha) => originalAlpha * OpacityPercent / MaxOpacity * Fade.Opacity;

    /// <summary>
    /// The Glossiness (smoothness) the game's bubble shader gets: the game's own value at 100 %, rising to 1 (mirror-smooth) at 0 %.
    /// Measured in game 2026-11-13 (zz-look-experiment, whiteness inside the bubble vs the game's look): smoothness 1 is the clearest (-0.036)
    /// with only a pin-point highlight; LOWERING it fills the bubble with an even haze (0.4: +0.082, 0: +0.036 / +0.052) - the "washed" look.
    /// Expected outcome: a value between the game's own value and 1.
    /// </summary>
    internal float ClearGlossiness(float gameValue)
    {
        var game = Math.Max(0f, Math.Min(1f, gameValue));
        return game + ((1f - game) * (MaxReflection - ReflectionPercent) / MaxReflection);
    }

    /// <summary>True while the opacity is the game's own (100 %, no auto-fade): nothing has to be faded.</summary>
    internal bool IsGameOpacity => OpacityPercent == MaxOpacity && Fade.Opacity >= BubbleFade.Full;

    /// <summary>
    /// The brightness the bubble's light gets, from the game's own intensity (D-016: the light dims with Opacity, 0 % = no light;
    /// D-019: the auto-fade dims it too, the Night rule only the light). Expected outcome: a value between 0 and the original.
    /// </summary>
    internal float ScaleIntensity(float gameIntensity) => gameIntensity * OpacityPercent / MaxOpacity * Fade.Opacity * Fade.Light;
}
