// BubblesFeature.cs - The bubble colour feature (D-004..D-009): owns the colour settings and answers "which ...

using System;
using BepInEx.Configuration;
using ComfortMagicBubbles.Configuration;
using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Integrations.Valheim;
using ComfortMagicBubbles.Presentation.Hub.Registration;
using ComfortMagicBubbles.Presentation.Hub.ViewModels;
using KydlCore.Common;
using KydlCore.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Infrastructure;

/// <summary>
///     The bubble colour feature (D-004..D-009): owns the colour settings and answers "which colour does this bubble
///     get?" for the Harmony patch. Gate: EnableMod. Running is false while the feature is off, so the patch leaves the
///     game's bubbles untouched.
/// </summary>
internal sealed class BubblesFeature : IFeature
{
    internal const string FeatureId = "bubbles";

    private readonly ConfigFile _config;

    internal BubblesFeature(ConfigFile config)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubblesFeature.BubblesFeature(config={config})");
        }

        _config = config;
        Colors = new BubbleColorSettings(config);
        Instance = this;
    }

    /// <summary>
    ///     The running feature (the Harmony patch and test hooks ask it). Null before the installer built it.
    /// </summary>
    internal BubbleColorSettings Colors { get; }

    internal BubbleLookSettings Looks { get; } = new();

    internal static BubblesFeature Instance { get; private set; }

    /// <summary>True between Start and Stop.</summary>
    internal bool Running { get; private set; }

    /// <summary>The auto-fade config entries, for the hub tab to show and change.</summary>
    internal BubbleFadeConfig Fade { get; } = new();

    /// <summary>
    ///     The auto-fade settings as plain values (D-019), always in step with the [Auto-fade] config section. Read
    ///     every frame by the bubbles.
    /// </summary>
    internal BubbleFadeSettings FadeSettings => Fade.Current;

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        {
            bool featureOn = ModSettings.FeatureOn(null);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubblesFeature.IsEnabled: returns {featureOn} (line 63)");
            }

            return featureOn;
        }
    }

    public bool Start()
    {
        ModSettings.MoveOldSections(
            _config); // before any bind: values saved under the 1.0.0 section names are picked up under today's names
        bool bound = Colors.Bind(kind => Looks.BindKind(_config, kind)) && Looks.Bound && Fade.Bind(_config);
        Running = bound;
        bool panels = bound && HubTabs.AddColourPanels(kind => ColourPageModel.Build(this, kind));
        if (bound)
        {
            // every entry of the mod is bound now: only now may entries that are no longer settings be dropped from the
            // file
            int dropped = ModSettings.Tidy(_config);
            ModLog.Verbose(
                $"BubblesFeature: all settings bound, {dropped} old entry(ies) dropped from the config file");
            _config.SettingChanged += OnSettingChanged;
            Colors.Changed += OnColoursChanged;
        }

        StyledBubble.RestyleAll();
        ModLog.State("bubbles feature", "stopped", Running ? "started" : "failed",
            $"settings bound {bound}, hub colour panels added {panels}");
        {
            bool start = Running;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubblesFeature.Start: returns {start} (line 87)");
            }

            return start;
        }
    }

    public bool Stop()
    {
        Running = false;
        bool gone = HubTabs.RemoveColourPanels();
        _config.SettingChanged -= OnSettingChanged;
        Colors.Changed -= OnColoursChanged;
        StyledBubble.RestyleAll();
        ModLog.State("bubbles feature", "started", "stopped",
            $"game bubbles are left as they are, hub colour panels removed {gone}");
        {
            bool stop = !Running;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubblesFeature.Stop: returns {stop} (line 99)");
            }

            return stop;
        }
    }

    /// <summary>The main look (opacity, distortion-free) of a bubble kind: the same for every wearer (D-011).</summary>
    internal BubbleLook LookOf(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubblesFeature.LookOf", RuleLog.StatusSeconds, $"BubblesFeature.LookOf(kind={kind})");
        }

        {
            BubbleLook lookOf = Looks.Get(kind);
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubblesFeature.LookOf:106", RuleLog.StatusSeconds,
                    $"BubblesFeature.LookOf: returns {lookOf} (line 106)");
            }

            return lookOf;
        }
    }

    /// <summary>
    ///     Appearance settings are read live from their entries, so a restyle right at the change sees the new value.
    ///     Colour rows restyle through <see cref="Restyle" /> once the book is updated.
    /// </summary>
    private void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        if (!BubbleSections.IsAppearance(e.ChangedSetting.Definition.Section))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose(
                    $"BubblesFeature.OnSettingChanged: returns (line 119) - inputs (sender={sender}, e={e})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose(
                        $"BubblesFeature.OnSettingChanged: returns (line 122) - inputs (sender={sender}, e={e})");
                }

                return;
            }
        }

        ModLog.Verbose(
            $"BubblesFeature: appearance setting " +
            $"[{e.ChangedSetting.Definition.Section}] {e.ChangedSetting.Definition.Key} changed - restyling the " +
            $"bubbles on screen");
        Restyle();
    }

    private void OnColoursChanged(object sender, EventArgs e)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubblesFeature.OnColoursChanged(sender={sender})");
        }

        Restyle();
    }

    private void Restyle()
    {
        try
        {
            StyledBubble.RestyleAll();
        }
        catch (Exception ex)
        {
            // Last resort: no exception type is known to happen here yet. The first type that shows up in a log gets
            // its own catch above this one.
            ModLog.Error(
                $"BubblesFeature: restyling the bubbles on screen after a settings change failed " +
                $"- {ex.GetType().FullName}: {ex.Message}. " +
                $"Bubbles already on screen keep their previous appearance; new bubbles get the new " +
                $"settings. {ex.StackTrace}");
        }
    }

    /// <summary>
    ///     The colour row for one bubble. For another player it first makes sure the player has a row (D-009). Expected
    ///     outcome: the row that applies;
    ///     <see cref="BubbleColorChoice.UseGameColor" /> true means "do not touch the bubble".
    /// </summary>
    internal BubbleColorChoice Choose(BubbleKind kind, BubbleTarget target, string playerName)
    {
        target = BubbleRules.RowOf(kind, target);
        if (target == BubbleTarget.OtherPlayer)
        {
            Colors.EnsurePlayer(kind, playerName);
        }

        BubbleColorChoice choice = Colors.Resolve(kind, target, playerName);
        ModLog.Decision("bubble colour", choice.UseGameColor ? "game colour" : choice.Color.ToHex(),
            $"{kind}, target {target}, player '{playerName}'");
        {
            BubbleColorChoice choose = choice;
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubblesFeature.Choose:166", RuleLog.StatusSeconds,
                    $"BubblesFeature.Choose: returns {choose} (line 166)");
            }

            return choose;
        }
    }
}
