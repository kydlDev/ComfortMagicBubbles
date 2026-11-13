using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.Tests.Unit
{
    public class BubbleColorBookTests
    {
        static readonly BubbleRgb Red = new BubbleRgb(255, 0, 0);
        static readonly BubbleRgb Green = new BubbleRgb(0, 255, 0);
        static readonly BubbleRgb Blue = new BubbleRgb(0, 0, 255);

        [Test]
        public void NewBook_EveryRowIsGameColor()
        {
            var book = new BubbleColorBook();
            foreach (BubbleTarget target in System.Enum.GetValues(typeof(BubbleTarget)))
                Assert.That(book.Resolve(target, "Anyone").UseGameColor, Is.True, target.ToString());
        }

        [Test]
        public void EnsurePlayer_AddsRowOnce_WithOtherPlayersColorAndGameColorOn()
        {
            var book = new BubbleColorBook();
            book.SetRow(BubbleTarget.OtherPlayer, new BubbleColorChoice(false, Green));

            Assert.That(book.EnsurePlayer("Player2"), Is.True);
            Assert.That(book.EnsurePlayer("Player2"), Is.False);

            var row = book.GetPlayer("Player2");
            Assert.That(row.UseGameColor, Is.True);
            Assert.That(row.Color, Is.EqualTo(Green));
            Assert.That(book.PlayerNames, Is.EqualTo(new[] { "Player2" }));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void EnsurePlayer_RejectsBlankNames(string name)
        {
            var book = new BubbleColorBook();
            Assert.That(book.EnsurePlayer(name), Is.False);
            Assert.That(book.PlayerNames, Is.Empty);
        }

        [Test]
        public void EnsurePlayer_KeepsAnExistingRowUntouched()
        {
            var book = new BubbleColorBook();
            book.SetPlayer("Player2", new BubbleColorChoice(false, Blue));
            book.SetRow(BubbleTarget.OtherPlayer, new BubbleColorChoice(false, Green));

            book.EnsurePlayer("Player2");

            Assert.That(book.GetPlayer("Player2").Color, Is.EqualTo(Blue));
            Assert.That(book.GetPlayer("Player2").UseGameColor, Is.False);
        }

        [Test]
        public void Resolve_Example_FromTheUserScenario()
        {
            var book = new BubbleColorBook();
            book.SetRow(BubbleTarget.Self, new BubbleColorChoice(false, Red));
            book.SetPlayer("Player2", new BubbleColorChoice(false, Green));
            book.SetPlayer("Player3", new BubbleColorChoice(false, Blue));
            book.SetRow(BubbleTarget.Tame, new BubbleColorChoice(false, BubbleRgb.White));

            Assert.That(book.Resolve(BubbleTarget.Self, null).Color, Is.EqualTo(Red));
            Assert.That(book.Resolve(BubbleTarget.OtherPlayer, "Player2").Color, Is.EqualTo(Green));
            Assert.That(book.Resolve(BubbleTarget.OtherPlayer, "Player3").Color, Is.EqualTo(Blue));
            Assert.That(book.Resolve(BubbleTarget.Tame, null).Color, Is.EqualTo(BubbleRgb.White));
            Assert.That(book.Resolve(BubbleTarget.Tame, null).UseGameColor, Is.False);
        }

        [Test]
        public void Resolve_UnknownPlayer_UsesOtherPlayersRow()
        {
            var book = new BubbleColorBook();
            book.SetRow(BubbleTarget.OtherPlayer, new BubbleColorChoice(false, Green));

            var row = book.Resolve(BubbleTarget.OtherPlayer, "Stranger");

            Assert.That(row.UseGameColor, Is.False);
            Assert.That(row.Color, Is.EqualTo(Green));
        }

        [Test]
        public void SetPlayer_ReturnsTrueWhenRowHoldsChoice_FalseForBlankName()
        {
            var book = new BubbleColorBook();
            Assert.That(book.SetPlayer("Player2", new BubbleColorChoice(false, Red)), Is.True);
            Assert.That(book.SetPlayer(" ", new BubbleColorChoice(false, Red)), Is.False);
        }

        [Test]
        public void SetPlayer_UnknownPlayer_IsListed()
        {
            var book = new BubbleColorBook();
            book.SetPlayer("Player3", new BubbleColorChoice(false, Blue));
            Assert.That(book.PlayerNames, Is.EqualTo(new[] { "Player3" }));
        }
    }
}
