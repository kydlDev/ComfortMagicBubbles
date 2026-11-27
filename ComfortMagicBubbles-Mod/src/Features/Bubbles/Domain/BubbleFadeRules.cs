using System;
using ComfortMagicBubbles.Core;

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
    /// otherwise the smallest "fade to" of the rules that apply (opacity). The light factor stays 1: Night dims the whole bubble like every
    /// other rule (user, 2026-11-16 - a light-only Night was reported as "does not trigger any fading").
    /// </summary>
    internal static BubbleFade Target(BubbleFadeSettings settings, BubbleFadeFacts facts)
    {
        if (RuleLog.IsOn()) RuleLog.Every("BubbleFadeRules.Target", 2d, $"BubbleFadeRules.Target(settings={settings}, facts={facts})");
        var opacity = BubbleFade.Full;
        if (settings.Enabled)
        {
            opacity = Math.Min(opacity, settings.Crowd.When(IsCrowd(settings, facts)));
            opacity = Math.Min(opacity, settings.Interior.When(facts.Indoors));
            opacity = Math.Min(opacity, settings.Mounted.When(facts.Mounted));
            opacity = Math.Min(opacity, settings.Aiming.When(facts.Aiming));
            opacity = Math.Min(opacity, settings.Building.When(facts.Building));
            opacity = Math.Min(opacity, CameraClose(settings, facts));
            opacity = Math.Min(opacity, settings.Night.When(facts.Night));
        }

        { var returnedAt33 = new BubbleFade(opacity, BubbleFade.Full); if (RuleLog.IsOn()) RuleLog.Every("BubbleFadeRules.Target:33", 2d, $"BubbleFadeRules.Target: returns {returnedAt33} (line 33)"); return returnedAt33; }
    }

    /// <summary>
    /// The rules that apply to this bubble right now (a rule that is switched off never does), for the log. Expected outcome:
    /// <see cref="BubbleFadeCauses.None"/> while the functionality is off or nothing applies; one flag per applying rule otherwise.
    /// </summary>
    internal static BubbleFadeCauses Causes(BubbleFadeSettings settings, BubbleFadeFacts facts)
    {
        if (RuleLog.IsOn()) RuleLog.Every("BubbleFadeRules.Causes", 2d, $"BubbleFadeRules.Causes(settings={settings}, facts={facts})");
        var causes = BubbleFadeCauses.None;
        if (settings.Enabled)
        {
            // Stryker disable all : equivalent - every cause is a different flag added once to None, so |= and ^= give the same result
            causes |= Flag(settings.Crowd.On && IsCrowd(settings, facts), BubbleFadeCauses.Crowd);
            causes |= Flag(settings.Interior.On && facts.Indoors, BubbleFadeCauses.Interior);
            causes |= Flag(CameraClose(settings, facts) < BubbleFade.Full, BubbleFadeCauses.CameraClose);
            causes |= Flag(settings.Mounted.On && facts.Mounted, BubbleFadeCauses.Mounted);
            causes |= Flag(settings.Aiming.On && facts.Aiming, BubbleFadeCauses.Aiming);
            causes |= Flag(settings.Building.On && facts.Building, BubbleFadeCauses.Building);
            causes |= Flag(settings.Night.On && facts.Night, BubbleFadeCauses.Night);
            // Stryker restore all
        }

        { var returnedAt57 = causes; if (RuleLog.IsOn()) RuleLog.Every("BubbleFadeRules.Causes:57", 2d, $"BubbleFadeRules.Causes: returns {returnedAt57} (line 57)"); return returnedAt57; }
    }

    static BubbleFadeCauses Flag(bool applies, BubbleFadeCauses cause) => applies ? cause : BubbleFadeCauses.None;

    /// <summary>
    /// Crowd (user, 2026-11-13): "3 characters with bubbles (including the player), count either tamed animals or players, in an area less
    /// than 20m". Expected outcome: true for a bubble whose wearer is one of at least <see cref="BubbleFadeSettings.CrowdCount"/> counted characters.
    /// </summary>
    internal static bool IsCrowd(BubbleFadeSettings settings, BubbleFadeFacts facts) =>
        facts.InCrowdArea && facts.BubbledCharactersNearby >= settings.CrowdCount;

    /// <summary>
    /// Camera close (user, 2026-11-16: "full fade at threshold"): not dimmed while the camera is further outside the shell than the start
    /// distance; at the rule's "fade to" from the start distance inwards (also with the camera inside the bubble). The blend time smooths
    /// the change. Expected outcome: the rule's "fade to" or 1; 1 while the rule is off.
    /// </summary>
    internal static float CameraClose(BubbleFadeSettings settings, BubbleFadeFacts facts)
    {
        if (RuleLog.IsOn()) RuleLog.Every("BubbleFadeRules.CameraClose", 2d, $"BubbleFadeRules.CameraClose(settings={settings}, facts={facts})");
        var outsideShell = facts.CameraDistanceMetres - facts.BubbleRadiusMetres;
        // A negative start distance counts as 0: only at the shell or inside it.
        var close = outsideShell <= Math.Max(0f, settings.CameraStartMetres);

        // A bubble without a radius was not measured (facts not set): the rule does not apply to it.
        var applies = settings.CameraClose.On && facts.BubbleRadiusMetres > 0f;
        { var returnedAt83 = applies && close ? settings.CameraClose.FadeTo : BubbleFade.Full; if (RuleLog.IsOn()) RuleLog.Every("BubbleFadeRules.CameraClose:83", 2d, $"BubbleFadeRules.CameraClose: returns {returnedAt83} (line 83)"); return returnedAt83; }
    }

    /// <summary>
    /// One step of the blend: moves a factor towards its target at the speed that covers the whole range (1) in
    /// <paramref name="blendSeconds"/>. Expected outcome: a value between current and target, the target itself once it is within reach
    /// or when the blend time is 0.
    /// </summary>
    internal static float Step(float current, float target, float elapsedSeconds, float blendSeconds)
    {
        if (RuleLog.IsOn()) RuleLog.Every("BubbleFadeRules.Step", 2d, $"BubbleFadeRules.Step(current={current}, target={target}, elapsedSeconds={elapsedSeconds}, blendSeconds={blendSeconds})");
        var reach = blendSeconds <= 0f ? BubbleFade.Full : Math.Max(0f, elapsedSeconds) / blendSeconds;
        var distance = target - current;
        // Stryker disable once Equality : equivalent - at distance == reach, current + reach is the target
        { var returnedAt97 = Math.Abs(distance) <= reach ? target : current + (Math.Sign(distance) * reach); if (RuleLog.IsOn()) RuleLog.Every("BubbleFadeRules.Step:97", 2d, $"BubbleFadeRules.Step: returns {returnedAt97} (line 97)"); return returnedAt97; }
    }

    /// <summary>Both factors one blend step closer to their targets.</summary>
    internal static BubbleFade Step(BubbleFade current, BubbleFade target, float elapsedSeconds, float blendSeconds) =>
        new BubbleFade(Step(current.Opacity, target.Opacity, elapsedSeconds, blendSeconds), Step(current.Light, target.Light, elapsedSeconds, blendSeconds));
}
