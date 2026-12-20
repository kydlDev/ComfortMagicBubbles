// StructEqualityTests.cs - The value structs of the domain compare by value (IEquatable)

using System;
using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.Tests.Unit;

public class StructEqualityTests
{
    private static readonly BubbleRgb Red = new(255, 0, 0);
    private static readonly BubbleRgb Blue = new(0, 0, 255);

    private static void Compare<T>(T value, T same, params T[] different)
        where T : struct, IEquatable<T>
    {
        Assert.That(value.Equals(same), Is.True);
        Assert.That(value.Equals((object)same), Is.True);
        Assert.That(value.GetHashCode(), Is.EqualTo(same.GetHashCode()));
        Assert.That(value.Equals("not a " + typeof(T).Name), Is.False);
        foreach (T other in different)
        {
            Assert.That(value.Equals(other), Is.False, "differs in one part: " + other);
        }
    }

    [Test]
    public void ColorChoice_ComparesBothParts()
    {
        Compare(new BubbleColorChoice(true, Red), new BubbleColorChoice(true, Red),
            new BubbleColorChoice(false, Red), new BubbleColorChoice(true, Blue));
    }

    [Test]
    public void FadeRule_ComparesBothParts()
    {
        Compare(new BubbleFadeRule(true, 30), new BubbleFadeRule(true, 30), new BubbleFadeRule(false, 30),
            new BubbleFadeRule(true, 31));
    }

    [Test]
    public void Look_ComparesEveryPart()
    {
        BubblePatternSettings pattern = BubblePatternSettings.Game;
        var look = new BubbleLook(50, true, 40, pattern);
        Compare(look, new BubbleLook(50, true, 40, pattern), new BubbleLook(51, true, 40, pattern),
            new BubbleLook(50, false, 40, pattern), new BubbleLook(50, true, 41, pattern),
            new BubbleLook(50, true, 40, new BubblePatternSettings(BubblePattern.StardustGold, 100, 100, 100)),
            look.WithFade(new BubbleFade(0.5f, 0.5f)));
    }

    [Test]
    public void PatternInfo_ComparesEveryPart()
    {
        var info = new BubblePatternInfo("Label", 3, 1.5f, Red);
        Compare(info, new BubblePatternInfo("Label", 3, 1.5f, Red), new BubblePatternInfo("Other", 3, 1.5f, Red),
            new BubblePatternInfo("Label", 4, 1.5f, Red), new BubblePatternInfo("Label", 3, 2f, Red),
            new BubblePatternInfo("Label", 3, 1.5f, Blue));
    }

    [Test]
    public void PatternSettings_ComparesEveryPart()
    {
        var settings = new BubblePatternSettings(BubblePattern.StardustBlue, 100, 110, 120);
        Compare(settings, new BubblePatternSettings(BubblePattern.StardustBlue, 100, 110, 120),
            new BubblePatternSettings(BubblePattern.StardustGold, 100, 110, 120),
            new BubblePatternSettings(BubblePattern.StardustBlue, 101, 110, 120),
            new BubblePatternSettings(BubblePattern.StardustBlue, 100, 111, 120),
            new BubblePatternSettings(BubblePattern.StardustBlue, 100, 110, 121));
    }

    [Test]
    public void FadeFacts_ComparesEveryFact()
    {
        var facts = new BubbleFadeFacts
        {
            BubbledCharactersNearby = 2,
            InCrowdArea = true,
            Indoors = true,
            CameraDistanceMetres = 1f,
            BubbleRadiusMetres = 2f,
            Mounted = true,
            Aiming = true,
            Building = true,
            Night = true
        };
        BubbleFadeFacts night = facts;
        night.Night = false;
        BubbleFadeFacts radius = facts;
        radius.BubbleRadiusMetres = 3f;
        BubbleFadeFacts camera = facts;
        camera.CameraDistanceMetres = 0f;
        BubbleFadeFacts crowd = facts;
        crowd.BubbledCharactersNearby = 9;
        BubbleFadeFacts indoors = facts;
        indoors.Indoors = false;
        BubbleFadeFacts area = facts;
        area.InCrowdArea = false;
        BubbleFadeFacts mounted = facts;
        mounted.Mounted = false;
        BubbleFadeFacts aiming = facts;
        aiming.Aiming = false;
        BubbleFadeFacts building = facts;
        building.Building = false;
        Compare(facts, facts, night, radius, camera, crowd, indoors, area, mounted, aiming, building);
    }
}
