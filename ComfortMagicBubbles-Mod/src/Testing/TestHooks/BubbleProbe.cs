using HarmonyLib;
using UnityEngine;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>
/// Reads a bubble the way a test needs it: finds the Sphere of the bubble a status effect spawned on a character and turns its material into a
/// short text. Shared by the player hooks and the creature hooks, so both read the same thing. Read-only: it never changes a bubble.
/// </summary>
internal static class BubbleProbe
{
    internal const string NoEffect = "none", NoSphere = "no sphere";
    const string SphereName = "Sphere";
    const float FullByte = 255f, FullPercent = 100f;
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly AccessTools.FieldRef<StatusEffect, GameObject[]> Instances =
        AccessTools.FieldRefAccess<StatusEffect, GameObject[]>("m_startEffectInstances");

    /// <summary>
    /// The Sphere renderer of the bubble that <paramref name="effect"/> spawned on <paramref name="wearer"/>. Expected outcome: the renderer;
    /// null with <paramref name="problem"/> = "none" (the effect is not on the wearer) or "no sphere" (the effect has no bubble with a Sphere).
    /// </summary>
    internal static MeshRenderer SphereOf(Character wearer, string effect, out string problem)
    {
        var statusEffect = wearer.GetSEMan().GetStatusEffect(effect.GetStableHashCode());
        var instances = statusEffect != null ? Instances(statusEffect) : null;
        MeshRenderer found = null;
        if (instances != null)
        {
            foreach (var bubble in instances)
            {
                found = found != null ? found : SphereIn(bubble);
            }
        }

        problem = found != null ? null : statusEffect == null ? NoEffect : NoSphere;
        return found;
    }

    /// <summary>The Sphere renderer of one bubble object; null when the object is gone or has none.</summary>
    internal static MeshRenderer SphereIn(GameObject bubble)
    {
        var sphere = bubble != null ? bubble.transform.Find(SphereName) : null;
        return sphere != null ? sphere.GetComponent<MeshRenderer>() : null;
    }

    /// <summary>Colour and opacity of a bubble as "#RRGGBB/NN" (NN = the _Color alpha in whole percent), or "no sphere".</summary>
    internal static string Look(MeshRenderer sphere)
    {
        var material = sphere != null ? sphere.sharedMaterial : null;
        var readable = material != null && material.HasProperty(ColorId);
        var colour = readable ? material.GetColor(ColorId) : Color.clear;
        return readable
            ? $"#{Mathf.RoundToInt(colour.r * FullByte):X2}{Mathf.RoundToInt(colour.g * FullByte):X2}{Mathf.RoundToInt(colour.b * FullByte):X2}/{Mathf.RoundToInt(colour.a * FullPercent)}"
            : NoSphere;
    }
}
