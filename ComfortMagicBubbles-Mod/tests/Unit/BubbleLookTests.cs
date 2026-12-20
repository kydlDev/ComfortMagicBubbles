// BubbleLookTests.cs - Bubble Look Tests

using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.UnitTests;

[TestFixture]
public class BubbleLookTests
{
    [Test]
    public void GameLook_KeepsTheOriginalAlpha()
    {
        Assert.That(BubbleLook.Game.ScaleAlpha(0.518f), Is.EqualTo(0.518f).Within(0.0001f));
    }

    [TestCase(50, 0.5f, 0.25f)]
    [TestCase(0, 0.518f, 0f)]
    [TestCase(100, 0.098f, 0.098f)]
    public void Opacity_ScalesTheGameAlpha(int percent, float original, float expected)
    {
        Assert.That(new BubbleLook(percent, false).ScaleAlpha(original), Is.EqualTo(expected).Within(0.0001f));
    }

    [TestCase(-20, 0)]
    [TestCase(250, 100)]
    public void Opacity_IsClampedToZeroToHundred(int given, int expected)
    {
        Assert.That(new BubbleLook(given, false).OpacityPercent, Is.EqualTo(expected));
    }

    // D-016: the bubble's point light dims with Opacity (the game's lights are 1 or 2 bright); Opacity 0 = no light at
    // all.
    [TestCase(100, 2f, 2f)]
    [TestCase(50, 2f, 1f)]
    [TestCase(50, 1f, 0.5f)]
    [TestCase(0, 2f, 0f)]
    public void Opacity_ScalesTheLightIntensity(int percent, float gameIntensity, float expected)
    {
        Assert.That(new BubbleLook(percent, false).ScaleIntensity(gameIntensity), Is.EqualTo(expected).Within(0.0001f));
    }

    [Test]
    public void IsGameOpacity_OnlyAtFullOpacity()
    {
        Assert.That(new[] { BubbleLook.Game.IsGameOpacity, new BubbleLook(99, false).IsGameOpacity },
            Is.EqualTo(new[] { true, false }));
    }

    [Test]
    public void DistortionFree_IsKept()
    {
        Assert.That(new BubbleLook(100, true).DistortionFree, Is.True);
    }

    [Test]
    public void Game_KeepsTheRefraction()
    {
        Assert.That(BubbleLook.Game.DistortionFree, Is.False);
    }
}
