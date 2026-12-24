// UiText.cs - Player-facing text of the mod, English only (user rule: no other languages). Shared by ...

using System;
using System.Collections.Generic;

namespace ComfortMagicBubbles.Ui;

/// <summary>
///     Player-facing text of the mod, English only (user rule: no other languages). Shared by the game (registered in
///     Plugin.Awake through KydlCore.Common.Loc) and the Unity preview (English). Every key starts with
///     "comfortmagicbubbles_" so it never clashes with another mod.
/// </summary>
internal static class UiText
{
    internal static readonly Dictionary<string, string> En = new()
    {
        { "comfortmagicbubbles_menu_title", "ComfortMagicBubbles" },
        { "comfortmagicbubbles_menu_footer", "Esc to close" },
        { "comfortmagicbubbles_tab_settings", "Settings" },
        {
            "comfortmagicbubbles_colour_help",
            "An extra on top of the appearance. 'Default color' ON keeps the game's own colour for that target. " +
            "'Pick colour', then Apply: the colour is saved and 'Default color' is turned off, so it is used. The " +
            "small square shows the saved colour (faded while 'Default color' is on)."
        },
        { "comfortmagicbubbles_colour_apply_note", "Saves the colour and turns 'Default color' off for this row." },
        { "comfortmagicbubbles_colour_default", "Default color" },
        { "comfortmagicbubbles_colour_apply", "Apply" },
        { "comfortmagicbubbles_colour_pick", "Pick colour" },
        { "comfortmagicbubbles_colour_title", "Colour - {0}" },
        { "comfortmagicbubbles_colour_unused", " (not used while 'Default color' is on)" },
        { "comfortmagicbubbles_preview_title", "Bubble design - {0}" },
        {
            "comfortmagicbubbles_preview_hint",
            "Drag to turn the bubble, mouse wheel to zoom. Shows the design only (any colour); it follows the " +
            "settings above."
        },
        { "comfortmagicbubbles_preview_reset", "Reset view" },
        { "comfortmagicbubbles_preview_none", "The preview is not available here." },
        { "comfortmagicbubbles_name_staff_of_protection", "Staff of Protection" },
        { "comfortmagicbubbles_name_northern_vengeance", "Northern Vengeance" },
        { "comfortmagicbubbles_name_goblin_shaman_shield", "Goblin Shaman shield" },
        { "comfortmagicbubbles_name_yourself", "Yourself" },
        { "comfortmagicbubbles_name_other_players", "Other players" },
        { "comfortmagicbubbles_name_tamed_animals", "Tamed animals" },
        { "comfortmagicbubbles_name_other_creatures", "Other creatures" }
    };

    /// Where the views get their texts: the English table in the Unity preview, KydlCore's Loc in the game
    /// (Plugin.Awake).
    internal static Func<string, string> Source { get; set; } = English;

    /// The text of that key as the player sees it.
    internal static string Shown(string key)
    {
        return Source(key);
    }

    /// The name of a bubble kind or a colour row as the player sees it; a name not in the table (a player) as it is.
    internal static string Name(string english)
    {
        string key = "comfortmagicbubbles_name_" + english.ToLowerInvariant().Replace(' ', '_');
        return En.ContainsKey(key) ? Shown(key) : english;
    }

    /// English text (the Unity preview; the game reads the same table through KydlCore.Common.Loc).
    internal static string English(string key)
    {
        string s;
        return En.TryGetValue(key, out s) ? s : key;
    }
}
