// BubbleTestHooks.cs - DrakesTestLab hooks for the bubble colour suite. They call the game's REAL paths ...

using System;
using System.Collections.Generic;
using System.Globalization;
using ComfortMagicBubbles.Integrations.Valheim;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for the bubble colour suite. They call the game's REAL paths (SEMan.AddStatusEffect -> Setup
///     -> TriggerStartEffects, so the mod's Harmony postfix runs exactly as in play) and READ the result from the
///     spawned bubble's material; they never copy a rule. Effects: "Staff_shield", "Staff_FrostOrbs",
///     "GoblinShaman_shield" (the ObjectDB status effect names).
/// </summary>
internal static partial class BubbleTestHooks
{
    private const float Number255 = 255f;
    private const float Number100 = 100f;

    private static readonly Dictionary<string, string> PrefabOf = new()
    {
        ["Staff_shield"] = "vfx_StaffShield",
        ["Staff_FrostOrbs"] = "vfx_FrostOrbs",
        ["GoblinShaman_shield"] = "vfx_GoblinShield"
    };

    private static GameObject _replica;

    private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZDOID, ZDO>> ZdosById =
        AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZDOID, ZDO>>("m_objectsByID");

    /// Gives the status effect to a player ("me" or a name) and re-creates it when it is already on. Expected outcome:
    /// "added" / "no player" / "no effect".
    [TestHook("ComfortMagicBubbles.bubble.give")]
    private static string Give(string who, string effect)
    {
        Player player = FindPlayer(who);
        if (player == null)
        {
            return Reason($"no player '{who}'");
        }

        int hash = effect.GetStableHashCode();
        if (ObjectDB.instance == null || ObjectDB.instance.GetStatusEffect(hash) == null)
        {
            return Reason($"no status effect '{effect}'");
        }

        SEMan sem = player.GetSEMan();
        ModLog.Verbose(
            $"BubbleTestHooks: give {effect} to '{player.GetPlayerName()}' (id {player.GetInstanceID()}, " +
            $"local {player == Player.m_localPlayer}, owner {player.IsOwner()}), already " +
            $"on {sem.HaveStatusEffect(hash)}");
        sem.RemoveStatusEffect(hash, true);
        StatusEffect added = sem.AddStatusEffect(hash);
        return added != null ? "added" : Reason($"'{effect}' was not added to {player.GetPlayerName()}");
    }

    /// Removes the status effect (and its bubble) from a player. Expected outcome: "removed" / "not on".
    [TestHook("ComfortMagicBubbles.bubble.clear")]
    private static string Clear(string who, string effect)
    {
        Player player = FindPlayer(who);
        if (player == null)
        {
            return Reason($"no player '{who}'");
        }

        return player.GetSEMan().RemoveStatusEffect(effect.GetStableHashCode(), true) ? "removed" : "not on";
    }

    /// The colour of the bubble the effect spawned on that player, read from the Sphere material: "#RRGGBB", or "none"
    /// / "no sphere".
    [TestHook("ComfortMagicBubbles.bubble.colour")]
    private static string Colour(string who, string effect)
    {
        MeshRenderer sphere = FindSphere(who, effect, out string problem);
        if (sphere == null)
        {
            return problem;
        }

        Material material = sphere.sharedMaterial;
        if (material == null || !material.HasProperty("_Color"))
        {
            return Reason($"sphere material '{(material != null ? material.name : "null")}' has no _Color");
        }

        Color c = material.GetColor("_Color");
        return $"#{Mathf.RoundToInt(c.r * 255f):X2}{Mathf.RoundToInt(c.g * 255f):X2}{Mathf.RoundToInt(c.b * 255f):X2}";
    }

    /// Colour and steady brightness of the light of the bubble the effect spawned on that player: "#RRGGBB/NN" (NN =
    /// brightness x 100), or "none" (effect not on) / "no sphere" / "no light".
    [TestHook("ComfortMagicBubbles.bubble.light")]
    private static string LightOf(string who, string effect)
    {
        MeshRenderer sphere = FindSphere(who, effect, out string problem);
        return sphere != null ? BubbleProbe.LightOf(sphere) : problem;
    }

    /// Start colour and opacity of NEW smoke particles of that bubble: "#RRGGBB/NN" (NN = alpha in percent), or "none"
    /// / "no sphere" / "no smoke".
    [TestHook("ComfortMagicBubbles.bubble.smoke")]
    private static string SmokeOf(string who, string effect)
    {
        MeshRenderer sphere = FindSphere(who, effect, out string problem);
        return sphere != null ? BubbleProbe.SmokeOf(sphere) : problem;
    }

    /// The name of the player the lab knows, e.g. to check that a puppet exists. Expected outcome: a comma list of
    /// player names.
    [TestHook("ComfortMagicBubbles.bubble.players")]
    private static string Players()
    {
        var names = new List<string>();
        foreach (Player p in Player.GetAllPlayers())
        {
            names.Add(p.GetPlayerName());
        }

        return string.Join(",", names);
    }

    /// Removes trees, bushes, logs and rocks and every creature (not players) within radius m of the player, so nothing
    /// blocks the view of a bubble. Expected outcome: "removed N".
    [TestHook("ComfortMagicBubbles.bubble.clearArea")]
    private static string ClearArea(double radius)
    {
        Vector3 centre = Player.m_localPlayer.transform.position;
        int removed =
            BubbleShelterTestHooks
                .RemoveHut(); // a hut left behind by a failed bubble-shelter test would push the camera into the bubble
        foreach (ZNetView view in Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None))
        {
            if (view == null || !view.IsValid())
            {
                continue;
            }

            GameObject go = view.gameObject;
            Vector3 offset = go.transform.position - centre;
            if (new Vector2(offset.x, offset.z).magnitude > radius)
            {
                continue;
            }

            bool scenery = go.GetComponent<TreeBase>() != null || go.GetComponent<TreeLog>() != null ||
                           go.GetComponent<MineRock>() != null
                           || go.GetComponent<MineRock5>() != null || (go.GetComponent<Destructible>() != null &&
                                                                       go.GetComponent<Piece>() == null &&
                                                                       go.GetComponent<Character>() == null);
            bool creature = go.GetComponent<Character>() != null && go.GetComponent<Player>() == null;
            if (!scenery && !creature)
            {
                continue;
            }

            view.ClaimOwnership();
            ZNetScene.instance.Destroy(go);
            removed++;
        }

        ModLog.Info($"BubbleTestHooks: removed {removed} object(s) within {radius:0} m of the player");
        return $"removed {removed}";
    }

    /// The opacity of the bubble's sphere as whole percent of full alpha (_Color alpha x 100). Expected outcome: a
    /// number, or "none" / "no sphere".
    [TestHook("ComfortMagicBubbles.bubble.alpha")]
    private static string Alpha(string who, string effect)
    {
        MeshRenderer sphere = FindSphere(who, effect, out string problem);
        if (sphere == null)
        {
            return problem;
        }

        Material material = sphere.sharedMaterial;
        if (material == null || !material.HasProperty("_Color"))
        {
            return Reason("sphere material has no _Color");
        }

        float alpha = material.HasProperty("_Opacity") ? material.GetFloat("_Opacity") : material.GetColor("_Color").a;
        return Mathf.RoundToInt(alpha * Number100).ToString();
    }

    /// Whether the bubble's sphere is switched on: "True" / "False", or "none" / "no sphere".
    [TestHook("ComfortMagicBubbles.bubble.sphereOn")]
    private static string SphereOn(string who, string effect)
    {
        MeshRenderer sphere = FindSphere(who, effect, out string problem);
        return sphere == null ? problem : sphere.enabled.ToString();
    }

    /// The sphere's _RefractionIntensity (distortion) with two decimals, or "no refraction" when the material has none.
    [TestHook("ComfortMagicBubbles.bubble.refraction")]
    private static string Refraction(string who, string effect)
    {
        MeshRenderer sphere = FindSphere(who, effect, out string problem);
        if (sphere == null)
        {
            return problem;
        }

        Material material = sphere.sharedMaterial;
        if (material == null || !material.HasProperty("_RefractionIntensity"))
        {
            return "no refraction";
        }

        return material.GetFloat("_RefractionIntensity").ToString("0.00", CultureInfo.InvariantCulture);
    }

    /// The sphere's reflection as "metallic/glossiness" with two decimals (the game's Staff of Shield values are
    /// 1.00/0.80), or "no reflection" when the material has neither property.
    [TestHook("ComfortMagicBubbles.bubble.reflection")]
    private static string Reflection(string who, string effect)
    {
        MeshRenderer sphere = FindSphere(who, effect, out string problem);
        if (sphere == null)
        {
            return problem;
        }

        Material material = sphere.sharedMaterial;
        if (material == null || !material.HasProperty("_Metallic") || !material.HasProperty("_Glossiness"))
        {
            return "no reflection";
        }

        CultureInfo culture = CultureInfo.InvariantCulture;
        return material.GetFloat("_Metallic").ToString("0.00", culture) + "/" +
               material.GetFloat("_Glossiness").ToString("0.00", culture);
    }

    /// Simulates a bubble another client owns: creates the bubble prefab at that player and hands it to the mod's
    /// replicated-bubble entry (the same call the ZNetScene.CreateObject patch makes), without any status effect.
    /// Expected outcome: "spawned" / reason.
    [TestHook("ComfortMagicBubbles.bubble.spawnReplica")]
    private static string SpawnReplica(string who, string effect)
    {
        Player player = FindPlayer(who);
        if (player == null)
        {
            return Reason($"no player '{who}'");
        }

        if (!PrefabOf.TryGetValue(effect, out string prefabName))
        {
            return Reason($"unknown effect '{effect}'");
        }

        GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
        if (prefab == null)
        {
            return Reason($"no prefab '{prefabName}'");
        }

        RemoveReplica();
        _replica = Object.Instantiate(prefab, player.GetCenterPoint(), Quaternion.identity);
        return BubbleStyler.WatchReplicated(_replica) ? "spawned" : Reason("WatchReplicated refused the bubble");
    }

    /// The colour and alpha percent of the simulated replicated bubble: "#RRGGBB/NN", or "none" / "no sphere".
    [TestHook("ComfortMagicBubbles.bubble.replicaLook")]
    private static string ReplicaLook()
    {
        if (_replica == null)
        {
            return "none";
        }

        Transform sphere = _replica.transform.Find("Sphere");
        MeshRenderer renderer = sphere != null ? sphere.GetComponent<MeshRenderer>() : null;
        if (renderer == null || !renderer.sharedMaterial.HasProperty("_Color"))
        {
            return "no sphere";
        }

        Color c = renderer.sharedMaterial.GetColor("_Color");
        return "#" + Mathf.RoundToInt(c.r * Number255).ToString("X2") +
               Mathf.RoundToInt(c.g * Number255).ToString("X2") +
               Mathf.RoundToInt(c.b * Number255).ToString("X2") + "/" + Mathf.RoundToInt(c.a * 100f);
    }

    /// Removes the simulated replicated bubble.
    [TestHook("ComfortMagicBubbles.bubble.clearReplica")]
    private static string ClearReplica()
    {
        if (_replica == null)
        {
            return "none";
        }

        return RemoveReplica() ? "removed" : Reason("the replica's network object is still there");
    }

    /// <summary>
    ///     Removes the simulated replicated bubble WITH its network object. The bubble prefab has a ZNetView, so
    ///     Instantiate gave it a ZDO; a plain Object.Destroy left that ZDO behind without an instance, and the game's
    ///     respawn (ZNetScene.IsAreaReady around the spawn point) then waited for it forever: ValheimDiscordRelay's
    ///     death tests never respawned after this suite ran in the same session (2026-11-14, 4 orphan vfx_StaffShield
    ///     ZDOs). Expected outcome: true when the replica is gone (its ZDO is removed through the game's own path).
    /// </summary>
    private static bool RemoveReplica()
    {
        if (_replica == null)
        {
            return _replica == null;
        }

        ZNetView view = _replica.GetComponent<ZNetView>();
        ZDO zdo = view != null && view.IsValid() ? view.GetZDO() : null;
        if (zdo != null && ZNetScene.instance != null)
        {
            view.ClaimOwnership();
            ZNetScene.instance.Destroy(_replica);
        }
        else
        {
            Object.Destroy(_replica);
        }

        _replica = null;
        // ZNetScene.Destroy queues the ZDO's removal (ZDOMan sends it on its next update), so the ZDO can still be
        // listed for a frame here
        ModLog.Verbose(
            "BubbleTestHooks: replica removed " +
            "(" + (zdo == null
                ? "it had no network object"
                : "network object " + zdo.m_uid + " removed through ZNetScene.Destroy") + ")");
        return _replica == null;
    }

    /// Bubble ZDOs (Staff shield / Frost orbs / Goblin shield) in the world that have NO instance: orphans like these
    /// block the game's respawn near them (see RemoveReplica). Expected outcome after a test cleans up: 0.
    [TestHook("ComfortMagicBubbles.bubble.orphanZdos")]
    private static int OrphanZdos()
    {
        if (ZNetScene.instance == null || ZDOMan.instance == null)
        {
            return -1;
        }

        var hashes = new HashSet<int>();
        foreach (string name in PrefabOf.Values)
        {
            hashes.Add(name.GetStableHashCode());
        }

        int orphans = 0, all = 0;
        foreach (ZDO zdo in ZdosById(ZDOMan.instance).Values)
        {
            if (zdo == null || !hashes.Contains(zdo.GetPrefab()))
            {
                continue;
            }

            all++;
            if (ZNetScene.instance.FindInstance(zdo) == null)
            {
                orphans++;
            }
        }

        ModLog.Verbose($"BubbleTestHooks: {orphans} of {all} bubble ZDO(s) have no instance");
        return orphans;
    }

    /// How a weapon's attacks are set up in the game data: for every item prefab whose name starts with a given prefix
    /// (comma list, e.g. "Staff,Bow") primary and secondary attack as "type/bowDraw/drawState/chargeBool/reload". Tells
    /// which weapons the Aiming rule (IsDrawingBow = bowDraw) covers. Expected outcome: one entry per matching item.
    [TestHook("ComfortMagicBubbles.bubble.weaponAttacks")]
    private static string WeaponAttacks(string prefixes)
    {
        if (ObjectDB.instance == null)
        {
            return Reason("no ObjectDB");
        }

        string[] wanted = prefixes.Split(',');
        var list = new List<string>();
        foreach (GameObject prefab in ObjectDB.instance.m_items)
        {
            if (prefab == null)
            {
                continue;
            }

            bool starts = false;
            foreach (string prefix in wanted)
            {
                starts |= prefab.name.StartsWith(prefix, StringComparison.Ordinal);
            }

            ItemDrop drop = starts ? prefab.GetComponent<ItemDrop>() : null;
            if (drop == null)
            {
                continue;
            }

            ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
            list.Add(
                $"{prefab.name} [{shared.m_itemType}] 1st {Describe(shared.m_attack)} " +
                $"2nd {Describe(shared.m_secondaryAttack)}");
        }

        string text = string.Join(" | ", list);
        ModLog.Info($"BubbleTestHooks: weapon attacks: {text}");
        return list.Count > 0 ? text : Reason($"no item starts with '{prefixes}'");
    }

    private static string Describe(Attack attack)
    {
        return attack == null
            ? "-"
            : attack.m_attackType + "/" + attack.m_bowDraw + "/" + attack.m_drawAnimationState + "/" +
              attack.m_chargeAnimationBool + "/" + attack.m_requiresReload;
    }

    /// The shader of a bubble's sphere material and, for the pattern shader, its pattern values: "shader NAME" or
    /// "shader NAME pattern P density D strength S speed V reflection R distortion X". Expected outcome: a non-empty
    /// text.
    [TestHook("ComfortMagicBubbles.bubble.material")]
    private static string Material(string who, string effect)
    {
        MeshRenderer sphere = FindSphere(who, effect, out string problem);
        if (sphere == null)
        {
            return problem;
        }

        Material m = sphere.sharedMaterial;
        string text = $"shader {m.shader.name}";
        if (!m.HasProperty("_Pattern"))
        {
            return text;
        }

        return
            $"{text} pattern {m.GetFloat("_Pattern"):0.#} density {m.GetFloat("_Density"):0.##} " +
            $"strength {m.GetFloat("_Strength"):0.##} " +
            $"speed {m.GetFloat("_Speed"):0.##} reflection {m.GetFloat("_Reflection"):0.###} " +
            $"distortion {m.GetFloat("_Distortion"):0.###}";
    }

    /// Lists the shader properties of a bubble's sphere material with their current values (name:type=value, comma
    /// separated)
    /// - what can be tuned beside colour and refraction (e.g. a reflection / specular / fresnel term). Expected
    /// outcome: a non-empty list.
    [TestHook("ComfortMagicBubbles.bubble.shaderProps")]
    private static string ShaderProps(string who, string effect)
    {
        MeshRenderer sphere = FindSphere(who, effect, out string problem);
        if (sphere == null)
        {
            return problem;
        }

        Material material = sphere.sharedMaterial;
        Shader shader = material.shader;
        var list = new List<string>();
        for (int i = 0; i < shader.GetPropertyCount(); i++)
        {
            string name = shader.GetPropertyName(i);
            ShaderPropertyType type = shader.GetPropertyType(i);
            string value;
            switch (type)
            {
                case ShaderPropertyType.Color:
                    value = material.GetColor(name).ToString();
                    break;
                case ShaderPropertyType.Float:
                case ShaderPropertyType.Range:
                    value = material.GetFloat(name).ToString("0.###");
                    break;
                case ShaderPropertyType.Vector:
                    value = material.GetVector(name).ToString();
                    break;
                default:
                    value = material.GetTexture(name) != null ? material.GetTexture(name).name : "none";
                    break;
            }

            list.Add($"{name}:{type}={value}");
        }

        string text =
            $"shader '{shader.name}' (queue {material.renderQueue}), keywords " +
            $"[{string.Join(" ", material.shaderKeywords)}]: {string.Join(", ", list)}";
        ModLog.Info($"BubbleTestHooks: {text}");
        return text;
    }

    private static Player FindPlayer(string who)
    {
        if (string.IsNullOrEmpty(who) || who == "me")
        {
            return Player.m_localPlayer;
        }

        foreach (Player p in Player.GetAllPlayers())
        {
            if (p.GetPlayerName() == who)
            {
                return p;
            }
        }

        return null;
    }

    internal static MeshRenderer FindSphere(string who, string effect, out string problem)
    {
        problem = null;
        Player player = FindPlayer(who);
        if (player == null)
        {
            problem = Reason($"no player '{who}'");
            return null;
        }

        return BubbleProbe.SphereOf(player, effect, out problem);
    }

    internal static string Reason(string entry)
    {
        ModLog.Verbose($"BubbleTestHooks: {entry}");
        return entry;
    }
}
