// kydl:read-only-observer - only reads creatures (name, tamed, position) to style a bubble; never moves, commands or spawns one
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Features.Bubbles.Infrastructure;

namespace ComfortMagicBubbles.Integrations.Valheim;

/// <summary>
/// Entry points of the game side. Own bubbles (spawned by this client's status effect, with the wearer known) come in through
/// <see cref="StyleSpawned"/>; bubbles another client owns arrive as synced world objects and come in through <see cref="WatchReplicated"/>,
/// which finds the wearer first (D-012).
/// </summary>
internal static class BubbleStyler
{
    const float WearerSearchSeconds = 3f;
    static readonly AccessTools.FieldRef<StatusEffect, GameObject[]> Instances =
        AccessTools.FieldRefAccess<StatusEffect, GameObject[]>("m_startEffectInstances");

    /// <summary>Styles every known bubble this status effect just spawned. Expected outcome: the number of bubbles styled.</summary>
    internal static int StyleSpawned(StatusEffect effect)
    {
        var character = effect.m_character;
        var instances = Instances(effect);
        if (!Running || character == null || instances == null) return 0;
        var styled = 0;
        foreach (var bubble in instances)
            if (bubble != null && Style(bubble, character)) styled++;
        return styled;
    }

    /// <summary>Styles a bubble once its wearer is known. Expected outcome: true when the bubble is a known kind and was styled.</summary>
    internal static bool Style(GameObject bubble, Character wearer)
    {
        if (!BubbleRules.TryGetKind(bubble.name, out var kind) || bubble.GetComponent<StyledBubble>() != null) return false;
        var styled = bubble.AddComponent<StyledBubble>();
        if (styled.Initialise(kind, wearer)) return styled.Apply();
        Object.Destroy(styled);
        return false;
    }

    /// <summary>A bubble the world created from a synced object: waits (a few seconds at most) for its wearer, then styles it.</summary>
    internal static bool WatchReplicated(GameObject bubble)
    {
        if (!Running || bubble == null || !BubbleRules.TryGetKind(bubble.name, out _)) return false;
        if (bubble.GetComponent<StyledBubble>() != null || bubble.GetComponent<ReplicatedBubbleWatcher>() != null) return false;
        bubble.AddComponent<ReplicatedBubbleWatcher>().Begin(WearerSearchSeconds);
        return true;
    }

    static bool Running => BubblesFeature.Instance != null && BubblesFeature.Instance.Running;
}
