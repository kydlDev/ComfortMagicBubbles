// kydl:read-only-observer - only reads the player and the bubble wearers (position, tamed, interior) for the auto-fade rules; never moves, commands or spawns one
using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;
using ComfortMagicBubbles.Features.Bubbles.Domain;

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

    /// <summary>The facts of one bubble in this frame. Expected outcome: the shared facts plus whether this bubble's wearer is one of the crowd.</summary>
    internal static BubbleFadeFacts FactsFor(Character wearer, BubbleFadeSettings settings)
    {
        Refresh(settings);
        return new BubbleFadeFacts
        {
            BubbledCharactersNearby = Crowd.Count,
            InCrowdArea = Counts(wearer),
            Indoors = _indoors,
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
        if (Time.frameCount == _frame) return;

        _frame = Time.frameCount;
        var player = Player.m_localPlayer;
        _hasPlayer = player != null;
        _indoors = _hasPlayer && player.InInterior();
        _centre = _hasPlayer ? player.transform.position : Vector3.zero;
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
        if (Crowd.Count != _lastCrowd || _indoors != _lastIndoors)
        {
            ModLog.State("bubble surroundings", $"{_lastCrowd} bubbled player(s) / tame(s), indoors {_lastIndoors}", $"{Crowd.Count} bubbled player(s) / tame(s), indoors {_indoors}",
                $"counted within {_radius:0.#} m of the local player at {_centre:F0}, {StyledBubble.LiveBubbles.Count} bubble(s) on screen");
            _lastCrowd = Crowd.Count;
            _lastIndoors = _indoors;
        }
    }

    /// <summary>A player or a tamed animal within the crowd radius of the local player (wild creatures never count).</summary>
    static bool Counts(Character wearer) =>
        _hasPlayer && wearer != null && (wearer is Player || wearer.IsTamed()) && Vector3.Distance(wearer.transform.position, _centre) <= _radius;
}
