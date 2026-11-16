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
        internal bool Reflection { get; }
        internal Action<int> OnOpacity { get; }
        internal Action<bool> OnDistortionFree { get; }
        internal Action<bool> OnReflection { get; }
        internal IList<BubbleRowPage> Rows { get; }

        /// <summary>The pattern block (null while the mod has none to offer).</summary>
        internal PatternPage Pattern { get; }

        internal BubbleKindPage(string title, int opacity, bool distortionFree, Action<int> onOpacity, Action<bool> onDistortionFree, IList<BubbleRowPage> rows,
            bool reflection = true, Action<bool> onReflection = null, PatternPage pattern = null)
        {
            Pattern = pattern;
            Title = title; Opacity = opacity; DistortionFree = distortionFree; Reflection = reflection;
            OnReflection = onReflection ?? (v => { });
            OnOpacity = onOpacity ?? (v => { });
            OnDistortionFree = onDistortionFree ?? (v => { });
            Rows = rows ?? new List<BubbleRowPage>();
        }
    }

    /// <summary>The pattern choice of a bubble kind: the names, the chosen one and three sliders (percent of the pattern's authored value).</summary>
    internal sealed class PatternPage
    {
        internal IList<string> Choices { get; }
        internal string Chosen { get; }
        internal int Strength { get; }
        internal int Speed { get; }
        internal int Density { get; }
        internal Action<string> OnChosen { get; }
        internal Action<int> OnStrength { get; }
        internal Action<int> OnSpeed { get; }
        internal Action<int> OnDensity { get; }

        internal PatternPage(IList<string> choices, string chosen, int strength, int speed, int density,
            Action<string> onChosen, Action<int> onStrength, Action<int> onSpeed, Action<int> onDensity)
        {
            Choices = choices ?? new List<string>(); Chosen = chosen; Strength = strength; Speed = speed; Density = density;
            OnChosen = onChosen ?? (v => { });
            OnStrength = onStrength ?? (v => { });
            OnSpeed = onSpeed ?? (v => { });
            OnDensity = onDensity ?? (v => { });
        }
    }

    /// <summary>A number setting of an auto-fade rule (a slider): label, range, current value and the callback that writes it to the config.</summary>
    internal sealed class FadeNumberPage
    {
        internal string Label { get; }
        internal float Min { get; }
        internal float Max { get; }
        internal bool WholeNumbers { get; }
        internal float Value { get; }
        internal Action<float> OnValue { get; }

        internal FadeNumberPage(string label, float min, float max, bool wholeNumbers, float value, Action<float> onValue)
        {
            Label = label; Min = min; Max = max; WholeNumbers = wholeNumbers; Value = value;
            OnValue = onValue ?? (v => { });
        }
    }

    /// <summary>One auto-fade rule: its switch, how far it dims ("fade to", percent) and its number settings.</summary>
    internal sealed class FadeRulePage
    {
        internal string Title { get; }
        internal string Note { get; }
        internal bool On { get; }
        internal int FadeToPercent { get; }
        internal Action<bool> OnOn { get; }
        internal Action<int> OnFadeTo { get; }
        internal IList<FadeNumberPage> Numbers { get; }

        internal FadeRulePage(string title, string note, bool on, int fadeToPercent, Action<bool> onOn, Action<int> onFadeTo, IList<FadeNumberPage> numbers)
        {
            Title = title; Note = note; On = on; FadeToPercent = fadeToPercent;
            OnOn = onOn ?? (v => { });
            OnFadeTo = onFadeTo ?? (v => { });
            Numbers = numbers ?? new List<FadeNumberPage>();
        }
    }

    /// <summary>The auto-fade block of the Bubbles tab: the functionality switch, the blend time and one entry per rule.</summary>
    internal sealed class AutoFadePage
    {
        internal bool Enabled { get; }
        internal Action<bool> OnEnabled { get; }
        internal FadeNumberPage Blend { get; }
        internal IList<FadeRulePage> Rules { get; }

        internal AutoFadePage(bool enabled, Action<bool> onEnabled, FadeNumberPage blend, IList<FadeRulePage> rules)
        {
            Enabled = enabled; Blend = blend;
            OnEnabled = onEnabled ?? (v => { });
            Rules = rules ?? new List<FadeRulePage>();
        }
    }

    /// <summary>The data contract of the Bubbles tab (filled by src/Presentation/Hub/ViewModels/BubblesPageModel or by the Unity preview). No game types.</summary>
    internal sealed class BubblesPage
    {
        internal IList<BubbleKindPage> Kinds { get; }

        /// <summary>The auto-fade block; null = not shown.</summary>
        internal AutoFadePage AutoFade { get; }

        internal BubblesPage(IList<BubbleKindPage> kinds, AutoFadePage autoFade = null)
        {
            Kinds = kinds ?? new List<BubbleKindPage>();
            AutoFade = autoFade;
        }
    }
}
