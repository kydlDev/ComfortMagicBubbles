// CreatureBubbleTestHooks.cs - DrakesTestLab hooks for bubbles on creatures (tamed animals, the Goblin Shaman's ...

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Features.Diagnostics.Contracts;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for bubbles on creatures (tamed animals, the Goblin Shaman's allies). A test spawns a
///     creature under a tag, may tame it through the game's own taming, gives it a status effect through the game's own
///     path (SEMan.AddStatusEffect -> TriggerStartEffects, so the mod's Harmony postfix runs exactly as in play) and
///     READS the look from the bubble's material. Nothing here copies a rule of the mod. The lab's own spawn step is
///     not used: its offsets count from the test's START position, and every test first moves to the arena. Inert
///     outside a test: only the lab calls these methods, and every creature spawned here is removed by
///     "creature.clear".
/// </summary>
internal static class CreatureBubbleTestHooks
{
    private const float CreatureDistance = 2.5f;

    /// <summary>
    ///     Tameable.Tame is private; the game's public entry (its "tame" console command) tames every tameable creature
    ///     in a radius. 2 m = only the test creature.
    /// </summary>
    private const float TameRadiusMetres = 2f;

    private static readonly Dictionary<string, Character> Spawned = new(StringComparer.Ordinal);

    /// Spawns a creature prefab ahead of the player (TestArena.InFront: at least its minimum distance, on the ground;
    /// "side" metres to the right, so two test creatures do not stand in each other) and remembers it under the tag; a
    /// creature already under that tag is removed first. Expected outcome: "spawned" / the reason.
    [TestHook("ComfortMagicBubbles.creature.spawn")]
    private static string Spawn(string tag, string prefab, double distance, double side = 0d)
    {
        GameObject template = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        if (template == null || template.GetComponent<Character>() == null)
        {
            return Reason($"'{prefab}' is {(template == null ? "no prefab" : "no creature (it has no Character)")}");
        }

        Remove(tag);
        Vector3 at = TestArena.InFront((float)side, (float)distance);
        Character creature = Object.Instantiate(template, at, Quaternion.identity).GetComponent<Character>();
        Spawned[tag] = creature;
        FlightRecorder.Track(creature, $"test creature '{tag}' ({prefab})",
            () => creature != null ? $"tamed {creature.IsTamed()}" : "gone");
        ModLog.Info(
            $"CreatureBubbleTestHooks: spawned {prefab} as '{tag}' at {at:F1}, " +
            $"{Vector3.Distance(at, Player.m_localPlayer.transform.position):0.0} m from the player, tamed " +
            $"{creature.IsTamed()}, owner {creature.IsOwner()}");
        return "spawned";
    }

    /// Tames the creature through the game's own taming (Tameable.TameAllInArea around it -> Tameable.Tame); a creature
    /// that cannot be tamed in the game (no Tameable, e.g. a Goblin) gets the game's tamed flag directly. Expected
    /// outcome: "tamed" / the reason.
    [TestHook("ComfortMagicBubbles.creature.tame")]
    private static string Tame(string tag)
    {
        if (!TryGet(tag, out Character creature))
        {
            return Reason($"no creature '{tag}'");
        }

        Tameable tameable = creature.GetComponent<Tameable>();
        if (tameable != null)
        {
            Tameable.TameAllInArea(creature.transform.position, TameRadiusMetres);
        }
        else
        {
            creature.SetTamed(true);
        }

        ModLog.Info(
            $"CreatureBubbleTestHooks: '{tag}' ({creature.name}) tamed through " +
            $"{(tameable != null ? "Tameable.TameAllInArea" : "Character.SetTamed")}: tamed {creature.IsTamed()}");
        return creature.IsTamed() ? "tamed" : Reason($"'{tag}' is still wild after taming");
    }

    /// Gives the status effect to the creature and re-creates it when it is already on. Expected outcome: "added" / the
    /// reason.
    [TestHook("ComfortMagicBubbles.creature.give")]
    private static string Give(string tag, string effect)
    {
        int hash = effect.GetStableHashCode();
        if (!TryGet(tag, out Character creature))
        {
            return Reason($"no creature '{tag}'");
        }

        if (ObjectDB.instance == null || ObjectDB.instance.GetStatusEffect(hash) == null)
        {
            return Reason($"no status effect '{effect}'");
        }

        SEMan effects = creature.GetSEMan();
        ModLog.Verbose(
            $"CreatureBubbleTestHooks: give {effect} to '{tag}' ({creature.name}, tamed {creature.IsTamed()}, owner " +
            $"{creature.IsOwner()}), already on {effects.HaveStatusEffect(hash)}");
        effects.RemoveStatusEffect(hash, true);
        StatusEffect added = effects.AddStatusEffect(hash, false, BubbleProbe.StaffLevel);
        return added != null ? "added" : Reason($"'{effect}' was not added to '{tag}'");
    }

    /// Colour and opacity of the bubble the effect spawned on the creature, read from the Sphere material: "#RRGGBB/NN"
    /// (NN = alpha in percent), or "none" (effect not on) / "no sphere" / the reason.
    [TestHook("ComfortMagicBubbles.creature.look")]
    private static string Look(string tag, string effect)
    {
        if (!TryGet(tag, out Character creature))
        {
            return Reason($"no creature '{tag}'");
        }

        MeshRenderer sphere = BubbleProbe.SphereOf(creature, effect, out string problem);
        return sphere != null ? BubbleProbe.Look(sphere) : Reason(problem);
    }

    /// Fits the game's saddle on the tamed creature (Tameable.SetSaddle is private and an RPC: the saddle is there a
    /// moment later). Vanilla only. Expected outcome: "saddled" / the reason; the test waits a moment before "ride".
    [TestHook("ComfortMagicBubbles.creature.saddle")]
    private static string Saddle(string tag)
    {
        if (!TryGet(tag, out Character creature))
        {
            return Reason($"no creature '{tag}'");
        }

        Tameable tameable = creature.GetComponent<Tameable>();
        if (tameable == null)
        {
            return Reason($"'{tag}' ({creature.name}) is not tameable");
        }

        // The game's own saddle state: the creature's ZDO flag, then the handler the saddle item's RPC runs
        // (RPC_SetSaddle shows the saddle and enables the Sadle). The test creature is owned by this client, so both
        // run here at once.
        ZNetView view = creature.GetComponent<ZNetView>();
        if (view == null || view.GetZDO() == null)
        {
            return Reason($"'{tag}' has no network view");
        }

        view.GetZDO().Set(ZDOVars.s_haveSaddleHash, true);
        AccessTools.Method(typeof(Tameable), "RPC_SetSaddle")?.Invoke(tameable, new object[] { 0L, true });
        ModLog.Info(
            $"CreatureBubbleTestHooks: '{tag}' ({creature.name}) SetSaddle sent, have saddle " +
            $"{Private(tameable, "HaveSaddle")}");
        return "saddled";
    }

    /// The player asks to ride the tamed, saddled creature through the game's own saddle (Sadle.Interact, the same call
    /// as the E key on a Lox). The game answers over an RPC, so the test waits and then asks "ridden". Expected
    /// outcome: "requested" / the reason.
    [TestHook("ComfortMagicBubbles.creature.ride")]
    private static string Ride(string tag)
    {
        Player player = Player.m_localPlayer;
        if (player == null || !TryGet(tag, out Character creature))
        {
            return Reason($"no player / creature '{tag}'");
        }

        Sadle saddle = creature.GetComponentInChildren<Sadle>(true);
        if (saddle == null)
        {
            return Reason($"'{tag}' ({creature.name}) has no game saddle (Sadle)");
        }

        creature.transform.position = player.transform.position + player.transform.forward * CreatureDistance;
        Physics.SyncTransforms();
        Tameable tameable = creature.GetComponent<Tameable>();
        bool accepted = saddle.Interact(player, false, false);
        ModLog.Info(
            $"CreatureBubbleTestHooks: '{tag}' ({creature.name}) Sadle.Interact accepted {accepted}, tamed " +
            $"{creature.IsTamed()}, have saddle {tameable != null && Private(tameable, "HaveSaddle") is true}, " +
            $"distance {Vector3.Distance(player.transform.position, saddle.transform.position):0.0} m, in use " +
            $"distance {Private(saddle, "InUseDistance", player)}");
        if (!accepted)
        {
            // The key press was refused by a guard the test cannot see (the game's own checks on the player); the
            // saddle's own request path is what the key press starts: RPC_RequestControl (the owner hands the saddle
            // over) answers with RPC_RequestRespons, which starts the doodad control and the seat. Both are the game's
            // code.
            long me = ZDOMan.GetSessionID();
            Private(saddle, "RPC_RequestControl", me, me);
            ModLog.Info(
                $"CreatureBubbleTestHooks: Sadle.Interact was refused (player encumbered {player.IsEncumbered()}, " +
                $"dead {player.IsDead()}), the saddle's own RPC_RequestControl is sent instead");
            return "requested";
        }

        return accepted
            ? "requested"
            : Reason(
                $"Sadle.Interact refused '{tag}' (tamed {creature.IsTamed()}, have saddle " +
                $"{tameable != null && Private(tameable, "HaveSaddle") is true}, in use distance " +
                $"{Private(saddle, "InUseDistance", player)})");
    }

    /// Whether the player rides that creature on the game's saddle right now.
    [TestHook("ComfortMagicBubbles.creature.ridden")]
    private static bool Ridden(string tag)
    {
        Player player = Player.m_localPlayer;
        if (player == null || !player.IsRiding() || !TryGet(tag, out Character creature))
        {
            return false;
        }

        return player.GetDoodadController() is Sadle saddle && saddle.GetCharacter() == creature;
    }

    /// The player gets off the mount through the game's own call (Player.StopDoodadControl, what the jump key does).
    /// Expected outcome: "dismounted" / the reason.
    [TestHook("ComfortMagicBubbles.creature.dismount")]
    private static string Dismount()
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return Reason($"no player ({PlayerState()})");
        }

        player.StopDoodadControl();
        ModLog.Info($"CreatureBubbleTestHooks: dismount, player riding {player.IsRiding()}");
        return player.IsRiding() ? Reason($"the player still rides ({PlayerState()})") : "dismounted";
    }

    /// Removes every creature these hooks spawned. Expected outcome: "removed N".
    [TestHook("ComfortMagicBubbles.creature.clear")]
    private static string Clear()
    {
        int removed = 0;
        foreach (string tag in new List<string>(Spawned.Keys))
        {
            removed += Remove(tag) ? 1 : 0;
        }

        ModLog.Info($"CreatureBubbleTestHooks: removed {removed} test creature(s), {Spawned.Count} left");
        return $"removed {removed}";
    }

    /// <summary>
    ///     Forgets the tag and removes its creature from the world. Expected outcome: true when a living creature was
    ///     removed.
    /// </summary>
    private static bool Remove(string tag)
    {
        bool alive = TryGet(tag, out Character creature);
        Spawned.Remove(tag);
        if (alive)
        {
            FlightRecorder.Untrack(creature);
            ZNetScene.instance.Destroy(creature.gameObject);
        }

        return alive && !Spawned.ContainsKey(tag);
    }

    /// <summary>The living creature under a tag (a creature the game destroyed meanwhile counts as gone).</summary>
    private static bool TryGet(string tag, out Character creature)
    {
        return Spawned.TryGetValue(tag ?? string.Empty, out creature) && creature != null;
    }

    /// <summary>
    ///     The game keeps some saddle calls private (HaveSaddle, InUseDistance); a test only reads them. Expected
    ///     outcome: the result, or null when the game has no such method.
    /// </summary>
    private static object Private(object target, string method, params object[] args)
    {
        return AccessTools.Method(target.GetType(), method)?.Invoke(target, args);
    }

    private static string PlayerState()
    {
        return Player.m_localPlayer == null ? "none" : "present";
    }

    private static string Reason(string entry)
    {
        ModLog.Verbose($"CreatureBubbleTestHooks: {entry}");
        return entry;
    }
}
