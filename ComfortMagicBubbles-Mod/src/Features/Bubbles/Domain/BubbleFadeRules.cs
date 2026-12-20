// BubbleFadeRules.cs - The auto-fade decisions (D-019): from the settings and the facts of one bubble to the ...

using System;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     The auto-fade decisions (D-019): from the settings and the facts of one bubble to the factors it should have,
///     and the half-second blend towards them. Pure: no Unity / Valheim types, so every rule is unit-tested and
///     benchmarked (it runs every frame for every bubble). When several rules apply the strongest fade wins (the
///     smallest factor) - rules do not multiply each other.
/// </summary>
internal static class BubbleFadeRules
{
    /// <summary>
    ///     The factors this bubble should reach. Expected outcome: <see cref="BubbleFade.None" /> while the
    ///     functionality is
    ///     off or no rule applies;
    ///     otherwise the smallest "fade to" of the rules that apply (opacity). The light factor stays 1: Night dims the
    ///     whole bubble like every other rule (user, 2026-11-16 - a light-only Night was reported as "does not trigger
    ///     any fading").
    /// </summary>
    internal static BubbleFade Target(BubbleFadeSettings settings, BubbleFadeFacts facts)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFadeRules.Target", RuleLog.StatusSeconds,
                $"BubbleFadeRules.Target(settings={settings}, facts={facts})");
        }

        float opacity = BubbleFade.Full;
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

        {
            var targetResult = new BubbleFade(opacity, BubbleFade.Full);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleFadeRules.Target:33", RuleLog.StatusSeconds,
                    $"BubbleFadeRules.Target: returns {targetResult} (line 46)");
            }

            {
                BubbleFade targetValue = targetResult;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleFadeRules.Target:49", RuleLog.StatusSeconds,
                        $"BubbleFadeRules.Target: returns {targetValue} (line 49)");
                }

                return targetValue;
            }
        }
    }

    /// <summary>
    ///     The rules that apply to this bubble right now (a rule that is switched off never does), for the log.
    ///     Expected outcome: <see cref="BubbleFadeCauses.None" /> while the functionality is off or nothing applies;
    ///     one flag per applying rule otherwise.
    /// </summary>
    internal static BubbleFadeCauses Causes(BubbleFadeSettings settings, BubbleFadeFacts facts)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFadeRules.Causes", RuleLog.StatusSeconds,
                $"BubbleFadeRules.Causes(settings={settings}, facts={facts})");
        }

        BubbleFadeCauses causes = BubbleFadeCauses.None;
        if (settings.Enabled)
        {
            // Stryker disable all : equivalent - every cause is a different flag added once to None, so |= and ^= give
            // the same result
            causes |= Flag(settings.Crowd.On && IsCrowd(settings, facts), BubbleFadeCauses.Crowd);
            causes |= Flag(settings.Interior.On && facts.Indoors, BubbleFadeCauses.Interior);
            causes |= Flag(CameraClose(settings, facts) < BubbleFade.Full, BubbleFadeCauses.CameraClose);
            causes |= PlayerCauses(settings, facts);
            // Stryker restore all
        }

        {
            BubbleFadeCauses causesResult = causes;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleFadeRules.Causes:57", RuleLog.StatusSeconds,
                    $"BubbleFadeRules.Causes: returns {causesResult} (line 85)");
            }

            {
                BubbleFadeCauses causesValue = causesResult;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleFadeRules.Causes:88", RuleLog.StatusSeconds,
                        $"BubbleFadeRules.Causes: returns {causesValue} (line 88)");
                }

                return causesValue;
            }
        }
    }

    /// The rules that look at what the player does or the time of day.
    private static BubbleFadeCauses PlayerCauses(BubbleFadeSettings settings, BubbleFadeFacts facts)
    {
        BubbleFadeCauses causes = Flag(settings.Mounted.On && facts.Mounted, BubbleFadeCauses.Mounted);
        // Stryker disable once Assignment : each cause is its own flag bit, so | and ^ give the same
        causes |= Flag(settings.Aiming.On && facts.Aiming, BubbleFadeCauses.Aiming);
        // Stryker disable once Assignment : each cause is its own flag bit, so | and ^ give the same
        causes |= Flag(settings.Building.On && facts.Building, BubbleFadeCauses.Building);
        // Stryker disable once Assignment : each cause is its own flag bit, so | and ^ give the same
        causes |= Flag(settings.Night.On && facts.Night, BubbleFadeCauses.Night);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFadeRules.PlayerCauses", RuleLog.StatusSeconds,
                $"BubbleFadeRules.PlayerCauses: facts={facts}, returns {causes}");
        }

        return causes;
    }

    private static BubbleFadeCauses Flag(bool applies, BubbleFadeCauses cause)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFadeRules.Flag", RuleLog.StatusSeconds,
                $"BubbleFadeRules.Flag(applies={applies}, cause={cause})");
        }

        {
            BubbleFadeCauses flagResult = applies ? cause : BubbleFadeCauses.None;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleFadeRules.Flag:95", RuleLog.StatusSeconds,
                    $"BubbleFadeRules.Flag: returns {flagResult} (line 95)");
            }

            return flagResult;
        }
    }

    /// <summary>
    ///     Crowd (user, 2026-11-13): "3 characters with bubbles (including the player), count either tamed animals or
    ///     players, in an area less than 20m". Expected outcome: true for a bubble whose wearer is one of at least
    ///     <see cref="BubbleFadeSettings.CrowdCount" /> counted characters.
    /// </summary>
    internal static bool IsCrowd(BubbleFadeSettings settings, BubbleFadeFacts facts)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFadeRules.IsCrowd", RuleLog.StatusSeconds,
                $"BubbleFadeRules.IsCrowd(settings={settings}, facts={facts})");
        }

        {
            bool isCrowd = facts.InCrowdArea && facts.BubbledCharactersNearby >= settings.CrowdCount;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleFadeRules.IsCrowd:106", RuleLog.StatusSeconds,
                    $"BubbleFadeRules.IsCrowd: returns {isCrowd} (line 106)");
            }

            return isCrowd;
        }
    }

    /// <summary>
    ///     Camera close (user, 2026-11-16: "full fade at threshold"): not dimmed while the camera is further outside
    ///     the shell than the start distance; at the rule's "fade to" from the start distance inwards (also with the
    ///     camera inside the bubble). The blend time smooths the change. Expected outcome: the rule's "fade to" or 1; 1
    ///     while the rule is off.
    /// </summary>
    internal static float CameraClose(BubbleFadeSettings settings, BubbleFadeFacts facts)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFadeRules.CameraClose", RuleLog.StatusSeconds,
                $"BubbleFadeRules.CameraClose(settings={settings}, facts={facts})");
        }

        float outsideShell = facts.CameraDistanceMetres - facts.BubbleRadiusMetres;
        // A negative start distance counts as 0: only at the shell or inside it.
        bool close = outsideShell <= Math.Max(0f, settings.CameraStartMetres);

        // A bubble without a radius was not measured (facts not set): the rule does not apply to it.
        bool applies = settings.CameraClose.On && facts.BubbleRadiusMetres > 0f;
        {
            float cameraClose = applies && close ? settings.CameraClose.FadeTo : BubbleFade.Full;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleFadeRules.CameraClose:83", RuleLog.StatusSeconds,
                    $"BubbleFadeRules.CameraClose: returns {cameraClose} (line 134)");
            }

            {
                float cameraCloseResult = cameraClose;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleFadeRules.CameraClose:137", RuleLog.StatusSeconds,
                        $"BubbleFadeRules.CameraClose: returns {cameraCloseResult} (line 137)");
                }

                return cameraCloseResult;
            }
        }
    }

    /// <summary>
    ///     One step of the blend: moves a factor towards its target at the speed that covers the whole range (1) in
    ///     <paramref name="blendSeconds" />. Expected outcome: a value between current and target, the target itself
    ///     once it is within reach or when the blend time is 0.
    /// </summary>
    internal static float Step(float current, float target, float elapsedSeconds, float blendSeconds)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFadeRules.Step", RuleLog.StatusSeconds,
                $"BubbleFadeRules.Step(current={current}, target={target}, elapsedSeconds={elapsedSeconds}, " +
                $"blendSeconds={blendSeconds})");
        }

        float reach = blendSeconds <= 0f ? BubbleFade.Full : Math.Max(0f, elapsedSeconds) / blendSeconds;
        float distance = target - current;
        // Stryker disable once Equality : equivalent - at distance == reach, current + reach is the target
        {
            float stepResult = Math.Abs(distance) <= reach ? target : current + Math.Sign(distance) * reach;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleFadeRules.Step:162", RuleLog.StatusSeconds,
                    $"BubbleFadeRules.Step: returns {stepResult} (line 162)");
            }

            {
                float stepValue = stepResult;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleFadeRules.Step:165", RuleLog.StatusSeconds,
                        $"BubbleFadeRules.Step: returns {stepValue} (line 165)");
                }

                return stepValue;
            }
        }
    }

    /// <summary>Both factors one blend step closer to their targets.</summary>
    internal static BubbleFade Step(BubbleFade current, BubbleFade target, float elapsedSeconds, float blendSeconds)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFadeRules.Step", RuleLog.StatusSeconds,
                $"BubbleFadeRules.Step(current={current}, target={target}, elapsedSeconds={elapsedSeconds}, " +
                $"blendSeconds={blendSeconds})");
        }

        return new BubbleFade(Step(current.Opacity, target.Opacity, elapsedSeconds, blendSeconds),
            Step(current.Light, target.Light, elapsedSeconds, blendSeconds));
    }
}
