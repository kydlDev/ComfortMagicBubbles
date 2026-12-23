// Plugin.cs - ComfortMagicBubbles: client-side colour, opacity and distortion settings for the magic ...

using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using ComfortMagicBubbles.Configuration;
using ComfortMagicBubbles.Ui;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Integrations.Harmony;
using UnityEngine;

namespace ComfortMagicBubbles.Bootstrap;

/// <summary>
///     ComfortMagicBubbles: client-side colour, opacity and distortion settings for the magic bubbles (Staff of
///     Protection, Northern Vengeance, Goblin Shaman shield). Entry point. Order in Awake matters: log first, then the
///     config (player settings), then text, then everything that uses them.
/// </summary>
[BepInPlugin(ModGuid, ModName, ModVersion)]
// HARD dependency on KydlCore (T-070): BepInEx loads KydlCore first and refuses to load this mod without it (or with an
// older one). The version here = the KydlCore version in manifest.json (a test checks it). Raise both together when the
// mod needs a newer KydlCore.
[BepInDependency("com.kydldev.KydlCore", "1.3.0")]
// Network check: ModSync.cs (KydlCore 1.2.0 KyNetwork, ClientOnly - MIGRATION_PLAN part 0).
public sealed class Plugin : BaseUnityPlugin
{
    // ModGuid never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG
    // heading (tests check it).
    internal const string ModGuid = "com.kydldev.ComfortMagicBubbles";
    internal const string ModName = "ComfortMagicBubbles";
    internal const string ModVersion = "1.0.3";
    internal const string BundleName = "comfortmagicbubbles";

    private ModInstaller _installer;

    internal static Plugin Instance { get; private set; }

    /// This mod's AssetBundle (null while the mod has none yet: Unity has not built one).
    internal static AssetBundle Bundle { get; private set; }

    private void Awake()
    {
        Instance = this;
        ModLog.Init(Logger, ModName, () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value);
        ModLog.Info(ModName + " " + ModVersion + " loaded (dll built " +
                    File.GetLastWriteTime(typeof(Plugin).Assembly.Location).ToString("yyyy-MM-dd HH:mm:ss") +
                    ")");
        RuleLog.Sink = ModLog.Verbose; // the pure code logs through ModLog (PROJECT_RULES 8, KydlCore D-103)
        RuleLog.DebugOn = () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value;

        // the UI kit, its log, the input lock and the F6 hub belong to KydlCore: this mod sets no log sink / owner /
        // lock and has no menu key
        ModSettings.Bind(Config);
        int adminShared =
            KyNetwork.ShareAdminOnly(ModSync.Sync,
                Config); // network check + server-decided settings (KydlCore KyNetwork)
        Loc.Register(UiText.En);
        UiText.Source = key => Loc.T(key); // the views of the Unity project show the translated texts in the game

        Bundle = KyBundles.Load(BundleName);
        // Harmony patches live in src/Integrations/Harmony (MIGRATION_DECISIONS A5); each one asks the FeatureRegistry
        // whether its feature runs
        KyPatches.ApplyAll(new Harmony(ModGuid), "parts of the mod do not work");
        _installer = new ModInstaller(Config);
        bool installed =
            _installer.Install(); // features + the mod's KY hub page (F6), started per their Enable switches
        KyConfigText
            .Register(Config); // after the last Bind: the F6 page shows every setting text in the player's language
        ModLog.Verbose("Plugin: Awake finished, installer " + (installed ? "ok" : "had failures") +
                       ", " + adminShared + " setting(s) decided by the server");
    }

    private void OnDestroy()
    {
        if (_installer != null)
        {
            _installer.Uninstall();
            _installer = null;
        }

        ModLog.Verbose($"Plugin: destroyed, installer gone={_installer == null}");
    }
}
