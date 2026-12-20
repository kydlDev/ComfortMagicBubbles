// ModSettings.cs - All settings in one place (user rule, every mod):

using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using HarmonyLib;
using KydlCore.Common;

namespace ComfortMagicBubbles.Configuration;

/// <summary>
///     All settings in one place (user rule, every mod):
///     * PLAYER CONFIG (BepInEx entries below, bound once from Plugin.Awake): only what a player should change. Clear
///     descriptions, ranges, drop-downs (enums). Descriptions never mention older versions, old names or old values.
///     * DEV-ONLY values (Tunable fields below): fixed values chosen by the user, NOT in the player's file. The user's
///     KydlTools mod (F7) finds every static Tunable here by itself and lets the user change it in game - nothing to
///     register. When the user settles a value in game, it becomes the new fixed value / default here.
/// </summary>
internal static class ModSettings
{
    private const int Number2 = 2;

    private static string[] _savedLines;
    private static bool _tidied;

    // [General]
    internal static ConfigEntry<bool> EnableMod { get; private set; }

    // no MenuKey: the mod's menu is a set of tabs in the KY hub (F6, KydlCore), see
    // src/Presentation/Hub/Registration/HubTabs.cs One functionality = one [General] switch "Enable <Category>"
    // (PROJECT_RULES 11), only when the mod has several of them, e.g.:
    //   public static ConfigEntry<bool> ColoursEnable; // bound in General as "Enable Colours" with the value of the
    //   old Colours Enable entry; on only when On && ColoursEnable.Value
    // [DebugLog]
    internal static ConfigEntry<bool> DebugLog { get; private set; }

    /// Is the mod switched on ([General] Enable Mod)? Off = inert: no effects; nothing built is removed.
    internal static bool On => EnableMod == null || EnableMod.Value;

    /// The gate of one feature (IFeature.IsEnabled): Enable Mod AND its own [General] Enable <Feature>
    ///     (null = a mod with one feature: Enable Mod only). Read at call time, never cached, so a config change
    ///     applies at once.
    internal static bool FeatureOn(ConfigEntry<bool> ownEnable)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.FeatureOn(ownEnable={ownEnable})");
        }

        {
            bool featureOn = On && (ownEnable == null || ownEnable.Value);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ModSettings.FeatureOn: returns {featureOn} (line 44)");
            }

            return featureOn;
        }
    }

    /// The value the player had in an entry that moved (still in the file as an orphan before DropRemoved deletes it):
    /// the first of the given (section, key, section, key, ...) pairs that holds a bool; true when there is none.
    internal static bool Old(ConfigFile c, params string[] sectionAndKey)
    {
        IDictionary dict = OrphanedEntries(c);
        bool old = true;
        bool found = false;
        for (int i = 0; dict != null && !found && i + 1 < sectionAndKey.Length; i += Number2)
        {
            var def = new ConfigDefinition(sectionAndKey[i], sectionAndKey[i + 1]);
            found = dict.Contains(def) && bool.TryParse((dict[def] as string ?? "").Trim(), out old);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ModSettings.Old", RuleLog.StatusSeconds,
                $"ModSettings.Old(c={c}): returns {old}");
        }

        return old;
    }

    /// The values BepInEx keeps for entries that are not bound (yet); null when this BepInEx build has none.
    // OrphanedEntries is not a public member of every BepInEx 5 build (ConfigTools.DropRemoved reaches it the same way)
    private static IDictionary OrphanedEntries(ConfigFile c)
    {
        PropertyInfo orphans = AccessTools.Property(typeof(ConfigFile), "OrphanedEntries");
        IDictionary dict = orphans != null ? orphans.GetValue(c, null) as IDictionary : null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ModSettings.OrphanedEntries", RuleLog.StatusSeconds,
                $"ModSettings.OrphanedEntries(c={c}): returns {(dict != null ? dict.Count : -1)} value(s)");
        }

        return dict;
    }

    /// <summary>
    ///     Moves the values saved under the section names of version 1.0.0 to today's names (BubbleSections.Migrate /
    ///     MigrateValue), before the feature binds its entries: BepInEx keeps not-yet-bound values as "orphans", and a
    ///     bind picks its value up from there. Expected outcome: the number of moved or converted values; a value
    ///     already saved under the new name is never overwritten.
    /// </summary>
    internal static int MoveOldSections(ConfigFile c)
    {
        IDictionary dict = OrphanedEntries(c);
        int moved = 0;
        if (dict != null)
        {
            var old = new List<ConfigDefinition>();
            foreach (ConfigDefinition def in dict.Keys)
            {
                old.Add(def);
            }

            foreach (ConfigDefinition def in old)
            {
                moved += MoveOne(dict, def) ? 1 : 0;
            }
        }

        if (moved > 0)
        {
            ModLog.Info("Config: " + moved +
                        " saved value(s) moved to the new section names (Staff of Protection, Northern Vengeance, " +
                        "Appearance)");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ModSettings.MoveOldSections", RuleLog.StatusSeconds,
                $"ModSettings.MoveOldSections(c={c}): returns {moved}");
        }

        return moved;
    }

    /// One orphaned value moves to the migrated section / value; false when it already has today's names.
    private static bool MoveOne(IDictionary dict, ConfigDefinition def)
    {
        string text = dict[def] as string;
        string section = BubbleSections.Migrate(def.Section);
        string value = BubbleSections.MigrateValue(section, def.Key, text);
        bool changed = section != def.Section || value != text;
        if (changed)
        {
            var target = new ConfigDefinition(section, def.Key);
            dict.Remove(def);
            if (!dict.Contains(target))
            {
                dict[target] = value;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ModSettings.MoveOne", RuleLog.StatusSeconds,
                $"ModSettings.MoveOne: {def.Section}/{def.Key}, returns {changed}");
        }

        return changed;
    }

    /// <summary>
    ///     The comma fix and the removal of entries that are no longer settings. Called by the bubbles feature once ALL
    ///     its entries are bound (never before: an entry that is not bound yet counts as "removed" and would lose the
    ///     player's value). Runs once per game start. Expected outcome: the number of dropped entries (0 on every later
    ///     call).
    /// </summary>
    internal static int Tidy(ConfigFile c)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.Tidy(c={c})");
        }

        if (_tidied)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ModSettings.Tidy: returns 0 (line 164) - inputs (c={c})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"ModSettings.Tidy: returns 0 (line 167) - inputs (c={c})");
                }

                return 0;
            }
        }

        _tidied = true;
        ConfigTools.ApplyCommaFix(c, _savedLines ?? new string[0]); // "3,5" typed by hand means 3.5, not 35
        {
            int dropRemoved = ConfigTools.DropRemoved(c);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ModSettings.Tidy: returns {dropRemoved} (line 176)");
            }

            {
                int tidy = dropRemoved;
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"ModSettings.Tidy: returns {tidy} (line 179)");
                }

                return tidy;
            }
        }
    }

    /// Expected outcome: every player entry is bound (returns that check).
    internal static bool Bind(ConfigFile c)
    {
        _savedLines =
            ConfigTools.Capture(c); // before the first Bind: every Bind saves the file with what BepInEx parsed

        EnableMod = c.Bind("General", "Enable Mod", Old(c, "General", "Enable mod", "General", "EnableAll"),
            ConfigOrder.First(
                "Switches the whole mod on / off while playing. Off: no effects from this mod; things already built " +
                "stay in the world."));
        DebugLog = c.Bind("DebugLog", "Enable", false,
            "Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off " +
            "while playing normally.");

        // NOT here: ApplyCommaFix / DropRemoved. The bubble entries (colour rows, Look, Auto-fade) are bound later by
        // the feature; dropping "removed" entries at this point deleted every one of them at each game start (log
        // 2026-11-16: "90 entry(ies) ... removed") - see Tidy.

        EnableMod.SettingChanged += (s, e) => ModLog.Info("Config: Enable Mod = " + EnableMod.Value +
                                                          (EnableMod.Value
                                                              ? ", the mod is on"
                                                              : ", the mod is inert (no effects)"));
        ModLog.Verbose("Config: bound (Enable Mod " + EnableMod.Value + ", debug log " + DebugLog.Value + ")");
        return EnableMod != null && DebugLog != null;
    }
}
