using System;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
/// The main look settings of one bubble kind (D-011): global per weapon, never per receiving target. Opacity is a percentage of the game's own
/// opacity (100 = unchanged); distortion-free removes the refraction of the bubble.
/// </summary>
internal readonly struct BubbleLook
{
    internal const int MinOpacity = 0, MaxOpacity = 100;

    internal int OpacityPercent { get; }
    internal bool DistortionFree { get; }

    /// <summary>What the auto-fade rules add on top of the settings right now (D-019); <see cref="BubbleFade.None"/> without them.</summary>
    internal BubbleFade Fade { get; }

    internal BubbleLook(int opacityPercent, bool distortionFree)
        : this(opacityPercent, distortionFree, BubbleFade.None)
    {
    }

    BubbleLook(int opacityPercent, bool distortionFree, BubbleFade fade)
    {
        OpacityPercent = Math.Max(MinOpacity, Math.Min(MaxOpacity, opacityPercent));
        DistortionFree = distortionFree;
        Fade = fade;
    }

    /// <summary>The game's own look: full opacity, refraction kept.</summary>
    internal static BubbleLook Game => new BubbleLook(MaxOpacity, false);

    /// <summary>The same settings, dimmed by the auto-fade factors (D-019). Expected outcome: a look whose alpha and light are scaled by them too.</summary>
    internal BubbleLook WithFade(BubbleFade fade) => new BubbleLook(OpacityPercent, DistortionFree, fade);

    /// <summary>The alpha the bubble gets, from the game's own alpha (0..1). Expected outcome: a value between 0 and the original.</summary>
    internal float ScaleAlpha(float originalAlpha) => originalAlpha * OpacityPercent / MaxOpacity * Fade.Opacity;

    /// <summary>True while the opacity is the game's own (100 %, no auto-fade): nothing has to be faded.</summary>
    internal bool IsGameOpacity => OpacityPercent == MaxOpacity && Fade.Opacity >= BubbleFade.Full;

    /// <summary>
    /// The brightness the bubble's light gets, from the game's own intensity (D-016: the light dims with Opacity, 0 % = no light;
    /// D-019: the auto-fade dims it too, the Night rule only the light). Expected outcome: a value between 0 and the original.
    /// </summary>
    internal float ScaleIntensity(float gameIntensity) => gameIntensity * OpacityPercent / MaxOpacity * Fade.Opacity * Fade.Light;
}
