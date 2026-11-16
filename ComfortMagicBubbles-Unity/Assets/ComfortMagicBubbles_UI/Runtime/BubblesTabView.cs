using System;
using System.Collections.Generic;
using KydlCore.Ui;
using UnityEngine.UIElements;

namespace ComfortMagicBubbles.Ui
{
    /// <summary>
    /// WHAT the Bubbles tab shows in the KY hub: a drop-down picks the bubble kind (weapon); below it the appearance (opacity, distortion-free, reflection - the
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
            box.Add(UiControls.Note("Bubbles dim by themselves where they block the view. When several rules apply, the strongest fade wins. 'Fade to' = how much of the normal appearance is left (100 = not at all, 0 = invisible)."));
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
            content.Add(UiControls.Heading("Appearance - " + kind.Title));
            content.Add(UiControls.Note("The same for every bubble of this weapon, whoever wears it, and for every colour below."));
            content.Add(UiControls.Row("Opacity (%)", UiControls.Slider(0, 100, kind.Opacity, "0", v => kind.OnOpacity((int)Math.Round(v)))));
            content.Add(UiControls.Toggle("Distortion-free (no bending of the view)", kind.DistortionFree, kind.OnDistortionFree));
            content.Add(UiControls.Toggle("Reflection (the game's own shine; off = clear glass)", kind.Reflection, kind.OnReflection));
            if (kind.Pattern != null) AddPattern(content, kind);
            content.Add(UiControls.Heading("Colour - " + kind.Title));
            content.Add(UiControls.Note("An extra on top of the appearance. 'Default color' ON keeps the game's own colour for that target. 'Pick colour', then Apply: the colour is saved and 'Default color' is turned off, so it is used. The small square shows the saved colour (faded while 'Default color' is on)."));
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

        /// <summary>
        /// One colour row: "Default color" switch + "Pick colour". The picker only PREVIEWS (user, 2026-11-13: an Apply button); Apply saves the colour
        /// and turns "Default color" off for the row (with it on, a picked colour is never used - the user's first test changed nothing for that
        /// reason), then closes the picker. Closing with "Pick colour" without Apply drops the change; the picker reopens at the saved colour.
        /// </summary>
        static VisualElement Row(BubbleRowPage row)
        {
            var box = new VisualElement(); box.style.flexShrink = 0;
            string saved = row.Hex, pending = row.Hex;
            bool useGame = row.UseGame;

            // The saved colour, always visible on the row (user, 2026-11-13); dimmed while "Default color" is on (the colour is then not used).
            var swatch = new VisualElement(); swatch.style.width = 28; swatch.style.height = 22; swatch.style.flexShrink = 0; swatch.style.marginLeft = 6;
            UiKit.Radius(swatch, 4); UiKit.Borders(swatch, 1, UiKit.Border);
            void ShowSwatch()
            {
                if (UnityEngine.ColorUtility.TryParseHtmlString(saved, out var c)) swatch.style.backgroundColor = c;
                swatch.style.opacity = useGame ? 0.35f : 1f;
                swatch.tooltip = saved + (useGame ? " (not used while 'Default color' is on)" : "");
            }

            var toggleSlot = new VisualElement(); toggleSlot.style.flexShrink = 0;
            void ShowToggle(bool on)
            {
                toggleSlot.Clear();
                toggleSlot.Add(UiControls.Toggle("Default color", on, v => { useGame = v; row.OnUseGame(v); ShowSwatch(); }));
            }
            ShowToggle(useGame);
            ShowSwatch();

            var picker = new UiColorPicker(saved, hex => pending = hex, false);
            var hexField = picker.Root.Q<TextField>();
            var panel = new VisualElement(); panel.style.flexShrink = 0; panel.style.display = DisplayStyle.None;
            panel.Add(picker.Root);
            var open = false;
            void SetOpen(bool value)
            {
                open = value;
                if (open && UnityEngine.ColorUtility.TryParseHtmlString(saved, out var c)) { picker.Set(c); pending = saved; }
                panel.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            }

            var apply = UiControls.Button("Apply", () =>
            {
                // The picker keeps its hex box equal to the colour shown (sliders and swatches write it too), so the box is the truth: text put
                // into it without a change event (TestLab's `type`, a paste) is applied as well. Anything that is not #RRGGBB keeps `pending`.
                var typed = hexField != null ? hexField.value?.Trim() : null;
                if (!string.IsNullOrEmpty(typed))
                {
                    var withHash = typed.StartsWith("#") ? typed : "#" + typed;
                    if (withHash.Length == 7 && UnityEngine.ColorUtility.TryParseHtmlString(withHash, out _)) pending = withHash.ToUpperInvariant();
                }
                row.OnHex(pending);
                saved = pending;
                if (useGame) { useGame = false; row.OnUseGame(false); ShowToggle(false); }
                ShowSwatch();
                SetOpen(false);
            }, true);
            panel.Add(UiControls.Line(apply, UiControls.Note("Saves the colour and turns 'Default color' off for this row.")));

            var edit = UiControls.Button("Pick colour", () => SetOpen(!open));

            // Fixed names so TestLab drives this row like a player (click / type by object name): CmbPick_<Row>, CmbHex_<Row>, CmbApply_<Row>.
            var id = row.Label.Replace(" ", "");
            edit.name = "CmbPick_" + id;
            apply.name = "CmbApply_" + id;
            if (hexField != null) hexField.name = "CmbHex_" + id;

            box.Add(UiControls.Row(row.Label, UiControls.Line(toggleSlot, edit, swatch)));
            box.Add(panel);
            return box;
        }
    }
}
