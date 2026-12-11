// kydl:read-only-observer - only reads creatures (name, tamed, position) to style a bubble; never moves, commands or spawns one
using KydlCore.Common;
using UnityEngine;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Integrations.Valheim;

/// <summary>
/// A synced bubble carries no link to who wears it, so the wearer is the character nearest to the bubble's centre. Looks every frame for a short
/// time (the synced position arrives a moment after the object), styles the bubble, then removes itself.
/// </summary>
internal sealed class ReplicatedBubbleWatcher : MonoBehaviour
{
    const float MaxWearerDistance = 4f;

    float _giveUpAt;

    internal void Begin(float seconds) => _giveUpAt = Time.time + seconds;

    void Update()
    {
        var wearer = NearestCharacter(transform.position, out var distance);
        ModLog.Every("bubble-wearer-search", 1f, $"ReplicatedBubbleWatcher: looking for the wearer of '{name}': nearest {(wearer != null ? wearer.name : "none")} at {distance:0.0} m (limit {MaxWearerDistance:0} m), {_giveUpAt - Time.time:0.0} s left");
        if (wearer != null && distance <= MaxWearerDistance)
        {
            ModLog.Verbose($"ReplicatedBubbleWatcher: '{name}' belongs to {wearer.name} ({distance:0.0} m)");
            BubbleStyler.Style(gameObject, wearer);
            Destroy(this);
        }
        else if (Time.time > _giveUpAt)
        {
            ModLog.Warn($"ReplicatedBubbleWatcher: no character within {MaxWearerDistance:0} m of '{name}' - left as the game made it");
            Destroy(this);
        }
    }

    static Character NearestCharacter(Vector3 position, out float distance)
    {
        if (RuleLog.IsOn()) ModLog.Every("ReplicatedBubbleWatcher.NearestCharacter", 2d, $"ReplicatedBubbleWatcher.NearestCharacter(position={position})");
        Character best = null;
        distance = float.MaxValue;
        foreach (var character in Character.GetAllCharacters())
        {
            var d = Vector3.Distance(character.GetCenterPoint(), position);
            if (d >= distance) continue;
            distance = d;
            best = character;
        }
        { var nearestCharacter = best; if (RuleLog.IsOn()) ModLog.Every("ReplicatedBubbleWatcher.NearestCharacter:49", 2d, $"ReplicatedBubbleWatcher.NearestCharacter: returns {nearestCharacter} (line 49)"); return nearestCharacter; }
    }
}
