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
    private const int HexLength = 7;
    private const long FollowMs = 100;

    internal static VisualElement Build(BubbleKindPage kind)
    {
        var panel = new VisualElement();
        panel.style.flexShrink = 0;
        // T-012 (user 2026-11-27): the bubble's design in 3D, so people see what to expect; it follows the pattern,
        // reflection, opacity and distortion settings.
        if (kind.MakeModel != null)
        {
            var viewer = new KyViewer(kind.MakeModel, new KyViewerOptions
            {
                Settings = kind.Viewer,
                Slot = kind.Slot,
                Hint = UiText.Shown("comfortmagicbubbles_preview_hint"),
                ResetText = UiText.Shown("comfortmagicbubbles_preview_reset"),
                Unavailable = UiText.Shown("comfortmagicbubbles_preview_none")
            });
            panel.Add(viewer.Root);
            string title = string.Format(UiText.Shown("comfortmagicbubbles_preview_title"), UiText.Name(kind.Title));
            viewer.Show(kind.ModelId, title);
            Follow(viewer, kind, title);
        }

        panel.Add(UiControls.Heading(string.Format(UiText.Shown("comfortmagicbubbles_colour_title"),
            UiText.Name(kind.Title))));
        panel.Add(UiControls.Note(UiText.Shown("comfortmagicbubbles_colour_help")));
        foreach (BubbleRowPage row in kind.Rows)
        {
            panel.Add(Row(row));
        }

        UiLog.Verbose("ColourPanelView: built for " + kind.Title + ", " + kind.Rows.Count + " row(s)");
        return panel;
    }

    /// The view is a picture that is drawn only when told to: a changed setting draws it again, from the same side.
    private static void Follow(KyViewer viewer, BubbleKindPage kind, string title)
    {
        if (kind.Design != null)
        {
            object drawn = kind.Design();
            viewer.Root.schedule.Execute(() =>
            {
                object now = kind.Design();
                if (!now.Equals(drawn))
                {
                    drawn = now;
                    viewer.Show(kind.ModelId, title, true);
                }
            }).Every(FollowMs);
        }

        UiLog.Verbose("ColourPanelView.Follow: " + kind.Title + ", follows the settings " + (kind.Design != null));
    }

    /// <summary>
    ///     One colour row: "Default color" switch + "Pick colour". The picker only PREVIEWS (user, 2026-11-13: an Apply
    ///     button); Apply saves the colour and turns "Default color" off for the row (with it on, a picked colour is
    ///     never used - the user's first test changed nothing for that reason), then closes the picker. Closing with
    ///     "Pick colour" without Apply drops the change; the picker reopens at the saved colour.
    /// </summary>
    private static VisualElement Row(BubbleRowPage row)
    {
        return new RowView(row).Create();
    }

    /// The state and the controls of one colour row.
    private sealed class RowView
    {
        private readonly VisualElement _panel = new();
        private readonly BubbleRowPage _row;
        private readonly VisualElement _swatch = new();
        private readonly VisualElement _toggleSlot = new();
        private TextField _hexField;
        private UiColorPicker _picker;
        private string _saved, _pending;
        private bool _useGame, _open;

        internal RowView(BubbleRowPage row)
        {
            _row = row;
            _saved = row.Hex;
            _pending = row.Hex;
            _useGame = row.UseGame;
        }

        internal VisualElement Create()
        {
            var box = new VisualElement();
            box.style.flexShrink = 0;

            // The saved colour, always visible on the row (user, 2026-11-13); dimmed while "Default color" is on (the
            // colour is then not used).
            _swatch.style.width = Number28;
            _swatch.style.height = Number22;
            _swatch.style.flexShrink = 0;
            _swatch.style.marginLeft = Number6;
            UiKit.Radius(_swatch, Number4);
            UiKit.Borders(_swatch, 1, UiKit.Border);
            _toggleSlot.style.flexShrink = 0;
            ShowToggle(_useGame);
            ShowSwatch();

            _picker = new UiColorPicker(_saved, hex => _pending = hex, false);
            _hexField = _picker.Root.Q<TextField>();
            _panel.style.flexShrink = 0;
            _panel.style.display = DisplayStyle.None;
            _panel.Add(_picker.Root);

            Button apply = UiControls.Button(UiText.Shown("comfortmagicbubbles_colour_apply"), Apply, true);
            _panel.Add(UiControls.Line(apply,
                UiControls.Note(UiText.Shown("comfortmagicbubbles_colour_apply_note"))));
            Button edit = UiControls.Button(UiText.Shown("comfortmagicbubbles_colour_pick"), () => SetOpen(!_open));

            // Fixed names so TestLab drives this row like a player (click / type by object name): CmbPick_<Row>,
            // CmbHex_<Row>, CmbApply_<Row>.
            string id = _row.Label.Replace(" ", "");
            edit.name = "CmbPick_" + id;
            apply.name = "CmbApply_" + id;
            if (_hexField != null)
            {
                _hexField.name = "CmbHex_" + id;
            }

            box.Add(UiControls.Row(UiText.Name(_row.Label), UiControls.Line(_toggleSlot, edit, _swatch)));
            box.Add(_panel);
            return box;
        }

        private void ShowSwatch()
        {
            if (ColorUtility.TryParseHtmlString(_saved, out Color c))
            {
                _swatch.style.backgroundColor = c;
            }

            _swatch.style.opacity = _useGame ? Number0p35 : 1f;
            _swatch.tooltip = _saved + (_useGame ? UiText.Shown("comfortmagicbubbles_colour_unused") : "");
        }

        private void ShowToggle(bool on)
        {
            _toggleSlot.Clear();
            _toggleSlot.Add(UiControls.Toggle(UiText.Shown("comfortmagicbubbles_colour_default"), on, v =>
            {
                _useGame = v;
                _row.OnUseGame(v);
                ShowSwatch();
            }));
        }

        private void SetOpen(bool value)
        {
            _open = value;
            if (_open && ColorUtility.TryParseHtmlString(_saved, out Color c))
            {
                _picker.Set(c);
                _pending = _saved;
            }

            _panel.style.display = _open ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// The picker keeps its hex box equal to the colour shown (sliders and swatches write it too), so the box is
        /// the truth: text put into it without a change event (TestLab's `type`, a paste) is applied as well. Anything
        /// that is not #RRGGBB keeps `pending`.
        private void TakeTypedHex()
        {
            string typed = _hexField != null ? _hexField.value?.Trim() : null;
            if (!string.IsNullOrEmpty(typed))
            {
                string withHash = typed.StartsWith("#") ? typed : "#" + typed;
                if (withHash.Length == HexLength && ColorUtility.TryParseHtmlString(withHash, out _))
                {
                    _pending = withHash.ToUpperInvariant();
                }
            }
        }

        /// Saves the picked colour and turns "Default color" off for the row, then closes the picker.
        private void Apply()
        {
            TakeTypedHex();
            _row.OnHex(_pending);
            _saved = _pending;
            if (_useGame)
            {
                _useGame = false;
                _row.OnUseGame(false);
                ShowToggle(false);
            }

            ShowSwatch();
            SetOpen(false);
        }
    }
}
