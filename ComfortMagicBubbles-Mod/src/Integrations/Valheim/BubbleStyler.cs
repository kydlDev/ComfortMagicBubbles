// BubbleStyler.cs - Entry points of the game side. Own bubbles (spawned by this client's status effect, ...

// kydl:read-only-observer - only reads creatures (name, tamed, position) to style a bubble; never moves, commands or
// spawns one

using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Features.Bubbles.Infrastructure;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Integrations.Valheim;

/// <summary>
///     Entry points of the game side. Own bubbles (spawned by this client's status effect, with the wearer known) come
///     in through <see cref="StyleSpawned" />; bubbles another client owns arrive as synced world objects and come in
///     through <see cref="WatchReplicated" />, which finds the wearer first (D-012).
/// </summary>
internal static class BubbleStyler
{
    private const float WearerSearchSeconds = 3f;

    private static readonly AccessTools.FieldRef<StatusEffect, GameObject[]> Instances =
        AccessTools.FieldRefAccess<StatusEffect, GameObject[]>("m_startEffectInstances");

    private static bool Running => BubblesFeature.Instance != null && BubblesFeature.Instance.Running;

    /// <summary>
    ///     Styles every known bubble this status effect just spawned. Expected outcome: the number of bubbles styled.
    /// </summary>
    internal static int StyleSpawned(StatusEffect effect)
    {
        Character character = effect.m_character;
        GameObject[] instances = Instances(effect);
        int styled = StyleAll(instances, character);
        LogSpawned(effect, character, instances, styled);
        {
            int styleSpawned = styled;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubbleStyler.StyleSpawned: returns {styleSpawned} (line 60)");
            }

            {
                int styleSpawnedResult = styleSpawned;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleStyler.StyleSpawned:63", RuleLog.StatusSeconds,
                        $"BubbleStyler.StyleSpawned: returns {styleSpawnedResult} (line 63)");
                }

                return styleSpawnedResult;
            }
        }
    }

    /// <summary>
    ///     Styles a bubble once its wearer is known. Expected outcome: true when the bubble is a known kind and was
    ///     styled.
    /// </summary>
    internal static bool Style(GameObject bubble, Character wearer)
    {
        bool applied = false;
        if (BubbleRules.TryGetKind(bubble.name, out BubbleKind kind) && bubble.GetComponent<StyledBubble>() == null)
        {
            StyledBubble styled = bubble.AddComponent<StyledBubble>();
            bool initialised = styled.Initialise(kind, wearer);
            if (!initialised)
            {
                Object.Destroy(styled);
            }

            applied = initialised && styled.Apply();
            ModLog.Verbose(
                $"BubbleStyler: '{bubble.name}' ({kind}) worn by {(wearer != null ? wearer.name : "nobody")}: " +
                $"initialised {initialised}, styled {applied}");
        }

        {
            bool styleResult = applied;
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleStyler.Style:93", RuleLog.StatusSeconds,
                    $"BubbleStyler.Style: returns {styleResult} (line 93)");
            }

            {
                bool styleValue = styleResult;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleStyler.Style:96", RuleLog.StatusSeconds,
                        $"BubbleStyler.Style: returns {styleValue} (line 96)");
                }

                return styleValue;
            }
        }
    }

    /// Styles the spawned bubbles of a wearer; 0 while the feature is off.
    private static int StyleAll(GameObject[] instances, Character character)
    {
        int styled = 0;
        if (Running && character != null && instances != null)
        {
            foreach (GameObject bubble in instances)
            {
                if (bubble != null && Style(bubble, character))
                {
                    styled++;
                }
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleStyler.StyleAll", RuleLog.StatusSeconds,
                $"BubbleStyler.StyleAll(character={character}): returns {styled}");
        }

        return styled;
    }

    /// Runs for every status effect that starts on this client: the line is only built while the debug log is on.
    private static void LogSpawned(StatusEffect effect, Character character, GameObject[] instances, int styled)
    {
        if (ModLog.DebugOn)
        {
            ModLog.Verbose(
                $"BubbleStyler: start effects of '{effect.name}' " +
                $"on {(character != null ? character.name : "nobody")}: " +
                $"{(instances != null ? instances.Length : 0)} instance(s), {styled} bubble(s) styled, feature " +
                $"running {Running}");
        }
    }

    /// <summary>
    ///     A bubble the world created from a synced object: waits (a few seconds at most) for its wearer, then styles
    ///     it. Expected outcome: true when a wearer search was started on the bubble.
    /// </summary>
    internal static bool WatchReplicated(GameObject bubble)
    {
        // Runs for every object the world creates: the cheap checks come first and nothing is logged for objects that
        // are no bubble.
        bool candidate = Running && bubble != null && BubbleRules.TryGetKind(bubble.name, out _);
        bool watch = candidate && bubble.GetComponent<StyledBubble>() == null &&
                     bubble.GetComponent<ReplicatedBubbleWatcher>() == null;
        if (watch)
        {
            bubble.AddComponent<ReplicatedBubbleWatcher>().Begin(WearerSearchSeconds);
            ModLog.Verbose(
                $"BubbleStyler: synced bubble '{bubble.name}' at {bubble.transform.position} - looking for its " +
                $"wearer for up to {WearerSearchSeconds:0.#} s");
        }

        {
            bool watchReplicated = watch && bubble.GetComponent<ReplicatedBubbleWatcher>() != null;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubbleStyler.WatchReplicated: returns {watchReplicated} (line 123)");
            }

            {
                bool watchReplicatedResult = watchReplicated;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleStyler.WatchReplicated:126", RuleLog.StatusSeconds,
                        $"BubbleStyler.WatchReplicated: returns {watchReplicatedResult} (line 126)");
                }

                return watchReplicatedResult;
            }
        }
    }
}
