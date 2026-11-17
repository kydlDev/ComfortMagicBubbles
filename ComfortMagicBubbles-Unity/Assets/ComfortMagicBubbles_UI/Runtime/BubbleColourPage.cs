using System;
using System.Collections.Generic;

namespace ComfortMagicBubbles.Ui
{
    /// <summary>One colour row of a bubble kind: who it is for, "Default color" (game colour, priority 1) and the picked colour. Plain data + callbacks.</summary>
    internal sealed class BubbleRowPage
    {
        internal string Label { get; }
        internal bool UseGame { get; }
        /// "#RRGGBB".
        internal string Hex { get; }
        internal Action<bool> OnUseGame { get; }
        internal Action<string> OnHex { get; }

        internal BubbleRowPage(string label, bool useGame, string hex, Action<bool> onUseGame, Action<string> onHex)
        {
            Label = label; UseGame = useGame; Hex = hex;
            OnUseGame = onUseGame ?? (v => { });
            OnHex = onHex ?? (v => { });
        }
    }

    /// <summary>
    /// The data contract of the Colour panel at the end of a staff's tab in the KY hub (user, 2026-11-17: the Colour panel moved from the
    /// Bubbles tab into the tab of each staff): the kind's name and its colour rows. Filled by src/Presentation/Hub/ViewModels/ColourPageModel
    /// or by the Unity preview. No game types.
    /// </summary>
    internal sealed class BubbleKindPage
    {
        internal string Title { get; }
        internal IList<BubbleRowPage> Rows { get; }

        internal BubbleKindPage(string title, IList<BubbleRowPage> rows)
        {
            Title = title;
            Rows = rows ?? new List<BubbleRowPage>();
        }
    }
}
