namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>Facts from the game in, bubble identity out - the decisions the Harmony patch must not make itself.</summary>
internal static class BubbleRules
{
    internal const string CloneSuffix = "(Clone)";
    internal const string StaffShieldPrefab = "vfx_StaffShield", FrostOrbsPrefab = "vfx_FrostOrbs", GoblinShieldPrefab = "vfx_GoblinShield";

    /// <summary>Which bubble a spawned start-effect prefab is. Expected outcome: true and <paramref name="kind"/> set for the three known prefabs (with or without "(Clone)"); false otherwise.</summary>
    internal static bool TryGetKind(string prefabName, out BubbleKind kind)
    {
        kind = BubbleKind.StaffShield;
        var name = prefabName?.Trim();
        if (name != null && name.EndsWith(CloneSuffix)) name = name.Substring(0, name.Length - CloneSuffix.Length);
        var known = name == StaffShieldPrefab || name == FrostOrbsPrefab || name == GoblinShieldPrefab;
        if (name == FrostOrbsPrefab)
        {
            kind = BubbleKind.FrostOrbs;
        }
        else if (name == GoblinShieldPrefab)
        {
            kind = BubbleKind.GoblinShield;
        }

        return known;
    }

    /// <summary>Who wears the bubble: the local player, another player, a tamed animal, or any other creature (e.g. a goblin shaman's allies).</summary>
    internal static BubbleTarget Classify(bool isPlayer, bool isLocalPlayer, bool isTamed)
    {
        if (isPlayer) return isLocalPlayer ? BubbleTarget.Self : BubbleTarget.OtherPlayer;
        return isTamed ? BubbleTarget.Tame : BubbleTarget.Creature;
    }
}
