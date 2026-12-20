// BubbleRules.cs - Facts from the game in, bubble identity out - the decisions the Harmony patch must not ...

using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     Facts from the game in, bubble identity out - the decisions the Harmony patch must not make itself.
/// </summary>
internal static class BubbleRules
{
    internal const string CloneSuffix = "(Clone)";

    internal const string StaffShieldPrefab = "vfx_StaffShield",
        FrostOrbsPrefab = "vfx_FrostOrbs",
        GoblinShieldPrefab = "vfx_GoblinShield";

    /// <summary>
    ///     Which bubble a spawned start-effect prefab is. Expected outcome: true and <paramref name="kind" /> set for
    ///     the three known prefabs (with or without "(Clone)"); false otherwise.
    /// </summary>
    internal static bool TryGetKind(string prefabName, out BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleRules.TryGetKind", 2d, $"BubbleRules.TryGetKind(prefabName={prefabName})");
        }

        // Asked for every object the world creates: no string is built here (the first version trimmed and cut
        // "(Clone)" off, 40-64 bytes per object - tests/_quality/benchmarks.md). Only a name with white space around it
        // takes the trimming path.
        kind = BubbleKind.StaffShield;
        string name = NeedsTrim(prefabName) ? prefabName.Trim() : prefabName;
        bool frostOrbs = Is(name, FrostOrbsPrefab);
        bool goblinShield = Is(name, GoblinShieldPrefab);
        if (frostOrbs)
        {
            kind = BubbleKind.FrostOrbs;
        }
        else if (goblinShield)
        {
            kind = BubbleKind.GoblinShield;
        }

        {
            bool tryGetKind = frostOrbs || goblinShield || Is(name, StaffShieldPrefab);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleRules.TryGetKind:29", 2d,
                    $"BubbleRules.TryGetKind: returns {tryGetKind} (line 48)");
            }

            {
                bool tryGetKindResult = tryGetKind;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleRules.TryGetKind:51", 2d,
                        $"BubbleRules.TryGetKind: returns {tryGetKindResult} (line 51)");
                }

                return tryGetKindResult;
            }
        }
    }

    /// <summary>
    ///     True when the object name is the prefab's name, alone or followed by "(Clone)" (exact, ordinal comparison).
    /// </summary>
    private static bool Is(string name, string prefab)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleRules.Is", 2d, $"BubbleRules.Is(name={name}, prefab={prefab})");
        }

        bool plain = name != null && name.Length == prefab.Length;
        bool clone = name != null && name.Length == prefab.Length + CloneSuffix.Length
                                  && string.CompareOrdinal(name, prefab.Length, CloneSuffix, 0, CloneSuffix.Length) ==
                                  0;
        {
            bool result = (plain || clone) && string.CompareOrdinal(name, 0, prefab, 0, prefab.Length) == 0;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleRules.Is:73", 2d, $"BubbleRules.Is: returns {result} (line 73)");
            }

            {
                bool isResult = result;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleRules.Is:76", 2d, $"BubbleRules.Is: returns {isResult} (line 76)");
                }

                return isResult;
            }
        }
    }

    private static bool NeedsTrim(string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleRules.NeedsTrim", 2d, $"BubbleRules.NeedsTrim(name={name})");
        }

        {
            bool needsTrim = !string.IsNullOrEmpty(name) &&
                             (char.IsWhiteSpace(name[0]) || char.IsWhiteSpace(name[name.Length - 1]));
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleRules.NeedsTrim:83", 2d, $"BubbleRules.NeedsTrim: returns {needsTrim} (line 83)");
            }

            return needsTrim;
        }
    }

    /// <summary>
    ///     The colour row a bubble takes. The Goblin Shaman shield is cast by a creature, so it has ONE row ("Other
    ///     creatures") whoever wears it (user, 2026-11-16: "you only change how you see it when the creature uses it");
    ///     the staff bubbles have a row per target. Expected outcome: <see cref="BubbleTarget.Creature" /> for the
    ///     Goblin Shaman shield, the target itself otherwise.
    /// </summary>
    internal static BubbleTarget RowOf(BubbleKind kind, BubbleTarget target)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleRules.RowOf", 2d, $"BubbleRules.RowOf(kind={kind}, target={target})");
        }

        {
            BubbleTarget rowOf = HasOneRow(kind) ? BubbleTarget.Creature : target;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleRules.RowOf:95", 2d, $"BubbleRules.RowOf: returns {rowOf} (line 95)");
            }

            return rowOf;
        }
    }

    /// <summary>True for a kind with a single colour row and no rows per player (the Goblin Shaman shield).</summary>
    internal static bool HasOneRow(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleRules.HasOneRow", 2d, $"BubbleRules.HasOneRow(kind={kind})");
        }

        {
            bool hasOneRow = kind == BubbleKind.GoblinShield;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleRules.HasOneRow:102", 2d,
                    $"BubbleRules.HasOneRow: returns {hasOneRow} (line 102)");
            }

            return hasOneRow;
        }
    }

    /// <summary>
    ///     Who wears the bubble: the local player, another player, a tamed animal, or any other creature (e.g. a goblin
    ///     shaman's allies).
    /// </summary>
    internal static BubbleTarget Classify(bool isPlayer, bool isLocalPlayer, bool isTamed)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleRules.Classify", 2d,
                $"BubbleRules.Classify(isPlayer={isPlayer}, isLocalPlayer={isLocalPlayer}, isTamed={isTamed})");
        }

        if (isPlayer)
        {
            BubbleTarget classify = isLocalPlayer ? BubbleTarget.Self : BubbleTarget.OtherPlayer;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleRules.Classify:122", 2d, $"BubbleRules.Classify: returns {classify} (line 122)");
            }

            {
                BubbleTarget classifyValue = classify;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleRules.Classify:125", 2d,
                        $"BubbleRules.Classify: returns {classifyValue} (line 125)");
                }

                return classifyValue;
            }
        }

        {
            BubbleTarget classifyResult = isTamed ? BubbleTarget.Tame : BubbleTarget.Creature;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleRules.Classify:60", 2d,
                    $"BubbleRules.Classify: returns {classifyResult} (line 133)");
            }

            {
                BubbleTarget classify2 = classifyResult;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleRules.Classify:136", 2d,
                        $"BubbleRules.Classify: returns {classify2} (line 136)");
                }

                return classify2;
            }
        }
    }
}
