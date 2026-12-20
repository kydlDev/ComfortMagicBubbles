// HubTabs.cs - What this mod puts into the KY hub of KydlCore (F6) - the mod DECLARES its page here, ...

using System;
using BepInEx.Configuration;
using ComfortMagicBubbles.Bootstrap;
using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Ui;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;

namespace ComfortMagicBubbles.Presentation.Hub.Registration;

/// <summary>
///     What this mod puts into the KY hub of KydlCore (F6) - the mod DECLARES its page here, KydlCore draws it
///     (MIGRATION_DECISIONS B11). There is NO menu key, window or input lock in this mod: KydlCore owns them. Row 1 of
///     the hub shows this mod (SetModTitle), row 2 its tabs. The settings tab is the only tab of the mod: KydlCore
///     shows it as one tab per config category ("General" first, "DebugLog" last, one tab per staff). A staff's tab
///     ends with the Colour panel of that staff (user, 2026-11-17: the Bubbles tab is gone, everything is in the
///     settings tabs); the bubbles feature adds the panels in its Start and removes them in its Stop (FeatureRegistry),
///     so a feature that is switched off leaves no stale panel behind. What a panel DRAWS is a view in the Unity
///     project
///     (ComfortMagicBubbles-Unity/Assets/ComfortMagicBubbles_UI/Runtime);
///     what it SHOWS (values, callbacks) comes from src/Presentation/Hub/ViewModels.
/// </summary>
internal static class HubTabs
{
    internal const string SettingsId = "settings";
    private const int SettingsOrder = 100;

    /// <summary>
    ///     True between a successful <see cref="AddColourPanels" /> and <see cref="RemoveColourPanels" />.
    /// </summary>
    internal static bool ColourPanelsRegistered { get; private set; }

    /// Once from ModInstaller.Install: the mod's title and its settings tab. Expected outcome: the settings tab is
    /// registered.
    internal static bool RegisterModPage(ConfigFile config)
    {
        KyHub.SetModTitle(Plugin.ModGuid, Plugin.ModName);
        KyTab settings = KyHub.AddTab(Plugin.ModGuid, SettingsId, Loc.T("comfortmagicbubbles_tab_settings"),
            () => KyHub.ConfigEntries(config), SettingsOrder);
        ModLog.Verbose("HubTabs: title + settings tab " + (settings != null ? "registered" : "FAILED"));
        return settings != null;
    }

    /// <summary>
    ///     The Colour panel at the end of each staff's tab (BubblesFeature.Start). `page` builds the colour rows of a
    ///     kind each time its tab is opened. The colour sections of the kind are drawn by the panel, not as plain
    ///     entries (the F1 menu and the .cfg file still hold them). Expected outcome: a panel is registered for every
    ///     bubble kind.
    /// </summary>
    internal static bool AddColourPanels(Func<BubbleKind, BubbleKindPage> page)
    {
        bool all = true;
        foreach (BubbleKind kind in Enum.GetValues(typeof(BubbleKind)))
        {
            BubbleKind each = kind;
            bool added = KyHub.SetGroupPanel(Plugin.ModGuid, BubbleSections.Kind(each),
                () => ColourPanelView.Build(page(each)), section => BubbleSections.IsColour(section, each));
            all &= added;
        }

        ColourPanelsRegistered = all;
        ModLog.Verbose("HubTabs: colour panels " + (all ? "registered" : "FAILED"));
        return all;
    }

    /// <summary>
    ///     The bubbles feature's Stop. Expected outcome: no colour panel is left, every staff tab draws its plain
    ///     entries again.
    /// </summary>
    internal static bool RemoveColourPanels()
    {
        foreach (BubbleKind kind in Enum.GetValues(typeof(BubbleKind)))
        {
            KyHub.RemoveGroupPanel(Plugin.ModGuid, BubbleSections.Kind(kind));
        }

        ColourPanelsRegistered = false;
        ModLog.Verbose($"HubTabs: colour panels removed (registered={ColourPanelsRegistered})");
        return !ColourPanelsRegistered;
    }

    /// Mod unload: every tab of this mod is removed. Expected outcome: the settings tab is gone.
    internal static bool UnregisterModPage()
    {
        RemoveColourPanels();
        bool removed = KyHub.RemoveTab(Plugin.ModGuid, SettingsId);
        bool gone = !KyHub.HasTab(Plugin.ModGuid, SettingsId);
        ModLog.Verbose("HubTabs: tab '" + SettingsId + "' " + (removed ? "removed" : "was not registered") +
                       (gone ? "" : " - STILL THERE"));
        {
            bool unregisterModPage = gone;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"HubTabs.UnregisterModPage: returns {unregisterModPage} (line 91)");
            }

            return unregisterModPage;
        }
    }
}
