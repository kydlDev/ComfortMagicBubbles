using System;
using System.Collections.Generic;
using KydlCore.Ui;
using UnityEngine.UIElements;

namespace ComfortMagicBubbles.Ui
{
    /// <summary>
    /// WHAT the Bubbles tab shows in the KY hub: a drop-down picks the bubble kind (weapon); below it the main look (opacity, distortion-free - the
    /// same for every wearer) and one colour row per target (yourself, other players, tames, each known player): "Default color" switch + a colour
    /// editor that opens under the row. Values and callbacks come in through <see cref="BubblesPage"/>; every change goes straight to the config entries
    /// (the mod side), so the hub and the config file stay in sync.
    /// </summary>
    internal static class BubblesTabView
    {
        internal static VisualElement Build(Func<string, string> text, BubblesPage page)
        {
            var c = new VisualElement();
            if (page.Kinds.Count == 0) { c.Add(UiControls.Note("No bubble kinds.")); return c; }
            var titles = new List<string>();
            foreach (var k in page.Kinds) titles.Add(k.Title);
            var content = new VisualElement();
            c.Add(UiControls.Heading("Bubble"));
            c.Add(UiControls.Dropdown(titles, titles[0], t => t, chosen => Fill(content, page.Kinds[Math.Max(0, titles.IndexOf(chosen))])));
            c.Add(content);
            Fill(content, page.Kinds[0]);
            UiLog.Verbose("BubblesTabView: built, " + page.Kinds.Count + " kind(s)");
            return c;
        }

        static void Fill(VisualElement content, BubbleKindPage kind)
        {
            content.Clear();
            content.Add(UiControls.Heading("Look - " + kind.Title));
            content.Add(UiControls.Note("The same for every bubble of this weapon, whoever wears it, and for every colour below."));
            content.Add(UiControls.Row("Opacity (%)", UiControls.Slider(0, 100, kind.Opacity, "0", v => kind.OnOpacity((int)Math.Round(v)))));
            content.Add(UiControls.Toggle("Distortion-free (no bending of the view)", kind.DistortionFree, kind.OnDistortionFree));
            content.Add(UiControls.Heading("Colour - " + kind.Title));
            content.Add(UiControls.Note("An extra on top of the look. 'Default color' ON keeps the game's own colour for that target; turn it OFF to use the colour you pick."));
            foreach (var row in kind.Rows) content.Add(Row(row));
        }

        static VisualElement Row(BubbleRowPage row)
        {
            var box = new VisualElement(); box.style.flexShrink = 0;
            var picker = new UiColorPicker(row.Hex, hex => row.OnHex(hex), false);
            picker.Root.style.display = DisplayStyle.None;
            var open = false;
            var edit = UiControls.Button("Pick colour", () =>
            {
                open = !open;
                picker.Root.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            });
            box.Add(UiControls.Row(row.Label, UiControls.Line(UiControls.Toggle("Default color", row.UseGame, row.OnUseGame), edit)));
            box.Add(picker.Root);
            return box;
        }
    }
}
