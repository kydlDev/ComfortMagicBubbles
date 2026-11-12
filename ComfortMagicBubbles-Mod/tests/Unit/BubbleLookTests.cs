using ComfortMagicBubbles.Features.Bubbles.Domain;
using NUnit.Framework;

namespace ComfortMagicBubbles.UnitTests;

[TestFixture]
public class BubbleLookTests
{
    [Test] public void GameLook_KeepsTheOriginalAlpha() => Assert.That(BubbleLook.Game.ScaleAlpha(0.518f), Is.EqualTo(0.518f).Within(0.0001f));

    [TestCase(50, 0.5f, 0.25f)]
    [TestCase(0, 0.518f, 0f)]
    [TestCase(100, 0.098f, 0.098f)]
    public void Opacity_ScalesTheGameAlpha(int percent, float original, float expected) =>
        Assert.That(new BubbleLook(percent, false).ScaleAlpha(original), Is.EqualTo(expected).Within(0.0001f));

    [TestCase(-20, 0)]
    [TestCase(250, 100)]
    public void Opacity_IsClampedToZeroToHundred(int given, int expected) => Assert.That(new BubbleLook(given, false).OpacityPercent, Is.EqualTo(expected));

    [Test] public void DistortionFree_IsKept() => Assert.That(new BubbleLook(100, true).DistortionFree, Is.True);
}