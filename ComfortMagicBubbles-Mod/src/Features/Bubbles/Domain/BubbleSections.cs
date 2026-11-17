using System;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
/// The names of the bubble kinds as the player sees them (config sections, hub) and the move of config entries saved under the names of
/// version 1.0.0. User, 2026-11-16: the staves carry their English in-game names ("Staff of Protection", "Northern Vengeance"), the main
/// settings of a kind are its "Appearance" (never "Look"), and Reflection is a switch (it was 0-100, where 0-99 all looked the same).
/// Pure: no Unity / BepInEx types.
/// </summary>
internal static class BubbleSections
{
    internal const string Separator = " - ", Appearance = "Appearance", OldAppearance = "Look", ReflectionKey = "Reflection";
    const int OldReflectionOn = 100;

    /// <summary>The name of a bubble kind.</summary>
    internal static string Kind(BubbleKind kind)
    {
        switch (kind)
        {
            case BubbleKind.StaffShield: return "Staff of Protection";
            case BubbleKind.FrostOrbs: return "Northern Vengeance";
            default: return "Goblin Shaman shield";
        }
    }

    /// <summary>The name the kind had in version 1.0.0 (the same for the Goblin Shaman shield).</summary>
    internal static string OldKind(BubbleKind kind)
    {
        switch (kind)
        {
            case BubbleKind.StaffShield: return "Staff of Shield";
            case BubbleKind.FrostOrbs: return "Staff of Frost Orbs";
            default: return "Goblin Shaman shield";
        }
    }

    /// <summary>The config section with a kind's main settings.</summary>
    internal static string AppearanceOf(BubbleKind kind) => Kind(kind) + Separator + Appearance;

    /// <summary>True for a section with a kind's main settings (a change in it restyles the bubbles).</summary>
    internal static bool IsAppearance(string section) => section != null && section.EndsWith(Separator + Appearance, StringComparison.Ordinal);

    /// <summary>
    /// True for a section of one kind's colour rows ("Staff of Protection - Yourself", "... - Player: Bjorn"): the sections of the kind other than its
    /// Appearance. The F6 hub draws these as the kind's Colour panel instead of plain entries (user, 2026-11-17); a section of another kind, or one
    /// that is not a bubble section ("General", "Auto-fade"), is not one.
    /// </summary>
    internal static bool IsColour(string section, BubbleKind kind) =>
        section != null && section.StartsWith(Kind(kind) + Separator, StringComparison.Ordinal) && !IsAppearance(section);

    /// <summary>
    /// Where a section saved by version 1.0.0 lives now. Expected outcome: the new section name ("Staff of Shield - Look" becomes
    /// "Staff of Protection - Appearance", "Staff of Frost Orbs - Yourself" becomes "Northern Vengeance - Yourself"); the section itself when
    /// nothing changed for it or it is not a bubble section.
    /// </summary>
    internal static string Migrate(string section)
    {
        if (string.IsNullOrEmpty(section)) return section;
        foreach (BubbleKind kind in Enum.GetValues(typeof(BubbleKind)))
        {
            var prefix = OldKind(kind) + Separator;
            if (!section.StartsWith(prefix, StringComparison.Ordinal)) continue;
            var rest = section.Substring(prefix.Length);
            return Kind(kind) + Separator + (rest == OldAppearance ? Appearance : rest);
        }

        return section;
    }

    /// <summary>
    /// The saved text of an entry in today's form. Expected outcome: for Reflection in an Appearance section a number becomes "true" (100)
    /// or "false" (0-99); every other value is returned as it is.
    /// </summary>
    internal static string MigrateValue(string newSection, string key, string value)
    {
        // Stryker disable once String : the replacement text of the null guard is not an integer either, TryParse fails the same way (equivalent mutant)
        var isOldReflection = IsAppearance(newSection) && key == ReflectionKey && int.TryParse((value ?? "").Trim(), out _);
        if (!isOldReflection) return value;
        return int.Parse(value.Trim()) >= OldReflectionOn ? "true" : "false";
    }
}
