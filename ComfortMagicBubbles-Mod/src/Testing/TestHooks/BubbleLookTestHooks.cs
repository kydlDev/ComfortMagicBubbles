using System.Globalization;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>
/// DrakesTestLab hooks that look at the bubble ON SCREEN (user, 2026-11-13: "add a test for how 0 % reflection looks"). The game camera is
/// rendered into a small texture and the pixels inside the bubble's circle are measured, so the test sees what a player sees - not only the
/// material values (bubble-reflection reads those).
/// </summary>
internal static class BubbleLookTestHooks
{
    const int ShotWidth = 480;
    static float _baseWhiteness = -1f, _baseLuma = -1f;

    /// <summary>
    /// How "milky" the bubble looks: the mean of min(R, G, B) over the pixels inside the bubble's circle on screen (0 = no white at all,
    /// 1 = pure white; a bubble washed out by its white base colour scores high). mark "base" stores the value; mark "vs" returns how much
    /// whiter it is now than the stored base (negative = less white). Expected outcome: a number with three decimals, or a reason.
    /// </summary>
    [TestHook("ComfortMagicBubbles.bubble.whiteness")]
    static string Whiteness(string who, string effect, string mark)
    {
        var sphere = BubbleTestHooks.FindSphere(who, effect, out var problem);
        if (sphere == null) return problem;
        var camera = Camera.main;
        if (camera == null) return BubbleTestHooks.Reason("no main camera");
        if (!Measure(camera, sphere, out var whiteness, out var pixels, out var why, out var mean)) return BubbleTestHooks.Reason(why);

        var culture = CultureInfo.InvariantCulture;
        if (mark == "base")
        {
            _baseWhiteness = whiteness;
            _baseLuma = Luma(mean);
            ModLog.Info($"BubbleLookTestHooks: whiteness base {whiteness:0.000} over {pixels} pixel(s)");
            return whiteness.ToString("0.000", culture);
        }
        if (_baseWhiteness < 0f) return BubbleTestHooks.Reason("no base measured (call with mark \"base\" first)");
        var rise = whiteness - _baseWhiteness;
        ModLog.Info($"BubbleLookTestHooks: whiteness {whiteness:0.000} vs base {_baseWhiteness:0.000} = {rise:+0.000;-0.000} over {pixels} pixel(s)");
        return rise.ToString("0.000", culture);
    }

    /// <summary>
    /// How much darker the bubble looks now than at the stored base (call bubble.whiteness with mark "base" first): base luminance - luminance now,
    /// over the pixels inside the bubble's circle (0..1; the dark-red glass of 2026-11-14, tint 0.85, was 0.197 darker than the game's look).
    /// Expected outcome: a number with three decimals, or a reason.
    /// </summary>
    [TestHook("ComfortMagicBubbles.bubble.dimming")]
    static string Dimming(string who, string effect)
    {
        var sphere = BubbleTestHooks.FindSphere(who, effect, out var problem);
        if (sphere == null) return problem;
        var camera = Camera.main;
        if (camera == null) return BubbleTestHooks.Reason("no main camera");
        if (_baseLuma < 0f) return BubbleTestHooks.Reason("no base measured (call bubble.whiteness with mark \"base\" first)");
        if (!Measure(camera, sphere, out _, out var pixels, out var why, out var mean)) return BubbleTestHooks.Reason(why);
        var drop = _baseLuma - Luma(mean);
        ModLog.Info($"BubbleLookTestHooks: luminance {Luma(mean):0.000} vs base {_baseLuma:0.000} = {drop:+0.000;-0.000} darker over {pixels} pixel(s)");
        return drop.ToString("0.000", CultureInfo.InvariantCulture);
    }

    static float Luma(Color c) => (0.2126f * c.r) + (0.7152f * c.g) + (0.0722f * c.b);

    /// <summary>
    /// The average colour inside the bubble's circle on screen, "R,G,B" (0..255), to compare a look with the game's (the clear glass must not be
    /// much darker or redder than the game's bubble). Expected outcome: "r,g,b" or a reason.
    /// </summary>
    [TestHook("ComfortMagicBubbles.bubble.meanColour")]
    static string MeanColour(string who, string effect)
    {
        var sphere = BubbleTestHooks.FindSphere(who, effect, out var problem);
        if (sphere == null) return problem;
        var camera = Camera.main;
        if (camera == null) return BubbleTestHooks.Reason("no main camera");
        if (!Measure(camera, sphere, out _, out var pixels, out var why, out var mean)) return BubbleTestHooks.Reason(why);
        var text = $"{Mathf.RoundToInt(mean.r * 255f)},{Mathf.RoundToInt(mean.g * 255f)},{Mathf.RoundToInt(mean.b * 255f)}";
        ModLog.Info($"BubbleLookTestHooks: mean colour {text} over {pixels} pixel(s)");
        return text;
    }

    /// <summary>
    /// Writes the sphere material's _Metallic straight away (bypassing the mod) - ONLY for the negative test that puts the old "milky" behaviour
    /// back (Metallic scaled to 0). The next restyle of the bubble writes the mod's value again. Expected outcome: "metallic N.NN".
    /// </summary>
    [TestHook("ComfortMagicBubbles.bubble.forceMetallic")]
    static string ForceMetallic(string who, string effect, double value)
    {
        var sphere = BubbleTestHooks.FindSphere(who, effect, out var problem);
        if (sphere == null) return problem;
        var material = sphere.sharedMaterial;
        if (material == null || !material.HasProperty("_Metallic")) return BubbleTestHooks.Reason("sphere material has no _Metallic");
        material.SetFloat("_Metallic", (float)value);
        return "metallic " + material.GetFloat("_Metallic").ToString("0.00", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Probe for look experiments: writes a float of the sphere material straight away (bypassing the mod; the next restyle writes the mod's
    /// values again). Expected outcome: "prop = N.NNN" or a reason.
    /// </summary>
    [TestHook("ComfortMagicBubbles.bubble.setFloat")]
    static string SetFloat(string who, string effect, string prop, double value)
    {
        var sphere = BubbleTestHooks.FindSphere(who, effect, out var problem);
        if (sphere == null) return problem;
        var material = sphere.sharedMaterial;
        if (material == null || !material.HasProperty(prop)) return BubbleTestHooks.Reason($"sphere material has no {prop}");
        material.SetFloat(prop, (float)value);
        return prop + " = " + material.GetFloat(prop).ToString("0.000", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Probe for look experiments: switches a shader keyword of the sphere material on / off and lists the keywords the shader knows.
    /// Expected outcome: "known [..] on [..]".
    /// </summary>
    [TestHook("ComfortMagicBubbles.bubble.keyword")]
    static string Keyword(string who, string effect, string keyword, bool on)
    {
        var sphere = BubbleTestHooks.FindSphere(who, effect, out var problem);
        if (sphere == null) return problem;
        var material = sphere.sharedMaterial;
        if (material == null) return BubbleTestHooks.Reason("sphere has no material");
        if (!string.IsNullOrEmpty(keyword)) { if (on) material.EnableKeyword(keyword); else material.DisableKeyword(keyword); }
        var known = string.Join(" ", material.shader.keywordSpace.keywordNames);
        var text = $"known [{known}] on [{string.Join(" ", material.shaderKeywords)}]";
        ModLog.Info("BubbleLookTestHooks: " + text);
        return text;
    }

    /// Renders the camera into a small texture and averages min(R, G, B) inside the bubble's circle. Expected outcome: true with at least 50 pixels.
    static bool Measure(Camera camera, MeshRenderer sphere, out float whiteness, out int pixels, out string why, out Color mean)
    {
        whiteness = 0f; pixels = 0; why = null; mean = Color.black;
        int w = ShotWidth, h = Mathf.Max(1, Mathf.RoundToInt(ShotWidth * (float)Screen.height / Mathf.Max(1, Screen.width)));
        var bounds = sphere.bounds;
        var centre = camera.WorldToViewportPoint(bounds.center);
        var edge = camera.WorldToViewportPoint(bounds.center + camera.transform.right * bounds.extents.x);
        if (centre.z <= 0f) { why = "the bubble is behind the camera"; return false; }
        float cx = centre.x * w, cy = centre.y * h, radius = Mathf.Abs(edge.x - centre.x) * w * 0.9f;   // 90 %: leave the rim out

        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
        var target = camera.targetTexture;
        var active = RenderTexture.active;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        try
        {
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            tex.Apply(false);
        }
        finally
        {
            camera.targetTexture = target;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
        }

        double sum = 0, sr = 0, sg = 0, sb = 0;
        var colours = tex.GetPixels32();
        Object.Destroy(tex);
        for (int y = Mathf.Max(0, (int)(cy - radius)); y < Mathf.Min(h, (int)(cy + radius) + 1); y++)
        {
            for (int x = Mathf.Max(0, (int)(cx - radius)); x < Mathf.Min(w, (int)(cx + radius) + 1); x++)
            {
                float dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy > radius * radius) continue;
                var c = colours[y * w + x];
                sum += Mathf.Min(c.r, Mathf.Min(c.g, c.b)) / 255f;
                sr += c.r / 255f; sg += c.g / 255f; sb += c.b / 255f;
                pixels++;
            }
        }
        if (pixels < 50) { why = $"only {pixels} pixel(s) of the bubble on screen (radius {radius:0.0} px)"; return false; }
        whiteness = (float)(sum / pixels);
        mean = new Color((float)(sr / pixels), (float)(sg / pixels), (float)(sb / pixels));
        return true;
    }
}
