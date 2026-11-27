using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Integrations.Valheim;

/// <summary>
/// The lights of one bubble (D-016): they take the bubble's colour and dim with the Opacity setting, so a bubble at 0 % leaves no glow on its
/// wearer. Remembers the game's own colour and brightness once and always starts from them.
/// The game's LightFlicker rewrites Light.intensity every frame from its own base value (read in its Awake), so the brightness is set on that
/// base value; a light without a LightFlicker gets it directly.
/// </summary>
internal sealed class BubbleLights
{
    static readonly AccessTools.FieldRef<LightFlicker, float> FlickerBase = AccessTools.FieldRefAccess<LightFlicker, float>("m_baseIntensity");

    readonly Light[] _lights;
    readonly LightFlicker[] _flickers;
    readonly Color[] _gameColors;
    readonly float[] _gameIntensities;

    /// <summary>Reads the game's own values of every light under the bubble (inactive ones too).</summary>
    internal BubbleLights(GameObject bubble)
    {
        _lights = bubble.GetComponentsInChildren<Light>(true);
        _flickers = new LightFlicker[_lights.Length];
        _gameColors = new Color[_lights.Length];
        _gameIntensities = new float[_lights.Length];
        for (var i = 0; i < _lights.Length; i++)
        {
            _flickers[i] = _lights[i].GetComponent<LightFlicker>();
            _gameColors[i] = _lights[i].color;
            _gameIntensities[i] = BaseIntensity(_lights[i]);
            ModLog.Verbose($"BubbleLights: '{bubble.name}' light '{_lights[i].name}': game colour {_gameColors[i]}, game brightness {_gameIntensities[i]:0.##}, " +
                $"flicker {(_flickers[i] != null ? "yes (brightness goes through its base value)" : "no")}");
        }
    }

    /// <summary>How many lights the bubble has.</summary>
    internal int Count => _lights.Length;

    /// <summary>
    /// The steady brightness of a light: the LightFlicker's base value when it has one (Light.intensity itself flickers every frame),
    /// otherwise the light's own intensity.
    /// </summary>
    internal static float BaseIntensity(Light light)
    {
        if (RuleLog.IsOn()) ModLog.Every("BubbleLights.BaseIntensity", 2d, $"BubbleLights.BaseIntensity(light={light})");
        var flicker = light != null ? light.GetComponent<LightFlicker>() : null;
        { var returnedAt52 = flicker != null ? FlickerBase(flicker) : light != null ? light.intensity : 0f; if (RuleLog.IsOn()) ModLog.Every("BubbleLights.BaseIntensity:52", 2d, $"BubbleLights.BaseIntensity: returns {returnedAt52} (line 52)"); return returnedAt52; }
    }

    /// <summary>
    /// Gives every light the colour (the picked one, or the game's own) and the brightness for the look.
    /// Expected outcome: the number of lights written (lights the game destroyed meanwhile are skipped).
    /// </summary>
    internal int Apply(bool recolour, Color colour, BubbleLook look)
    {
        if (RuleLog.IsOn()) ModLog.Every("BubbleLights.Apply", 2d, $"BubbleLights.Apply(recolour={recolour}, colour={colour}, look={look})");
        var written = 0;
        for (var i = 0; i < _lights.Length; i++)
        {
            if (_lights[i] != null)
            {
                _lights[i].color = recolour ? colour : _gameColors[i];
                SetBrightness(i, look.ScaleIntensity(_gameIntensities[i]));
                written++;
            }
        }

        { var returnedAt73 = written; if (RuleLog.IsOn()) ModLog.Every("BubbleLights.Apply:73", 2d, $"BubbleLights.Apply: returns {returnedAt73} (line 73)"); return returnedAt73; }
    }

    void SetBrightness(int index, float brightness)
    {
        if (RuleLog.IsOn()) ModLog.Every("BubbleLights.SetBrightness", 2d, $"BubbleLights.SetBrightness(index={index}, brightness={brightness})");
        if (_flickers[index] != null)
        {
            FlickerBase(_flickers[index]) = brightness;
        }
        else
        {
            _lights[index].intensity = brightness;
        }
    }
}
