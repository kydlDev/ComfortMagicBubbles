// BubbleShelterTestHooks.cs - DrakesTestLab hooks for the Interior rule's "sheltered under a roof" case (user, ...

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for the Interior rule's "sheltered under a roof" case (user, 2026-11-16): a small wooden hut
///     is built around the local player with the game's own pieces, so Player.InShelter is the real state the rule
///     reads, and removed again.
/// </summary>
internal static class BubbleShelterTestHooks
{
    private const float LeftWallYaw = 270f;
    private const float QuarterTurnDegrees = 90f;
    private const float HalfTurnDegrees = 180f;
    private const int WallLevels = 2;

    private const string WallPrefab = "woodwall", RoofPrefab = "wood_roof";
    private const float HalfWidth = 1f, WallCentreHeight = 1f, WallHeight = 2f, RoofHeight = 3f;
    private static readonly List<GameObject> Hut = new();

    /// Builds a closed 2 x 2 m hut around the local player, or removes it: walls two pieces high, and a thatch roof
    /// piece between them (the game does not count a wooden floor as a roof - it is "leaky", run
    /// m1116-ComfortMagicBubbles-1 of 10:16 read "open sky" under one). The game works out the shelter state about once
    /// a second: read it back with the sheltered hook after a short wait. Expected outcome: "hut built (9 pieces)" /
    /// "hut removed (9 pieces)".
    [TestHook("ComfortMagicBubbles.bubble.hut")]
    private static string BuildHut(bool build)
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return BubbleTestHooks.Reason("no local player");
        }

        int removed = RemoveHut();
        if (!build)
        {
            return $"hut removed ({removed} pieces)";
        }

        GameObject wall = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(WallPrefab) : null;
        GameObject roof = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(RoofPrefab) : null;
        if (wall == null || roof == null)
        {
            return BubbleTestHooks.Reason(
                $"piece prefab missing ({WallPrefab} {wall != null}, {RoofPrefab} {roof != null})");
        }

        Vector3 feet = player.transform.position;
        feet.y = ZoneSystem.instance.GetGroundHeight(feet);
        for (int level = 0; level < WallLevels; level++)
        {
            float height = WallCentreHeight + level * WallHeight;
            Place(wall, feet + new Vector3(0f, height, HalfWidth), 0f);
            Place(wall, feet + new Vector3(0f, height, -HalfWidth), HalfTurnDegrees);
            Place(wall, feet + new Vector3(HalfWidth, height, 0f), QuarterTurnDegrees);
            Place(wall, feet + new Vector3(-HalfWidth, height, 0f), LeftWallYaw);
        }

        Place(roof, feet + new Vector3(0f, RoofHeight, 0f), 0f);
        ModLog.Info($"BubbleTestHooks: hut of {Hut.Count} piece(s) built around the local player at {feet:F1}");
        return $"hut built ({Hut.Count} pieces)";
    }

    /// What the game says about the roof over the local player right now. Expected outcome: "sheltered" or "open sky"
    /// (plus "indoors" when the game also reports an interior, which a hut never is).
    [TestHook("ComfortMagicBubbles.bubble.sheltered")]
    private static string Sheltered()
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return BubbleTestHooks.Reason("no local player");
        }

        var t = Traverse.Create(player);
        ModLog.Info(
            $"BubbleTestHooks: shelter state - InShelter {player.InShelter()}, under roof " +
            $"{t.Field("m_underRoof").GetValue()}, cover {t.Field("m_coverPercentage").GetValue()}, hut pieces " +
            $"{Hut.Count}");
        return (player.InShelter() ? "sheltered" : "open sky") + (player.InInterior() ? ", indoors" : "");
    }

    private static void Place(GameObject prefab, Vector3 at, float yaw)
    {
        GameObject piece = Object.Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f));
        // a test hut must not fall apart while the test reads the shelter state: no wear from missing support
        WearNTear wear = piece.GetComponent<WearNTear>();
        if (wear != null)
        {
            wear.m_noSupportWear = false;
        }

        Hut.Add(piece);
    }

    /// <summary>
    ///     Removes a hut a test left behind (a test that failed half-way never reaches its own removal step).
    /// </summary>
    internal static int RemoveHut()
    {
        int removed = 0;
        foreach (GameObject piece in Hut)
        {
            if (piece == null)
            {
                continue;
            }

            ZNetView view = piece.GetComponent<ZNetView>();
            if (view != null && view.IsValid())
            {
                view.Destroy();
            }
            else
            {
                Object.Destroy(piece);
            }

            removed++;
        }

        Hut.Clear();
        return removed;
    }
}
