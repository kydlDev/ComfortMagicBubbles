// BubbleFadeTests.cs - The fade value itself (D-019): clamping, the "unset means not dimmed" default and equality

using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.UnitTests;

/// <summary>The fade value itself (D-019): clamping, the "unset means not dimmed" default and equality.</summary>
[TestFixture]
public class BubbleFadeTests
{
    private const float Tolerance = 0.0001f;

    [TestCase(-1f, 0f)]
    [TestCase(-0.001f, 0f)]
    [TestCase(0f, 0f)]
    [TestCase(0.4f, 0.4f)]
    [TestCase(1f, 1f)]
    [TestCase(1.001f, 1f)]
    [TestCase(7f, 1f)]
    public void Factors_AreClampedToZeroAndOne(float given, float expected)
    {
        var fade = new BubbleFade(given, given);

        Assert.That(fade.Opacity, Is.EqualTo(expected).Within(Tolerance));
        Assert.That(fade.Light, Is.EqualTo(expected).Within(Tolerance));
    }

    [Test]
    public void OpacityAndLight_AreIndependent()
    {
        var fade = new BubbleFade(0.25f, 0.75f);

        Assert.That(fade.Opacity, Is.EqualTo(0.25f).Within(Tolerance));
        Assert.That(fade.Light, Is.EqualTo(0.75f).Within(Tolerance));
    }

    [Test]
    public void Unset_IsNotDimmed()
    {
        Assert.That(default(BubbleFade).Opacity, Is.EqualTo(1f).And.EqualTo(default(BubbleFade).Light));
    }

    [Test]
    public void SameFactors_AreEqual_AndHashTheSame()
    {
        var a = new BubbleFade(0.3f, 0.6f);
        var b = new BubbleFade(0.3f, 0.6f);

        Assert.That(a.Equals(b), Is.True);
        Assert.That(a.Equals((object)b), Is.True);
        Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
    }

    [Test]
    public void DifferentOpacity_IsNotEqual()
    {
        Assert.That(new BubbleFade(0.3f, 0.6f).Equals(new BubbleFade(0.5f, 0.6f)), Is.False);
    }

    [Test]
    public void DifferentLight_IsNotEqual()
    {
        Assert.That(new BubbleFade(0.3f, 0.6f).Equals(new BubbleFade(0.3f, 0.9f)), Is.False);
    }

    [Test]
    public void NotABubbleFade_IsNotEqual()
    {
        Assert.That(new BubbleFade(0.3f, 0.6f).Equals("0.3"), Is.False);
    }

    [Test]
    public void HashCode_UsesBothFactors()
    {
        Assert.That(new BubbleFade(0.3f, 0.6f).GetHashCode(), Is.Not.EqualTo(new BubbleFade(0.3f, 0.9f).GetHashCode()));
    }
}
