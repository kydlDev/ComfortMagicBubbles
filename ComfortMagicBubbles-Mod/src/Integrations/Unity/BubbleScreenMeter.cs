// BubbleScreenMeter.cs - Looks at a bubble ON SCREEN: renders the game camera into a small texture and measures ...

using ComfortMagicBubbles.Core;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Integrations.Unity;

/// <summary>
///     Looks at a bubble ON SCREEN: renders the game camera into a small texture and measures the pixels inside the
///     bubble's circle. Used by the glass guard (StyledBubble) and by the DrakesTestLab hooks, so the mod and the tests
///     see the same numbers.
/// </summary>
internal static class BubbleScreenMeter
{
    private const int Number50 = 50;
    private const float Number2552 = 255f;

    private const float Number255 = 255f;

    /// <summary>
    ///     Renders the camera into a texture of <paramref name="width" /> pixels and averages min(R, G, B)
    ///     ("whiteness", 0..1) and the colour inside the bubble's circle (90 % of its radius: the rim is left out).
    ///     Expected outcome: true with at least 50 pixels, else false and the reason.
    /// </summary>
    internal static bool Measure(Camera camera, MeshRenderer sphere, int width, out float whiteness, out int pixels,
        out string why, out Color mean)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleScreenMeter.Measure", RuleLog.StatusSeconds,
                $"BubbleScreenMeter.Measure(sphere={sphere.name}, width={width})");
        }

        whiteness = 0f;
        pixels = 0;
        why = null;
        mean = Color.black;
        int w = width, h = Mathf.Max(1, Mathf.RoundToInt(width * (float)Screen.height / Mathf.Max(1, Screen.width)));
        Bounds bounds = sphere.bounds;
        Vector3 centre = camera.WorldToViewportPoint(bounds.center);
        Vector3 edge = camera.WorldToViewportPoint(bounds.center + camera.transform.right * bounds.extents.x);
        if (centre.z <= 0f)
        {
            why = "the bubble is behind the camera";
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleScreenMeter.Measure:22", RuleLog.StatusSeconds,
                    $"BubbleScreenMeter.Measure: returns false ({why}, depth {centre.z})");
            }

            return false;
        }

        float cx = centre.x * w, cy = centre.y * h, radius = Mathf.Abs(edge.x - centre.x) * w * 0.9f;

        double sum = 0, sr = 0, sg = 0, sb = 0;
        Color32[] colours = ReadScreen(camera, w, h);
        for (int y = Mathf.Max(0, (int)(cy - radius)); y < Mathf.Min(h, (int)(cy + radius) + 1); y++)
        {
            for (int x = Mathf.Max(0, (int)(cx - radius)); x < Mathf.Min(w, (int)(cx + radius) + 1); x++)
            {
                float dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy > radius * radius)
                {
                    continue;
                }

                Color32 c = colours[y * w + x];
                sum += Mathf.Min(c.r, Mathf.Min(c.g, c.b)) / Number255;
                sr += c.r / Number255;
                sg += c.g / Number2552;
                sb += c.b / Number2552;
                pixels++;
            }
        }

        if (pixels < Number50)
        {
            why = $"only {pixels} pixel(s) of the bubble on screen (radius {radius:0.0} px)";
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleScreenMeter.Measure:59", RuleLog.StatusSeconds,
                    $"BubbleScreenMeter.Measure: returns false ({why})");
            }

            return false;
        }

        whiteness = (float)(sum / pixels);
        mean = new Color((float)(sr / pixels), (float)(sg / pixels), (float)(sb / pixels));
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleScreenMeter.Measure:62", RuleLog.StatusSeconds,
                $"BubbleScreenMeter.Measure: returns true, whiteness {whiteness:0.000} over {pixels} pixel(s), " +
                $"mean {mean}");
        }

        return true;
    }

    /// The camera rendered into a temporary texture of w x h pixels, read back (the camera's own target is restored).
    private static Color32[] ReadScreen(Camera camera, int w, int h)
    {
        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
        RenderTexture target = camera.targetTexture;
        RenderTexture active = RenderTexture.active;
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

        Color32[] colours = tex.GetPixels32();
        Object.Destroy(tex);
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleScreenMeter.ReadScreen", RuleLog.StatusSeconds,
                $"BubbleScreenMeter.ReadScreen({w} x {h}): returns {colours.Length} pixel(s)");
        }

        return colours;
    }
}
