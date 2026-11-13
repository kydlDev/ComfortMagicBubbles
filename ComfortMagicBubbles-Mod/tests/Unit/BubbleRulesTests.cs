using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.Tests.Unit
{
    public class BubbleRulesTests
    {
        [TestCase("vfx_StaffShield", BubbleKind.StaffShield)]
        [TestCase("vfx_StaffShield(Clone)", BubbleKind.StaffShield)]
        [TestCase("vfx_FrostOrbs(Clone)", BubbleKind.FrostOrbs)]
        [TestCase("vfx_GoblinShield", BubbleKind.GoblinShield)]
        [TestCase("vfx_GoblinShield(Clone)", BubbleKind.GoblinShield)]
        [TestCase("vfx_FrostOrbs", BubbleKind.FrostOrbs)]
        [TestCase("  vfx_StaffShield(Clone) ", BubbleKind.StaffShield)]
        public void TryGetKind_KnownPrefabs(string prefab, BubbleKind expected)
        {
            Assert.That(BubbleRules.TryGetKind(prefab, out var kind), Is.True);
            Assert.That(kind, Is.EqualTo(expected));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("fx_StaffShield_Hit(Clone)")]
        [TestCase("vfx_GoblinShield_old")]
        [TestCase("vfx_StaffShield(Clone)(Clone)")]
        [TestCase("vfx_StaffShield(clone)")]
        [TestCase("VFX_StaffShield")]
        [TestCase("xvfx_FrostOrbs")]
        [TestCase("vfx_FrostOrb")]
        [TestCase("   ")]
        public void TryGetKind_UnknownPrefabs(string prefab)
        {
            Assert.That(BubbleRules.TryGetKind(prefab, out _), Is.False);
        }

        [TestCase(true, true, false, BubbleTarget.Self)]
        [TestCase(true, false, false, BubbleTarget.OtherPlayer)]
        [TestCase(false, false, true, BubbleTarget.Tame)]
        [TestCase(false, false, false, BubbleTarget.Creature)]
        public void Classify_PicksTheTarget(bool player, bool local, bool tamed, BubbleTarget expected)
        {
            Assert.That(BubbleRules.Classify(player, local, tamed), Is.EqualTo(expected));
        }
    }

    public class BubbleRgbTests
    {
        [TestCase("#FF8000", 255, 128, 0)]
        [TestCase("ff8000", 255, 128, 0)]
        [TestCase("  #000001 ", 0, 0, 1)]
        public void TryParseHex_Valid(string text, int r, int g, int b)
        {
            Assert.That(BubbleRgb.TryParseHex(text, out var color), Is.True);
            Assert.That(color, Is.EqualTo(new BubbleRgb(r, g, b)));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("#FFF")]
        [TestCase("#GG0000")]
        [TestCase("#FF00000")]
        public void TryParseHex_Invalid_ReturnsFalseAndWhite(string text)
        {
            Assert.That(BubbleRgb.TryParseHex(text, out var color), Is.False);
            Assert.That(color, Is.EqualTo(BubbleRgb.White));
        }

        [Test]
        public void Constructor_ClampsInto0To255()
        {
            var color = new BubbleRgb(-5, 300, 12);
            Assert.That(color.R, Is.EqualTo(0));
            Assert.That(color.G, Is.EqualTo(255));
            Assert.That(color.B, Is.EqualTo(12));
        }

        [Test]
        public void ToHex_RoundTrips()
        {
            Assert.That(new BubbleRgb(1, 171, 255).ToHex(), Is.EqualTo("#01ABFF"));
        }

        [TestCase(" vfx_FrostOrbs")]
        [TestCase("vfx_FrostOrbs(Clone) ")]
        public void TryGetKind_WhiteSpaceOnOneSide_IsTrimmed(string name)
        {
            Assert.That(BubbleRules.TryGetKind(name, out var kind), Is.True);
            Assert.That(kind, Is.EqualTo(BubbleKind.FrostOrbs));
        }

        [Test]
        public void Rgb_EachChannelCountsForEquality()
        {
            var colour = new BubbleRgb(10, 20, 30);
            Assert.That(colour.Equals(new BubbleRgb(10, 20, 30)), Is.True);
            Assert.That(colour.Equals((object)new BubbleRgb(10, 20, 30)), Is.True);
            Assert.That(colour.Equals(new BubbleRgb(11, 20, 30)), Is.False, "red differs");
            Assert.That(colour.Equals(new BubbleRgb(10, 21, 30)), Is.False, "green differs");
            Assert.That(colour.Equals(new BubbleRgb(10, 20, 31)), Is.False, "blue differs");
            Assert.That(colour.Equals("#0A141E"), Is.False);
        }

        [Test]
        public void Rgb_EachChannelChangesTheHash()
        {
            var hash = new BubbleRgb(10, 20, 30).GetHashCode();
            Assert.That(new BubbleRgb(10, 20, 30).GetHashCode(), Is.EqualTo(hash));
            Assert.That(new[] { new BubbleRgb(11, 20, 30).GetHashCode(), new BubbleRgb(10, 21, 30).GetHashCode(), new BubbleRgb(10, 20, 31).GetHashCode() },
                Has.None.EqualTo(hash));
        }
    }
}
