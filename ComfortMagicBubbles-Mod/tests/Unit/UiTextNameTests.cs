// UiTextNameTests.cs - The names of the bubble kinds and colour rows go through the text table

using System;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Ui;

namespace ComfortMagicBubbles.Tests.Unit;

/// <summary>The names of the bubble kinds and colour rows go through the text table; a player's name stays.</summary>
[TestFixture]
public class UiTextNameTests
{
    [SetUp]
    public void Translate()
    {
        UiText.Source = key => "<" + key + ">";
    }

    [TearDown]
    public void BackToEnglish()
    {
        UiText.Source = UiText.English;
    }

    [TestCase("Yourself", "<comfortmagicbubbles_name_yourself>")]
    [TestCase("Other players", "<comfortmagicbubbles_name_other_players>")]
    [TestCase("Tamed animals", "<comfortmagicbubbles_name_tamed_animals>")]
    [TestCase("Other creatures", "<comfortmagicbubbles_name_other_creatures>")]
    public void Name_OfARow_IsTranslated(string english, string expected)
    {
        Assert.That(UiText.Name(english), Is.EqualTo(expected));
    }

    [Test]
    public void Name_OfEveryBubbleKind_IsTranslated()
    {
        foreach (BubbleKind kind in Enum.GetValues(typeof(BubbleKind)))
        {
            Assert.That(UiText.Name(BubbleSections.Kind(kind)), Does.StartWith("<comfortmagicbubbles_name_"));
        }
    }

    [Test]
    public void Name_OfAPlayer_StaysAsItIs()
    {
        Assert.That(UiText.Name("Bjornita"), Is.EqualTo("Bjornita"));
    }
}
