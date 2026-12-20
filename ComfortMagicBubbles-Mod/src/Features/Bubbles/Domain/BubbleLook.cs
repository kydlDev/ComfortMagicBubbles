// BubbleLook.cs - The main look settings of one bubble kind (D-011): global per weapon, never per ...

using System;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     The main look settings of one bubble kind (D-011): global per weapon, never per receiving target. Opacity is a
///     percentage of the game's own opacity (100 = unchanged); distortion-free removes the refraction of the bubble;
///     reflection is a percentage of the game's own reflection (the shader's Glossiness, 100 = unchanged, 0 = no light
///     points; Metallic stays the game's, 2026-11-13).
/// </summary>
internal readonly struct BubbleLook : IEquatable<BubbleLook>
{
    internal const int MinOpacity = 0, MaxOpacity = 100;
    internal const int MinReflection = 0, MaxReflection = 100;

    internal int OpacityPercent { get; }
    internal bool DistortionFree { get; }

    /// <summary>How much of the game's own reflection stays, in percent (100 = unchanged).</summary>
    internal int ReflectionPercent { get; }

    /// <summary>
    ///     What the auto-fade rules add on top of the settings right now (D-019); <see cref="BubbleFade.None" />
    ///     without them.
    /// </summary>
    internal BubbleFade Fade { get; }

    /// <summary>
    ///     The pattern the bubble shows (D-028); <see cref="BubblePatternSettings.Game" /> keeps the game's own bubble.
    /// </summary>
    internal BubblePatternSettings Pattern { get; }

    internal BubbleLook(int opacityPercent, bool distortionFree, int reflectionPercent = MaxReflection,
        BubblePatternSettings? pattern = null)
        : this(opacityPercent, distortionFree, reflectionPercent, BubbleFade.None,
            pattern ?? BubblePatternSettings.Game)
    {
    }

    private BubbleLook(int opacityPercent, bool distortionFree, int reflectionPercent, BubbleFade fade,
        BubblePatternSettings pattern)
    {
        Pattern = pattern;
        ReflectionPercent = Math.Max(MinReflection, Math.Min(MaxReflection, reflectionPercent));
        OpacityPercent = Math.Max(MinOpacity, Math.Min(MaxOpacity, opacityPercent));
        DistortionFree = distortionFree;
        Fade = fade;
    }

    /// <summary>The game's own look: full opacity, refraction kept.</summary>
    internal static BubbleLook Game => new(MaxOpacity, false);

    /// <summary>
    ///     The same settings, dimmed by the auto-fade factors (D-019). Expected outcome: a look whose alpha and light
    ///     are scaled by them too.
    /// </summary>
    internal BubbleLook WithFade(BubbleFade fade)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleLook.WithFade", RuleLog.StatusSeconds, $"BubbleLook.WithFade(fade={fade})");
        }

        {
            var withFade = new BubbleLook(OpacityPercent, DistortionFree, ReflectionPercent, fade, Pattern);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleLook.WithFade:61", RuleLog.StatusSeconds,
                    $"BubbleLook.WithFade: returns {withFade} (line 61)");
            }

            return withFade;
        }
    }

    /// <summary>The same look at opacity 0: lights and smoke follow it to nothing (the "Invisible" pattern).</summary>
    internal BubbleLook Hidden()
    {
        // Stryker disable once Block : equivalent - the braces only wrap the log call and the return, nothing else runs
        {
            var hidden = new BubbleLook(MinOpacity, DistortionFree, ReflectionPercent, Fade, Pattern);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleLook.Hidden:68", RuleLog.StatusSeconds,
                    $"BubbleLook.Hidden: returns {hidden} (line 68)");
            }

            return hidden;
        }
    }

    /// <summary>
    ///     The alpha the bubble gets, from the game's own alpha (0..1). Expected outcome: a value between 0 and the
    ///     original.
    /// </summary>
    internal float ScaleAlpha(float originalAlpha)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleLook.ScaleAlpha", RuleLog.StatusSeconds,
                $"BubbleLook.ScaleAlpha(originalAlpha={originalAlpha})");
        }

        {
            float scaleAlpha = originalAlpha * OpacityPercent / MaxOpacity * Fade.Opacity;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleLook.ScaleAlpha:78", RuleLog.StatusSeconds,
                    $"BubbleLook.ScaleAlpha: returns {scaleAlpha} (line 78)");
            }

            return scaleAlpha;
        }
    }

    /// <summary>
    ///     True when the game's default bubble is drawn as clear glass by the mod's own shader (user, 2026-11-14,
    ///     option 2): the game's pattern with Reflection below 100 %. Valheim's bubble shader always draws the sun's
    ///     highlight (it has no switch for it; measured 2026-11-13: lowering its smoothness only spreads the highlight
    ///     into an even haze - the "washed" look, raising it leaves a pin-point), the mod's shader has no light
    ///     highlights at all and scales its reflection with the setting. Expected outcome: false at 100 % (the game's
    ///     own material stays).
    /// </summary>
    internal bool UsesClearGlass => Pattern.IsGame && ReflectionPercent < MaxReflection;

    /// <summary>True while the opacity is the game's own (100 %, no auto-fade): nothing has to be faded.</summary>
    internal bool IsGameOpacity => OpacityPercent == MaxOpacity && Fade.Opacity >= BubbleFade.Full;

    /// <summary>
    ///     The brightness the bubble's light gets, from the game's own intensity (D-016: the light dims with Opacity, 0
    ///     % = no
    ///     light;
    ///     D-019: the auto-fade dims it too, the Night rule only the light). Expected outcome: a value between 0 and
    ///     the original.
    /// </summary>
    internal float ScaleIntensity(float gameIntensity)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleLook.ScaleIntensity", RuleLog.StatusSeconds,
                $"BubbleLook.ScaleIntensity(gameIntensity={gameIntensity})");
        }

        {
            float scaleIntensity = gameIntensity * OpacityPercent / MaxOpacity * Fade.Opacity * Fade.Light;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleLook.ScaleIntensity:104", RuleLog.StatusSeconds,
                    $"BubbleLook.ScaleIntensity: returns {scaleIntensity} (line 104)");
            }

            return scaleIntensity;
        }
    }

    private const int HashFactor = 31;

    /// <summary>The same values (every part is compared).</summary>
    public bool Equals(BubbleLook other)
    {
        bool part1 = OpacityPercent == other.OpacityPercent && DistortionFree == other.DistortionFree &&
                     ReflectionPercent == other.ReflectionPercent;
        bool part2 = Fade.Equals(other.Fade) && Pattern.Equals(other.Pattern);
        bool equal = part1 && part2;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleLook.Equals", RuleLog.StatusSeconds,
                $"BubbleLook.Equals(other={other}): returns {equal}");
        }

        return equal;
    }

    /// <summary>The same values as another object of this type.</summary>
    public override bool Equals(object obj)
    {
        bool equal = obj is BubbleLook other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleLook.Equals", RuleLog.StatusSeconds, $"BubbleLook.Equals(obj={obj}): returns {equal}");
        }

        return equal;
    }

    /// <summary>A hash that is the same for the same values.</summary>
    // Stryker disable all : hash mixing - any mix of the compared parts is a valid hash
    public override int GetHashCode()
    {
        unchecked
        {
            int hash = OpacityPercent.GetHashCode();
            hash = (hash * HashFactor) ^ DistortionFree.GetHashCode();
            hash = (hash * HashFactor) ^ ReflectionPercent.GetHashCode();
            hash = (hash * HashFactor) ^ Fade.GetHashCode();
            hash = (hash * HashFactor) ^ Pattern.GetHashCode();
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleLook.GetHashCode", RuleLog.StatusSeconds,
                    $"BubbleLook.GetHashCode: returns {hash}");
            }

            return hash;
        }
    }
    // Stryker restore all
}
