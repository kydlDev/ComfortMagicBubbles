// BubbleFadeRulesTests.cs - The auto-fade rules of D-019 (user, 2026-11-13), one fixture: every rule alone, rules ...

using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.UnitTests;

/// <summary>
///     The auto-fade rules of D-019 (user, 2026-11-13), one fixture: every rule alone, rules together, switches, and
///     the blend.
/// </summary>
[TestFixture]
public class BubbleFadeRulesTests
{
    private const float Tolerance = 0.0001f;
    private const float FadeTo = 0.3f;

    private static BubbleFadeSettings Defaults()
    {
        return new BubbleFadeSettings();
    }

    /// <summary>A measured bubble far from the camera in an empty, bright, outdoor scene: nothing applies.</summary>
    private static BubbleFadeFacts Quiet()
    {
        return new BubbleFadeFacts { CameraDistanceMetres = 50f, BubbleRadiusMetres = 2f };
    }

    [Test]
    public void Defaults_AreTheUsersStartingValues()
    {
        BubbleFadeSettings s = Defaults();
        Assert.Multiple(() =>
        {
            Assert.That(s.Enabled, Is.True);
            Assert.That(
                new[]
                {
                    s.Crowd.On, s.Interior.On, s.CameraClose.On, s.Mounted.On, s.Aiming.On, s.Building.On, s.Night.On
                }, Is.All.True, "every rule is on");
            Assert.That(
                new[]
                {
                    s.Crowd.FadeToPercent, s.Interior.FadeToPercent, s.CameraClose.FadeToPercent,
                    s.Mounted.FadeToPercent, s.Aiming.FadeToPercent, s.Building.FadeToPercent, s.Night.FadeToPercent
                }, Is.All.EqualTo(30));
            Assert.That(s.CrowdCount, Is.EqualTo(3));
            Assert.That(s.CrowdRadiusMetres, Is.EqualTo(20f));
            Assert.That(s.CameraStartMetres, Is.EqualTo(3f));
            Assert.That(s.BlendSeconds, Is.EqualTo(0.5f));
        });
    }

    [Test]
    public void NothingApplies_NothingIsDimmed()
    {
        Assert.That(BubbleFadeRules.Target(Defaults(), Quiet()), Is.EqualTo(BubbleFade.None));
    }

    [Test]
    public void FactsNotSet_DimNothing()
    {
        Assert.That(BubbleFadeRules.Target(Defaults(), default), Is.EqualTo(BubbleFade.None));
    }

    [Test]
    public void UnsetFade_MeansNotDimmed()
    {
        Assert.That(default(BubbleFade), Is.EqualTo(BubbleFade.None));
    }

    // The user's examples: "2 players + me = 3 characters; 1 tamed + 1 character + me = 3 = fade".
    [TestCase(1, false)]
    [TestCase(2, false)]
    [TestCase(3, true)]
    [TestCase(7, true)]
    public void Crowd_FadesFromThreeBubbledCharacters(int bubbled, bool fades)
    {
        BubbleFadeFacts facts = Quiet();
        facts.BubbledCharactersNearby = bubbled;
        facts.InCrowdArea = true;
        Assert.That(BubbleFadeRules.Target(Defaults(), facts).Opacity,
            Is.EqualTo(fades ? FadeTo : 1f).Within(Tolerance));
    }

    [Test]
    public void Crowd_ABubbleOutsideTheAreaIsNotDimmed()
    {
        BubbleFadeFacts facts = Quiet();
        facts.BubbledCharactersNearby = 5;
        facts.InCrowdArea = false;
        Assert.That(BubbleFadeRules.Target(Defaults(), facts).Opacity, Is.EqualTo(1f));
    }

    [Test]
    public void Crowd_CountIsASetting()
    {
        BubbleFadeSettings settings = Defaults();
        settings.CrowdCount = 5;
        BubbleFadeFacts facts = Quiet();
        facts.InCrowdArea = true;
        facts.BubbledCharactersNearby = 4;
        Assert.That(BubbleFadeRules.IsCrowd(settings, facts), Is.False);
        facts.BubbledCharactersNearby = 5;
        Assert.That(BubbleFadeRules.IsCrowd(settings, facts), Is.True);
    }

    [Test]
    public void Interior_Fades()
    {
        BubbleFadeFacts facts = Quiet();
        facts.Indoors = true;
        Assert.That(BubbleFadeRules.Target(Defaults(), facts), Is.EqualTo(new BubbleFade(FadeTo, 1f)));
    }

    [Test]
    public void Mounted_Fades()
    {
        BubbleFadeFacts facts = Quiet();
        facts.Mounted = true;
        Assert.That(BubbleFadeRules.Target(Defaults(), facts).Opacity, Is.EqualTo(FadeTo).Within(Tolerance));
    }

    [Test]
    public void Aiming_Fades()
    {
        BubbleFadeFacts facts = Quiet();
        facts.Aiming = true;
        Assert.That(BubbleFadeRules.Target(Defaults(), facts).Opacity, Is.EqualTo(FadeTo).Within(Tolerance));
    }

    [Test]
    public void Building_Fades()
    {
        BubbleFadeFacts facts = Quiet();
        facts.Building = true;
        Assert.That(BubbleFadeRules.Target(Defaults(), facts).Opacity, Is.EqualTo(FadeTo).Within(Tolerance));
    }

    [Test]
    public void Night_DimsTheWholeBubble()
    {
        // user, 2026-11-16: a light-only Night was reported as "does not trigger any fading"
        BubbleFadeFacts facts = Quiet();
        facts.Night = true;
        Assert.That(BubbleFadeRules.Target(Defaults(), facts), Is.EqualTo(new BubbleFade(FadeTo, 1f)));
    }

    [Test]
    public void Night_IsOneOfTheRules_TheStrongestFadeWins()
    {
        BubbleFadeSettings settings = Defaults();
        settings.Night = new BubbleFadeRule(true, 10);
        BubbleFadeFacts facts = Quiet();
        facts.Night = true;
        facts.Mounted = true;
        Assert.That(BubbleFadeRules.Target(settings, facts), Is.EqualTo(new BubbleFade(0.1f, 1f)));
    }

    // user, 2026-11-16 ("full fade at threshold"). Bubble radius 2 m, start 3 m outside the shell: further than 5 m =
    // untouched, from 5 m inwards (also inside the bubble) = the full fade to 30 %, no in-between values.
    [TestCase(50f, 1f)]
    [TestCase(5.01f, 1f)]
    [TestCase(5f, 0.3f)]
    [TestCase(4.9f, 0.3f)]
    [TestCase(3.5f, 0.3f)]
    [TestCase(2f, 0.3f)]
    [TestCase(0.5f, 0.3f)]
    [TestCase(0f, 0.3f)]
    public void CameraClose_FadesFullyFromTheStartDistanceInwards(float cameraDistance, float expected)
    {
        BubbleFadeFacts facts = Quiet();
        facts.CameraDistanceMetres = cameraDistance;
        Assert.That(BubbleFadeRules.Target(Defaults(), facts).Opacity, Is.EqualTo(expected).Within(Tolerance));
    }

    [Test]
    public void CameraClose_StartZero_FadesOnlyFromTheShellInwards()
    {
        BubbleFadeSettings settings = Defaults();
        settings.CameraStartMetres = 0f;
        BubbleFadeFacts facts = Quiet();
        facts.CameraDistanceMetres = 2.01f;
        Assert.That(BubbleFadeRules.CameraClose(settings, facts), Is.EqualTo(1f));
        facts.CameraDistanceMetres = 2f;
        Assert.That(BubbleFadeRules.CameraClose(settings, facts), Is.EqualTo(FadeTo).Within(Tolerance));
    }

    [Test]
    public void SeveralRules_TheStrongestFadeWins_TheyDoNotMultiply()
    {
        BubbleFadeSettings settings = Defaults();
        settings.Interior = new BubbleFadeRule(true, 60);
        settings.Building = new BubbleFadeRule(true, 10);
        BubbleFadeFacts facts = Quiet();
        facts.Indoors = true;
        facts.Building = true;
        facts.Mounted = true;
        Assert.That(BubbleFadeRules.Target(settings, facts).Opacity, Is.EqualTo(0.1f).Within(Tolerance));
    }

    [Test]
    public void ARuleSwitchedOff_DoesNotDim()
    {
        BubbleFadeSettings settings = Defaults();
        settings.Interior = new BubbleFadeRule(false, 30);
        settings.Night = new BubbleFadeRule(false, 30);
        settings.CameraClose = new BubbleFadeRule(false, 30);
        BubbleFadeFacts facts = Quiet();
        facts.Indoors = true;
        facts.Night = true;
        facts.CameraDistanceMetres = 0f;
        Assert.That(BubbleFadeRules.Target(settings, facts), Is.EqualTo(BubbleFade.None));
    }

    [Test]
    public void FunctionalityOff_NoRuleDims()
    {
        BubbleFadeSettings settings = Defaults();
        settings.Enabled = false;
        var facts = new BubbleFadeFacts
        {
            BubbledCharactersNearby = 9,
            InCrowdArea = true,
            Indoors = true,
            Mounted = true,
            Aiming = true,
            Building = true,
            Night = true,
            CameraDistanceMetres = 0f,
            BubbleRadiusMetres = 2f
        };
        Assert.That(BubbleFadeRules.Target(settings, facts), Is.EqualTo(BubbleFade.None));
    }

    [TestCase(-5, 0)]
    [TestCase(130, 100)]
    public void FadeTo_IsClampedToZeroToHundred(int given, int expected)
    {
        Assert.That(new BubbleFadeRule(true, given).FadeToPercent, Is.EqualTo(expected));
    }

    // Half a second for the whole range: 0.1 s moves a factor by 0.2.
    [TestCase(1f, 0.3f, 0.1f, 0.8f)]
    [TestCase(0.3f, 1f, 0.1f, 0.5f)]
    [TestCase(0.4f, 0.3f, 0.1f, 0.3f)]
    [TestCase(0.3f, 0.3f, 0.1f, 0.3f)]
    [TestCase(1f, 0.3f, 0f, 1f)]
    [TestCase(1f, 0.3f, -1f, 1f)]
    [TestCase(1f, 0.3f, 5f, 0.3f)]
    public void Step_MovesTowardsTheTargetAtBlendSpeed(float current, float target, float elapsed, float expected)
    {
        Assert.That(BubbleFadeRules.Step(current, target, elapsed, 0.5f), Is.EqualTo(expected).Within(Tolerance));
    }

    [Test]
    public void Step_BlendTimeZero_JumpsToTheTarget()
    {
        Assert.That(BubbleFadeRules.Step(1f, 0.3f, 0.001f, 0f), Is.EqualTo(0.3f));
    }

    [Test]
    public void Step_ReachesTheTargetAfterTheBlendTime_FromOneToThirtyPercent()
    {
        float value = 1f;
        const float frame = 1f / 60f;
        int frames = 0;
        while (value > FadeTo && frames < 1000)
        {
            value = BubbleFadeRules.Step(value, FadeTo, frame, 0.5f);
            frames++;
        }

        // 0.7 of the range at 2 per second = 0.35 s = 21 frames at 60 fps.
        Assert.That(new[] { frames, value }, Is.EqualTo(new[] { 21f, FadeTo }).Within(Tolerance));
    }

    [Test]
    public void Step_BlendsBothFactors()
    {
        BubbleFade next = BubbleFadeRules.Step(BubbleFade.None, new BubbleFade(0.3f, 0.3f), 0.1f, 0.5f);
        Assert.That(new[] { next.Opacity, next.Light }, Is.EqualTo(new[] { 0.8f, 0.8f }).Within(Tolerance));
    }

    [Test]
    public void Causes_NothingApplies_None()
    {
        Assert.That(BubbleFadeRules.Causes(Defaults(), Quiet()), Is.EqualTo(BubbleFadeCauses.None));
    }

    [Test]
    public void Causes_NamesEveryRuleThatApplies()
    {
        BubbleFadeFacts facts = Quiet();
        facts.Indoors = true;
        facts.Mounted = true;
        facts.Night = true;
        facts.CameraDistanceMetres = 3f;
        Assert.That(BubbleFadeRules.Causes(Defaults(), facts),
            Is.EqualTo(BubbleFadeCauses.Interior | BubbleFadeCauses.Mounted | BubbleFadeCauses.Night |
                       BubbleFadeCauses.CameraClose));
    }

    [Test]
    public void Causes_StayTheSameWhileOnlyTheCameraFactorMoves()
    {
        BubbleFadeFacts near = Quiet();
        near.CameraDistanceMetres = 4f;
        BubbleFadeFacts nearer = Quiet();
        nearer.CameraDistanceMetres = 3f;
        Assert.That(BubbleFadeRules.Causes(Defaults(), near),
            Is.EqualTo(BubbleFadeRules.Causes(Defaults(), nearer)).And.EqualTo(BubbleFadeCauses.CameraClose));
    }

    [Test]
    public void Causes_ARuleSwitchedOffOrTheFunctionalityOff_IsNeverNamed()
    {
        BubbleFadeSettings settings = Defaults();
        settings.Building = new BubbleFadeRule(false, 30);
        BubbleFadeFacts facts = Quiet();
        facts.Building = true;
        facts.Aiming = true;
        Assert.That(BubbleFadeRules.Causes(settings, facts), Is.EqualTo(BubbleFadeCauses.Aiming));
        settings.Enabled = false;
        Assert.That(BubbleFadeRules.Causes(settings, facts), Is.EqualTo(BubbleFadeCauses.None));
    }

    // Option 2 (user, 2026-11-14): the game's bubble is drawn as clear glass by the mod's shader below 100 %
    // reflection; 100 % and every pattern keep their material.
    [TestCase(BubblePattern.GameDefault, 100, false)]
    [TestCase(BubblePattern.GameDefault, 99, true)]
    [TestCase(BubblePattern.GameDefault, 0, true)]
    [TestCase(BubblePattern.GameDefault, 150, false)]
    [TestCase(BubblePattern.Hex, 0, false)]
    [TestCase(BubblePattern.Invisible, 0, false)]
    public void ClearGlass_OnlyForTheGamesBubble_BelowFullReflection(BubblePattern pattern, int percent, bool expected)
    {
        Assert.That(
            new BubbleLook(100, false, percent, new BubblePatternSettings(pattern, 100, 100, 100)).UsesClearGlass,
            Is.EqualTo(expected));
    }

    [Test]
    public void Reflection_DefaultIsTheGamesOwn_AndSurvivesTheFade()
    {
        Assert.Multiple(() =>
        {
            Assert.That(BubbleLook.Game.ReflectionPercent, Is.EqualTo(100));
            Assert.That(new BubbleLook(50, true, 30).WithFade(new BubbleFade(0.3f, 0.3f)).ReflectionPercent,
                Is.EqualTo(30), "the auto-fade does not touch the reflection");
        });
    }

    // The fade multiplies the configured look: opacity 50 % and a fade to 30 % leave 15 % of the game's alpha / light;
    // a light factor dims the light further.
    [Test]
    public void Look_WithFade_ScalesAlphaAndLight()
    {
        BubbleLook look = new BubbleLook(50, false).WithFade(new BubbleFade(0.3f, 0.5f));
        Assert.Multiple(() =>
        {
            Assert.That(look.ScaleAlpha(1f), Is.EqualTo(0.15f).Within(Tolerance));
            Assert.That(look.ScaleIntensity(2f), Is.EqualTo(0.15f).Within(Tolerance));
            Assert.That(look.IsGameOpacity, Is.False);
            Assert.That(new BubbleLook(100, false).WithFade(new BubbleFade(1f, 0.3f)).IsGameOpacity, Is.True,
                "a light-only fade leaves the shell at the game's opacity");
            Assert.That(new BubbleLook(100, false).WithFade(new BubbleFade(0.99f, 1f)).IsGameOpacity, Is.False);
        });
    }

    [Test]
    public void Causes_CrowdAlone_IsNamed()
    {
        BubbleFadeFacts facts = Quiet();
        facts.InCrowdArea = true;
        facts.BubbledCharactersNearby = Defaults().CrowdCount;
        Assert.That(BubbleFadeRules.Causes(Defaults(), facts), Is.EqualTo(BubbleFadeCauses.Crowd));
    }

    [Test]
    public void Step_NoBlendTime_NoTimePassed_JumpsToTarget()
    {
        Assert.That(BubbleFadeRules.Step(0.2f, 0.8f, 0f, 0f), Is.EqualTo(0.8f));
    }
}
