// GlassGlowGuardTests.cs - Glass Glow Guard Tests

using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.UnitTests;

[TestFixture]
public class GlassGlowGuardTests
{
    // 0.03 = the error value, 0.025 = early warning (small step), 0.02 = the target (user, 2026-11-30).
    [Test]
    public void Thresholds_AreTheAgreedOnes()
    {
        Assert.That(new[] { GlassGlowGuard.Target, GlassGlowGuard.Early, GlassGlowGuard.Limit },
            Is.EqualTo(new[] { 0.02f, 0.025f, 0.03f }));
    }

    [TestCase(-0.05f, 0, 0)]
    [TestCase(0.0f, 0, 0)]
    [TestCase(0.024f, 0, 0)]
    [TestCase(0.025f, 0, 1)]
    [TestCase(0.027f, 1, 2)]
    [TestCase(0.027f, 2, 2)]
    [TestCase(0.03f, 0, 2)]
    [TestCase(0.041f, 0, 2)]
    [TestCase(0.03f, 1, 2)]
    [TestCase(0.03f, 2, 3)]
    [TestCase(0.05f, 3, 3)]
    [TestCase(0.0f, 2, 2)]
    public void NextLevel_StepsDownOnlyAsFarAsTheRiseNeeds(float rise, int level, int expected)
    {
        Assert.That(GlassGlowGuard.NextLevel(rise, level), Is.EqualTo(expected));
    }

    [Test]
    public void NextLevel_NeverLeavesTheLevelRange()
    {
        Assert.That(new[] { GlassGlowGuard.NextLevel(1f, 99), GlassGlowGuard.NextLevel(0f, -4) },
            Is.EqualTo(new[] { GlassGlowGuard.MaxLevel, 0 }));
    }

    [Test]
    public void GlowOf_FallsFromTheNormalGlowToTheLowestOne()
    {
        Assert.That(
            new[]
            {
                GlassGlowGuard.GlowOf(0), GlassGlowGuard.GlowOf(1), GlassGlowGuard.GlowOf(2), GlassGlowGuard.GlowOf(3),
                GlassGlowGuard.GlowOf(9), GlassGlowGuard.GlowOf(-1)
            },
            Is.EqualTo(new[] { 0.4f, 0.3f, 0.2f, 0.1f, 0.1f, 0.4f }));
    }

    [TestCase(0.019f, 0, 2f)]
    [TestCase(0.02f, 0, 0.5f)]
    [TestCase(0.02f, 3, 2f)]
    [TestCase(0.06f, 2, 0.5f)]
    public void CheckSeconds_IsQuickOnlyWhileThereIsRoomToLowerTheGlow(float rise, int level, float expected)
    {
        Assert.That(GlassGlowGuard.CheckSeconds(rise, level), Is.EqualTo(expected));
    }
}
