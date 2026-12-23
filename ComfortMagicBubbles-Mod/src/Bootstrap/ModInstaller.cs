// ModInstaller.cs - The start and the end of the mod: its page in the F6 menu and its features.

using System.Collections.Generic;
using BepInEx.Configuration;
using ComfortMagicBubbles.Features.Bubbles.Infrastructure;
using ComfortMagicBubbles.Presentation.Hub.Registration;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;

namespace ComfortMagicBubbles.Bootstrap;

/// <summary>
///     Starts and stops the mod: its page in the F6 menu and its features (through KydlCore's KyModInstaller).
/// </summary>
internal sealed class ModInstaller : KyModInstaller
{
    private const int SettingsPlace = 100;

    internal ModInstaller(ConfigFile config) : base(Plugin.ModGuid, Plugin.ModName, config)
    {
        ModLog.Verbose($"ModInstaller: made for {Title}");
    }

    internal static ModInstaller Current => Find<ModInstaller>();

    /// <inheritdoc />
    protected override int SettingsOrder => SettingsPlace;

    /// <inheritdoc />
    protected override string SettingsTitle => Loc.T("comfortmagicbubbles_tab_settings");

    /// <inheritdoc />
    protected override IEnumerable<IFeature> CreateFeatures()
    {
        var features = new IFeature[] { new BubblesFeature(Config) };
        ModLog.Verbose($"ModInstaller.CreateFeatures: returns {features.Length} feature(s)");
        return features;
    }

    /// <inheritdoc />
    protected override bool UnregisterPage()
    {
        bool pageGone = base.UnregisterPage();
        bool tabsGone = HubTabs.RemoveColourPanels();
        bool gone = pageGone && tabsGone;
        ModLog.Verbose($"ModInstaller.UnregisterPage: returns {gone}");
        return gone;
    }
}
