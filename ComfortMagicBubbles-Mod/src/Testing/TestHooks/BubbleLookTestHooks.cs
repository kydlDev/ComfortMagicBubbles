// BubbleLookTestHooks.cs - DrakesTestLab hooks that look at the bubble ON SCREEN (user, 2026-11-13: "add a test ...

using System.Globalization;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Integrations.Unity;
using ComfortMagicBubbles.Integrations.Valheim;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks that look at the bubble ON SCREEN (user, 2026-11-13: "add a test for how 0 % reflection
///     looks"). The game camera is rendered into a small texture and the pixels inside the bubble's circle are
///     measured, so the test sees what a player sees - not only the material values (bubble-reflection reads those).
/// </summary>
internal static class BubbleLookTestHooks
{
    private const float Number0p0722 = 0.0722f;
    private const float LumaRed = 0.2126f, LumaGreen = 0.7152f;

    private const int ShotWidth = 480;
    private static float _baseWhiteness = -1f, _baseLuma = -1f;

    /// <summary>
    ///     How "milky" the bubble looks: the mean of min(R, G, B) over the pixels inside the bubble's circle on screen
    ///     (0 = no white at all, 1 = pure white; a bubble washed out by its white base colour scores high). mark "base"
    ///     stores the value; mark "vs" returns how much whiter it is now than the stored base (negative = less white).
    ///     Expected outcome: a number with three decimals, or a reason.
    /// </summary>
    [TestHook("ComfortMagicBubbles.bubble.whiteness")]
    private static string Whiteness(string who, string effect, string mark)
    {
        MeshRenderer sphere = BubbleTestHooks.FindSphere(who, effect, out string problem);
        if (sphere == null)
        {
            return problem;
        }

        Camera camera = Camera.main;
        if (camera == null)
        {
            return BubbleTestHooks.Reason("no main camera");
        }

        if (!BubbleScreenMeter.Measure(camera, sphere, ShotWidth, out float whiteness, out int pixels, out string why,
                out Color mean))
        {
            return BubbleTestHooks.Reason(why);
        }

        CultureInfo culture = CultureInfo.InvariantCulture;
        if (mark == "base")
        {
            _baseWhiteness = whiteness;
            _baseLuma = Luma(mean);
            ModLog.Info($"BubbleLookTestHooks: whiteness base {whiteness:0.000} over {pixels} pixel(s)");
            return whiteness.ToString("0.000", culture);
        }

        if (_baseWhiteness < 0f)
        {
            return BubbleTestHooks.Reason("no base measured (call with mark \"base\" first)");
        }

        float rise = whiteness - _baseWhiteness;
        ModLog.Info(
            $"BubbleLookTestHooks: whiteness {whiteness:0.000} vs base {_baseWhiteness:0.000} = {rise:+0.000;-0.000} " +
            $"over {pixels} pixel(s)");
        return rise.ToString("0.000", culture);
    }

    /// <summary>
    ///     How much darker the bubble looks now than at the stored base (call bubble.whiteness with mark "base" first):
    ///     base luminance - luminance now, over the pixels inside the bubble's circle (0..1; the dark-red glass of
    ///     2026-11-14, tint 0.85, was 0.197 darker than the game's look). Expected outcome: a number with three
    ///     decimals, or a reason.
    /// </summary>
    [TestHook("ComfortMagicBubbles.bubble.dimming")]
    private static string Dimming(string who, string effect)
    {
        MeshRenderer sphere = BubbleTestHooks.FindSphere(who, effect, out string problem);
        if (sphere == null)
        {
            return problem;
        }

        Camera camera = Camera.main;
        if (camera == null)
        {
            return BubbleTestHooks.Reason("no main camera");
        }

        if (_baseLuma < 0f)
        {
            return BubbleTestHooks.Reason("no base measured (call bubble.whiteness with mark \"base\" first)");
        }

        if (!BubbleScreenMeter.Measure(camera, sphere, ShotWidth, out _, out int pixels, out string why,
                out Color mean))
        {
            return BubbleTestHooks.Reason(why);
        }

        float drop = _baseLuma - Luma(mean);
        ModLog.Info(
            $"BubbleLookTestHooks: luminance {Luma(mean):0.000} vs base {_baseLuma:0.000} = {drop:+0.000;-0.000} " +
            $"darker over {pixels} pixel(s)");
        return drop.ToString("0.000", CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     The settle check of the glass guard: "settled" when the glass is at most <paramref name="max" /> whiter than
    ///     the stored base (call bubble.whiteness with mark "base" first), else "high". The test waits for it, the
    ///     mod's guard lowers the glow meanwhile.
    /// </summary>
    [TestHook("ComfortMagicBubbles.bubble.glassSettled")]
    private static string GlassSettled(string who, string effect, double max)
    {
        MeshRenderer sphere = BubbleTestHooks.FindSphere(who, effect, out string problem);
        if (sphere == null)
        {
            return problem;
        }

        Camera camera = Camera.main;
        if (camera == null)
        {
            return BubbleTestHooks.Reason("no main camera");
        }

        if (_baseWhiteness < 0f)
        {
            return BubbleTestHooks.Reason("no base measured (call bubble.whiteness with mark \"base\" first)");
        }

        if (!BubbleScreenMeter.Measure(camera, sphere, ShotWidth, out float whiteness, out _, out string why, out _))
        {
            return BubbleTestHooks.Reason(why);
        }

        float rise = whiteness - _baseWhiteness;
        ModLog.Info(
            $"BubbleLookTestHooks: glass rise {rise:+0.000;-0.000} (limit {max:0.000}), guard {GlassState(sphere)}");
        return rise <= max ? "settled" : "high";
    }

    /// <summary>
    ///     The glass guard's state on the bubble: "level N glow G". Expected outcome: that text, or a reason.
    /// </summary>
    [TestHook("ComfortMagicBubbles.bubble.glassLevel")]
    private static string GlassLevel(string who, string effect)
    {
        MeshRenderer sphere = BubbleTestHooks.FindSphere(who, effect, out string problem);
        return sphere == null ? problem : GlassState(sphere);
    }

    private static string GlassState(MeshRenderer sphere)
    {
        StyledBubble bubble = sphere.GetComponentInParent<StyledBubble>();
        return bubble == null
            ? "no styled bubble"
            : $"level {bubble.GlassLevel} " +
              $"glow {GlassGlowGuard.GlowOf(bubble.GlassLevel).ToString("0.00", CultureInfo.InvariantCulture)}";
    }

    private static float Luma(Color c)
    {
        return LumaRed * c.r + LumaGreen * c.g + Number0p0722 * c.b;
    }

    /// <summary>
    ///     The average colour inside the bubble's circle on screen, "R,G,B" (0..255), to compare a look with the game's
    ///     (the clear glass must not be much darker or redder than the game's bubble). Expected outcome: "r,g,b" or a
    ///     reason.
    /// </summary>
    [TestHook("ComfortMagicBubbles.bubble.meanColour")]
    private static string MeanColour(string who, string effect)
    {
        MeshRenderer sphere = BubbleTestHooks.FindSphere(who, effect, out string problem);
        if (sphere == null)
        {
            return problem;
        }

        Camera camera = Camera.main;
        if (camera == null)
        {
            return BubbleTestHooks.Reason("no main camera");
        }

        if (!BubbleScreenMeter.Measure(camera, sphere, ShotWidth, out _, out int pixels, out string why,
                out Color mean))
        {
            return BubbleTestHooks.Reason(why);
        }

        string text =
            $"{Mathf.RoundToInt(mean.r * 255f)},{Mathf.RoundToInt(mean.g * 255f)},{Mathf.RoundToInt(mean.b * 255f)}";
        ModLog.Info($"BubbleLookTestHooks: mean colour {text} over {pixels} pixel(s)");
        return text;
    }

    /// <summary>
    ///     Writes the sphere material's _Metallic straight away (bypassing the mod) - ONLY for the negative test that
    ///     puts the old "milky" behaviour back (Metallic scaled to 0). The next restyle of the bubble writes the mod's
    ///     value again. Expected outcome: "metallic N.NN".
    /// </summary>
    [TestHook("ComfortMagicBubbles.bubble.forceMetallic")]
    private static string ForceMetallic(string who, string effect, double value)
    {
        MeshRenderer sphere = BubbleTestHooks.FindSphere(who, effect, out string problem);
        if (sphere == null)
        {
            return problem;
        }

        Material material = sphere.sharedMaterial;
        if (material == null || !material.HasProperty("_Metallic"))
        {
            return BubbleTestHooks.Reason("sphere material has no _Metallic");
        }

        material.SetFloat("_Metallic", (float)value);
        return "metallic " + material.GetFloat("_Metallic").ToString("0.00", CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     Probe for look experiments: writes a float of the sphere material straight away (bypassing the mod; the next
    ///     restyle writes the mod's values again). Expected outcome: "prop = N.NNN" or a reason.
    /// </summary>
    [TestHook("ComfortMagicBubbles.bubble.setFloat")]
    private static string SetFloat(string who, string effect, string prop, double value)
    {
        MeshRenderer sphere = BubbleTestHooks.FindSphere(who, effect, out string problem);
        if (sphere == null)
        {
            return problem;
        }

        Material material = sphere.sharedMaterial;
        if (material == null || !material.HasProperty(prop))
        {
            return BubbleTestHooks.Reason($"sphere material has no {prop}");
        }

        material.SetFloat(prop, (float)value);
        return prop + " = " + material.GetFloat(prop).ToString("0.000", CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     Probe for look experiments: switches a shader keyword of the sphere material on / off and lists the keywords
    ///     the shader knows. Expected outcome: "known [..] on [..]".
    /// </summary>
    [TestHook("ComfortMagicBubbles.bubble.keyword")]
    private static string Keyword(string who, string effect, string keyword, bool on)
    {
        MeshRenderer sphere = BubbleTestHooks.FindSphere(who, effect, out string problem);
        if (sphere == null)
        {
            return problem;
        }

        Material material = sphere.sharedMaterial;
        if (material == null)
        {
            return BubbleTestHooks.Reason("sphere has no material");
        }

        if (!string.IsNullOrEmpty(keyword))
        {
            if (on)
            {
                material.EnableKeyword(keyword);
            }
            else
            {
                material.DisableKeyword(keyword);
            }
        }

        string known = string.Join(" ", material.shader.keywordSpace.keywordNames);
        string text = $"known [{known}] on [{string.Join(" ", material.shaderKeywords)}]";
        ModLog.Info("BubbleLookTestHooks: " + text);
        return text;
    }
}
