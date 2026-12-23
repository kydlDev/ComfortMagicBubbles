// BubbleFadeConfig.cs - The player's auto-fade settings (D-019 / D-020): the switch [General] Enable Auto-Fade ...

using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using KydlCore.Common;

namespace ComfortMagicBubbles.Configuration;

/// <summary>
///     The player's auto-fade settings (D-019 / D-020): the switch [General] Enable Auto-Fade (PROJECT_RULES 11) and
///     the config section [Auto-fade] with, per rule, a switch, a "fade to" and its thresholds. The entries are the
///     saved truth; <see cref="Current" /> is their plain-value copy for the rules, rebuilt the moment an entry
///     changes, so a change applies at once.
/// </summary>
internal sealed class BubbleFadeConfig
{
    internal const string Section = "Auto-fade";

    internal const string
        EnableKey = "Enable Auto-Fade",
        BlendKey = "Blend seconds"; // EnableKey lives in [General] (PROJECT_RULES 11); it was [Auto-fade] Enable

    internal const string CrowdOnKey = "Crowd - Enabled",
        CrowdFadeToKey = "Crowd - Fade to",
        CrowdCountKey = "Crowd - Characters",
        CrowdRadiusKey = "Crowd - Radius";

    internal const string InteriorOnKey = "Interior - Enabled", InteriorFadeToKey = "Interior - Fade to";

    internal const string CameraOnKey = "Camera close - Enabled",
        CameraFadeToKey = "Camera close - Fade to",
        CameraStartKey = "Camera close - Start distance";

    internal const string MountedOnKey = "Mounted - Enabled", MountedFadeToKey = "Mounted - Fade to";
    internal const string AimingOnKey = "Aiming - Enabled", AimingFadeToKey = "Aiming - Fade to";
    internal const string BuildingOnKey = "Building - Enabled", BuildingFadeToKey = "Building - Fade to";
    internal const string NightOnKey = "Night - Enabled", NightFadeToKey = "Night - Fade to";

    /// <summary>
    ///     F1 Configuration Manager: "Blend seconds" is the first entry of the section, it applies to every rule (user,
    ///     2026-11-16).
    /// </summary>
    internal const int TopOfSection = 1000;

    private ConfigEntry<float> _blend, _crowdRadius, _cameraStart;

    private ConfigEntry<int> _crowdFadeTo,
        _crowdCount,
        _interiorFadeTo,
        _cameraFadeTo,
        _mountedFadeTo,
        _aimingFadeTo,
        _buildingFadeTo,
        _nightFadeTo;

    private ConfigEntry<bool> _crowdOn, _interiorOn, _cameraOn, _mountedOn, _aimingOn, _buildingOn, _nightOn;

    /// <summary>
    ///     The functionality switch entry ([General] Enable Auto-Fade) for the hub. Null before <see cref="Bind" />.
    /// </summary>
    internal ConfigEntry<bool> EnableEntry { get; private set; }

    /// <summary>The blend time entry for the hub. Null before <see cref="Bind" />.</summary>
    internal FadeNumberEntry BlendEntry => _blend == null
        ? null
        : FadeNumberEntry.Of("Blend (seconds)", _blend, BubbleFadeSettings.MinBlendSeconds,
            BubbleFadeSettings.MaxBlendSeconds);

    /// <summary>The rules for the hub, in the order the tab shows them. Empty before <see cref="Bind" />.</summary>
    internal IList<FadeRuleEntries> Rules { get; private set; } = new FadeRuleEntries[0];

    /// <summary>The settings as the rules read them. Before <see cref="Bind" />: everything off.</summary>
    internal BubbleFadeSettings Current { get; private set; } = new() { Enabled = false };

    /// <summary>
    ///     Binds the section once (a second call only re-reads the values) and keeps <see cref="Current" /> in step
    ///     with the entries. Expected outcome: every entry is bound and <see cref="Current" /> mirrors them.
    /// </summary>
    internal bool Bind(ConfigFile config)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleFadeConfig.Bind", RuleLog.StatusSeconds, $"BubbleFadeConfig.Bind(config={config})");
        }

        if (EnableEntry == null)
        {
            var fadeTo = new AcceptableValueRange<int>(BubbleFadeRule.MinPercent, BubbleFadeRule.MaxPercent);
            EnableEntry = config.Bind("General", EnableKey, ModSettings.Old(config, Section, "Enable"),
                "Auto-fade: bubbles dim by themselves in situations where they block the view (the rules below). " +
                "OFF: no rule dims anything; the Opacity settings still apply.");
            _blend = Watch(config.Bind(Section, BlendKey, BubbleFadeSettings.DefaultBlendSeconds, new ConfigDescription(
                "How long a full fade takes, in seconds (0 = at once). Fading in and out both blend at this speed. " +
                "Applies to every rule below.",
                new AcceptableValueRange<float>(BubbleFadeSettings.MinBlendSeconds, BubbleFadeSettings.MaxBlendSeconds),
                new ConfigurationManagerAttributes { Order = TopOfSection })));
            BindCrowdAndInterior(config, fadeTo);
            BindCameraAndMounted(config, fadeTo);
            BindAimingBuildingNight(config, fadeTo);
            Watch(EnableEntry);
            BuildRules();
        }

        Rebuild(null, EventArgs.Empty);
        {
            bool bind = EnableEntry != null && _nightFadeTo != null && Current.Enabled == EnableEntry.Value;
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleFadeConfig.Bind:194", RuleLog.StatusSeconds,
                    $"BubbleFadeConfig.Bind: returns {bind} (line 194)");
            }

            {
                bool bindResult = bind;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleFadeConfig.Bind:197", RuleLog.StatusSeconds,
                        $"BubbleFadeConfig.Bind: returns {bindResult} (line 197)");
                }

                return bindResult;
            }
        }
    }

    /// Binds the Crowd and the Interior rule entries.
    private void BindCrowdAndInterior(ConfigFile config, AcceptableValueRange<int> fadeTo)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleFadeConfig.BindCrowdAndInterior", RuleLog.StatusSeconds,
                $"BubbleFadeConfig.BindCrowdAndInterior(config={config})");
        }

        _crowdOn = Watch(config.Bind(Section, CrowdOnKey, true,
            "Crowd rule: when several players or tamed animals near you wear a bubble at the same time, their " +
            "bubbles (and yours) dim."));
        _crowdFadeTo = Watch(config.Bind(Section, CrowdFadeToKey, BubbleFadeRule.DefaultFadeToPercent,
            new ConfigDescription(
                "Crowd rule: how far the bubbles dim, in percent of their normal appearance (100 = not at all, 0 = " +
                "invisible).",
                fadeTo)));
        _crowdCount = Watch(config.Bind(Section, CrowdCountKey, BubbleFadeSettings.DefaultCrowdCount,
            new ConfigDescription(
                "Crowd rule: how many characters with a bubble make a crowd. Players and tamed animals count, you " +
                "included while you wear a bubble.",
                new AcceptableValueRange<int>(BubbleFadeSettings.MinCrowdCount,
                    BubbleFadeSettings.MaxCrowdCount))));
        _crowdRadius = Watch(config.Bind(Section, CrowdRadiusKey, BubbleFadeSettings.DefaultCrowdRadiusMetres,
            new ConfigDescription(
                "Crowd rule: characters with a bubble are counted within this distance of you, in metres.",
                new AcceptableValueRange<float>(BubbleFadeSettings.MinCrowdRadiusMetres,
                    BubbleFadeSettings.MaxCrowdRadiusMetres))));
        _interiorOn = Watch(config.Bind(Section, InteriorOnKey, true,
            "Interior rule: every bubble dims while you are inside a dungeon, cave or any other interior, or " +
            "sheltered under a roof (the game's Shelter status)."));
        _interiorFadeTo = Watch(config.Bind(Section, InteriorFadeToKey, BubbleFadeRule.DefaultFadeToPercent,
            new ConfigDescription(
                "Interior rule: how far the bubbles dim, in percent of their normal appearance (100 = not at all, 0 " +
                "= invisible).",
                fadeTo)));
    }

    /// Binds the Camera and the Mounted rule entries.
    private void BindCameraAndMounted(ConfigFile config, AcceptableValueRange<int> fadeTo)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleFadeConfig.BindCameraAndMounted", RuleLog.StatusSeconds,
                $"BubbleFadeConfig.BindCameraAndMounted(config={config})");
        }

        _cameraOn = Watch(config.Bind(Section, CameraOnKey, true,
            "Camera rule: a bubble dims as soon as the camera is closer to its shell than the start distance, or " +
            "inside it."));
        _cameraFadeTo = Watch(config.Bind(Section, CameraFadeToKey, BubbleFadeRule.DefaultFadeToPercent,
            new ConfigDescription(
                "Camera rule: how far a bubble dims while the camera is that close, in percent of its normal " +
                "appearance (100 = not at all, 0 = invisible).",
                fadeTo)));
        _cameraStart = Watch(config.Bind(Section, CameraStartKey, BubbleFadeSettings.DefaultCameraStartMetres,
            new ConfigDescription(
                "Camera rule: the bubble dims while the camera is within this distance outside its shell, in metres " +
                "(0 = only at the shell or inside it).",
                new AcceptableValueRange<float>(BubbleFadeSettings.MinCameraStartMetres,
                    BubbleFadeSettings.MaxCameraStartMetres))));
        _mountedOn = Watch(config.Bind(Section, MountedOnKey, true,
            "Mounted rule: while you ride, your bubble and your mount's bubble dim."));
        _mountedFadeTo = Watch(config.Bind(Section, MountedFadeToKey, BubbleFadeRule.DefaultFadeToPercent,
            new ConfigDescription(
                "Mounted rule: how far the bubbles dim, in percent of their normal appearance (100 = not at all, 0 = " +
                "invisible).",
                fadeTo)));
    }

    /// Binds the Aiming, the Building and the Night rule entries.
    private void BindAimingBuildingNight(ConfigFile config, AcceptableValueRange<int> fadeTo)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleFadeConfig.BindAimingBuildingNight", RuleLog.StatusSeconds,
                $"BubbleFadeConfig.BindAimingBuildingNight(config={config})");
        }

        _aimingOn = Watch(config.Bind(Section, AimingOnKey, true,
            "Aiming rule: your own bubble dims while you draw a bow (a charging staff cannot be told apart from the " +
            "game's data)."));
        _aimingFadeTo = Watch(config.Bind(Section, AimingFadeToKey, BubbleFadeRule.DefaultFadeToPercent,
            new ConfigDescription(
                "Aiming rule: how far your bubble dims, in percent of its normal appearance (100 = not at all, 0 = " +
                "invisible).",
                fadeTo)));
        _buildingOn = Watch(config.Bind(Section, BuildingOnKey, true,
            "Building rule: your own bubble dims while you have the hammer out (build mode)."));
        _buildingFadeTo = Watch(config.Bind(Section, BuildingFadeToKey, BubbleFadeRule.DefaultFadeToPercent,
            new ConfigDescription(
                "Building rule: how far your bubble dims, in percent of its normal appearance (100 = not at all, 0 = " +
                "invisible).",
                fadeTo)));
        _nightOn = Watch(config.Bind(Section, NightOnKey, true,
            "Night rule: at night every bubble dims."));
        _nightFadeTo = Watch(config.Bind(Section, NightFadeToKey, BubbleFadeRule.DefaultFadeToPercent,
            new ConfigDescription(
                "Night rule: how far the bubbles dim, in percent of their normal appearance (100 = not at all, 0 = " +
                "invisible).",
                fadeTo)));
    }

    /// The rules as the hub lists them.
    private void BuildRules()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleFadeConfig.BuildRules", RuleLog.StatusSeconds,
                $"BubbleFadeConfig.BuildRules: {(_nightFadeTo != null ? "entries bound" : "not bound")}");
        }

        Rules = new[]
        {
            new FadeRuleEntries("Crowd", "Several bubbled players / tames close together.", _crowdOn, _crowdFadeTo,
                FadeNumberEntry.Of("Characters", _crowdCount, BubbleFadeSettings.MinCrowdCount,
                    BubbleFadeSettings.MaxCrowdCount),
                FadeNumberEntry.Of("Radius (m)", _crowdRadius, BubbleFadeSettings.MinCrowdRadiusMetres,
                    BubbleFadeSettings.MaxCrowdRadiusMetres)),
            new FadeRuleEntries("Interior", "Inside a dungeon or cave, or sheltered under a roof.", _interiorOn,
                _interiorFadeTo),
            new FadeRuleEntries("Camera close", "The camera comes close to a bubble.", _cameraOn, _cameraFadeTo,
                FadeNumberEntry.Of("Distance (m outside the shell)", _cameraStart,
                    BubbleFadeSettings.MinCameraStartMetres, BubbleFadeSettings.MaxCameraStartMetres)),
            new FadeRuleEntries("Mounted", "While you ride: your and your mount's bubble.", _mountedOn,
                _mountedFadeTo),
            new FadeRuleEntries("Aiming", "While you draw a bow: your bubble.", _aimingOn, _aimingFadeTo),
            new FadeRuleEntries("Building", "With the hammer out: your bubble.", _buildingOn, _buildingFadeTo),
            new FadeRuleEntries("Night", "At night: every bubble.", _nightOn, _nightFadeTo)
        };
    }

    private ConfigEntry<T> Watch<T>(ConfigEntry<T> entry)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleFadeConfig.Watch", RuleLog.StatusSeconds, $"BubbleFadeConfig.Watch(entry={entry})");
        }

        entry.SettingChanged += Rebuild;
        {
            ConfigEntry<T> watch = entry;
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleFadeConfig.Watch:213", RuleLog.StatusSeconds,
                    $"BubbleFadeConfig.Watch: returns {watch} (line 213)");
            }

            {
                ConfigEntry<T> watchResult = watch;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleFadeConfig.Watch:216", RuleLog.StatusSeconds,
                        $"BubbleFadeConfig.Watch: returns {watchResult} (line 216)");
                }

                return watchResult;
            }
        }
    }

    private void Rebuild(object sender, EventArgs e)
    {
        Current = new BubbleFadeSettings
        {
            Enabled = EnableEntry.Value,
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
            Night = new BubbleFadeRule(_nightOn.Value, _nightFadeTo.Value)
        };
        ModLog.Verbose(
            $"BubbleFadeConfig: auto-fade {(Current.Enabled ? "on" : "off")}, blend {Current.BlendSeconds:0.##} s; " +
            $"crowd {Describe(Current.Crowd)} from {Current.CrowdCount} character(s) within " +
            $"{Current.CrowdRadiusMetres:0.#} m; interior {Describe(Current.Interior)}; camera " +
            $"{Describe(Current.CameraClose)} from {Current.CameraStartMetres:0.#} m; mounted " +
            $"{Describe(Current.Mounted)}; aiming {Describe(Current.Aiming)}; building {Describe(Current.Building)}; " +
            $"night {Describe(Current.Night)}");
    }

    private static string Describe(BubbleFadeRule rule)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleFadeConfig.Describe", RuleLog.StatusSeconds, $"BubbleFadeConfig.Describe(rule={rule})");
        }

        {
            string describe = $"{(rule.On ? "on" : "off")} -> {rule.FadeToPercent} %";
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleFadeConfig.Describe:249", RuleLog.StatusSeconds,
                    $"BubbleFadeConfig.Describe: returns {describe} (line 249)");
            }

            return describe;
        }
    }
}
