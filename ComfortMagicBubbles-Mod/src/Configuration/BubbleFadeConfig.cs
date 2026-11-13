using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using KydlCore.Common;
using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.Configuration;

/// <summary>
/// The player's auto-fade settings (D-019 / D-020): the config section [Auto-fade] with its own Enable (a functionality of the mod,
/// PROJECT_RULES 11) and, per rule, a switch, a "fade to" and its thresholds. The entries are the saved truth; <see cref="Current"/> is their
/// plain-value copy for the rules, rebuilt the moment an entry changes, so a change applies at once.
/// </summary>
internal sealed class BubbleFadeConfig
{
    internal const string Section = "Auto-fade";
    internal const string EnableKey = "Enable", BlendKey = "Blend seconds";
    internal const string CrowdOnKey = "Crowd - Enabled", CrowdFadeToKey = "Crowd - Fade to", CrowdCountKey = "Crowd - Characters", CrowdRadiusKey = "Crowd - Radius";
    internal const string InteriorOnKey = "Interior - Enabled", InteriorFadeToKey = "Interior - Fade to";
    internal const string CameraOnKey = "Camera close - Enabled", CameraFadeToKey = "Camera close - Fade to", CameraStartKey = "Camera close - Start distance";
    internal const string MountedOnKey = "Mounted - Enabled", MountedFadeToKey = "Mounted - Fade to";
    internal const string AimingOnKey = "Aiming - Enabled", AimingFadeToKey = "Aiming - Fade to";
    internal const string BuildingOnKey = "Building - Enabled", BuildingFadeToKey = "Building - Fade to";
    internal const string NightOnKey = "Night - Enabled", NightFadeToKey = "Night - Fade to";

    ConfigEntry<bool> _enable, _crowdOn, _interiorOn, _cameraOn, _mountedOn, _aimingOn, _buildingOn, _nightOn;
    ConfigEntry<int> _crowdFadeTo, _crowdCount, _interiorFadeTo, _cameraFadeTo, _mountedFadeTo, _aimingFadeTo, _buildingFadeTo, _nightFadeTo;
    ConfigEntry<float> _blend, _crowdRadius, _cameraStart;

    /// <summary>The functionality switch entry ([Auto-fade] Enable) for the hub. Null before <see cref="Bind"/>.</summary>
    internal ConfigEntry<bool> EnableEntry => _enable;

    /// <summary>The blend time entry for the hub. Null before <see cref="Bind"/>.</summary>
    internal FadeNumberEntry BlendEntry => _blend == null ? null : FadeNumberEntry.Of("Blend (seconds)", _blend, BubbleFadeSettings.MinBlendSeconds, BubbleFadeSettings.MaxBlendSeconds);

    /// <summary>The rules for the hub, in the order the tab shows them. Empty before <see cref="Bind"/>.</summary>
    internal IList<FadeRuleEntries> Rules { get; private set; } = new FadeRuleEntries[0];

    /// <summary>The settings as the rules read them. Before <see cref="Bind"/>: everything off.</summary>
    internal BubbleFadeSettings Current { get; private set; } = new BubbleFadeSettings { Enabled = false };

    /// <summary>
    /// Binds the section once (a second call only re-reads the values) and keeps <see cref="Current"/> in step with the entries.
    /// Expected outcome: every entry is bound and <see cref="Current"/> mirrors them.
    /// </summary>
    internal bool Bind(ConfigFile config)
    {
        if (_enable == null)
        {
            var fadeTo = new AcceptableValueRange<int>(BubbleFadeRule.MinPercent, BubbleFadeRule.MaxPercent);
            _enable = config.Bind(Section, EnableKey, true,
                "Auto-fade: bubbles dim by themselves in situations where they block the view (the rules below). OFF: no rule dims anything; the Opacity settings still apply.");
            _blend = Watch(config.Bind(Section, BlendKey, BubbleFadeSettings.DefaultBlendSeconds, new ConfigDescription(
                "How long a full fade takes, in seconds (0 = at once). Fading in and out both blend at this speed.",
                new AcceptableValueRange<float>(BubbleFadeSettings.MinBlendSeconds, BubbleFadeSettings.MaxBlendSeconds))));
            _crowdOn = Watch(config.Bind(Section, CrowdOnKey, true,
                "Crowd rule: when several players or tamed animals near you wear a bubble at the same time, their bubbles (and yours) dim."));
            _crowdFadeTo = Watch(config.Bind(Section, CrowdFadeToKey, BubbleFadeRule.DefaultFadeToPercent, new ConfigDescription(
                "Crowd rule: how far the bubbles dim, in percent of their normal look (100 = not at all, 0 = invisible).", fadeTo)));
            _crowdCount = Watch(config.Bind(Section, CrowdCountKey, BubbleFadeSettings.DefaultCrowdCount, new ConfigDescription(
                "Crowd rule: how many characters with a bubble make a crowd. Players and tamed animals count, you included while you wear a bubble.",
                new AcceptableValueRange<int>(BubbleFadeSettings.MinCrowdCount, BubbleFadeSettings.MaxCrowdCount))));
            _crowdRadius = Watch(config.Bind(Section, CrowdRadiusKey, BubbleFadeSettings.DefaultCrowdRadiusMetres, new ConfigDescription(
                "Crowd rule: characters with a bubble are counted within this distance of you, in metres.",
                new AcceptableValueRange<float>(BubbleFadeSettings.MinCrowdRadiusMetres, BubbleFadeSettings.MaxCrowdRadiusMetres))));
            _interiorOn = Watch(config.Bind(Section, InteriorOnKey, true,
                "Interior rule: every bubble dims while you are inside a dungeon, cave or any other interior."));
            _interiorFadeTo = Watch(config.Bind(Section, InteriorFadeToKey, BubbleFadeRule.DefaultFadeToPercent, new ConfigDescription(
                "Interior rule: how far the bubbles dim, in percent of their normal look (100 = not at all, 0 = invisible).", fadeTo)));
            _cameraOn = Watch(config.Bind(Section, CameraOnKey, true,
                "Camera rule: a bubble dims more and more the closer the camera comes to it, and is fully dimmed with the camera at or inside its shell."));
            _cameraFadeTo = Watch(config.Bind(Section, CameraFadeToKey, BubbleFadeRule.DefaultFadeToPercent, new ConfigDescription(
                "Camera rule: how far a bubble dims with the camera at its shell, in percent of its normal look (100 = not at all, 0 = invisible).", fadeTo)));
            _cameraStart = Watch(config.Bind(Section, CameraStartKey, BubbleFadeSettings.DefaultCameraStartMetres, new ConfigDescription(
                "Camera rule: the dimming starts this far outside the shell, in metres (0 = only at the shell).",
                new AcceptableValueRange<float>(BubbleFadeSettings.MinCameraStartMetres, BubbleFadeSettings.MaxCameraStartMetres))));
            _mountedOn = Watch(config.Bind(Section, MountedOnKey, true,
                "Mounted rule: while you ride, your bubble and your mount's bubble dim."));
            _mountedFadeTo = Watch(config.Bind(Section, MountedFadeToKey, BubbleFadeRule.DefaultFadeToPercent, new ConfigDescription(
                "Mounted rule: how far the bubbles dim, in percent of their normal look (100 = not at all, 0 = invisible).", fadeTo)));
            _aimingOn = Watch(config.Bind(Section, AimingOnKey, true,
                "Aiming rule: your own bubble dims while you draw a bow (a charging staff cannot be told apart from the game's data)."));
            _aimingFadeTo = Watch(config.Bind(Section, AimingFadeToKey, BubbleFadeRule.DefaultFadeToPercent, new ConfigDescription(
                "Aiming rule: how far your bubble dims, in percent of its normal look (100 = not at all, 0 = invisible).", fadeTo)));
            _buildingOn = Watch(config.Bind(Section, BuildingOnKey, true,
                "Building rule: your own bubble dims while you have the hammer out (build mode)."));
            _buildingFadeTo = Watch(config.Bind(Section, BuildingFadeToKey, BubbleFadeRule.DefaultFadeToPercent, new ConfigDescription(
                "Building rule: how far your bubble dims, in percent of its normal look (100 = not at all, 0 = invisible).", fadeTo)));
            _nightOn = Watch(config.Bind(Section, NightOnKey, true,
                "Night rule: at night the light of the bubbles dims (the shell itself stays as it is)."));
            _nightFadeTo = Watch(config.Bind(Section, NightFadeToKey, BubbleFadeRule.DefaultFadeToPercent, new ConfigDescription(
                "Night rule: how far the bubble light dims, in percent of its normal brightness (100 = not at all, 0 = dark).", fadeTo)));
            Watch(_enable);
            Rules = new[]
            {
                new FadeRuleEntries("Crowd", "Several bubbled players / tames close together.", _crowdOn, _crowdFadeTo,
                    FadeNumberEntry.Of("Characters", _crowdCount, BubbleFadeSettings.MinCrowdCount, BubbleFadeSettings.MaxCrowdCount),
                    FadeNumberEntry.Of("Radius (m)", _crowdRadius, BubbleFadeSettings.MinCrowdRadiusMetres, BubbleFadeSettings.MaxCrowdRadiusMetres)),
                new FadeRuleEntries("Interior", "Inside a dungeon, cave or any other interior.", _interiorOn, _interiorFadeTo),
                new FadeRuleEntries("Camera close", "The camera comes close to a bubble.", _cameraOn, _cameraFadeTo,
                    FadeNumberEntry.Of("Starts (m outside the shell)", _cameraStart, BubbleFadeSettings.MinCameraStartMetres, BubbleFadeSettings.MaxCameraStartMetres)),
                new FadeRuleEntries("Mounted", "While you ride: your and your mount's bubble.", _mountedOn, _mountedFadeTo),
                new FadeRuleEntries("Aiming", "While you draw a bow: your bubble.", _aimingOn, _aimingFadeTo),
                new FadeRuleEntries("Building", "With the hammer out: your bubble.", _buildingOn, _buildingFadeTo),
                new FadeRuleEntries("Night", "At night: only the light of the bubbles.", _nightOn, _nightFadeTo),
            };
        }

        Rebuild(null, EventArgs.Empty);
        return _enable != null && _nightFadeTo != null && Current.Enabled == _enable.Value;
    }

    ConfigEntry<T> Watch<T>(ConfigEntry<T> entry)
    {
        entry.SettingChanged += Rebuild;
        return entry;
    }

    void Rebuild(object sender, EventArgs e)
    {
        Current = new BubbleFadeSettings
        {
            Enabled = _enable.Value,
            BlendSeconds = _blend.Value,
            Crowd = new BubbleFadeRule(_crowdOn.Value, _crowdFadeTo.Value),
            CrowdCount = _crowdCount.Value,
            CrowdRadiusMetres = _crowdRadius.Value,
            Interior = new BubbleFadeRule(_interiorOn.Value, _interiorFadeTo.Value),
            CameraClose = new BubbleFadeRule(_cameraOn.Value, _cameraFadeTo.Value),
            CameraStartMetres = _cameraStart.Value,
            Mounted = new BubbleFadeRule(_mountedOn.Value, _mountedFadeTo.Value),
            Aiming = new BubbleFadeRule(_aimingOn.Value, _aimingFadeTo.Value),
            Building = new BubbleFadeRule(_buildingOn.Value, _buildingFadeTo.Value),
            Night = new BubbleFadeRule(_nightOn.Value, _nightFadeTo.Value),
        };
        ModLog.Verbose($"BubbleFadeConfig: auto-fade {(Current.Enabled ? "on" : "off")}, blend {Current.BlendSeconds:0.##} s; " +
            $"crowd {Describe(Current.Crowd)} from {Current.CrowdCount} character(s) within {Current.CrowdRadiusMetres:0.#} m; interior {Describe(Current.Interior)}; " +
            $"camera {Describe(Current.CameraClose)} from {Current.CameraStartMetres:0.#} m; mounted {Describe(Current.Mounted)}; aiming {Describe(Current.Aiming)}; " +
            $"building {Describe(Current.Building)}; night {Describe(Current.Night)}");
    }

    static string Describe(BubbleFadeRule rule) => $"{(rule.On ? "on" : "off")} -> {rule.FadeToPercent} %";
}
