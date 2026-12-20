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
        { "comfortmagicbubbles_tab_settings", "Settings" }
    };


    /// English text (the Unity preview; the game reads the same table through KydlCore.Common.Loc).
    internal static string English(string key)
    {
        string s;
        return En.TryGetValue(key, out s) ? s : key;
    }
}
