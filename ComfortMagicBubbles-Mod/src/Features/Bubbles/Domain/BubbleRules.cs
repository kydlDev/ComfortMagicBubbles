using ComfortMagicBubbles.Core;
namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>Facts from the game in, bubble identity out - the decisions the Harmony patch must not make itself.</summary>
internal static class BubbleRules
{
    internal const string CloneSuffix = "(Clone)";
    internal const string StaffShieldPrefab = "vfx_StaffShield", FrostOrbsPrefab = "vfx_FrostOrbs", GoblinShieldPrefab = "vfx_GoblinShield";

    /// <summary>Which bubble a spawned start-effect prefab is. Expected outcome: true and <paramref name="kind"/> set for the three known prefabs (with or without "(Clone)"); false otherwise.</summary>
    internal static bool TryGetKind(string prefabName, out BubbleKind kind)
    {
        if (RuleLog.IsOn()) RuleLog.Every("BubbleRules.TryGetKind", 2d, $"BubbleRules.TryGetKind(prefabName={prefabName})");
        // Asked for every object the world creates: no string is built here (the first version trimmed and cut "(Clone)" off, 40-64 bytes per
        // object - tests/_quality/benchmarks.md). Only a name with white space around it takes the trimming path.
        kind = BubbleKind.StaffShield;
        var name = NeedsTrim(prefabName) ? prefabName.Trim() : prefabName;
        var frostOrbs = Is(name, FrostOrbsPrefab);
        var goblinShield = Is(name, GoblinShieldPrefab);
        if (frostOrbs)
        {
            kind = BubbleKind.FrostOrbs;
        }
        else if (goblinShield)
        {
            kind = BubbleKind.GoblinShield;
        }

        { var returnedAt29 = frostOrbs || goblinShield || Is(name, StaffShieldPrefab); if (RuleLog.IsOn()) RuleLog.Every("BubbleRules.TryGetKind:29", 2d, $"BubbleRules.TryGetKind: returns {returnedAt29} (line 29)"); return returnedAt29; }
    }

    /// <summary>True when the object name is the prefab's name, alone or followed by "(Clone)" (exact, ordinal comparison).</summary>
    static bool Is(string name, string prefab)
    {
        if (RuleLog.IsOn()) RuleLog.Every("BubbleRules.Is", 2d, $"BubbleRules.Is(name={name}, prefab={prefab})");
        var plain = name != null && name.Length == prefab.Length;
        var clone = name != null && name.Length == prefab.Length + CloneSuffix.Length
            && string.CompareOrdinal(name, prefab.Length, CloneSuffix, 0, CloneSuffix.Length) == 0;
        { var returnedAt39 = (plain || clone) && string.CompareOrdinal(name, 0, prefab, 0, prefab.Length) == 0; if (RuleLog.IsOn()) RuleLog.Every("BubbleRules.Is:39", 2d, $"BubbleRules.Is: returns {returnedAt39} (line 39)"); return returnedAt39; }
    }

    static bool NeedsTrim(string name) =>
        !string.IsNullOrEmpty(name) && (char.IsWhiteSpace(name[0]) || char.IsWhiteSpace(name[name.Length - 1]));

    /// <summary>
    /// The colour row a bubble takes. The Goblin Shaman shield is cast by a creature, so it has ONE row ("Other creatures") whoever wears it
    /// (user, 2026-11-16: "you only change how you see it when the creature uses it"); the staff bubbles have a row per target.
    /// Expected outcome: <see cref="BubbleTarget.Creature"/> for the Goblin Shaman shield, the target itself otherwise.
    /// </summary>
    internal static BubbleTarget RowOf(BubbleKind kind, BubbleTarget target) => HasOneRow(kind) ? BubbleTarget.Creature : target;

    /// <summary>True for a kind with a single colour row and no rows per player (the Goblin Shaman shield).</summary>
    internal static bool HasOneRow(BubbleKind kind) => kind == BubbleKind.GoblinShield;

    /// <summary>Who wears the bubble: the local player, another player, a tamed animal, or any other creature (e.g. a goblin shaman's allies).</summary>
    internal static BubbleTarget Classify(bool isPlayer, bool isLocalPlayer, bool isTamed)
    {
        if (RuleLog.IsOn()) RuleLog.Every("BubbleRules.Classify", 2d, $"BubbleRules.Classify(isPlayer={isPlayer}, isLocalPlayer={isLocalPlayer}, isTamed={isTamed})");
        if (isPlayer) { var returnedAt59 = isLocalPlayer ? BubbleTarget.Self : BubbleTarget.OtherPlayer; if (RuleLog.IsOn()) RuleLog.Every("BubbleRules.Classify:59", 2d, $"BubbleRules.Classify: returns {returnedAt59} (line 59)"); return returnedAt59; }
        { var returnedAt60 = isTamed ? BubbleTarget.Tame : BubbleTarget.Creature; if (RuleLog.IsOn()) RuleLog.Every("BubbleRules.Classify:60", 2d, $"BubbleRules.Classify: returns {returnedAt60} (line 60)"); return returnedAt60; }
    }
}
