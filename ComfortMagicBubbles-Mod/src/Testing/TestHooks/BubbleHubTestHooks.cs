using System;
using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>The hub-page hooks (rows, colours, opacity, auto-fade rules, scrolling) of the test hooks - split out of BubbleTestHooks to keep each class under 500 lines (G04).</summary>
internal static partial class BubbleTestHooks
{
    /// Is the Bubbles tab registered in the KY hub right now?
    [TestHook("ComfortMagicBubbles.bubble.hubTab")]
    static bool HubTab() => global::KydlCore.Features.Hub.Contracts.KyHub.HasTab(Bootstrap.Plugin.ModGuid, Presentation.Hub.Registration.HubTabs.BubblesId);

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

    /// Moves the hub's opacity slider of a kind. Expected outcome: "ok" / reason.
    [TestHook("ComfortMagicBubbles.bubble.hubSetOpacity")]
    static string HubSetOpacity(string kind, double percent)
    {
        var page = HubKind(kind);
        if (page == null) return Reason($"no hub page for '{kind}'");
        page.OnOpacity((int)percent);
        return "ok";
    }

    /// What the hub's opacity slider of a kind shows: the whole percent.
    [TestHook("ComfortMagicBubbles.bubble.hubOpacity")]
    static string HubOpacity(string kind)
    {
        var page = HubKind(kind);
        return page != null ? page.Opacity.ToString() : Reason($"no hub page for '{kind}'");
    }

    /// What the hub's Auto-fade block shows for a rule as "on/fade-to%" (e.g. "true/30"); rule "Auto-fade" = the functionality switch ("true/-").
    /// Expected outcome: the values of the config entries.
    [TestHook("ComfortMagicBubbles.bubble.hubFade")]
    static string HubFade(string rule)
    {
        var fade = HubFadePage();
        if (fade == null) return Reason("no hub auto-fade block");
        if (rule == "Auto-fade") return $"{fade.Enabled.ToString().ToLowerInvariant()}/-";
        var found = FindFadeRule(fade, rule);
        return found != null ? $"{found.On.ToString().ToLowerInvariant()}/{found.FadeToPercent}" : Reason($"no hub auto-fade rule '{rule}'");
    }

    /// Changes a rule of the hub's Auto-fade block the way the hub does: action "on" / "off" or "fadeTo" with value. Expected outcome: "ok".
    [TestHook("ComfortMagicBubbles.bubble.hubSetFade")]
    static string HubSetFade(string rule, string action, float value)
    {
        var fade = HubFadePage();
        if (fade == null) return Reason("no hub auto-fade block");
        if (rule == "Auto-fade")
        {
            fade.OnEnabled(action == "on");
            return "ok";
        }

        var found = FindFadeRule(fade, rule);
        if (found == null) return Reason($"no hub auto-fade rule '{rule}'");
        if (action == "fadeTo") found.OnFadeTo((int)value);
        else found.OnOn(action == "on");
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

    static Ui.AutoFadePage HubFadePage()
    {
        var feature = Features.Bubbles.Infrastructure.BubblesFeature.Instance;
        return feature != null && feature.Running ? Presentation.Hub.ViewModels.BubblesPageModel.Build(feature).AutoFade : null;
    }

    static Ui.FadeRulePage FindFadeRule(Ui.AutoFadePage fade, string rule)
    {
        foreach (var r in fade.Rules)
            if (r.Title == rule) return r;
        return null;
    }

    static Ui.BubbleKindPage HubKind(string kind)
    {
        var feature = Features.Bubbles.Infrastructure.BubblesFeature.Instance;
        if (feature == null || !feature.Running) return null;
        foreach (var page in Presentation.Hub.ViewModels.BubblesPageModel.Build(feature).Kinds)
            if (page.Title == kind) return page;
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
