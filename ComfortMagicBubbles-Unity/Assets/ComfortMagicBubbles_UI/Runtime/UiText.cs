using System.Collections.Generic;

namespace ComfortMagicBubbles.Ui
{
    /// <summary>
    /// Player-facing text of the mod, English only (user rule: no other languages). Shared by the game (registered with Jotunn in Plugin.Awake through KydlCore.Common.Loc)
    /// and the Unity preview (English). Every key starts with "comfortmagicbubbles_" so it never clashes with another mod.
    /// </summary>
    internal static class UiText
    {
        internal static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "comfortmagicbubbles_menu_title", "ComfortMagicBubbles" },
            { "comfortmagicbubbles_menu_footer", "Esc to close" },
            { "comfortmagicbubbles_tab_example", "Example" },
            { "comfortmagicbubbles_tab_settings", "Settings" },
            { "comfortmagicbubbles_tab_example_section", "Example" },
            { "comfortmagicbubbles_tab_example_note", "This is the starting tab of the mod in the KY hub (F6). Replace its content in ExampleTabView." },
            { "comfortmagicbubbles_tab_example_slider", "Example value" },
        };


        /// English text (the Unity preview; the game reads the same table through Jotunn).
        internal static string English(string key)
        {
            string s;
            return En.TryGetValue(key, out s) ? s : key;
        }
    }
}
