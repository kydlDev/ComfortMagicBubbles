// BubblePropertyTests.cs - Property tests (FsCheck): colours, fading and the dimmed look hold for any input

using System;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using FsCheck;

namespace ComfortMagicBubbles.Tests.Unit;

/// <summary>
///     Property tests (FsCheck): a colour survives its hex text, a fade never runs past its goal, and no setting makes
///     a bubble stronger than the game's own.
/// </summary>
[TestFixture]
public class BubblePropertyTests
{
    private const float Tolerance = 0.0001f;
    private static readonly Gen<int> AnyChannel = Gen.Choose(-500, 800);
    private static readonly Gen<float> Share = Gen.Choose(0, 1000).Select(i => i / 1000f);

    [Test]
    public void AColour_SurvivesItsHexText_AndEveryChannelIsInRange()
    {
        Props.Check(Prop.ForAll(AnyChannel.ToArbitrary(), AnyChannel.ToArbitrary(), AnyChannel.ToArbitrary(),
            (r, g, b) =>
            {
                var colour = new BubbleRgb(r, g, b);
                bool read = BubbleRgb.TryParseHex(colour.ToHex().ToLowerInvariant(), out BubbleRgb back);
                bool range = Math.Min(colour.R, Math.Min(colour.G, colour.B)) >= BubbleRgb.Min &&
                             Math.Max(colour.R, Math.Max(colour.G, colour.B)) <= BubbleRgb.Max;
                return read && back.Equals(colour) && range;
            }));
    }

    [Test]
    public void AFadeStep_GoesTowardsItsGoal_AndNeverPastIt()
    {
        Props.Check(Prop.ForAll(Share.ToArbitrary(), Share.ToArbitrary(), Gen.Choose(0, 3000).ToArbitrary(),
            (current, target, milliseconds) =>
            {
                float next = BubbleFadeRules.Step(current, target, milliseconds / 1000f, 1.5f);
                return next >= Math.Min(current, target) - Tolerance && next <= Math.Max(current, target) + Tolerance &&
                       Math.Abs(target - next) <= Math.Abs(target - current) + Tolerance;
            }));
    }

    [Test]
    public void NoLook_MakesABubbleStrongerThanTheGame()
    {
        Props.Check(Prop.ForAll(AnyChannel.ToArbitrary(), Share.ToArbitrary(), Share.ToArbitrary(),
            (opacity, fade, light) =>
            {
                BubbleLook look = new BubbleLook(opacity, false).WithFade(new BubbleFade(fade, light));
                float alpha = look.ScaleAlpha(1f);
                float glow = look.ScaleIntensity(1f);
                return alpha >= 0f && alpha <= 1f && glow >= 0f && glow <= alpha + Tolerance;
            }));
    }
}
