using System;
using BepInEx.Configuration;
using KydlCore.Common;
using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.Configuration;

/// <summary>
/// The player's auto-fade settings (D-019 / D-020): the config section [Auto-fade] with its own Enable (a functionality of the mod,
/// PROJECT_RULES 11) and, per rule, a switch, a "fade to" and its thresholds. The entries are the saved truth; <see cref="Current"/> is their
/// plain-value copy for the rules, rebuilt the moment an entry changes, so a change applies at once.
/// Rules that are not built yet (camera close, mounted, aiming, building, night) have no entries and stay off in <see cref="Current"/>.
/// </summary>
internal sealed class BubbleFadeConfig
{
    internal const string Section = "Auto-fade";
    internal const string EnableKey = "Enable", BlendKey = "Blend seconds";
    internal const string CrowdOnKey = "Crowd - Enabled", CrowdFadeToKey = "Crowd - Fade to", CrowdCountKey = "Crowd - Characters", CrowdRadiusKey = "Crowd - Radius";
    internal const string InteriorOnKey = "Interior - Enabled", InteriorFadeToKey = "Interior - Fade to";

    static readonly BubbleFadeRule Off = new BubbleFadeRule(false, BubbleFadeRule.MaxPercent);

    ConfigEntry<bool> _enable, _crowdOn, _interiorOn;
    ConfigEntry<int> _crowdFadeTo, _crowdCount, _interiorFadeTo;
    ConfigEntry<float> _blend, _crowdRadius;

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
            Watch(_enable);
        }

        Rebuild(null, EventArgs.Empty);
        return _enable != null && _interiorFadeTo != null && Current.Enabled == _enable.Value;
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
            CameraClose = Off,
            Mounted = Off,
            Aiming = Off,
            Building = Off,
            Night = Off,
        };
        ModLog.Verbose($"BubbleFadeConfig: auto-fade {(Current.Enabled ? "on" : "off")}, blend {Current.BlendSeconds:0.##} s; " +
            $"crowd {(Current.Crowd.On ? "on" : "off")} -> {Current.Crowd.FadeToPercent} % from {Current.CrowdCount} character(s) within {Current.CrowdRadiusMetres:0.#} m; " +
            $"interior {(Current.Interior.On ? "on" : "off")} -> {Current.Interior.FadeToPercent} %");
    }
}
