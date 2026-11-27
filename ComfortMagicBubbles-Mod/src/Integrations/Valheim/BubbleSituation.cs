// kydl:read-only-observer - only reads the player and the bubble wearers (position, tamed, interior / shelter) for the auto-fade rules; never moves, commands or spawns one
using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Integrations.Valheim;

/// <summary>
/// Reads from the game what the auto-fade rules need (D-019 / D-020) and hands it over as plain facts. What is the same for every bubble
/// (the crowd count around the local player, whether he is indoors) is read once per frame, however many bubbles ask.
/// Crowd (user, 2026-11-13): "any 3 characters that have bubble within 20 meters" - players and tamed animals wearing a bubble within the
/// radius of the local player; a character with two bubbles counts once; the local player counts only while he wears one himself.
/// </summary>
internal static class BubbleSituation
{
    static readonly List<Character> Crowd = new List<Character>(8);
    static int _frame = -1;
    static bool _hasPlayer;
    static bool _indoors;
    static Vector3 _centre;
    static float _radius;
    static int _lastCrowd;
    static bool _lastIndoors;
    static bool _riding, _aiming, _building, _night;

    static readonly HarmonyLib.AccessTools.FieldRef<Player, bool> AttackHold =
        HarmonyLib.AccessTools.FieldRefAccess<Player, bool>("m_attackHold");

    /// Aiming = drawing a bow, or holding the attack button through a staff attack (the game has no draw flag for staffs:
    /// measured 2026-11-13, a held GreenRoots reads inAttack + attackHold for as long as the button is down).
    static bool IsAiming(Player player)
    {
        if (RuleLog.IsOn()) ModLog.Every("BubbleSituation.IsAiming", 2d, $"BubbleSituation.IsAiming(player={player})");
        if (player.IsDrawingBow()) { if (RuleLog.IsOn()) ModLog.Every("BubbleSituation.IsAiming:36", 2d, $"BubbleSituation.IsAiming: returns true (line 36) - inputs (player={player})"); return true; }
        if (!AttackHold(player)) { if (RuleLog.IsOn()) ModLog.Every("BubbleSituation.IsAiming:37", 2d, $"BubbleSituation.IsAiming: returns false (line 37) - inputs (player={player})"); return false; }
        var skill = player.GetCurrentWeapon()?.m_shared.m_skillType;
        if (skill != Skills.SkillType.ElementalMagic && skill != Skills.SkillType.BloodMagic) { if (RuleLog.IsOn()) ModLog.Every("BubbleSituation.IsAiming:39", 2d, $"BubbleSituation.IsAiming: returns false (line 39) - inputs (player={player})"); return false; }

        // A held staff attack runs in cycles: InAttack drops for a few frames between two casts while the button stays down.
        // The grace time keeps the fade through those gaps (a lab run saw the bubble flick back to 17 %).
        if (player.InAttack()) _lastStaffAttack = Time.time;
        { var returnedAt44 = Time.time - _lastStaffAttack < StaffGraceSeconds; if (RuleLog.IsOn()) ModLog.Every("BubbleSituation.IsAiming:44", 2d, $"BubbleSituation.IsAiming: returns {returnedAt44} (line 44)"); return returnedAt44; }
    }

    const float StaffGraceSeconds = 0.6f;
    static float _lastStaffAttack = float.NegativeInfinity;
    static Character _mount;
    static int _lastFlags;

    /// <summary>The facts of one bubble in this frame. Expected outcome: the shared facts plus whether this bubble's wearer is one of the crowd.</summary>
    internal static BubbleFadeFacts FactsFor(Character wearer, BubbleFadeSettings settings)
    {
        if (RuleLog.IsOn()) ModLog.Every("BubbleSituation.FactsFor", 2d, $"BubbleSituation.FactsFor(wearer={wearer}, settings={settings})");
        Refresh(settings);
        return new BubbleFadeFacts
        {
            BubbledCharactersNearby = Crowd.Count,
            InCrowdArea = Counts(wearer),
            Indoors = _indoors,
            Mounted = wearer != null && _hasPlayer && _riding && (wearer == Player.m_localPlayer || wearer == _mount),
            Aiming = wearer != null && _hasPlayer && _aiming && wearer == Player.m_localPlayer,
            Building = wearer != null && _hasPlayer && _building && wearer == Player.m_localPlayer,
            Night = _night,
        };
    }

    /// <summary>The shared facts as text for a log line (the values of the last frame that was read).</summary>
    internal static string Describe() =>
        _hasPlayer
            ? $"{Crowd.Count} bubbled player(s) / tame(s) within {_radius:0.#} m of the local player, local player indoors {_indoors}"
            : "no local player";

    /// <summary>Reads the shared facts once per frame.</summary>
    static void Refresh(BubbleFadeSettings settings)
    {
        if (Time.frameCount == _frame) { if (RuleLog.IsOn()) ModLog.Every("BubbleSituation.Refresh:78", 2d, $"BubbleSituation.Refresh: returns (line 78) - inputs (settings={settings})"); return; }

        _frame = Time.frameCount;
        var player = Player.m_localPlayer;
        _hasPlayer = player != null;
        // Interior = the game's interiors (dungeon, cave, hall) or sheltered under a roof (the game's Shelter status) - user, 2026-11-16.
        _indoors = _hasPlayer && (player.InInterior() || player.InShelter());
        _centre = _hasPlayer ? player.transform.position : Vector3.zero;
        _mount = _hasPlayer ? MountOf(player) : null;
        _riding = _mount != null;
        _aiming = _hasPlayer && IsAiming(player);
        _building = _hasPlayer && player.InPlaceMode();
        _night = EnvMan.instance != null && EnvMan.IsNight();
        _radius = settings.CrowdRadiusMetres;
        Crowd.Clear();
        foreach (var bubble in StyledBubble.LiveBubbles)
        {
            var wearer = bubble != null ? bubble.Wearer : null;
            if (Counts(wearer) && !Crowd.Contains(wearer))
            {
                Crowd.Add(wearer);
            }
        }

        // The count is what the Crowd rule decides on: every change is on record (run t008b-1 could not show why a fade did not come back).
        var flags = (_riding ? 1 : 0) | (_aiming ? 2 : 0) | (_building ? 4 : 0) | (_night ? 8 : 0);
        if (Crowd.Count != _lastCrowd || _indoors != _lastIndoors || flags != _lastFlags)
        {
            ModLog.State("bubble surroundings", $"{_lastCrowd} bubbled player(s) / tame(s), indoors {_lastIndoors}, {SituationText(_lastFlags)}",
                $"{Crowd.Count} bubbled player(s) / tame(s), indoors {_indoors}, {SituationText(flags)}",
                $"counted within {_radius:0.#} m of the local player at {_centre:F0}, {StyledBubble.LiveBubbles.Count} bubble(s) on screen");
            _lastCrowd = Crowd.Count;
            _lastIndoors = _indoors;
            _lastFlags = flags;
        }
    }

    /// <summary>
    /// The creature the player rides, or null. The game's own saddle (Sadle) and the saddle of another mod (e.g. SteveTheTroll's TrollSaddle, which is NOT a Sadle,
    /// so Player.IsRiding is false for it) are both found the same way: the active doodad controller sits on the mount (or on a child of it). Ships and chairs have no Character above them.
    /// </summary>
    static Character MountOf(Player player)
    {
        if (RuleLog.IsOn()) ModLog.Every("BubbleSituation.MountOf", 2d, $"BubbleSituation.MountOf(player={player})");
        var controller = player.GetDoodadController();
        if (controller == null || !controller.IsValid()) { if (RuleLog.IsOn()) ModLog.Every("BubbleSituation.MountOf:123", 2d, $"BubbleSituation.MountOf: returns null (line 123) - inputs (player={player})"); return null; }
        if (controller is Sadle saddle) { var returnedAt124 = saddle.GetCharacter(); if (RuleLog.IsOn()) ModLog.Every("BubbleSituation.MountOf:124", 2d, $"BubbleSituation.MountOf: returns {returnedAt124} (line 124)"); return returnedAt124; }
        var component = controller as Component;
        var mount = component != null ? component.GetComponentInParent<Character>() : null;
        { var returnedAt127 = mount != player ? mount : null; if (RuleLog.IsOn()) ModLog.Every("BubbleSituation.MountOf:127", 2d, $"BubbleSituation.MountOf: returns {returnedAt127} (line 127)"); return returnedAt127; }
    }

    /// <summary>Riding / aiming / building / night as text (built only when one of them changed).</summary>
    static string SituationText(int flags) =>
        $"riding {(flags & 1) != 0}, aiming {(flags & 2) != 0}, building {(flags & 4) != 0}, night {(flags & 8) != 0}";

    /// <summary>A player or a tamed animal within the crowd radius of the local player (wild creatures never count).</summary>
    static bool Counts(Character wearer) =>
        _hasPlayer && wearer != null && (wearer is Player || wearer.IsTamed()) && Vector3.Distance(wearer.transform.position, _centre) <= _radius;
}
