// BubbleSituation.cs - Reads from the game what the auto-fade rules need (D-019 / D-020) and hands it over as ...

// kydl:read-only-observer - only reads the player and the bubble wearers (position, tamed, interior / shelter) for the
// auto-fade rules; never moves, commands or spawns one

using System.Collections.Generic;
using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Integrations.Valheim;

/// <summary>
///     Reads from the game what the auto-fade rules need (D-019 / D-020) and hands it over as plain facts. What is the
///     same for every bubble (the crowd count around the local player, whether he is indoors) is read once per frame,
///     however many bubbles ask. Crowd (user, 2026-11-13): "any 3 characters that have bubble within 20 meters" -
///     players and tamed animals wearing a bubble within the radius of the local player; a character with two bubbles
///     counts once; the local player counts only while he wears one himself.
/// </summary>
internal static class BubbleSituation
{
    private const float StaffGraceSeconds = 0.6f;
    private const int RidingFlag = 1, AimingFlag = 2, BuildingFlag = 4, NightFlag = 8;
    private static readonly List<Character> Crowd = new(8);
    private static int _frame = -1;
    private static bool _hasPlayer;
    private static bool _indoors;
    private static Vector3 _centre;
    private static float _radius;
    private static int _lastCrowd;
    private static bool _lastIndoors;
    private static bool _riding, _aiming, _building, _night;

    private static readonly AccessTools.FieldRef<Player, bool> AttackHold =
        AccessTools.FieldRefAccess<Player, bool>("m_attackHold");

    private static float _lastStaffAttack = float.NegativeInfinity;
    private static Character _mount;
    private static int _lastFlags;

    /// Aiming = drawing a bow, or holding the attack button through a staff attack (the game has no draw flag for
    /// staffs: measured 2026-11-13, a held GreenRoots reads inAttack + attackHold for as long as the button is down).
    private static bool IsAiming(Player player)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSituation.IsAiming", RuleLog.StatusSeconds,
                $"BubbleSituation.IsAiming(player={player})");
        }

        bool aiming = player.IsDrawingBow();
        if (!aiming && IsStaffHeld(player))
        {
            // A held staff attack runs in cycles: InAttack drops for a few frames between two casts while the button
            // stays down. The grace time keeps the fade through those gaps (a lab run saw the bubble flick back to 17
            // %).
            if (player.InAttack())
            {
                _lastStaffAttack = Time.time;
            }

            aiming = Time.time - _lastStaffAttack < StaffGraceSeconds;
        }

        {
            bool isAiming = aiming;
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSituation.IsAiming:61", RuleLog.StatusSeconds,
                    $"BubbleSituation.IsAiming: returns {isAiming} (line 61)");
            }

            return isAiming;
        }
    }

    /// The attack button is held with a magic weapon in hand.
    private static bool IsStaffHeld(Player player)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSituation.IsStaffHeld", RuleLog.StatusSeconds,
                $"BubbleSituation.IsStaffHeld(player={player})");
        }

        bool held = AttackHold(player);
        if (held)
        {
            Skills.SkillType? skill = player.GetCurrentWeapon()?.m_shared.m_skillType;
            held = skill == Skills.SkillType.ElementalMagic || skill == Skills.SkillType.BloodMagic;
        }

        {
            bool isStaffHeld = held;
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSituation.IsStaffHeld:75", RuleLog.StatusSeconds,
                    $"BubbleSituation.IsStaffHeld: returns {isStaffHeld} (line 75)");
            }

            return isStaffHeld;
        }
    }

    /// <summary>
    ///     The facts of one bubble in this frame. Expected outcome: the shared facts plus whether this bubble's wearer
    ///     is one of the crowd.
    /// </summary>
    internal static BubbleFadeFacts FactsFor(Character wearer, BubbleFadeSettings settings)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSituation.FactsFor", RuleLog.StatusSeconds,
                $"BubbleSituation.FactsFor(wearer={wearer}, settings={settings})");
        }

        Refresh(settings);
        bool known = wearer != null && _hasPlayer;
        bool isLocal = known && wearer == Player.m_localPlayer;
        return new BubbleFadeFacts
        {
            BubbledCharactersNearby = Crowd.Count,
            InCrowdArea = Counts(wearer),
            Indoors = _indoors,
            Mounted = known && _riding && (isLocal || wearer == _mount),
            Aiming = isLocal && _aiming,
            Building = isLocal && _building,
            Night = _night
        };
    }

    /// <summary>The shared facts as text for a log line (the values of the last frame that was read).</summary>
    internal static string Describe()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSituation.Describe", RuleLog.StatusSeconds,
                $"BubbleSituation.Describe: has player {_hasPlayer}, radius {_radius:0.#}");
        }

        return _hasPlayer
            ? $"{Crowd.Count} bubbled player(s) / tame(s) within {_radius:0.#} m of the local player, local player " +
              $"indoors {_indoors}"
            : "no local player";
    }

    /// <summary>Reads the shared facts once per frame.</summary>
    private static void Refresh(BubbleFadeSettings settings)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSituation.Refresh", RuleLog.StatusSeconds,
                $"BubbleSituation.Refresh(settings={settings})");
        }

        if (Time.frameCount != _frame)
        {
            _frame = Time.frameCount;
            _radius = settings.CrowdRadiusMetres;
            ReadPlayerFacts();
            RebuildCrowd();
            LogChange();
        }
    }

    /// The facts that come from the local player (none while there is no player).
    private static void ReadPlayerFacts()
    {
        Player player = Player.m_localPlayer;
        _hasPlayer = player != null;
        // Interior = the game's interiors (dungeon, cave, hall) or sheltered under a roof (the game's Shelter status) -
        // user, 2026-11-16.
        _indoors = _hasPlayer && (player.InInterior() || player.InShelter());
        _centre = _hasPlayer ? player.transform.position : Vector3.zero;
        _mount = _hasPlayer ? MountOf(player) : null;
        _riding = _mount != null;
        _aiming = _hasPlayer && IsAiming(player);
        _building = _hasPlayer && player.InPlaceMode();
        _night = EnvMan.instance != null && EnvMan.IsNight();
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSituation.ReadPlayerFacts", RuleLog.StatusSeconds,
                $"BubbleSituation.ReadPlayerFacts: player {_hasPlayer}, indoors {_indoors}, riding {_riding}, " +
                $"aiming {_aiming}, building {_building}, night {_night}");
        }
    }

    /// The characters wearing a bubble within the radius (a character with two bubbles counts once).
    private static void RebuildCrowd()
    {
        Crowd.Clear();
        foreach (StyledBubble bubble in StyledBubble.LiveBubbles)
        {
            Character wearer = bubble != null ? bubble.Wearer : null;
            if (Counts(wearer) && !Crowd.Contains(wearer))
            {
                Crowd.Add(wearer);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSituation.RebuildCrowd", RuleLog.StatusSeconds,
                $"BubbleSituation.RebuildCrowd: {Crowd.Count} in the crowd");
        }
    }

    private static int FlagIf(bool on, int flag)
    {
        int value = on ? flag : 0;
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSituation.FlagIf", RuleLog.StatusSeconds,
                $"BubbleSituation.FlagIf(on={on}, flag={flag}): returns {value}");
        }

        return value;
    }

    /// The riding / aiming / building / night flags as one number.
    private static int SituationFlags()
    {
        int flags = FlagIf(_riding, RidingFlag) | FlagIf(_aiming, AimingFlag) | FlagIf(_building, BuildingFlag) |
                    FlagIf(_night, NightFlag);
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSituation.SituationFlags", RuleLog.StatusSeconds,
                $"BubbleSituation.SituationFlags: returns {flags}");
        }

        return flags;
    }

    /// The count is what the Crowd rule decides on: every change is on record (run t008b-1 could not show why a fade
    /// did not come back).
    private static void LogChange()
    {
        int flags = SituationFlags();
        if (Crowd.Count != _lastCrowd || _indoors != _lastIndoors || flags != _lastFlags)
        {
            ModLog.State("bubble surroundings",
                $"{_lastCrowd} bubbled player(s) / tame(s), indoors {_lastIndoors}, {SituationText(_lastFlags)}",
                $"{Crowd.Count} bubbled player(s) / tame(s), indoors {_indoors}, {SituationText(flags)}",
                $"counted within {_radius:0.#} m of the local player " +
                $"at {_centre:F0}, {StyledBubble.LiveBubbles.Count} bubble(s) on screen");
            _lastCrowd = Crowd.Count;
            _lastIndoors = _indoors;
            _lastFlags = flags;
        }
    }

    /// <summary>
    ///     The creature the player rides, or null. The game's own saddle (Sadle) and the saddle of another mod (e.g.
    ///     SteveTheTroll's TrollSaddle, which is NOT a Sadle, so Player.IsRiding is false for it) are both found the
    ///     same way: the active doodad controller sits on the mount (or on a child of it). Ships and chairs have no
    ///     Character above them.
    /// </summary>
    private static Character MountOf(Player player)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSituation.MountOf", RuleLog.StatusSeconds, $"BubbleSituation.MountOf(player={player})");
        }

        IDoodadController controller = player.GetDoodadController();
        Character mount = null;
        if (controller != null && controller.IsValid())
        {
            mount = controller is Sadle saddle ? saddle.GetCharacter() : CharacterAbove(controller, player);
        }

        {
            Character mountOf = mount;
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSituation.MountOf:198", RuleLog.StatusSeconds,
                    $"BubbleSituation.MountOf: returns {mountOf} (line 198)");
            }

            return mountOf;
        }
    }

    /// The character above a controller that is not the game's saddle (never the player himself).
    private static Character CharacterAbove(IDoodadController controller, Player player)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSituation.CharacterAbove", RuleLog.StatusSeconds,
                $"BubbleSituation.CharacterAbove(controller={controller}, player={player})");
        }

        var component = controller as Component;
        Character found = component != null ? component.GetComponentInParent<Character>() : null;
        {
            Character characterAbove = found != player ? found : null;
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSituation.CharacterAbove:207", RuleLog.StatusSeconds,
                    $"BubbleSituation.CharacterAbove: returns {characterAbove} (line 207)");
            }

            return characterAbove;
        }
    }

    /// <summary>Riding / aiming / building / night as text (built only when one of them changed).</summary>
    private static string SituationText(int flags)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSituation.SituationText", RuleLog.StatusSeconds,
                $"BubbleSituation.SituationText(flags={flags})");
        }

        return
            $"riding {(flags & RidingFlag) != 0}, aiming {(flags & AimingFlag) != 0}, " +
            $"building {(flags & BuildingFlag) != 0}, night {(flags & NightFlag) != 0}";
    }

    /// <summary>
    ///     A player or a tamed animal within the crowd radius of the local player (wild creatures never count).
    /// </summary>
    private static bool Counts(Character wearer)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSituation.Counts", RuleLog.StatusSeconds, $"BubbleSituation.Counts(wearer={wearer})");
        }

        bool counts = _hasPlayer && wearer != null;
        if (counts)
        {
            counts = (wearer is Player || wearer.IsTamed()) &&
                     Vector3.Distance(wearer.transform.position, _centre) <= _radius;
        }

        {
            bool countsResult = counts;
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSituation.Counts:232", RuleLog.StatusSeconds,
                    $"BubbleSituation.Counts: returns {countsResult} (line 232)");
            }

            return countsResult;
        }
    }
}
