using System;
using System.Collections.Generic;
using ComfortMagicBubbles.Configuration;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Features.Bubbles.Infrastructure;
using ComfortMagicBubbles.Ui;

namespace ComfortMagicBubbles.Presentation.Hub.ViewModels
{
    /// <summary>
    /// WHAT the Bubbles tab shows: built from the config entries every time the tab opens, so the hub always shows what the config file says. A change in
    /// the hub is written straight into the config entry (the same entry the file holds), which restyles the bubbles on screen at once.
    /// </summary>
    internal static class BubblesPageModel
    {
        internal static BubblesPage Build(BubblesFeature feature)
        {
            var kinds = new List<BubbleKindPage>();
            foreach (BubbleKind kind in Enum.GetValues(typeof(BubbleKind)))
            {
                var opacity = feature.Looks.OpacityEntry(kind);
                var distortion = feature.Looks.DistortionFreeEntry(kind);
                if (opacity == null || distortion == null) continue;
                var rows = new List<BubbleRowPage>();
                foreach (var pair in feature.Colors.RowsOf(kind))
                {
                    var entries = pair.Value;
                    rows.Add(new BubbleRowPage(pair.Key, entries.UseGame.Value, entries.Hex, on => entries.UseGame.Value = on, hex => entries.SetHex(hex)));
                }
                kinds.Add(new BubbleKindPage(BubbleLabels.Kind(kind), opacity.Value, distortion.Value, v => opacity.Value = v, on => distortion.Value = on, rows));
            }
            return new BubblesPage(kinds);
        }
    }
}
