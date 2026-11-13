using System;
using System.Collections.Generic;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Contracts;
using UnityEngine;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>
/// DrakesTestLab hooks for bubbles on creatures (tamed animals, the Goblin Shaman's allies). A test spawns a creature under a tag, may tame it
/// through the game's own taming, gives it a status effect through the game's own path (SEMan.AddStatusEffect -> TriggerStartEffects, so the mod's
/// Harmony postfix runs exactly as in play) and READS the look from the bubble's material. Nothing here copies a rule of the mod.
/// The lab's own spawn step is not used: its offsets count from the test's START position, and every test first moves to the arena.
/// Inert outside a test: only the lab calls these methods, and every creature spawned here is removed by "creature.clear".
/// </summary>
internal static class CreatureBubbleTestHooks
{
    /// <summary>Tameable.Tame is private; the game's public entry (its "tame" console command) tames every tameable creature in a radius. 2 m = only the test creature.</summary>
    const float TameRadiusMetres = 2f;

    static readonly Dictionary<string, Character> Spawned = new Dictionary<string, Character>(StringComparer.Ordinal);

    /// Spawns a creature prefab ahead of the player (TestArena.InFront: at least its minimum distance, on the ground; "side" metres to the right,
    /// so two test creatures do not stand in each other) and remembers it under the tag; a creature already under that tag is removed first.
    /// Expected outcome: "spawned" / the reason.
    [TestHook("ComfortMagicBubbles.creature.spawn")]
    static string Spawn(string tag, string prefab, double distance, double side = 0d)
    {
        var template = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        if (template == null || template.GetComponent<Character>() == null)
        {
            return Reason($"'{prefab}' is {(template == null ? "no prefab" : "no creature (it has no Character)")}");
        }

        Remove(tag);
        var at = TestArena.InFront((float)side, (float)distance);
        var creature = UnityEngine.Object.Instantiate(template, at, Quaternion.identity).GetComponent<Character>();
        Spawned[tag] = creature;
        FlightRecorder.Track(creature, $"test creature '{tag}' ({prefab})", () => creature != null ? $"tamed {creature.IsTamed()}" : "gone");
        ModLog.Info($"CreatureBubbleTestHooks: spawned {prefab} as '{tag}' at {at:F1}, {Vector3.Distance(at, Player.m_localPlayer.transform.position):0.0} m from the player, " +
            $"tamed {creature.IsTamed()}, owner {creature.IsOwner()}");
        return "spawned";
    }

    /// Tames the creature through the game's own taming (Tameable.TameAllInArea around it -> Tameable.Tame); a creature that cannot be tamed in the game (no Tameable, e.g. a Goblin)
    /// gets the game's tamed flag directly. Expected outcome: "tamed" / the reason.
    [TestHook("ComfortMagicBubbles.creature.tame")]
    static string Tame(string tag)
    {
        if (!TryGet(tag, out var creature))
        {
            return Reason($"no creature '{tag}'");
        }

        var tameable = creature.GetComponent<Tameable>();
        if (tameable != null)
        {
            Tameable.TameAllInArea(creature.transform.position, TameRadiusMetres);
        }
        else
        {
            creature.SetTamed(true);
        }

        ModLog.Info($"CreatureBubbleTestHooks: '{tag}' ({creature.name}) tamed through {(tameable != null ? "Tameable.TameAllInArea" : "Character.SetTamed")}: tamed {creature.IsTamed()}");
        return creature.IsTamed() ? "tamed" : Reason($"'{tag}' is still wild after taming");
    }

    /// Gives the status effect to the creature and re-creates it when it is already on. Expected outcome: "added" / the reason.
    [TestHook("ComfortMagicBubbles.creature.give")]
    static string Give(string tag, string effect)
    {
        var hash = effect.GetStableHashCode();
        if (!TryGet(tag, out var creature))
        {
            return Reason($"no creature '{tag}'");
        }

        if (ObjectDB.instance == null || ObjectDB.instance.GetStatusEffect(hash) == null)
        {
            return Reason($"no status effect '{effect}'");
        }

        var effects = creature.GetSEMan();
        ModLog.Verbose($"CreatureBubbleTestHooks: give {effect} to '{tag}' ({creature.name}, tamed {creature.IsTamed()}, owner {creature.IsOwner()}), already on {effects.HaveStatusEffect(hash)}");
        effects.RemoveStatusEffect(hash, true);
        return effects.AddStatusEffect(hash) != null ? "added" : Reason($"'{effect}' was not added to '{tag}'");
    }

    /// Colour and opacity of the bubble the effect spawned on the creature, read from the Sphere material: "#RRGGBB/NN" (NN = alpha in percent),
    /// or "none" (effect not on) / "no sphere" / the reason.
    [TestHook("ComfortMagicBubbles.creature.look")]
    static string Look(string tag, string effect)
    {
        if (!TryGet(tag, out var creature))
        {
            return Reason($"no creature '{tag}'");
        }

        var sphere = BubbleProbe.SphereOf(creature, effect, out var problem);
        return sphere != null ? BubbleProbe.Look(sphere) : Reason(problem);
    }

    /// Removes every creature these hooks spawned. Expected outcome: "removed N".
    [TestHook("ComfortMagicBubbles.creature.clear")]
    static string Clear()
    {
        var removed = 0;
        foreach (var tag in new List<string>(Spawned.Keys))
        {
            removed += Remove(tag) ? 1 : 0;
        }

        ModLog.Info($"CreatureBubbleTestHooks: removed {removed} test creature(s), {Spawned.Count} left");
        return $"removed {removed}";
    }

    /// <summary>Forgets the tag and removes its creature from the world. Expected outcome: true when a living creature was removed.</summary>
    static bool Remove(string tag)
    {
        var alive = TryGet(tag, out var creature);
        Spawned.Remove(tag);
        if (alive)
        {
            FlightRecorder.Untrack(creature);
            ZNetScene.instance.Destroy(creature.gameObject);
        }

        return alive && !Spawned.ContainsKey(tag);
    }

    /// <summary>The living creature under a tag (a creature the game destroyed meanwhile counts as gone).</summary>
    static bool TryGet(string tag, out Character creature) => Spawned.TryGetValue(tag ?? string.Empty, out creature) && creature != null;

    static string Reason(string text)
    {
        ModLog.Verbose($"CreatureBubbleTestHooks: {text}");
        return text;
    }
}
