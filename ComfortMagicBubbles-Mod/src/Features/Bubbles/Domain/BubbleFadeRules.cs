using System;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
/// The auto-fade decisions (D-019): from the settings and the facts of one bubble to the factors it should have, and the half-second blend
/// towards them. Pure: no Unity / Valheim types, so every rule is unit-tested and benchmarked (it runs every frame for every bubble).
/// When several rules apply the strongest fade wins (the smallest factor) - rules do not multiply each other.
/// </summary>
internal static class BubbleFadeRules
{
    /// <summary>
    /// The factors this bubble should reach. Expected outcome: <see cref="BubbleFade.None"/> while the functionality is off or no rule applies;
    /// otherwise the smallest "fade to" of the rules that apply (opacity) and the Night rule's value (light).
    /// </summary>
    internal static BubbleFade Target(BubbleFadeSettings settings, BubbleFadeFacts facts)
    {
        var opacity = BubbleFade.Full;
        var light = BubbleFade.Full;
        if (settings.Enabled)
        {
            opacity = Math.Min(opacity, settings.Crowd.When(IsCrowd(settings, facts)));
            opacity = Math.Min(opacity, settings.Interior.When(facts.Indoors));
            opacity = Math.Min(opacity, settings.Mounted.When(facts.Mounted));
            opacity = Math.Min(opacity, settings.Aiming.When(facts.Aiming));
            opacity = Math.Min(opacity, settings.Building.When(facts.Building));
            opacity = Math.Min(opacity, CameraClose(settings, facts));
            light = settings.Night.When(facts.Night);
        }

        return new BubbleFade(opacity, light);
    }

    /// <summary>
    /// The rules that apply to this bubble right now (a rule that is switched off never does), for the log. Expected outcome:
    /// <see cref="BubbleFadeCauses.None"/> while the functionality is off or nothing applies; one flag per applying rule otherwise.
    /// </summary>
    internal static BubbleFadeCauses Causes(BubbleFadeSettings settings, BubbleFadeFacts facts)
    {
        var causes = BubbleFadeCauses.None;
        if (settings.Enabled)
        {
            causes |= Flag(settings.Crowd.On && IsCrowd(settings, facts), BubbleFadeCauses.Crowd);
            causes |= Flag(settings.Interior.On && facts.Indoors, BubbleFadeCauses.Interior);
            causes |= Flag(CameraClose(settings, facts) < BubbleFade.Full, BubbleFadeCauses.CameraClose);
            causes |= Flag(settings.Mounted.On && facts.Mounted, BubbleFadeCauses.Mounted);
            causes |= Flag(settings.Aiming.On && facts.Aiming, BubbleFadeCauses.Aiming);
            causes |= Flag(settings.Building.On && facts.Building, BubbleFadeCauses.Building);
            causes |= Flag(settings.Night.On && facts.Night, BubbleFadeCauses.Night);
        }

        return causes;
    }

    static BubbleFadeCauses Flag(bool applies, BubbleFadeCauses cause) => applies ? cause : BubbleFadeCauses.None;

    /// <summary>
    /// Crowd (user, 2026-11-13): "3 characters with bubbles (including the player), count either tamed animals or players, in an area less
    /// than 20m". Expected outcome: true for a bubble whose wearer is one of at least <see cref="BubbleFadeSettings.CrowdCount"/> counted characters.
    /// </summary>
    internal static bool IsCrowd(BubbleFadeSettings settings, BubbleFadeFacts facts) =>
        facts.InCrowdArea && facts.BubbledCharactersNearby >= settings.CrowdCount;

    /// <summary>
    /// Camera close: not dimmed while the camera is further from the shell than the start distance, dimmed more and more as it comes closer,
    /// and at the rule's "fade to" from the shell inwards (also with the camera inside the bubble). Expected outcome: a factor between
    /// the rule's "fade to" and 1; 1 while the rule is off.
    /// </summary>
    internal static float CameraClose(BubbleFadeSettings settings, BubbleFadeFacts facts)
    {
        var outsideShell = facts.CameraDistanceMetres - facts.BubbleRadiusMetres;
        var start = settings.CameraStartMetres;
        var nearness = outsideShell <= 0f ? BubbleFade.Full : start <= 0f ? BubbleFade.Gone : BubbleFade.Clamp(1f - (outsideShell / start));
        var fadeTo = settings.CameraClose.FadeTo;

        // A bubble without a radius was not measured (facts not set): the rule does not apply to it.
        var applies = settings.CameraClose.On && facts.BubbleRadiusMetres > 0f;
        return applies ? BubbleFade.Full - (nearness * (BubbleFade.Full - fadeTo)) : BubbleFade.Full;
    }

    /// <summary>
    /// One step of the blend: moves a factor towards its target at the speed that covers the whole range (1) in
    /// <paramref name="blendSeconds"/>. Expected outcome: a value between current and target, the target itself once it is within reach
    /// or when the blend time is 0.
    /// </summary>
    internal static float Step(float current, float target, float elapsedSeconds, float blendSeconds)
    {
        var reach = blendSeconds <= 0f ? BubbleFade.Full : Math.Max(0f, elapsedSeconds) / blendSeconds;
        var distance = target - current;
        return Math.Abs(distance) <= reach ? target : current + (Math.Sign(distance) * reach);
    }

    /// <summary>Both factors one blend step closer to their targets.</summary>
    internal static BubbleFade Step(BubbleFade current, BubbleFade target, float elapsedSeconds, float blendSeconds) =>
        new BubbleFade(Step(current.Opacity, target.Opacity, elapsedSeconds, blendSeconds), Step(current.Light, target.Light, elapsedSeconds, blendSeconds));
}
