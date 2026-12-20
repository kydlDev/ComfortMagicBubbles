// AreaTestHooks.cs - DrakesTestLab hooks that look at or clear the world around the player (nothing of the bubble
// itself).

using System;
using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for the world around the player: clearing it and reading the game's weapon data.
/// </summary>
internal static class AreaTestHooks
{
    /// Removes trees, bushes, logs and rocks and every creature (not players) within radius m of the player, so nothing
    /// blocks the view of a bubble. Expected outcome: "removed N".
    [TestHook("ComfortMagicBubbles.bubble.clearArea")]
    internal static string ClearArea(double radius)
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
            if (!IsRemovable(go) || FlatDistance(go.transform.position, centre) > radius)
            {
                continue;
            }

            view.ClaimOwnership();
            ZNetScene.instance.Destroy(go);
            removed++;
        }

        ModLog.Info($"AreaTestHooks: removed {removed} object(s) within {radius:0} m of the player");
        return $"removed {removed}";
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        return new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }

    /// Scenery (trees, logs, rocks, plain destructibles) or a creature that is not a player.
    private static bool IsRemovable(GameObject go)
    {
        bool character = go.GetComponent<Character>() != null;
        if (character)
        {
            return go.GetComponent<Player>() == null;
        }

        bool scenery = go.GetComponent<TreeBase>() != null || go.GetComponent<TreeLog>() != null ||
                       go.GetComponent<MineRock>() != null || go.GetComponent<MineRock5>() != null;
        return scenery || (go.GetComponent<Destructible>() != null && go.GetComponent<Piece>() == null);
    }

    /// How a weapon's attacks are set up in the game data: for every item prefab whose name starts with a given prefix
    /// (comma list, e.g. "Staff,Bow") primary and secondary attack as "type/bowDraw/drawState/chargeBool/reload". Tells
    /// which weapons the Aiming rule (IsDrawingBow = bowDraw) covers. Expected outcome: one entry per matching item.
    [TestHook("ComfortMagicBubbles.bubble.weaponAttacks")]
    private static string WeaponAttacks(string prefixes)
    {
        if (ObjectDB.instance == null)
        {
            return BubbleTestHooks.Reason("no ObjectDB");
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
        ModLog.Info($"AreaTestHooks: weapon attacks: {text}");
        return list.Count > 0 ? text : BubbleTestHooks.Reason($"no item starts with '{prefixes}'");
    }

    private static string Describe(Attack attack)
    {
        return attack == null
            ? "-"
            : attack.m_attackType + "/" + attack.m_bowDraw + "/" + attack.m_drawAnimationState + "/" +
              attack.m_chargeAnimationBool + "/" + attack.m_requiresReload;
    }
}
