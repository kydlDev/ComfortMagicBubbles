// BubbleFadeTracker.cs - Where one bubble's auto-fade blend is now and where it is going.

using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Integrations.Valheim;

/// <summary>
///     The auto-fade of one bubble (D-019): asks the rules where it should be and moves one blend step towards it. The
///     log follows the rules that apply, not the factors: the camera rule moves its factor every frame.
/// </summary>
internal sealed class BubbleFadeTracker
{
    private BubbleFadeCauses _causes = BubbleFadeCauses.None;

    /// <summary>The factors shown right now (mid-blend values included).</summary>
    internal BubbleFade Fade { get; private set; } = BubbleFade.None;

    /// <summary>The factors the rules ask for.</summary>
    internal BubbleFade Target { get; private set; } = BubbleFade.None;

    /// <summary>No fade left over (the feature is off).</summary>
    internal void Reset()
    {
        Fade = BubbleFade.None;
        Target = BubbleFade.None;
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleFadeTracker.Reset", RuleLog.StatusSeconds,
                $"BubbleFadeTracker.Reset: fade {Fade}, target {Target}");
        }
    }

    /// <summary>
    ///     One frame: measures the facts, takes the rules' target and blends one step; true when the fade moved.
    /// </summary>
    internal bool Advance(Character wearer, MeshRenderer sphere, BubbleFadeSettings settings, string label)
    {
        BubbleFadeFacts facts = BubbleSituation.FactsFor(wearer, settings);
        BubbleWearer.MeasureCamera(sphere, ref facts);
        BubbleFade target = BubbleFadeRules.Target(settings, facts);
        BubbleFadeCauses causes = BubbleFadeRules.Causes(settings, facts);
        if (causes != _causes)
        {
            ModLog.State($"auto-fade rules of {label}", _causes.ToString(), causes.ToString(),
                $"target {target}, camera {facts.CameraDistanceMetres:0.0} m from the centre, " +
                $"radius {facts.BubbleRadiusMetres:0.0} m; {BubbleSituation.Describe()}");
            _causes = causes;
        }

        Target = target;
        BubbleFade next = BubbleFadeRules.Step(Fade, target, Time.deltaTime, settings.BlendSeconds);
        bool moved = !next.Equals(Fade);
        if (moved)
        {
            Fade = next;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleFadeTracker.Advance", RuleLog.StatusSeconds,
                $"BubbleFadeTracker.Advance: {label}, target {target}, fade {Fade}, returns {moved}");
        }

        return moved;
    }
}
