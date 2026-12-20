// BubblePatternTests.cs - Bubble Pattern Tests

using System;
using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.UnitTests;

[TestFixture]
public class BubblePatternTests
{
    [Test]
    public void EveryPattern_HasAUniqueLabelThatFindsItAgain()
    {
        foreach (BubblePattern pattern in Enum.GetValues(typeof(BubblePattern)))
        {
            Assert.That(BubblePatterns.FromLabel(BubblePatterns.Info(pattern).Label), Is.EqualTo(pattern));
        }

        Assert.That(BubblePatterns.Labels(), Is.Unique);
    }

    [Test]
    public void Labels_StartWithTheGameDefault()
    {
        Assert.That(BubblePatterns.Labels()[0], Is.EqualTo("Game's default"));
    }

    [Test]
    public void UnknownLabel_FallsBackToTheGameDefault()
    {
        Assert.That(BubblePatterns.FromLabel("nope"), Is.EqualTo(BubblePattern.GameDefault));
    }

    [TestCase(BubblePattern.StardustBlue, 0, 1f)]
    [TestCase(BubblePattern.StardustGold, 0, 0.6f)]
    [TestCase(BubblePattern.StardustViolet, 1, 2f)]
    [TestCase(BubblePattern.ClearSky, 2, 1f)]
    [TestCase(BubblePattern.Hex, 3, 1f)]
    [TestCase(BubblePattern.Cage, 4, 1f)]
    [TestCase(BubblePattern.Comb, 5, 1f)]
    public void Presets_MapToTheShaderValues(BubblePattern pattern, int shaderId, float density)
    {
        BubblePatternInfo info = BubblePatterns.Info(pattern);
        Assert.That(new[] { info.ShaderId, (int)Math.Round(info.Density * 10) },
            Is.EqualTo(new[] { shaderId, (int)Math.Round(density * 10) }));
    }

    [Test]
    public void Sliders_AreClamped()
    {
        var low = new BubblePatternSettings(BubblePattern.Hex, -5, -5, 0);
        var high = new BubblePatternSettings(BubblePattern.Hex, 999, 999, 999);
        Assert.That(
            new[]
            {
                low.StrengthPercent, low.SpeedPercent, low.DensityPercent, high.StrengthPercent, high.SpeedPercent,
                high.DensityPercent
            },
            Is.EqualTo(new[] { 0, 0, 25, 200, 400, 400 }));
    }

    [Test]
    public void GameSettings_AreTheGameDefault()
    {
        Assert.That(BubblePatternSettings.Game.IsGame, Is.True);
    }

    [Test]
    public void LookWithFade_KeepsThePattern()
    {
        var look = new BubbleLook(80, true, 50, new BubblePatternSettings(BubblePattern.Cage, 100, 100, 100));
        Assert.That(look.WithFade(new BubbleFade(0.5f, 1f)).Pattern.Pattern, Is.EqualTo(BubblePattern.Cage));
    }

    /// <summary>
    ///     The labels are the values saved in the config file: renaming one silently resets every user's choice to the
    ///     game's default.
    /// </summary>
    [Test]
    public void Labels_AreTheSavedConfigValues_InHubOrder()
    {
        Assert.That(BubblePatterns.Labels(), Is.EqualTo(new[]
        {
            "Game's default", "Stardust - blue", "Stardust - gold", "Stardust - violet", "Stardust - clear sky",
            "Hex", "Comb", "Cage", "Outline only", "Invisible - no bubble"
        }));
    }

    [TestCase(BubblePattern.GameDefault)]
    [TestCase(BubblePattern.Invisible)]
    public void PatternsWithoutShader_HaveNoShaderId(BubblePattern pattern)
    {
        Assert.That(BubblePatterns.Info(pattern).ShaderId, Is.EqualTo(-1));
    }

    [Test]
    public void IsInvisible_OnlyForInvisible()
    {
        Assert.That(new BubblePatternSettings(BubblePattern.Invisible, 100, 100, 100).IsInvisible, Is.True);
        Assert.That(new BubblePatternSettings(BubblePattern.Hex, 100, 100, 100).IsInvisible, Is.False);
        Assert.That(BubblePatternSettings.Game.IsInvisible, Is.False);
    }
}
