// BubbleSituationTestHooks.cs - DrakesTestLab hooks that put the local player into a situation the auto-fade rules ...

using ComfortMagicBubbles.Integrations.Harmony;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks that put the local player into a situation the auto-fade rules read (interior, night, hammer
///     out, attack held).
/// </summary>
internal static class BubbleSituationTestHooks
{
    private const float Number0p5 = 0.5f;

    private const float InteriorTestHeight = 5000f, GroundClearance = 0.5f;

    /// Puts the local player at interior height or back on the ground where he stands. The game treats everything above
    /// 3000 m as an interior (dungeons are built up there), so this is the real "indoors" state of Character.InInterior
    /// without needing a dungeon near the arena. He starts to fall up there (the test runs in god mode): check within a
    /// second, then bring him back. Expected outcome: "indoors" / "outdoors" as the GAME reports it after the move.
    [TestHook("ComfortMagicBubbles.bubble.indoors")]
    private static string Indoors(bool inside)
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return BubbleTestHooks.Reason("no local player");
        }

        Vector3 at = player.transform.position;
        float ground = ZoneSystem.instance.GetGroundHeight(at);
        at.y = inside ? InteriorTestHeight : ground + GroundClearance;
        Rigidbody body = player.GetComponent<Rigidbody>();
        player.transform.position = at;
        if (body != null)
        {
            body.position = at;
            body.linearVelocity = Vector3.zero;
        }

        ModLog.Info(
            $"BubbleTestHooks: local player moved to {at:F1} (ground {ground:0.0} m) - the game says " +
            $"indoors {player.InInterior()}");
        return player.InInterior() ? "indoors" : "outdoors";
    }

    /// Makes it night or day with the game's own debug time of day (the lab freezes time anyway). Expected outcome:
    /// "night requested" / "day requested" (EnvMan.IsNight follows on the game's next update: read it back with the
    /// timeOfDay hook).
    [TestHook("ComfortMagicBubbles.bubble.night")]
    private static string Night(bool night)
    {
        EnvMan env = EnvMan.instance;
        if (env == null)
        {
            return BubbleTestHooks.Reason("no EnvMan");
        }

        env.m_debugTimeOfDay = true;
        env.m_debugTime = night ? 0f : Number0p5;
        return night ? "night requested" : "day requested";
    }

    /// What the game says about the time right now. Expected outcome: "night" or "day".
    [TestHook("ComfortMagicBubbles.bubble.timeOfDay")]
    private static string TimeOfDay()
    {
        return EnvMan.instance != null && EnvMan.IsNight() ? "night" : "day";
    }

    /// Takes the hammer out or puts every item away: the game's build mode (InPlaceMode, set on its next update) is
    /// what the Building rule reads. Expected outcome: "hammer out" / "hammer away".
    [TestHook("ComfortMagicBubbles.bubble.building")]
    private static string Building(bool hammerOut)
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return BubbleTestHooks.Reason("no local player");
        }

        if (hammerOut)
        {
            ItemDrop.ItemData hammer =
                player.GetInventory().GetAllItems().Find(i => i.m_shared.m_name == "$item_hammer");
            if (hammer == null)
            {
                return BubbleTestHooks.Reason("no hammer in the inventory (give it first)");
            }

            player.EquipItem(hammer);
        }
        else
        {
            player.UnequipAllItems();
        }

        return hammerOut ? "hammer out" : "hammer away";
    }

    /// What the game says about the local player's attack right now (for the Aiming rule): drawing a bow, the draw
    /// time, whether an attack is running and what the attack / hold flags read. Expected outcome: a text line.
    [TestHook("ComfortMagicBubbles.bubble.attackState")]
    private static string AttackState()
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return BubbleTestHooks.Reason("no local player");
        }

        var t = Traverse.Create(player);
        ItemDrop.ItemData weapon = player.GetCurrentWeapon();
        return $"weapon {(weapon != null ? weapon.m_dropPrefab?.name : "none")}, drawingBow {player.IsDrawingBow()}, " +
               $"drawTime {t.Field("m_attackDrawTime").GetValue()}, " +
               $"currentAttack {t.Field("m_currentAttack").GetValue() != null}, " +
               $"inAttack {player.InAttack()}, attackHold {t.Field("m_attackHold").GetValue()}, " +
               $"blocking {player.IsBlocking()}";
    }

    /// Holds the attack button down for the local player (the lab's pressKey is one tap, no hold) until it is called
    /// with false. Expected outcome: "hold on" / "hold off".
    [TestHook("ComfortMagicBubbles.bubble.holdAttack")]
    private static string HoldAttack(bool on)
    {
        TestAttackHold.Set(on);
        return on ? "hold on" : "hold off";
    }
}
