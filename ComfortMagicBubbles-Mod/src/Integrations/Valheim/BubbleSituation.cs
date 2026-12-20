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

        if (player.IsDrawingBow())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSituation.IsAiming:36", RuleLog.StatusSeconds,
                    $"BubbleSituation.IsAiming: returns true (line 54) - inputs (player={player})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleSituation.IsAiming:57", RuleLog.StatusSeconds,
                        $"BubbleSituation.IsAiming: returns true (line 57) - inputs (player={player})");
                }

                return true;
            }
        }

        if (!AttackHold(player))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSituation.IsAiming:37", RuleLog.StatusSeconds,
                    $"BubbleSituation.IsAiming: returns false (line 65) - inputs (player={player})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleSituation.IsAiming:68", RuleLog.StatusSeconds,
                        $"BubbleSituation.IsAiming: returns false (line 68) - inputs (player={player})");
                }

                return false;
            }
        }

        Skills.SkillType? skill = player.GetCurrentWeapon()?.m_shared.m_skillType;
        if (skill != Skills.SkillType.ElementalMagic && skill != Skills.SkillType.BloodMagic)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSituation.IsAiming:39", RuleLog.StatusSeconds,
                    $"BubbleSituation.IsAiming: returns false (line 77) - inputs (player={player})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleSituation.IsAiming:80", RuleLog.StatusSeconds,
                        $"BubbleSituation.IsAiming: returns false (line 80) - inputs (player={player})");
                }

                return false;
            }
        }

        // A held staff attack runs in cycles: InAttack drops for a few frames between two casts while the button stays
        // down. The grace time keeps the fade through those gaps (a lab run saw the bubble flick back to 17 %).
        if (player.InAttack())
        {
            _lastStaffAttack = Time.time;
        }

        {
            bool isAiming = Time.time - _lastStaffAttack < StaffGraceSeconds;
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSituation.IsAiming:44", RuleLog.StatusSeconds,
                    $"BubbleSituation.IsAiming: returns {isAiming} (line 95)");
            }

            {
                bool isAimingResult = isAiming;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleSituation.IsAiming:98", RuleLog.StatusSeconds,
                        $"BubbleSituation.IsAiming: returns {isAimingResult} (line 98)");
                }

                return isAimingResult;
            }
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
        return new BubbleFadeFacts
        {
            BubbledCharactersNearby = Crowd.Count,
            InCrowdArea = Counts(wearer),
            Indoors = _indoors,
            Mounted = wearer != null && _hasPlayer && _riding && (wearer == Player.m_localPlayer || wearer == _mount),
            Aiming = wearer != null && _hasPlayer && _aiming && wearer == Player.m_localPlayer,
            Building = wearer != null && _hasPlayer && _building && wearer == Player.m_localPlayer,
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
        if (Time.frameCount == _frame)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSituation.Refresh:78", RuleLog.StatusSeconds,
                    $"BubbleSituation.Refresh: returns (line 145) - inputs (settings={settings})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleSituation.Refresh:148", RuleLog.StatusSeconds,
                        $"BubbleSituation.Refresh: returns (line 148) - inputs (settings={settings})");
                }

                return;
            }
        }

        _frame = Time.frameCount;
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
        _radius = settings.CrowdRadiusMetres;
        Crowd.Clear();
        foreach (StyledBubble bubble in StyledBubble.LiveBubbles)
        {
            Character wearer = bubble != null ? bubble.Wearer : null;
            if (Counts(wearer) && !Crowd.Contains(wearer))
            {
                Crowd.Add(wearer);
            }
        }

        // The count is what the Crowd rule decides on: every change is on record (run t008b-1 could not show why a fade
        // did not come back).
        int flags = (_riding ? 1 : 0) | (_aiming ? 2 : 0) | (_building ? 4 : 0) | (_night ? 8 : 0);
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
        if (controller == null || !controller.IsValid())
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSituation.MountOf:123", RuleLog.StatusSeconds,
                    $"BubbleSituation.MountOf: returns null (line 209) - inputs (player={player})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleSituation.MountOf:212", RuleLog.StatusSeconds,
                        $"BubbleSituation.MountOf: returns null (line 212) - inputs (player={player})");
                }

                return null;
            }
        }

        if (controller is Sadle saddle)
        {
            Character mountOf = saddle.GetCharacter();
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSituation.MountOf:124", RuleLog.StatusSeconds,
                    $"BubbleSituation.MountOf: returns {mountOf} (line 221)");
            }

            {
                Character mountOfValue = mountOf;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleSituation.MountOf:224", RuleLog.StatusSeconds,
                        $"BubbleSituation.MountOf: returns {mountOfValue} (line 224)");
                }

                return mountOfValue;
            }
        }

        var component = controller as Component;
        Character mount = component != null ? component.GetComponentInParent<Character>() : null;
        {
            Character mountOfResult = mount != player ? mount : null;
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSituation.MountOf:127", RuleLog.StatusSeconds,
                    $"BubbleSituation.MountOf: returns {mountOfResult} (line 234)");
            }

            {
                Character mountOf2 = mountOfResult;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleSituation.MountOf:237", RuleLog.StatusSeconds,
                        $"BubbleSituation.MountOf: returns {mountOf2} (line 237)");
                }

                return mountOf2;
            }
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
            $"riding {(flags & 1) != 0}, aiming {(flags & 2) != 0}, building {(flags & 4) != 0}, " +
            $"night {(flags & 8) != 0}";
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

        return _hasPlayer && wearer != null && (wearer is Player || wearer.IsTamed()) &&
               Vector3.Distance(wearer.transform.position, _centre) <= _radius;
    }
}
