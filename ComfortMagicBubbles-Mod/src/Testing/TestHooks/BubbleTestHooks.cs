using System;
using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>
/// DrakesTestLab hooks for the bubble colour suite. They call the game's REAL paths (SEMan.AddStatusEffect -> Setup -> TriggerStartEffects, so the
/// mod's Harmony postfix runs exactly as in play) and READ the result from the spawned bubble's material; they never copy a rule.
/// Effects: "Staff_shield", "Staff_FrostOrbs", "GoblinShaman_shield" (the ObjectDB status effect names).
/// </summary>
internal static class BubbleTestHooks
{
    /// Gives the status effect to a player ("me" or a name) and re-creates it when it is already on. Expected outcome: "added" / "no player" / "no effect".
    [TestHook("ComfortMagicBubbles.bubble.give")]
    static string Give(string who, string effect)
    {
        var player = FindPlayer(who);
        if (player == null) return Reason($"no player '{who}'");
        var hash = effect.GetStableHashCode();
        if (ObjectDB.instance == null || ObjectDB.instance.GetStatusEffect(hash) == null) return Reason($"no status effect '{effect}'");
        var sem = player.GetSEMan();
        ModLog.Verbose($"BubbleTestHooks: give {effect} to '{player.GetPlayerName()}' (id {player.GetInstanceID()}, local {player == Player.m_localPlayer}, owner {player.IsOwner()}), already on {sem.HaveStatusEffect(hash)}");
        sem.RemoveStatusEffect(hash, true);
        var added = sem.AddStatusEffect(hash);
        return added != null ? "added" : Reason($"'{effect}' was not added to {player.GetPlayerName()}");
    }

    /// Removes the status effect (and its bubble) from a player. Expected outcome: "removed" / "not on".
    [TestHook("ComfortMagicBubbles.bubble.clear")]
    static string Clear(string who, string effect)
    {
        var player = FindPlayer(who);
        if (player == null) return Reason($"no player '{who}'");
        return player.GetSEMan().RemoveStatusEffect(effect.GetStableHashCode(), true) ? "removed" : "not on";
    }

    /// The colour of the bubble the effect spawned on that player, read from the Sphere material: "#RRGGBB", or "none" / "no sphere".
    [TestHook("ComfortMagicBubbles.bubble.colour")]
    static string Colour(string who, string effect)
    {
        var sphere = FindSphere(who, effect, out var problem);
        if (sphere == null) return problem;
        var material = sphere.sharedMaterial;
        if (material == null || !material.HasProperty("_Color")) return Reason($"sphere material '{(material != null ? material.name : "null")}' has no _Color");
        var c = material.GetColor("_Color");
        return $"#{Mathf.RoundToInt(c.r * 255f):X2}{Mathf.RoundToInt(c.g * 255f):X2}{Mathf.RoundToInt(c.b * 255f):X2}";
    }

    /// Colour and steady brightness of the light of the bubble the effect spawned on that player: "#RRGGBB/NN" (NN = brightness x 100),
    /// or "none" (effect not on) / "no sphere" / "no light".
    [TestHook("ComfortMagicBubbles.bubble.light")]
    static string LightOf(string who, string effect)
    {
        var sphere = FindSphere(who, effect, out var problem);
        return sphere != null ? BubbleProbe.LightOf(sphere) : problem;
    }

    /// Start colour and opacity of NEW smoke particles of that bubble: "#RRGGBB/NN" (NN = alpha in percent), or "none" / "no sphere" / "no smoke".
    [TestHook("ComfortMagicBubbles.bubble.smoke")]
    static string SmokeOf(string who, string effect)
    {
        var sphere = FindSphere(who, effect, out var problem);
        return sphere != null ? BubbleProbe.SmokeOf(sphere) : problem;
    }

    /// Puts the local player at interior height or back on the ground where he stands. The game treats everything above 3000 m as an interior
    /// (dungeons are built up there), so this is the real "indoors" state of Character.InInterior without needing a dungeon near the arena.
    /// He starts to fall up there (the test runs in god mode): check within a second, then bring him back. Expected outcome: "indoors" /
    /// "outdoors" as the GAME reports it after the move.
    [TestHook("ComfortMagicBubbles.bubble.indoors")]
    static string Indoors(bool inside)
    {
        var player = Player.m_localPlayer;
        if (player == null) return Reason("no local player");
        var at = player.transform.position;
        var ground = ZoneSystem.instance.GetGroundHeight(at);
        at.y = inside ? InteriorTestHeight : ground + GroundClearance;
        var body = player.GetComponent<Rigidbody>();
        player.transform.position = at;
        if (body != null)
        {
            body.position = at;
            body.linearVelocity = Vector3.zero;
        }

        ModLog.Info($"BubbleTestHooks: local player moved to {at:F1} (ground {ground:0.0} m) - the game says indoors {player.InInterior()}");
        return player.InInterior() ? "indoors" : "outdoors";
    }

    const float InteriorTestHeight = 5000f, GroundClearance = 0.5f;

    /// Makes it night or day with the game's own debug time of day (the lab freezes time anyway). Expected outcome: "night requested" / "day requested"
    /// (EnvMan.IsNight follows on the game's next update: read it back with the timeOfDay hook).
    [TestHook("ComfortMagicBubbles.bubble.night")]
    static string Night(bool night)
    {
        var env = EnvMan.instance;
        if (env == null) return Reason("no EnvMan");
        env.m_debugTimeOfDay = true;
        env.m_debugTime = night ? 0f : 0.5f;
        return night ? "night requested" : "day requested";
    }

    /// What the game says about the time right now. Expected outcome: "night" or "day".
    [TestHook("ComfortMagicBubbles.bubble.timeOfDay")]
    static string TimeOfDay() => EnvMan.instance != null && EnvMan.IsNight() ? "night" : "day";

    /// Takes the hammer out or puts every item away: the game's build mode (InPlaceMode, set on its next update) is what the Building rule reads.
    /// Expected outcome: "hammer out" / "hammer away".
    [TestHook("ComfortMagicBubbles.bubble.building")]
    static string Building(bool hammerOut)
    {
        var player = Player.m_localPlayer;
        if (player == null) return Reason("no local player");
        if (hammerOut)
        {
            var hammer = player.GetInventory().GetAllItems().Find(i => i.m_shared.m_name == "$item_hammer");
            if (hammer == null) return Reason("no hammer in the inventory (give it first)");
            player.EquipItem(hammer);
        }
        else
        {
            player.UnequipAllItems();
        }

        return hammerOut ? "hammer out" : "hammer away";
    }

    /// What the game says about the local player's attack right now (for the Aiming rule): drawing a bow, the draw time,
    /// whether an attack is running and what the attack / hold flags read. Expected outcome: a text line.
    [TestHook("ComfortMagicBubbles.bubble.attackState")]
    static string AttackState()
    {
        var player = Player.m_localPlayer;
        if (player == null) return Reason("no local player");
        var t = HarmonyLib.Traverse.Create(player);
        var weapon = player.GetCurrentWeapon();
        return $"weapon {(weapon != null ? weapon.m_dropPrefab?.name : "none")}, drawingBow {player.IsDrawingBow()}, " +
               $"drawTime {t.Field("m_attackDrawTime").GetValue()}, currentAttack {(t.Field("m_currentAttack").GetValue() != null)}, " +
               $"inAttack {player.InAttack()}, attackHold {t.Field("m_attackHold").GetValue()}, blocking {player.IsBlocking()}";
    }

    static bool _forceHold;
    static HarmonyLib.Harmony _holdPatch;

    /// Holds the attack button down for the local player (the lab's pressKey is one tap, no hold) until it is called with false.
    /// Expected outcome: "hold on" / "hold off".
    [TestHook("ComfortMagicBubbles.bubble.holdAttack")]
    static string HoldAttack(bool on)
    {
        if (_holdPatch == null)
        {
            _holdPatch = new HarmonyLib.Harmony("com.kydldev.ComfortMagicBubbles.testhold");
            _holdPatch.Patch(HarmonyLib.AccessTools.Method(typeof(Player), "SetControls"),
                prefix: new HarmonyLib.HarmonyMethod(typeof(BubbleTestHooks), nameof(ForceHoldPrefix)));
        }

        _forceHold = on;
        return on ? "hold on" : "hold off";
    }

    static void ForceHoldPrefix(Player __instance, ref bool attackHold)
    {
        if (_forceHold && __instance == Player.m_localPlayer) attackHold = true;
    }

    /// The name of the player the lab knows, e.g. to check that a puppet exists. Expected outcome: a comma list of player names.
    [TestHook("ComfortMagicBubbles.bubble.players")]
    static string Players()
    {
        var names = new List<string>();
        foreach (var p in Player.GetAllPlayers()) names.Add(p.GetPlayerName());
        return string.Join(",", names);
    }

    /// Removes trees, bushes, logs and rocks and every creature (not players) within radius m of the player, so nothing blocks the view of a bubble.
    /// Expected outcome: "removed N".
    [TestHook("ComfortMagicBubbles.bubble.clearArea")]
    static string ClearArea(double radius)
    {
        var centre = Player.m_localPlayer.transform.position;
        var removed = 0;
        foreach (var view in UnityEngine.Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None))
        {
            if (view == null || !view.IsValid()) continue;
            var go = view.gameObject;
            var offset = go.transform.position - centre;
            if (new Vector2(offset.x, offset.z).magnitude > radius) continue;
            var scenery = go.GetComponent<TreeBase>() != null || go.GetComponent<TreeLog>() != null || go.GetComponent<MineRock>() != null
                || go.GetComponent<MineRock5>() != null || (go.GetComponent<Destructible>() != null && go.GetComponent<Piece>() == null && go.GetComponent<Character>() == null);
            var creature = go.GetComponent<Character>() != null && go.GetComponent<Player>() == null;
            if (!scenery && !creature) continue;
            view.ClaimOwnership();
            ZNetScene.instance.Destroy(go);
            removed++;
        }
        ModLog.Info($"BubbleTestHooks: removed {removed} object(s) within {radius:0} m of the player");
        return $"removed {removed}";
    }

    /// The opacity of the bubble's sphere as whole percent of full alpha (_Color alpha x 100). Expected outcome: a number, or "none" / "no sphere".
    [TestHook("ComfortMagicBubbles.bubble.alpha")]
    static string Alpha(string who, string effect)
    {
        var sphere = FindSphere(who, effect, out var problem);
        if (sphere == null) return problem;
        var material = sphere.sharedMaterial;
        if (material == null || !material.HasProperty("_Color")) return Reason("sphere material has no _Color");
        var alpha = material.HasProperty("_Opacity") ? material.GetFloat("_Opacity") : material.GetColor("_Color").a;
        return Mathf.RoundToInt(alpha * 100f).ToString();
    }

    /// Whether the bubble's sphere is switched on: "True" / "False", or "none" / "no sphere".
    [TestHook("ComfortMagicBubbles.bubble.sphereOn")]
    static string SphereOn(string who, string effect)
    {
        var sphere = FindSphere(who, effect, out var problem);
        return sphere == null ? problem : sphere.enabled.ToString();
    }

    /// The sphere's _RefractionIntensity (distortion) with two decimals, or "no refraction" when the material has none.
    [TestHook("ComfortMagicBubbles.bubble.refraction")]
    static string Refraction(string who, string effect)
    {
        var sphere = FindSphere(who, effect, out var problem);
        if (sphere == null) return problem;
        var material = sphere.sharedMaterial;
        if (material == null || !material.HasProperty("_RefractionIntensity")) return "no refraction";
        return material.GetFloat("_RefractionIntensity").ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// The sphere's reflection as "metallic/glossiness" with two decimals (the game's Staff of Shield values are 1.00/0.80), or "no reflection"
    /// when the material has neither property.
    [TestHook("ComfortMagicBubbles.bubble.reflection")]
    static string Reflection(string who, string effect)
    {
        var sphere = FindSphere(who, effect, out var problem);
        if (sphere == null) return problem;
        var material = sphere.sharedMaterial;
        if (material == null || !material.HasProperty("_Metallic") || !material.HasProperty("_Glossiness")) return "no reflection";
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        return material.GetFloat("_Metallic").ToString("0.00", culture) + "/" + material.GetFloat("_Glossiness").ToString("0.00", culture);
    }

    static readonly Dictionary<string, string> PrefabOf = new Dictionary<string, string>
    {
        ["Staff_shield"] = "vfx_StaffShield", ["Staff_FrostOrbs"] = "vfx_FrostOrbs", ["GoblinShaman_shield"] = "vfx_GoblinShield",
    };
    static GameObject _replica;

    /// Simulates a bubble another client owns: creates the bubble prefab at that player and hands it to the mod's replicated-bubble entry
    /// (the same call the ZNetScene.CreateObject patch makes), without any status effect. Expected outcome: "spawned" / reason.
    [TestHook("ComfortMagicBubbles.bubble.spawnReplica")]
    static string SpawnReplica(string who, string effect)
    {
        var player = FindPlayer(who);
        if (player == null) return Reason($"no player '{who}'");
        if (!PrefabOf.TryGetValue(effect, out var prefabName)) return Reason($"unknown effect '{effect}'");
        var prefab = ZNetScene.instance.GetPrefab(prefabName);
        if (prefab == null) return Reason($"no prefab '{prefabName}'");
        if (_replica != null) UnityEngine.Object.Destroy(_replica);
        _replica = UnityEngine.Object.Instantiate(prefab, player.GetCenterPoint(), Quaternion.identity);
        return Integrations.Valheim.BubbleStyler.WatchReplicated(_replica) ? "spawned" : Reason("WatchReplicated refused the bubble");
    }

    /// The colour and alpha percent of the simulated replicated bubble: "#RRGGBB/NN", or "none" / "no sphere".
    [TestHook("ComfortMagicBubbles.bubble.replicaLook")]
    static string ReplicaLook()
    {
        if (_replica == null) return "none";
        var sphere = _replica.transform.Find("Sphere");
        var renderer = sphere != null ? sphere.GetComponent<MeshRenderer>() : null;
        if (renderer == null || !renderer.sharedMaterial.HasProperty("_Color")) return "no sphere";
        var c = renderer.sharedMaterial.GetColor("_Color");
        return $"#{Mathf.RoundToInt(c.r * 255f):X2}{Mathf.RoundToInt(c.g * 255f):X2}{Mathf.RoundToInt(c.b * 255f):X2}/{Mathf.RoundToInt(c.a * 100f)}";
    }

    /// Removes the simulated replicated bubble.
    [TestHook("ComfortMagicBubbles.bubble.clearReplica")]
    static string ClearReplica()
    {
        if (_replica == null) return "none";
        UnityEngine.Object.Destroy(_replica);
        _replica = null;
        return "removed";
    }
    /// Is the Bubbles tab registered in the KY hub right now?
    [TestHook("ComfortMagicBubbles.bubble.hubTab")]
    static bool HubTab() => global::KydlCore.Features.Hub.Contracts.KyHub.HasTab(Bootstrap.Plugin.ModGuid, Presentation.Hub.Registration.HubTabs.BubblesId);

    /// What the hub page shows for one colour row of a kind (built from the config like the tab does): "useGame/#RRGGBB", or a reason.
    [TestHook("ComfortMagicBubbles.bubble.hubRow")]
    static string HubRow(string kind, string row)
    {
        var found = FindHubRow(kind, row, out var problem);
        return found != null ? $"{found.UseGame.ToString().ToLowerInvariant()}/{found.Hex}" : problem;
    }

    /// Picks a colour in the hub for one row (the colour editor's callback). Expected outcome: "ok" / reason.
    [TestHook("ComfortMagicBubbles.bubble.hubSetColour")]
    static string HubSetColour(string kind, string row, string hex)
    {
        var found = FindHubRow(kind, row, out var problem);
        if (found == null) return problem;
        found.OnHex(hex);
        return "ok";
    }

    /// Moves the hub's opacity slider of a kind. Expected outcome: "ok" / reason.
    [TestHook("ComfortMagicBubbles.bubble.hubSetOpacity")]
    static string HubSetOpacity(string kind, double percent)
    {
        var page = HubKind(kind);
        if (page == null) return Reason($"no hub page for '{kind}'");
        page.OnOpacity((int)percent);
        return "ok";
    }

    /// What the hub's opacity slider of a kind shows: the whole percent.
    [TestHook("ComfortMagicBubbles.bubble.hubOpacity")]
    static string HubOpacity(string kind)
    {
        var page = HubKind(kind);
        return page != null ? page.Opacity.ToString() : Reason($"no hub page for '{kind}'");
    }

    /// What the hub's Auto-fade block shows for a rule as "on/fade-to%" (e.g. "true/30"); rule "Auto-fade" = the functionality switch ("true/-").
    /// Expected outcome: the values of the config entries.
    [TestHook("ComfortMagicBubbles.bubble.hubFade")]
    static string HubFade(string rule)
    {
        var fade = HubFadePage();
        if (fade == null) return Reason("no hub auto-fade block");
        if (rule == "Auto-fade") return $"{fade.Enabled.ToString().ToLowerInvariant()}/-";
        var found = FindFadeRule(fade, rule);
        return found != null ? $"{found.On.ToString().ToLowerInvariant()}/{found.FadeToPercent}" : Reason($"no hub auto-fade rule '{rule}'");
    }

    /// Changes a rule of the hub's Auto-fade block the way the hub does: action "on" / "off" or "fadeTo" with value. Expected outcome: "ok".
    [TestHook("ComfortMagicBubbles.bubble.hubSetFade")]
    static string HubSetFade(string rule, string action, float value)
    {
        var fade = HubFadePage();
        if (fade == null) return Reason("no hub auto-fade block");
        if (rule == "Auto-fade")
        {
            fade.OnEnabled(action == "on");
            return "ok";
        }

        var found = FindFadeRule(fade, rule);
        if (found == null) return Reason($"no hub auto-fade rule '{rule}'");
        if (action == "fadeTo") found.OnFadeTo((int)value);
        else found.OnOn(action == "on");
        return "ok";
    }

    /// How a weapon's attacks are set up in the game data: for every item prefab whose name starts with a given prefix (comma list, e.g. "Staff,Bow")
    /// primary and secondary attack as "type/bowDraw/drawState/chargeBool/reload". Tells which weapons the Aiming rule (IsDrawingBow = bowDraw) covers.
    /// Expected outcome: one entry per matching item.
    [TestHook("ComfortMagicBubbles.bubble.weaponAttacks")]
    static string WeaponAttacks(string prefixes)
    {
        if (ObjectDB.instance == null) return Reason("no ObjectDB");
        var wanted = prefixes.Split(',');
        var list = new List<string>();
        foreach (var prefab in ObjectDB.instance.m_items)
        {
            if (prefab == null) continue;
            var starts = false;
            foreach (var prefix in wanted) starts |= prefab.name.StartsWith(prefix, StringComparison.Ordinal);
            var drop = starts ? prefab.GetComponent<ItemDrop>() : null;
            if (drop == null) continue;
            var shared = drop.m_itemData.m_shared;
            list.Add($"{prefab.name} [{shared.m_itemType}] 1st {Describe(shared.m_attack)} 2nd {Describe(shared.m_secondaryAttack)}");
        }

        var text = string.Join(" | ", list);
        ModLog.Info($"BubbleTestHooks: weapon attacks: {text}");
        return list.Count > 0 ? text : Reason($"no item starts with '{prefixes}'");
    }

    static string Describe(Attack attack) =>
        attack == null ? "-" : $"{attack.m_attackType}/{attack.m_bowDraw}/{attack.m_drawAnimationState}/{attack.m_chargeAnimationBool}/{attack.m_requiresReload}";

    /// The shader of a bubble's sphere material and, for the pattern shader, its pattern values: "shader NAME" or
    /// "shader NAME pattern P density D strength S speed V reflection R distortion X". Expected outcome: a non-empty text.
    [TestHook("ComfortMagicBubbles.bubble.material")]
    static string Material(string who, string effect)
    {
        var sphere = FindSphere(who, effect, out var problem);
        if (sphere == null) return problem;
        var m = sphere.sharedMaterial;
        var text = $"shader {m.shader.name}";
        if (!m.HasProperty("_Pattern")) return text;
        return $"{text} pattern {m.GetFloat("_Pattern"):0.#} density {m.GetFloat("_Density"):0.##} strength {m.GetFloat("_Strength"):0.##} " +
               $"speed {m.GetFloat("_Speed"):0.##} reflection {m.GetFloat("_Reflection"):0.###} distortion {m.GetFloat("_Distortion"):0.###}";
    }

    /// Lists the shader properties of a bubble's sphere material with their current values (name:type=value, comma separated) - what can be tuned
    /// beside colour and refraction (e.g. a reflection / specular / fresnel term). Expected outcome: a non-empty list.
    [TestHook("ComfortMagicBubbles.bubble.shaderProps")]
    static string ShaderProps(string who, string effect)
    {
        var sphere = FindSphere(who, effect, out var problem);
        if (sphere == null) return problem;
        var material = sphere.sharedMaterial;
        var shader = material.shader;
        var list = new List<string>();
        for (var i = 0; i < shader.GetPropertyCount(); i++)
        {
            var name = shader.GetPropertyName(i);
            var type = shader.GetPropertyType(i);
            string value;
            switch (type)
            {
                case UnityEngine.Rendering.ShaderPropertyType.Color: value = material.GetColor(name).ToString(); break;
                case UnityEngine.Rendering.ShaderPropertyType.Float:
                case UnityEngine.Rendering.ShaderPropertyType.Range: value = material.GetFloat(name).ToString("0.###"); break;
                case UnityEngine.Rendering.ShaderPropertyType.Vector: value = material.GetVector(name).ToString(); break;
                default: value = material.GetTexture(name) != null ? material.GetTexture(name).name : "none"; break;
            }

            list.Add($"{name}:{type}={value}");
        }

        var text = $"shader '{shader.name}' (queue {material.renderQueue}), keywords [{string.Join(" ", material.shaderKeywords)}]: {string.Join(", ", list)}";
        ModLog.Info($"BubbleTestHooks: {text}");
        return text;
    }

    /// Scrolls every scroll view of the open hub to the given offset in pixels (for a screenshot of the lower part of a long tab).
    /// Expected outcome: "scrolled N view(s)" with N >= 1 while the hub is open.
    [TestHook("ComfortMagicBubbles.bubble.hubScroll")]
    static string HubScroll(float y)
    {
        var count = 0;
        foreach (var document in UnityEngine.Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsSortMode.None))
        {
            if (document.rootVisualElement == null) continue;
            UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.ScrollView>(document.rootVisualElement).ForEach(view =>
            {
                view.scrollOffset = new Vector2(0f, y);
                count++;
            });

            // The hub scrolls with the kit's own KydlCore.Ui.UiScroll (not a Unity ScrollView): its root element carries it in userData.
            UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.VisualElement>(document.rootVisualElement, "kydl-scroll").ForEach(element =>
            {
                if (!(element.userData is KydlCore.Ui.UiScroll scroll)) return;
                scroll.ScrollTo(y);
                count++;
            });
        }

        return $"scrolled {count} view(s)";
    }

    static Ui.AutoFadePage HubFadePage()
    {
        var feature = Features.Bubbles.Infrastructure.BubblesFeature.Instance;
        return feature != null && feature.Running ? Presentation.Hub.ViewModels.BubblesPageModel.Build(feature).AutoFade : null;
    }

    static Ui.FadeRulePage FindFadeRule(Ui.AutoFadePage fade, string rule)
    {
        foreach (var r in fade.Rules)
            if (r.Title == rule) return r;
        return null;
    }

    static Ui.BubbleKindPage HubKind(string kind)
    {
        var feature = Features.Bubbles.Infrastructure.BubblesFeature.Instance;
        if (feature == null || !feature.Running) return null;
        foreach (var page in Presentation.Hub.ViewModels.BubblesPageModel.Build(feature).Kinds)
            if (page.Title == kind) return page;
        return null;
    }

    static Ui.BubbleRowPage FindHubRow(string kind, string row, out string problem)
    {
        problem = null;
        var page = HubKind(kind);
        if (page == null) { problem = Reason($"no hub page for '{kind}'"); return null; }
        foreach (var r in page.Rows)
            if (r.Label == row) return r;
        problem = Reason($"no hub row '{row}' in '{kind}'");
        return null;
    }

    static Player FindPlayer(string who)
    {
        if (string.IsNullOrEmpty(who) || who == "me") return Player.m_localPlayer;
        foreach (var p in Player.GetAllPlayers())
            if (p.GetPlayerName() == who) return p;
        return null;
    }

    static MeshRenderer FindSphere(string who, string effect, out string problem)
    {
        problem = null;
        var player = FindPlayer(who);
        if (player == null) { problem = Reason($"no player '{who}'"); return null; }
        return BubbleProbe.SphereOf(player, effect, out problem);
    }

    static string Reason(string text)
    {
        ModLog.Verbose($"BubbleTestHooks: {text}");
        return text;
    }
}
