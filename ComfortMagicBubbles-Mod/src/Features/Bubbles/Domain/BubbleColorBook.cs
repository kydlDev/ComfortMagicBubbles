using System;
using System.Collections.Generic;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
/// The colour settings of ONE bubble kind: a row each for yourself, all tames, other creatures and the "Other players" default, plus one row per
/// other player by name (D-007, D-008). A player row is added when the player is first seen with the "Other players" colour and "Default color"
/// ON (D-009). Pure: no Unity / Valheim types, so every branch is unit-tested.
/// </summary>
internal sealed class BubbleColorBook
{
    readonly Dictionary<BubbleTarget, BubbleColorChoice> _rows = new Dictionary<BubbleTarget, BubbleColorChoice>
    {
        [BubbleTarget.Self] = BubbleColorChoice.GameDefault,
        [BubbleTarget.OtherPlayer] = BubbleColorChoice.GameDefault,
        [BubbleTarget.Tame] = BubbleColorChoice.GameDefault,
        [BubbleTarget.Creature] = BubbleColorChoice.GameDefault,
    };

    readonly Dictionary<string, BubbleColorChoice> _players = new Dictionary<string, BubbleColorChoice>(StringComparer.Ordinal);
    readonly List<string> _playerOrder = new List<string>();

    /// <summary>Names of the known other players, in the order they were first seen.</summary>
    internal IReadOnlyList<string> PlayerNames => _playerOrder;

    /// <summary>Sets the row of a target; for <see cref="BubbleTarget.OtherPlayer"/> it is the "Other players" default.</summary>
    internal void SetRow(BubbleTarget target, BubbleColorChoice choice) => _rows[target] = choice;

    /// <summary>The row of a target (for <see cref="BubbleTarget.OtherPlayer"/> the "Other players" default).</summary>
    internal BubbleColorChoice GetRow(BubbleTarget target) => _rows[target];

    /// <summary>
    /// Adds the row of a player seen for the first time. Expected outcome: true when the row was added now; false for a blank name or a known
    /// player (the existing row is untouched).
    /// </summary>
    internal bool EnsurePlayer(string name)
    {
        var isNew = !string.IsNullOrWhiteSpace(name) && !_players.ContainsKey(name);
        if (isNew)
        {
            _players[name] = new BubbleColorChoice(true, _rows[BubbleTarget.OtherPlayer].Color);
            _playerOrder.Add(name);
        }

        return isNew && _players.ContainsKey(name);
    }

    /// <summary>Sets a player's row (adds it when unknown). Expected outcome: true when the row now holds the given choice.</summary>
    internal bool SetPlayer(string name, BubbleColorChoice choice)
    {
        var named = !string.IsNullOrWhiteSpace(name);
        if (named)
        {
            EnsurePlayer(name);
            _players[name] = choice;
        }

        return named && _players[name].Color.Equals(choice.Color) && _players[name].UseGameColor == choice.UseGameColor;
    }

    /// <summary>The row of a known player; for an unknown or blank name the "Other players" default.</summary>
    internal BubbleColorChoice GetPlayer(string name) =>
        name != null && _players.TryGetValue(name, out var row) ? row : _rows[BubbleTarget.OtherPlayer];

    /// <summary>The row that applies to a bubble: the player's own row for another player, otherwise the target's row.</summary>
    internal BubbleColorChoice Resolve(BubbleTarget target, string playerName) =>
        target == BubbleTarget.OtherPlayer ? GetPlayer(playerName) : _rows[target];
}
