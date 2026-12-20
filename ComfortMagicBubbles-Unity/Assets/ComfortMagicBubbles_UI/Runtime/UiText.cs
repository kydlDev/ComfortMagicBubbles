// UiText.cs - Player-facing text of the mod, English only (user rule: no other languages). Shared by ...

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
            "'Pick colour', then Apply: the colour is saved and 'Default color' is turned off, so it is used. " +
            "The small square shows the saved colour (faded while 'Default color' is on)."
        },
        { "comfortmagicbubbles_colour_apply_note", "Saves the colour and turns 'Default color' off for this row." },
        { "comfortmagicbubbles_colour_default", "Default color" },
        { "comfortmagicbubbles_colour_apply", "Apply" },
        { "comfortmagicbubbles_colour_pick", "Pick colour" },
        { "comfortmagicbubbles_zoom_in", "+" },
        { "comfortmagicbubbles_zoom_out", "-" },
        { "comfortmagicbubbles_reset", "Reset" }
    };


    /// English text (the Unity preview; the game reads the same table through KydlCore.Common.Loc).
    internal static string English(string key)
    {
        string s;
        return En.TryGetValue(key, out s) ? s : key;
    }
}
