// ColourPageModel.cs - WHAT the Colour panel of a staff's tab shows: built from the config entries every time ...

using System.Collections.Generic;
using ComfortMagicBubbles.Configuration;
using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Features.Bubbles.Infrastructure;
using ComfortMagicBubbles.Integrations.Unity;
using ComfortMagicBubbles.Integrations.Valheim;
using ComfortMagicBubbles.Ui;
using KydlCore.Common;

namespace ComfortMagicBubbles.Presentation.Hub.ViewModels;

/// <summary>
///     WHAT the Colour panel of a staff's tab shows: built from the config entries every time the tab opens, so the hub
///     always shows what the config file says. A change in the hub is written straight into the config entry (the same
///     entry the file holds), which restyles the bubbles on screen at once. Everything else of a staff (appearance,
///     pattern) and the auto-fade rules are plain config entries drawn by KydlCore.
/// </summary>
internal static class ColourPageModel
{
    /// <summary>
    ///     The colour rows of one bubble kind (yourself, other players, tames, every known player). Expected outcome:
    ///     the page, with no rows while none are bound.
    /// </summary>
    internal static BubbleKindPage Build(BubblesFeature feature, BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ColourPageModel.Build(feature={feature}, kind={kind})");
        }

        var rows = new List<BubbleRowPage>();
        foreach (KeyValuePair<string, BubbleRowEntries> pair in feature.Colors.RowsOf(kind))
        {
            BubbleRowEntries entries = pair.Value;
            rows.Add(new BubbleRowPage(pair.Key, entries.UseGame.Value, entries.Hex, on => entries.UseGame.Value = on,
                hex => entries.SetHex(hex)));
        }

        // T-012: the design preview; the scene is made when the panel is drawn and disposed by the viewport (one rig
        // per tab open).
        var viewer = new ViewerSettings { FrameHeight = 280f, Margin = 0.2f };
        viewer.Clamp();
        {
            var build = new BubbleKindPage(BubbleLabels.Kind(kind), rows,
                () => ViewerScene.Make(BubblePreviewModel.Make, viewer), kind.ToString(), viewer);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ColourPageModel.Build: returns {build} (line 49)");
            }

            {
                BubbleKindPage buildResult = build;
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"ColourPageModel.Build: returns {buildResult} (line 52)");
                }

                return buildResult;
            }
        }
    }
}
