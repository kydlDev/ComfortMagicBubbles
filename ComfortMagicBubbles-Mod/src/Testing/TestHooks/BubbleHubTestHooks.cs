using System;
using System.Collections.Generic;
using KydlCore.Common;
using ComfortMagicBubbles.Core;
using UnityEngine;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>The hub-page hooks (rows, colours, opacity, auto-fade rules, scrolling) of the test hooks - split out of BubbleTestHooks to keep each class under 500 lines (G04).</summary>
internal static partial class BubbleTestHooks
{
    /// Are the Colour panels of the staves registered in the KY hub right now (the panel at the end of each staff's tab)?
    [TestHook("ComfortMagicBubbles.bubble.hubPanels")]
    static bool HubPanels() => Presentation.Hub.Registration.HubTabs.ColourPanelsRegistered;

    /// What the hub page shows for one colour row of a kind (built from the config like the tab does): "useGame/#RRGGBB", or a reason.
    [TestHook("ComfortMagicBubbles.bubble.hubRow")]
    static string HubRow(string kind, string row)
    {
        var found = FindHubRow(kind, row, out var problem);
        return found != null ? $"{found.UseGame.ToString().ToLowerInvariant()}/{found.Hex}" : problem;
    }

    /// Picks a colour in the hub for one row (the colour editor's callback). Expected outcome: "ok" / reason.
    [TestHook("ComfortMagicBubbles.bubble.hubSetColour")]
    static string HubSetColour(string kind, string row, string hex)
    {
        var found = FindHubRow(kind, row, out var problem);
        if (found == null) return problem;
        found.OnHex(hex);
        return "ok";
    }

    /// Scrolls every scroll view of the open hub to the given offset in pixels (for a screenshot of the lower part of a long tab).
    /// Expected outcome: "scrolled N view(s)" with N >= 1 while the hub is open.
    [TestHook("ComfortMagicBubbles.bubble.hubScroll")]
    static string HubScroll(float y)
    {
        var count = 0;
        foreach (var document in UnityEngine.Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsSortMode.None))
        {
            if (document.rootVisualElement == null) continue;
            UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.ScrollView>(document.rootVisualElement).ForEach(view =>
            {
                view.scrollOffset = new Vector2(0f, y);
                count++;
            });

            // The hub scrolls with the kit's own KydlCore.Ui.UiScroll (not a Unity ScrollView): its root element carries it in userData.
            UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.VisualElement>(document.rootVisualElement, "kydl-scroll").ForEach(element =>
            {
                if (!(element.userData is KydlCore.Ui.UiScroll scroll)) return;
                scroll.ScrollTo(y);
                count++;
            });
        }

        return $"scrolled {count} view(s)";
    }

    /// The 3D design preview of a staff's Colour panel (T-012), made and rendered like the panel does it: "shown True, texture 256x256, rendered True,
    /// preview bubbles N" (N = preview bubbles alive while it is shown), or a reason. The scene is disposed again.
    [TestHook("ComfortMagicBubbles.bubble.hubPreview")]
    static string HubPreview(string kind)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"BubbleTestHooks.HubPreview(kind={kind})");
        var page = HubKind(kind);
        if (page == null || page.MakeScene == null) { var hubPreviewResult = page == null ? "no such kind or the feature is off" : "the page has no preview"; if (RuleLog.IsOn()) ModLog.Verbose($"BubbleTestHooks.HubPreview: returns {hubPreviewResult} (line 70)"); return hubPreviewResult; }
        var scene = page.MakeScene();
        try
        {
            var shown = scene.Show(page.ModelId);
            var sized = scene.Resize(256, 256);
            var rendered = scene.Render(20f, 12f, 1f, 0f, 0f, 0f);
            var previews = 0;
            foreach (var bubble in Integrations.Valheim.StyledBubble.LiveBubbles) if (bubble != null && bubble.IsPreview) previews++;
            var texture = scene.Texture != null ? scene.Texture.width + "x" + scene.Texture.height : "none";
            { var hubPreviewValue = $"shown {shown}, sized {sized}, texture {texture}, rendered {rendered}, preview bubbles {previews}"; if (RuleLog.IsOn()) ModLog.Verbose($"BubbleTestHooks.HubPreview: returns {hubPreviewValue} (line 79)"); return hubPreviewValue; }
        }
        finally
        {
            scene.Dispose();
        }
    }

    static Ui.BubbleKindPage HubKind(string kind)
    {
        var feature = Features.Bubbles.Infrastructure.BubblesFeature.Instance;
        if (feature == null || !feature.Running) return null;
        foreach (Features.Bubbles.Domain.BubbleKind each in Enum.GetValues(typeof(Features.Bubbles.Domain.BubbleKind)))
            if (Configuration.BubbleLabels.Kind(each) == kind) return Presentation.Hub.ViewModels.ColourPageModel.Build(feature, each);
        return null;
    }

    static Ui.BubbleRowPage FindHubRow(string kind, string row, out string problem)
    {
        problem = null;
        var page = HubKind(kind);
        if (page == null) { problem = Reason($"no hub page for '{kind}'"); return null; }
        foreach (var r in page.Rows)
            if (r.Label == row) return r;
        problem = Reason($"no hub row '{row}' in '{kind}'");
        return null;
    }

}


