// ColourPanelView.cs - WHAT the Colour panel shows at the end of a staff's tab in the KY hub (user, ...

using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace ComfortMagicBubbles.Ui;

/// <summary>
///     WHAT the Colour panel shows at the end of a staff's tab in the KY hub (user, 2026-11-17: it moved here from the
///     Bubbles tab, which is gone): one colour row per target (yourself, other players, tames, each known player):
///     "Default color" switch + "Pick colour". The extended colour editor (swatches, Red / Green / Blue, Hex, Apply)
///     opens under a row ONLY when "Pick colour" is clicked. Values and callbacks come in through
///     <see cref="BubbleKindPage" />; every change goes straight to the config entries (the mod side), so the hub and
///     the config file stay in sync.
/// </summary>
internal static class ColourPanelView
{
    private const float Number0p35 = 0.35f;
    private const int Number4 = 4;
    private const int Number6 = 6;
    private const int Number22 = 22;
    private const int Number28 = 28;

    internal static VisualElement Build(BubbleKindPage kind)
    {
        var panel = new VisualElement();
        panel.style.flexShrink = 0;
        // T-012 (user 2026-11-27): the bubble's design in 3D, so people see what to expect; it follows the pattern,
        // reflection, opacity and distortion settings.
        if (kind.MakeScene != null)
        {
            panel.Add(ModelViewportView.Build("Bubble design - " + kind.Title, kind.ModelId, kind.MakeScene,
                kind.Viewer ?? new ViewerSettings(),
                "Drag to turn the bubble, mouse wheel to zoom. Shows the design only (any colour); it follows the " +
                "settings above.",
                "Reset view", "The preview is not available here."));
        }

        panel.Add(UiControls.Heading("Colour - " + kind.Title));
        panel.Add(UiControls.Note(
            "An extra on top of the appearance. 'Default color' ON keeps the game's own colour for that target. " +
            "'Pick colour', then Apply: the colour is saved and 'Default color' is turned off, so it is used. " +
            "The small square shows the saved colour (faded while 'Default color' is on)."));
        foreach (BubbleRowPage row in kind.Rows)
        {
            panel.Add(Row(row));
        }

        UiLog.Verbose("ColourPanelView: built for " + kind.Title + ", " + kind.Rows.Count + " row(s)");
        return panel;
    }

    /// <summary>
    ///     One colour row: "Default color" switch + "Pick colour". The picker only PREVIEWS (user, 2026-11-13: an Apply
    ///     button); Apply saves the colour and turns "Default color" off for the row (with it on, a picked colour is
    ///     never used - the user's first test changed nothing for that reason), then closes the picker. Closing with
    ///     "Pick colour" without Apply drops the change; the picker reopens at the saved colour.
    /// </summary>
    private static VisualElement Row(BubbleRowPage row)
    {
        var box = new VisualElement();
        box.style.flexShrink = 0;
        string saved = row.Hex, pending = row.Hex;
        bool useGame = row.UseGame;

        // The saved colour, always visible on the row (user, 2026-11-13); dimmed while "Default color" is on (the
        // colour is then not used).
        var swatch = new VisualElement();
        swatch.style.width = Number28;
        swatch.style.height = Number22;
        swatch.style.flexShrink = 0;
        swatch.style.marginLeft = Number6;
        UiKit.Radius(swatch, Number4);
        UiKit.Borders(swatch, 1, UiKit.Border);

        void ShowSwatch()
        {
            if (ColorUtility.TryParseHtmlString(saved, out Color c))
            {
                swatch.style.backgroundColor = c;
            }

            swatch.style.opacity = useGame ? Number0p35 : 1f;
            swatch.tooltip = saved + (useGame ? " (not used while 'Default color' is on)" : "");
        }

        var toggleSlot = new VisualElement();
        toggleSlot.style.flexShrink = 0;

        void ShowToggle(bool on)
        {
            toggleSlot.Clear();
            toggleSlot.Add(UiControls.Toggle("Default color", on, v =>
            {
                useGame = v;
                row.OnUseGame(v);
                ShowSwatch();
            }));
        }

        ShowToggle(useGame);
        ShowSwatch();

        var picker = new UiColorPicker(saved, hex => pending = hex, false);
        TextField hexField = picker.Root.Q<TextField>();
        var panel = new VisualElement();
        panel.style.flexShrink = 0;
        panel.style.display = DisplayStyle.None;
        panel.Add(picker.Root);
        bool open = false;

        void SetOpen(bool value)
        {
            open = value;
            if (open && ColorUtility.TryParseHtmlString(saved, out Color c))
            {
                picker.Set(c);
                pending = saved;
            }

            panel.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
        }

        Button apply = UiControls.Button("Apply", () =>
        {
            // The picker keeps its hex box equal to the colour shown (sliders and swatches write it too), so the box is
            // the truth: text put into it without a change event (TestLab's `type`, a paste) is applied as well.
            // Anything that is not #RRGGBB keeps `pending`.
            string typed = hexField != null ? hexField.value?.Trim() : null;
            if (!string.IsNullOrEmpty(typed))
            {
                string withHash = typed.StartsWith("#") ? typed : "#" + typed;
                if (withHash.Length == 7 && ColorUtility.TryParseHtmlString(withHash, out _))
                {
                    pending = withHash.ToUpperInvariant();
                }
            }

            row.OnHex(pending);
            saved = pending;
            if (useGame)
            {
                useGame = false;
                row.OnUseGame(false);
                ShowToggle(false);
            }

            ShowSwatch();
            SetOpen(false);
        }, true);
        panel.Add(UiControls.Line(apply,
            UiControls.Note("Saves the colour and turns 'Default color' off for this row.")));

        Button edit = UiControls.Button("Pick colour", () => SetOpen(!open));

        // Fixed names so TestLab drives this row like a player (click / type by object name): CmbPick_<Row>,
        // CmbHex_<Row>, CmbApply_<Row>.
        string id = row.Label.Replace(" ", "");
        edit.name = "CmbPick_" + id;
        apply.name = "CmbApply_" + id;
        if (hexField != null)
        {
            hexField.name = "CmbHex_" + id;
        }

        box.Add(UiControls.Row(row.Label, UiControls.Line(toggleSlot, edit, swatch)));
        box.Add(panel);
        return box;
    }
}
