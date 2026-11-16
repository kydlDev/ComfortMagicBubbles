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
                var reflection = feature.Looks.ReflectionEntry(kind);
                if (opacity == null || distortion == null || reflection == null) continue;
                var rows = new List<BubbleRowPage>();
                foreach (var pair in feature.Colors.RowsOf(kind))
                {
                    var entries = pair.Value;
                    rows.Add(new BubbleRowPage(pair.Key, entries.UseGame.Value, entries.Hex, on => entries.UseGame.Value = on, hex => entries.SetHex(hex)));
                }
                kinds.Add(new BubbleKindPage(BubbleLabels.Kind(kind), opacity.Value, distortion.Value, v => opacity.Value = v, on => distortion.Value = on, rows, reflection.Value, on => reflection.Value = on, Pattern(feature, kind)));
            }
            return new BubblesPage(kinds, AutoFade(feature.Fade));
        }

        /// <summary>The pattern block of a kind from its config entries; null while they are not bound. The hub offers patterns only when the shader loaded.</summary>
        static PatternPage Pattern(BubblesFeature feature, BubbleKind kind)
        {
            var pattern = feature.Looks.PatternEntry(kind);
            var strength = feature.Looks.StrengthEntry(kind);
            var speed = feature.Looks.SpeedEntry(kind);
            var density = feature.Looks.DensityEntry(kind);
            if (pattern == null || strength == null || speed == null || density == null || !Integrations.Unity.PatternShader.Available) return null;
            return new PatternPage(BubblePatterns.Labels(), BubblePatterns.Info(pattern.Value).Label, strength.Value, speed.Value, density.Value,
                label => pattern.Value = BubblePatterns.FromLabel(label), v => strength.Value = v, v => speed.Value = v, v => density.Value = v);
        }

        /// <summary>The auto-fade block from the config entries; null while they are not bound.</summary>
        static AutoFadePage AutoFade(BubbleFadeConfig fade)
        {
            var enable = fade.EnableEntry;
            if (enable == null) return null;
            var rules = new List<FadeRulePage>();
            foreach (var rule in fade.Rules)
            {
                var on = rule.On;
                var fadeTo = rule.FadeTo;
                var numbers = new List<FadeNumberPage>();
                foreach (var number in rule.Numbers) numbers.Add(Number(number));
                rules.Add(new FadeRulePage(rule.Title, rule.Note, on.Value, fadeTo.Value, v => on.Value = v, v => fadeTo.Value = v, numbers));
            }

            return new AutoFadePage(enable.Value, v => enable.Value = v, Number(fade.BlendEntry), rules);
        }

        static FadeNumberPage Number(FadeNumberEntry entry) =>
            entry == null ? null : new FadeNumberPage(entry.Label, entry.Min, entry.Max, entry.WholeNumbers, entry.Get(), entry.Set);
    }
}
