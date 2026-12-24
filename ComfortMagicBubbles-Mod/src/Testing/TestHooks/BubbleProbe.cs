// BubbleProbe.cs - Reads a bubble the way a test needs it: finds the Sphere of the bubble a status effect ...

using ComfortMagicBubbles.Integrations.Valheim;
using HarmonyLib;
using UnityEngine;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>
///     Reads a bubble the way a test needs it: finds the Sphere of the bubble a status effect spawned on a character
///     and turns its material into a short text. Shared by the player hooks and the creature hooks, so both read the
///     same thing. Read-only: it never changes a bubble.
/// </summary>
internal static class BubbleProbe
{
    // The item level of a real staff: with level 0 the shield has no time to live at all, which no player can have.
    internal const int StaffLevel = 1;

    internal const string NoEffect = "none", NoSphere = "no sphere", NoLight = "no light", NoSmoke = "no smoke";
    private const string SphereName = "Sphere";
    private const float FullByte = 255f, FullPercent = 100f;
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int PatternOpacityId = Shader.PropertyToID("_Opacity");

    private static readonly AccessTools.FieldRef<StatusEffect, GameObject[]> Instances =
        AccessTools.FieldRefAccess<StatusEffect, GameObject[]>("m_startEffectInstances");

    /// <summary>
    ///     The Sphere renderer of the bubble that <paramref name="effect" /> spawned on <paramref name="wearer" />.
    ///     Expected outcome: the renderer; null with <paramref name="problem" /> = "none" (the effect is not on the
    ///     wearer) or "no sphere" (the effect has no bubble with a Sphere).
    /// </summary>
    internal static MeshRenderer SphereOf(Character wearer, string effect, out string problem)
    {
        StatusEffect statusEffect = wearer.GetSEMan().GetStatusEffect(effect.GetStableHashCode());
        GameObject[] instances = statusEffect != null ? Instances(statusEffect) : null;
        MeshRenderer found = null;
        if (instances != null)
        {
            foreach (GameObject bubble in instances)
            {
                found = found != null ? found : SphereIn(bubble);
            }
        }

        problem = null;
        if (found == null)
        {
            problem = statusEffect == null ? NoEffect : NoSphere;
        }

        return found;
    }

    /// <summary>The Sphere renderer of one bubble object; null when the object is gone or has none.</summary>
    internal static MeshRenderer SphereIn(GameObject bubble)
    {
        Transform sphere = bubble != null ? bubble.transform.Find(SphereName) : null;
        return sphere != null ? sphere.GetComponent<MeshRenderer>() : null;
    }

    /// <summary>
    ///     Colour and steady brightness of the bubble's first light as "#RRGGBB/NN" (NN = brightness x 100; the game's
    ///     lights are 100 or 200), read the way the mod sets it
    ///     (<see cref="Integrations.Valheim.BubbleLights.BaseIntensity" />: Light.intensity itself flickers). "no
    ///     light" without one.
    /// </summary>
    internal static string LightOf(MeshRenderer sphere)
    {
        Light light = sphere != null ? sphere.transform.parent.GetComponentInChildren<Light>(true) : null;
        return light != null
            ? $"{Hex(light.color)}/{Mathf.RoundToInt(BubbleLights.BaseIntensity(light) * FullPercent)}"
            : NoLight;
    }

    /// <summary>
    ///     Start colour and opacity that NEW smoke particles of the bubble get, as "#RRGGBB/NN" (NN = alpha in whole
    ///     percent), from the first particle system that is switched on. "no smoke" when the bubble shows none (Staff
    ///     of Shield has only switched-off ones, Frost Orbs has none).
    /// </summary>
    internal static string SmokeOf(MeshRenderer sphere)
    {
        ParticleSystem shown = null;
        ParticleSystem[] systems = sphere != null
            ? sphere.transform.parent.GetComponentsInChildren<ParticleSystem>(false)
            : new ParticleSystem[0];
        foreach (ParticleSystem system in systems)
        {
            shown = shown != null ? shown : system;
        }

        Color colour = shown != null ? BubbleSmoke.StartColour(shown) : Color.clear;
        return shown != null ? $"{Hex(colour)}/{Mathf.RoundToInt(colour.a * FullPercent)}" : NoSmoke;
    }

    private static string Hex(Color colour)
    {
        return "#" + Mathf.RoundToInt(colour.r * FullByte).ToString("X2") +
               Mathf.RoundToInt(colour.g * FullByte).ToString("X2") +
               Mathf.RoundToInt(colour.b * FullByte).ToString("X2");
    }

    /// <summary>
    ///     Colour and opacity of a bubble as "#RRGGBB/NN" (NN = the _Color alpha in whole percent; for a pattern bubble
    ///     the shader's _Opacity), or "no sphere".
    /// </summary>
    internal static string Look(MeshRenderer sphere)
    {
        Material material = sphere != null ? sphere.sharedMaterial : null;
        bool readable = material != null && material.HasProperty(ColorId);
        Color colour = readable ? material.GetColor(ColorId) : Color.clear;
        if (readable && material.HasProperty(PatternOpacityId))
        {
            colour.a = material.GetFloat(PatternOpacityId);
        }

        return readable ? $"{Hex(colour)}/{Mathf.RoundToInt(colour.a * FullPercent)}" : NoSphere;
    }
}
