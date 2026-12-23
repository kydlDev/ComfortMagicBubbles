// Plugin.cs - ComfortMagicBubbles: client-side colour, opacity and distortion settings for the magic ...

using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using ComfortMagicBubbles.Configuration;
using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Ui;
using HarmonyLib;
using KydlCore.Common;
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
public sealed class Plugin : BaseUnityPlugin, IDisposable
{
    // ModGuid never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG
    // heading (tests check it).
    internal const string ModGuid = "com.kydldev.ComfortMagicBubbles";
    internal const string ModName = "ComfortMagicBubbles";
    internal const string ModVersion = "1.0.3";
    internal const string BundleName = "comfortmagicbubbles";

    private ConfigReloader _cfgWatcher;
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
            ModSync.ShareAdminOnly(Config); // network check + server-decided settings (KydlCore KyNetwork)
        _cfgWatcher = new ConfigReloader(Config);
        Loc.Register(UiText.En);
        UiText.Source = key => Loc.T(key); // the views of the Unity project show the translated texts in the game

        Bundle = LoadBundle();
        // Harmony patches live in src/Integrations/Harmony (MIGRATION_DECISIONS A5); each one asks the FeatureRegistry
        // whether its feature runs
        new Harmony(ModGuid).PatchAll(typeof(Plugin).Assembly);
        _installer = new ModInstaller(Config);
        bool installed =
            _installer.Install(); // features + the mod's KY hub page (F6), started per their Enable switches
        KyConfigText
            .Register(Config); // after the last Bind: the F6 page shows every setting text in the player's language
        Config.SettingChanged +=
            OnSettingChanged; // a player's config change switches features at once (PROJECT_RULES 17)
        ModLog.Verbose("Plugin: Awake finished (architecture " + Architecture.Tag +
                       ", Harmony patches applied, installer " + (installed ? "ok" : "had failures") + ")");
    }

    private void Update()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Plugin.Update", RuleLog.StatusSeconds,
                $"Plugin.Update: tick - cfgWatcher={_cfgWatcher != null}, installer={_installer != null}");
        }

        if (_cfgWatcher != null)
        {
            _cfgWatcher.Tick();
        }
    }

    private void OnDestroy()
    {
        Config.SettingChanged -= OnSettingChanged;
        if (_installer != null)
        {
            _installer.Uninstall();
            _installer = null;
        }

        Dispose();
        ModLog.Verbose($"Plugin: destroyed - installer={_installer != null}, cfgWatcher={_cfgWatcher != null}");
    }

    /// <summary>Releases the config watcher (the plugin is destroyed).</summary>
    public void Dispose()
    {
        bool had = _cfgWatcher != null;
        _cfgWatcher?.Dispose();
        _cfgWatcher = null;
        ModLog.Verbose($"Plugin: watcher released (had one {had})");
    }

    private void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        ModLog.Verbose("Plugin: config [" + e.ChangedSetting.Definition.Section + "] " +
                       e.ChangedSetting.Definition.Key + " changed - refreshing the features");
        if (_installer != null)
        {
            _installer.Refresh();
        }
    }

    // 1) embedded in the DLL (Kydl.Mod.targets embeds Assets\<bundle>; read fully into memory: LoadFromStream breaks
    // once the stream
    //    is disposed), 2) the file next to the DLL (the Gale test profile gets both). No bundle at all is normal for a
    //    new mod.
    private static AssetBundle LoadBundle()
    {
        Assembly asm = typeof(Plugin).Assembly;
        AssetBundle bundle = LoadEmbedded(asm);
        if (bundle == null)
        {
            bundle = LoadBesideDll(asm);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Plugin.LoadBundle: returns {bundle}");
        }

        return bundle;
    }

    /// The bundle embedded in the DLL; null when there is none or it could not be loaded.
    private static AssetBundle LoadEmbedded(Assembly asm)
    {
        AssetBundle bundle = null;
        foreach (string res in asm.GetManifestResourceNames())
        {
            if (bundle == null && (res == BundleName || res.EndsWith("." + BundleName)))
            {
                bundle = ReadEmbedded(asm, res);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Plugin.LoadEmbedded: returns {bundle}");
        }

        return bundle;
    }

    /// One embedded resource read fully into memory and loaded as a bundle.
    private static AssetBundle ReadEmbedded(Assembly asm, string res)
    {
        AssetBundle bundle;
        using (Stream stream = asm.GetManifestResourceStream(res))
        {
            using (var ms = new MemoryStream())
            {
                if (stream != null)
                {
                    stream.CopyTo(ms);
                }

                bundle = AssetBundle.LoadFromMemory(ms.ToArray());
            }
        }

        if (bundle != null)
        {
            ModLog.Verbose("Plugin: bundle '" + BundleName + "' loaded from the DLL (" +
                           bundle.GetAllAssetNames().Length + " asset(s))");
        }
        else
        {
            ModLog.Warn("Plugin: the embedded bundle '" + res + "' could not be loaded");
        }

        return bundle;
    }

    /// The bundle file next to the DLL; null when there is none (normal for a mod without assets).
    private static AssetBundle LoadBesideDll(Assembly asm)
    {
        string path = Path.Combine(Path.GetDirectoryName(asm.Location) ?? "", BundleName);
        AssetBundle bundle = null;
        if (File.Exists(path))
        {
            bundle = AssetBundle.LoadFromFile(path);
            if (bundle == null)
            {
                ModLog.Warn("Plugin: bundle file " + path + " could not be loaded");
            }
            else
            {
                ModLog.Verbose("Plugin: bundle loaded from " + path);
            }
        }
        else
        {
            ModLog.Verbose("Plugin: no bundle '" + BundleName + "' (not embedded, not at " + path +
                           ") - fine until the mod has assets");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"Plugin.LoadBesideDll: returns {bundle}");
        }

        return bundle;
    }
}
