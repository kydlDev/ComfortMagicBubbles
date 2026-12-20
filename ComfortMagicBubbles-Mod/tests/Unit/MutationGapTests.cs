// MutationGapTests.cs - Pins down the cases Stryker Advanced found open (2026-11-16): an impossible camera ...

using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.UnitTests;

/// <summary>
///     Pins down the cases Stryker Advanced found open (2026-11-16): an impossible camera start distance.
/// </summary>
[TestFixture]
public class MutationGapTests
{
    [Test]
    public void CameraClose_ANegativeStartDistance_NeverDims()
    {
        var settings = new BubbleFadeSettings { CameraStartMetres = -1f };
        var facts = new BubbleFadeFacts { CameraDistanceMetres = 50f, BubbleRadiusMetres = 2f };

        Assert.That(BubbleFadeRules.CameraClose(settings, facts), Is.EqualTo(BubbleFade.Full));
    }

    // A negative start distance counts as 0: the rule still applies at the shell and inside the bubble, never outside
    // it.
    [TestCase(2.5f, 1f)]
    [TestCase(2f, 0.3f)]
    [TestCase(1.5f, 0.3f)]
    public void CameraClose_ANegativeStartDistance_CountsAsZero(float cameraDistance, float expected)
    {
        var settings = new BubbleFadeSettings { CameraStartMetres = -1f };
        var facts = new BubbleFadeFacts { CameraDistanceMetres = cameraDistance, BubbleRadiusMetres = 2f };

        Assert.That(BubbleFadeRules.CameraClose(settings, facts), Is.EqualTo(expected).Within(0.0001f));
    }

    // user, 2026-11-16: the Goblin Shaman shield is cast by a creature - one colour row whoever wears it; the staff
    // bubbles keep a row per target.
    [TestCase(BubbleKind.GoblinShield, BubbleTarget.Self, BubbleTarget.Creature)]
    [TestCase(BubbleKind.GoblinShield, BubbleTarget.OtherPlayer, BubbleTarget.Creature)]
    [TestCase(BubbleKind.GoblinShield, BubbleTarget.Tame, BubbleTarget.Creature)]
    [TestCase(BubbleKind.GoblinShield, BubbleTarget.Creature, BubbleTarget.Creature)]
    [TestCase(BubbleKind.StaffShield, BubbleTarget.Self, BubbleTarget.Self)]
    [TestCase(BubbleKind.StaffShield, BubbleTarget.OtherPlayer, BubbleTarget.OtherPlayer)]
    [TestCase(BubbleKind.FrostOrbs, BubbleTarget.Tame, BubbleTarget.Tame)]
    public void RowOf_GoblinShieldHasOneRow_StaffBubblesOnePerTarget(BubbleKind kind, BubbleTarget target,
        BubbleTarget expected)
    {
        Assert.That(BubbleRules.RowOf(kind, target), Is.EqualTo(expected));
    }

    [TestCase(BubbleKind.GoblinShield, true)]
    [TestCase(BubbleKind.StaffShield, false)]
    [TestCase(BubbleKind.FrostOrbs, false)]
    public void HasOneRow_OnlyTheGoblinShield(BubbleKind kind, bool expected)
    {
        Assert.That(BubbleRules.HasOneRow(kind), Is.EqualTo(expected));
    }

    [Test]
    public void Fade_EqualFadesHashEqual()
    {
        var first = new BubbleFade(0.4f, 0.6f);
        var second = new BubbleFade(0.4f, 0.6f);

        Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
    }
}
