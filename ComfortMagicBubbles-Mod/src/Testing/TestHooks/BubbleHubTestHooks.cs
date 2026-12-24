// BubbleHubTestHooks.cs - The hub-page hooks (rows, colours, opacity, auto-fade rules, scrolling) of the test ...

using System;
using ComfortMagicBubbles.Configuration;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Features.Bubbles.Infrastructure;
using ComfortMagicBubbles.Integrations.Valheim;
using ComfortMagicBubbles.Presentation.Hub.Registration;
using ComfortMagicBubbles.Presentation.Hub.ViewModels;
using ComfortMagicBubbles.Ui;
using KydlCore.Common;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>
///     The hub-page hooks (rows, colours, opacity, auto-fade rules, scrolling) of the test hooks - split out of
///     BubbleTestHooks to keep each class under 500 lines (G04).
/// </summary>
internal static partial class BubbleTestHooks
{
    /// Are the Colour panels of the staves registered in the KY hub right now (the panel at the end of each staff's
    /// tab)?
    [TestHook("ComfortMagicBubbles.bubble.hubPanels")]
    private static bool HubPanels()
    {
        return HubTabs.ColourPanelsRegistered;
    }

    /// What the hub page shows for one colour row of a kind (built from the config like the tab does):
    /// "useGame/#RRGGBB", or a reason.
    [TestHook("ComfortMagicBubbles.bubble.hubRow")]
    private static string HubRow(string kind, string row)
    {
        BubbleRowPage found = FindHubRow(kind, row, out string problem);
        return found != null ? $"{found.UseGame.ToString().ToLowerInvariant()}/{found.Hex}" : problem;
    }

    /// Picks a colour in the hub for one row (the colour editor's callback). Expected outcome: "ok" / reason.
    [TestHook("ComfortMagicBubbles.bubble.hubSetColour")]
    private static string HubSetColour(string kind, string row, string hex)
    {
        BubbleRowPage found = FindHubRow(kind, row, out string problem);
        if (found == null)
        {
            return problem;
        }

        found.OnHex(hex);
        return "ok";
    }

    /// Scrolls every scroll view of the open hub to the given offset in pixels (for a screenshot of the lower part of a
    /// long tab). Expected outcome: "scrolled N view(s)" with N >= 1 while the hub is open.
    [TestHook("ComfortMagicBubbles.bubble.hubScroll")]
    private static string HubScroll(float y)
    {
        int count = 0;
        foreach (UIDocument document in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
        {
            if (document.rootVisualElement == null)
            {
                continue;
            }

            document.rootVisualElement.Query<ScrollView>().ForEach(view =>
            {
                view.scrollOffset = new Vector2(0f, y);
                count++;
            });

            // The hub scrolls with the kit's own KydlCore.Ui.UiScroll (not a Unity ScrollView): its root element
            // carries it in userData.
            document.rootVisualElement.Query<VisualElement>("kydl-scroll").ForEach(element =>
            {
                if (!(element.userData is UiScroll scroll))
                {
                    return;
                }

                scroll.ScrollTo(y);
                count++;
            });
        }

        return $"scrolled {count} view(s)";
    }

    /// The 3D design preview of the open Colour panel (T-012): "drawn True, preview bubbles N" (N = preview bubbles
    /// alive while it is shown). After the hub is closed: "drawn False, preview bubbles 0".
    [TestHook("ComfortMagicBubbles.bubble.hubPreview")]
    private static string HubPreview()
    {
        bool drawn = false;
        foreach (UIDocument document in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
        {
            Image view = document.rootVisualElement?.Q<Image>("kydl-viewport-image");
            drawn |= view != null && view.image != null && view.image.width > 0;
        }

        string text = $"drawn {drawn}, preview bubbles {CountPreviews()}";
        ModLog.Info("BubbleTestHooks.HubPreview: " + text);
        return text;
    }

    /// How red the preview picture is against its blue, in percent: far above 100 for the game's own red bubble, about
    /// 100 for the white patterns; -1 while nothing is drawn.
    [TestHook("ComfortMagicBubbles.bubble.hubPreviewRed")]
    private static int HubPreviewRed()
    {
        int percent = -1;
        foreach (UIDocument document in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
        {
            Image view = document.rootVisualElement?.Q<Image>("kydl-viewport-image");
            if (view != null && view.image is RenderTexture picture)
            {
                percent = RedAgainstBlue(picture);
            }
        }

        ModLog.Info($"BubbleTestHooks.HubPreviewRed: returns {percent}");
        return percent;
    }

    private static int RedAgainstBlue(RenderTexture picture)
    {
        const int percent = 100;
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = picture;
        var copy = new Texture2D(picture.width, picture.height, TextureFormat.RGBA32, false);
        copy.ReadPixels(new Rect(0, 0, picture.width, picture.height), 0, 0);
        RenderTexture.active = before;
        long red = 0;
        long blue = 1;
        foreach (Color32 pixel in copy.GetPixels32())
        {
            red += pixel.r;
            blue += pixel.b;
        }

        Object.Destroy(copy);
        ModLog.Verbose($"BubbleTestHooks.RedAgainstBlue: red {red}, blue {blue}, returns {percent * red / blue}");
        return (int)(percent * red / blue);
    }

    private static int CountPreviews()
    {
        int previews = 0;
        foreach (StyledBubble bubble in StyledBubble.LiveBubbles)
        {
            previews += bubble != null && bubble.IsPreview ? 1 : 0;
        }

        return previews;
    }

    private static BubbleKindPage HubKind(string kind)
    {
        BubblesFeature feature = BubblesFeature.Instance;
        if (feature == null || !feature.Running)
        {
            return null;
        }

        foreach (BubbleKind each in Enum.GetValues(typeof(BubbleKind)))
        {
            if (BubbleLabels.Kind(each) == kind)
            {
                return ColourPageModel.Build(feature, each);
            }
        }

        return null;
    }

    private static BubbleRowPage FindHubRow(string kind, string row, out string problem)
    {
        problem = null;
        BubbleKindPage page = HubKind(kind);
        if (page == null)
        {
            problem = Reason($"no hub page for '{kind}'");
            return null;
        }

        foreach (BubbleRowPage r in page.Rows)
        {
            if (r.Label == row)
            {
                return r;
            }
        }

        problem = Reason($"no hub row '{row}' in '{kind}'");
        return null;
    }
}
