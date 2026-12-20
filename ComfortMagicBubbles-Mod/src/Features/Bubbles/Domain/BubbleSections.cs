// BubbleSections.cs - The names of the bubble kinds as the player sees them (config sections, hub) and the ...

using System;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     The names of the bubble kinds as the player sees them (config sections, hub) and the move of config entries
///     saved under the names of version 1.0.0. User, 2026-11-16: the staves carry their English in-game names ("Staff
///     of Protection", "Northern Vengeance"), the main settings of a kind are its "Appearance" (never "Look"), and
///     Reflection is a switch (it was 0-100, where 0-99 all looked the same). Pure: no Unity / BepInEx types.
/// </summary>
internal static class BubbleSections
{
    internal const string Separator = " - ",
        Appearance = "Appearance",
        OldAppearance = "Look",
        ReflectionKey = "Reflection";

    private const int OldReflectionOn = 100;

    /// <summary>The name of a bubble kind.</summary>
    internal static string Kind(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleSections.Kind", RuleLog.StatusSeconds, $"BubbleSections.Kind(kind={kind})");
        }

        switch (kind)
        {
            case BubbleKind.StaffShield:
            {
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleSections.Kind:23", RuleLog.StatusSeconds,
                        $"BubbleSections.Kind: returns \"Staff of Protection\" (line 36) - inputs (kind={kind})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        RuleLog.Every("BubbleSections.Kind:39", RuleLog.StatusSeconds,
                            $"BubbleSections.Kind: returns \"Staff of Protection\" (line 39) - inputs (kind={kind})");
                    }

                    return "Staff of Protection";
                }
            }
            case BubbleKind.FrostOrbs:
            {
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleSections.Kind:24", RuleLog.StatusSeconds,
                        $"BubbleSections.Kind: returns \"Northern Vengeance\" (line 46) - inputs (kind={kind})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        RuleLog.Every("BubbleSections.Kind:49", RuleLog.StatusSeconds,
                            $"BubbleSections.Kind: returns \"Northern Vengeance\" (line 49) - inputs (kind={kind})");
                    }

                    return "Northern Vengeance";
                }
            }
            default:
            {
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleSections.Kind:25", RuleLog.StatusSeconds,
                        $"BubbleSections.Kind: returns \"Goblin Shaman shield\" (line 56) - inputs (kind={kind})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        RuleLog.Every("BubbleSections.Kind:59", RuleLog.StatusSeconds,
                            $"BubbleSections.Kind: returns \"Goblin Shaman shield\" (line 59) - inputs (kind={kind})");
                    }

                    return "Goblin Shaman shield";
                }
            }
        }
    }

    /// <summary>The name the kind had in version 1.0.0 (the same for the Goblin Shaman shield).</summary>
    internal static string OldKind(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleSections.OldKind", RuleLog.StatusSeconds, $"BubbleSections.OldKind(kind={kind})");
        }

        switch (kind)
        {
            case BubbleKind.StaffShield:
            {
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleSections.OldKind:35", RuleLog.StatusSeconds,
                        $"BubbleSections.OldKind: returns \"Staff of Shield\" (line 79) - inputs (kind={kind})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        RuleLog.Every("BubbleSections.OldKind:82", RuleLog.StatusSeconds,
                            $"BubbleSections.OldKind: returns \"Staff of Shield\" (line 82) - inputs (kind={kind})");
                    }

                    return "Staff of Shield";
                }
            }
            case BubbleKind.FrostOrbs:
            {
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleSections.OldKind:36", RuleLog.StatusSeconds,
                        $"BubbleSections.OldKind: returns \"Staff of Frost Orbs\" (line 89) - inputs (kind={kind})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        RuleLog.Every("BubbleSections.OldKind:92", RuleLog.StatusSeconds,
                            $"BubbleSections.OldKind: returns \"Staff of Frost Orbs\" (line 92) - inputs " +
                            $"(kind={kind})");
                    }

                    return "Staff of Frost Orbs";
                }
            }
            default:
            {
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleSections.OldKind:37", RuleLog.StatusSeconds,
                        $"BubbleSections.OldKind: returns \"Goblin Shaman shield\" (line 99) - inputs (kind={kind})");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        RuleLog.Every("BubbleSections.OldKind:102", RuleLog.StatusSeconds,
                            $"BubbleSections.OldKind: returns \"Goblin Shaman shield\" (line 102) - inputs " +
                            $"(kind={kind})");
                    }

                    return "Goblin Shaman shield";
                }
            }
        }
    }

    /// <summary>The config section with a kind's main settings.</summary>
    internal static string AppearanceOf(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"BubbleSections.AppearanceOf(kind={kind})");
        }

        {
            string appearanceOf = Kind(kind) + Separator + Appearance;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"BubbleSections.AppearanceOf: returns {appearanceOf} (line 111)");
            }

            return appearanceOf;
        }
    }

    /// <summary>True for a section with a kind's main settings (a change in it restyles the bubbles).</summary>
    internal static bool IsAppearance(string section)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"BubbleSections.IsAppearance(section={section})");
        }

        {
            bool isAppearance = section != null && section.EndsWith(Separator + Appearance, StringComparison.Ordinal);
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"BubbleSections.IsAppearance: returns {isAppearance} (line 118)");
            }

            return isAppearance;
        }
    }

    /// <summary>
    ///     True for a section of one kind's colour rows ("Staff of Protection - Yourself", "... - Player: Bjorn"): the
    ///     sections of the kind other than its Appearance. The F6 hub draws these as the kind's Colour panel instead of
    ///     plain entries (user, 2026-11-17); a section of another kind, or one that is not a bubble section ("General",
    ///     "Auto-fade"), is not one.
    /// </summary>
    internal static bool IsColour(string section, BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"BubbleSections.IsColour(section={section}, kind={kind})");
        }

        return section != null && section.StartsWith(Kind(kind) + Separator, StringComparison.Ordinal) &&
               !IsAppearance(section);
    }

    /// <summary>
    ///     Where a section saved by version 1.0.0 lives now. Expected outcome: the new section name ("Staff of Shield -
    ///     Look" becomes "Staff of Protection - Appearance", "Staff of Frost Orbs - Yourself" becomes "Northern
    ///     Vengeance - Yourself"); the section itself when nothing changed for it or it is not a bubble section.
    /// </summary>
    internal static string Migrate(string section)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleSections.Migrate", RuleLog.StatusSeconds,
                $"BubbleSections.Migrate(section={section})");
        }

        if (string.IsNullOrEmpty(section))
        {
            string migrate = section;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleSections.Migrate:151", RuleLog.StatusSeconds,
                    $"BubbleSections.Migrate: returns {migrate} (line 151)");
            }

            {
                string migrate2 = migrate;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleSections.Migrate:154", RuleLog.StatusSeconds,
                        $"BubbleSections.Migrate: returns {migrate2} (line 154)");
                }

                return migrate2;
            }
        }

        foreach (BubbleKind kind in Enum.GetValues(typeof(BubbleKind)))
        {
            string prefix = OldKind(kind) + Separator;
            if (!section.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            string rest = section.Substring(prefix.Length);
            {
                string migrateResult = Kind(kind) + Separator + (rest == OldAppearance ? Appearance : rest);
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleSections.Migrate:69", RuleLog.StatusSeconds,
                        $"BubbleSections.Migrate: returns {migrateResult} (line 171)");
                }

                {
                    string migrate3 = migrateResult;
                    if (RuleLog.IsOn())
                    {
                        RuleLog.Every("BubbleSections.Migrate:174", RuleLog.StatusSeconds,
                            $"BubbleSections.Migrate: returns {migrate3} (line 174)");
                    }

                    return migrate3;
                }
            }
        }

        {
            string migrateValue = section;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleSections.Migrate:72", RuleLog.StatusSeconds,
                    $"BubbleSections.Migrate: returns {migrateValue} (line 183)");
            }

            {
                string migrate4 = migrateValue;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleSections.Migrate:186", RuleLog.StatusSeconds,
                        $"BubbleSections.Migrate: returns {migrate4} (line 186)");
                }

                return migrate4;
            }
        }
    }

    /// <summary>
    ///     The saved text of an entry in today's form. Expected outcome: for Reflection in an Appearance section a
    ///     number becomes "true" (100) or "false" (0-99); every other value is returned as it is.
    /// </summary>
    internal static string MigrateValue(string newSection, string key, string value)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"BubbleSections.MigrateValue(newSection={newSection}, key={key}, value={value})");
        }

        // Stryker disable once String : the replacement text of the null guard is not an integer either, TryParse fails
        // the same way (equivalent mutant)
        bool isOldReflection = IsAppearance(newSection) && key == ReflectionKey &&
                               int.TryParse((value ?? "").Trim(), out _);
        if (!isOldReflection)
        {
            string migrateValue = value;
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"BubbleSections.MigrateValue: returns {migrateValue} (line 210)");
            }

            {
                string migrateValueValue = migrateValue;
                if (RuleLog.IsOn())
                {
                    RuleLog.Verbose($"BubbleSections.MigrateValue: returns {migrateValueValue} (line 213)");
                }

                return migrateValueValue;
            }
        }

        {
            string migrateValueResult = int.Parse(value.Trim()) >= OldReflectionOn ? "true" : "false";
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"BubbleSections.MigrateValue: returns {migrateValueResult} (line 220)");
            }

            {
                string migrateValue2 = migrateValueResult;
                if (RuleLog.IsOn())
                {
                    RuleLog.Verbose($"BubbleSections.MigrateValue: returns {migrateValue2} (line 223)");
                }

                return migrateValue2;
            }
        }
    }
}
