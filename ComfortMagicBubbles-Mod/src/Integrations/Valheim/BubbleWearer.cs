// BubbleWearer.cs - What a styled bubble needs to know about who wears it and where the camera is.

using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Integrations.Valheim;

/// <summary>The wearer of a bubble (player / tamed / wild) and the camera facts the auto-fade rules read.</summary>
internal static class BubbleWearer
{
    /// Which kind of wearer this is (own player, other player, tamed creature, wild creature); playerName is the
    /// player's name, or null for a creature.
    internal static BubbleTarget Target(Character wearer, out string playerName)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleWearer.Target", RuleLog.StatusSeconds,
                $"BubbleWearer.Target: wearer={(wearer != null ? wearer.name : "none")}");
        }

        var player = wearer as Player;
        playerName = player != null ? player.GetPlayerName() : null;
        BubbleTarget target = BubbleRules.Classify(player != null, player != null && player == Player.m_localPlayer,
            wearer.IsTamed());
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleWearer.Target:result", RuleLog.StatusSeconds,
                $"BubbleWearer.Target: returns {target}");
        }

        return target;
    }

    /// <summary>
    ///     Camera rule facts: the distance from the camera to the shell's centre and the shell's radius, both measured
    ///     from the Sphere renderer's world bounds (so a bubble that grows or shrinks is followed). Without a camera or
    ///     sphere the radius stays 0 and the rule does not apply.
    /// </summary>
    internal static void MeasureCamera(MeshRenderer sphere, ref BubbleFadeFacts facts)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleWearer.MeasureCamera", RuleLog.StatusSeconds,
                $"BubbleWearer.MeasureCamera(facts={facts})");
        }

        Camera camera = Camera.main;
        if (sphere == null || camera == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleWearer.MeasureCamera:none", RuleLog.StatusSeconds,
                    $"BubbleWearer.MeasureCamera: returns, no sphere or camera (facts={facts})");
            }

            return;
        }

        Bounds bounds = sphere.bounds;
        facts.BubbleRadiusMetres = bounds.extents.x;
        facts.CameraDistanceMetres = Vector3.Distance(camera.transform.position, bounds.center);
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleWearer.MeasureCamera:done", RuleLog.StatusSeconds,
                $"BubbleWearer.MeasureCamera: returns, radius {facts.BubbleRadiusMetres}, " +
                $"distance {facts.CameraDistanceMetres}");
        }
    }
}
