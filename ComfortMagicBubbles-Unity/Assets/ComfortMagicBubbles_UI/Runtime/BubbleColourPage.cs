// BubbleColourPage.cs - One colour row of a bubble kind: who it is for, "Default color" (game colour, priority ...

using System;
using System.Collections.Generic;
using KydlCore.Ui;
using UnityEngine;

namespace ComfortMagicBubbles.Ui;

/// <summary>
///     One colour row of a bubble kind: who it is for, "Default color" (game colour, priority 1) and the picked colour.
///     Plain data + callbacks.
/// </summary>
internal sealed class BubbleRowPage
{
    internal BubbleRowPage(string label, bool useGame, string hex, Action<bool> onUseGame, Action<string> onHex)
    {
        Label = label;
        UseGame = useGame;
        Hex = hex;
        OnUseGame = onUseGame ?? (v => { });
        OnHex = onHex ?? (v => { });
    }

    internal string Label { get; }
    internal bool UseGame { get; }

    /// "#RRGGBB".
    internal string Hex { get; }

    internal Action<bool> OnUseGame { get; }
    internal Action<string> OnHex { get; }
}

/// <summary>
///     The data contract of the Colour panel at the end of a staff's tab in the KY hub (user, 2026-11-17: the Colour
///     panel moved from the Bubbles tab into the tab of each staff): the kind's name and its colour rows. Filled by
///     src/Presentation/Hub/ViewModels/ColourPageModel or by the Unity preview. No game types.
/// </summary>
internal sealed class BubbleKindPage
{
    internal BubbleKindPage(string title, IList<BubbleRowPage> rows, Func<string, GameObject> makeModel = null,
        string modelId = null, KyViewerSettings viewer = null)
    {
        Title = title;
        Rows = rows ?? new List<BubbleRowPage>();
        MakeModel = makeModel;
        ModelId = modelId;
        Viewer = viewer;
    }

    internal string Title { get; }
    internal IList<BubbleRowPage> Rows { get; }

    /// <summary>
    ///     Makes the 3D preview of the bubble (T-012: the DESIGN only - shape, pattern, reflection); null = no preview
    ///     (the Unity preview and the unit tests).
    /// </summary>
    internal Func<string, GameObject> MakeModel { get; }

    /// <summary>What the preview shows (the id the game side turns into a bubble).</summary>
    internal string ModelId { get; }

    /// <summary>
    ///     The settings the preview shows as one value (Equals tells a change); null = they never change (the Unity
    ///     preview).
    /// </summary>
    internal Func<object> Design { get; set; }

    /// <summary>
    ///     The preview's own place in the 3D scene: a view that has just closed is not in the next one's picture.
    /// </summary>
    internal int Slot { get; set; }

    /// <summary>The viewer's settings; null = the defaults.</summary>
    internal KyViewerSettings Viewer { get; }
}
