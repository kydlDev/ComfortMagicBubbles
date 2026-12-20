// PatternShader.cs - The pattern shader (D-028): taken from the mod's AssetBundle, which the plugin loads ...

using ComfortMagicBubbles.Bootstrap;
using ComfortMagicBubbles.Core;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Integrations.Unity;

/// <summary>
///     The pattern shader (D-028): taken from the mod's AssetBundle, which the plugin loads once from the DLL (Unity
///     refuses to load a bundle twice). When the bundle or the shader is missing or the graphics card cannot run it,
///     <see cref="Available" /> is false and every bubble keeps the game's own look - the mod never breaks a bubble for
///     a pattern.
/// </summary>
internal static class PatternShader
{
    private const string ShaderName = "ComfortMagicBubbles/Pattern";

    private static Shader _shader;
    private static bool _tried;

    /// <summary>The pattern shader, or null when it could not be loaded (the first call looks for it).</summary>
    internal static Shader Shader
    {
        get
        {
            if (!_tried)
            {
                Load();
            }

            return _shader;
        }
    }

    /// <summary>
    ///     True when the pattern shader is loaded and the graphics card supports it. Expected outcome: false means
    ///     "keep the game's bubble".
    /// </summary>
    internal static bool Available => Shader != null;

    private static void Load()
    {
        AssetBundle bundle = Plugin.Bundle;
        if (bundle == null)
        {
            // Not cached as "tried": the plugin may not have loaded the bundle yet when something asks very early.
            ModLog.Warn(
                $"PatternShader: the plugin has no AssetBundle (not embedded in the DLL, or Unity could not read it) " +
                $"- patterns are unavailable, bubbles keep the game's look (bundle={bundle != null}).");
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose("PatternShader.Load: returns (line 50) - bundle=" + (bundle != null));
                }

                return;
            }
        }

        _tried = true;
        foreach (Shader candidate in bundle.LoadAllAssets<Shader>())
        {
            if (candidate != null && candidate.name == ShaderName)
            {
                _shader = candidate;
            }
        }

        if (_shader != null && !_shader.isSupported)
        {
            ModLog.Warn(
                $"PatternShader: '{ShaderName}' is not supported by this graphics card - patterns are unavailable.");
            _shader = null;
        }

        ModLog.State("pattern shader", "not loaded", _shader != null ? "loaded" : "unavailable",
            $"bundle assets {bundle.GetAllAssetNames().Length}, shader '{ShaderName}'");
    }
}
