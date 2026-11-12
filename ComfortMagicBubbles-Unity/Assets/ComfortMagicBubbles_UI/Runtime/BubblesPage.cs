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

    /// <summary>One bubble kind (weapon): its main look (opacity, distortion-free; the same for every wearer) and its colour rows.</summary>
    internal sealed class BubbleKindPage
    {
        internal string Title { get; }
        internal int Opacity { get; }
        internal bool DistortionFree { get; }
        internal Action<int> OnOpacity { get; }
        internal Action<bool> OnDistortionFree { get; }
        internal IList<BubbleRowPage> Rows { get; }

        internal BubbleKindPage(string title, int opacity, bool distortionFree, Action<int> onOpacity, Action<bool> onDistortionFree, IList<BubbleRowPage> rows)
        {
            Title = title; Opacity = opacity; DistortionFree = distortionFree;
            OnOpacity = onOpacity ?? (v => { });
            OnDistortionFree = onDistortionFree ?? (v => { });
            Rows = rows ?? new List<BubbleRowPage>();
        }
    }

    /// <summary>The data contract of the Bubbles tab (filled by src/Presentation/Hub/ViewModels/BubblesPageModel or by the Unity preview). No game types.</summary>
    internal sealed class BubblesPage
    {
        internal IList<BubbleKindPage> Kinds { get; }

        internal BubblesPage(IList<BubbleKindPage> kinds) { Kinds = kinds ?? new List<BubbleKindPage>(); }
    }
}
