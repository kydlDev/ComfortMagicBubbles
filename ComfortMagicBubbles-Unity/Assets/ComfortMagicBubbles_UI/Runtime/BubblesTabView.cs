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
            if (page.AutoFade != null) c.Add(AutoFade(page.AutoFade));
            UiLog.Verbose("BubblesTabView: built, " + page.Kinds.Count + " kind(s), auto-fade block " + (page.AutoFade != null));
            return c;
        }

        /// <summary>
        /// The auto-fade block (D-019): the functionality switch, the blend time and, per rule, a switch, how far it dims and its own numbers.
        /// It is not tied to the bubble kind above: the rules dim every bubble the same way. Changes go straight to the config entries.
        /// </summary>
        static VisualElement AutoFade(AutoFadePage fade)
        {
            var box = new VisualElement();
            box.Add(UiControls.Heading("Auto-fade"));
            box.Add(UiControls.Note("Bubbles dim by themselves where they block the view. When several rules apply, the strongest fade wins. 'Fade to' = how much of the normal look is left (100 = not at all, 0 = invisible)."));
            box.Add(UiControls.Toggle("Auto-fade on", fade.Enabled, fade.OnEnabled));
            if (fade.Blend != null) box.Add(Number(fade.Blend));
            foreach (var rule in fade.Rules)
            {
                box.Add(UiControls.Heading(rule.Title));
                if (!string.IsNullOrEmpty(rule.Note)) box.Add(UiControls.Note(rule.Note));
                box.Add(UiControls.Toggle("Enabled", rule.On, rule.OnOn));
                box.Add(UiControls.Row("Fade to (%)", UiControls.Slider(0, 100, rule.FadeToPercent, "0", v => rule.OnFadeTo((int)Math.Round(v)))));
                foreach (var number in rule.Numbers) box.Add(Number(number));
            }

            return box;
        }

        static VisualElement Number(FadeNumberPage number) =>
            UiControls.Row(number.Label, UiControls.Slider(number.Min, number.Max, number.Value, number.WholeNumbers ? "0" : "0.0", number.OnValue));

        static void Fill(VisualElement content, BubbleKindPage kind)
        {
            content.Clear();
            content.Add(UiControls.Heading("Look - " + kind.Title));
            content.Add(UiControls.Note("The same for every bubble of this weapon, whoever wears it, and for every colour below."));
            content.Add(UiControls.Row("Opacity (%)", UiControls.Slider(0, 100, kind.Opacity, "0", v => kind.OnOpacity((int)Math.Round(v)))));
            content.Add(UiControls.Toggle("Distortion-free (no bending of the view)", kind.DistortionFree, kind.OnDistortionFree));
            content.Add(UiControls.Row("Reflection (%)", UiControls.Slider(0, 100, kind.Reflection, "0", v => kind.OnReflection((int)Math.Round(v)))));
            if (kind.Pattern != null) AddPattern(content, kind);
            content.Add(UiControls.Heading("Colour - " + kind.Title));
            content.Add(UiControls.Note("An extra on top of the look. 'Default color' ON keeps the game's own colour for that target; turn it OFF to use the colour you pick."));
            foreach (var row in kind.Rows) content.Add(Row(row));
        }

        /// <summary>The pattern block: a drop-down with the patterns and the strength / speed / density sliders (shown for every pattern but the game's own).</summary>
        static void AddPattern(VisualElement content, BubbleKindPage kind)
        {
            var pattern = kind.Pattern;
            content.Add(UiControls.Heading("Pattern - " + kind.Title));
            content.Add(UiControls.Note("Draws a pattern on the bubble. It uses the colour you pick below (or its own colour while 'Default color' is on), the opacity, reflection and distortion settings above."));
            var sliders = new VisualElement();
            sliders.Add(UiControls.Row("Strength (%)", UiControls.Slider(0, 200, pattern.Strength, "0", v => pattern.OnStrength((int)Math.Round(v)))));
            sliders.Add(UiControls.Row("Speed (%)", UiControls.Slider(0, 400, pattern.Speed, "0", v => pattern.OnSpeed((int)Math.Round(v)))));
            sliders.Add(UiControls.Row("Density (%)", UiControls.Slider(25, 400, pattern.Density, "0", v => pattern.OnDensity((int)Math.Round(v)))));
            sliders.style.display = pattern.Chosen == pattern.Choices[0] ? DisplayStyle.None : DisplayStyle.Flex;
            content.Add(UiControls.Row("Pattern", UiControls.Dropdown(pattern.Choices, pattern.Chosen, t => t, chosen =>
            {
                pattern.OnChosen(chosen);
                sliders.style.display = chosen == pattern.Choices[0] ? DisplayStyle.None : DisplayStyle.Flex;
            })));
            content.Add(sliders);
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
