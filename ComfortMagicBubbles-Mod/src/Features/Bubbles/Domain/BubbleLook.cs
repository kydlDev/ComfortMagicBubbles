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

    internal BubbleLook(int opacityPercent, bool distortionFree)
    {
        OpacityPercent = Math.Max(MinOpacity, Math.Min(MaxOpacity, opacityPercent));
        DistortionFree = distortionFree;
    }

    /// <summary>The game's own look: full opacity, refraction kept.</summary>
    internal static BubbleLook Game => new BubbleLook(MaxOpacity, false);

    /// <summary>The alpha the bubble gets, from the game's own alpha (0..1). Expected outcome: a value between 0 and the original.</summary>
    internal float ScaleAlpha(float originalAlpha) => originalAlpha * OpacityPercent / MaxOpacity;

    /// <summary>True while the opacity is the game's own (100 %): nothing has to be faded.</summary>
    internal bool IsGameOpacity => OpacityPercent == MaxOpacity;

    /// <summary>
    /// The brightness the bubble's light gets, from the game's own intensity (D-016: the light dims with Opacity, 0 % = no light).
    /// Expected outcome: a value between 0 and the original.
    /// </summary>
    internal float ScaleIntensity(float gameIntensity) => gameIntensity * OpacityPercent / MaxOpacity;
}
