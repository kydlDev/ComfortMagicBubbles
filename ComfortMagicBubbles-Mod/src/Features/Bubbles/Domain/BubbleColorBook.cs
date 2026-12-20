// BubbleColorBook.cs - The colour settings of ONE bubble kind: a row each for yourself, all tames, other ...

using System;
using System.Collections.Generic;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     The colour settings of ONE bubble kind: a row each for yourself, all tames, other creatures and the "Other
///     players" default, plus one row per other player by name (D-007, D-008). A player row is added when the player is
///     first seen with the "Other players" colour and "Default color" ON (D-009). Pure: no Unity / Valheim types, so
///     every branch is unit-tested.
/// </summary>
internal sealed class BubbleColorBook
{
    private readonly List<string> _playerOrder = new();

    private readonly Dictionary<string, BubbleColorChoice> _players = new(StringComparer.Ordinal);

    private readonly Dictionary<BubbleTarget, BubbleColorChoice> _rows = new()
    {
        [BubbleTarget.Self] = BubbleColorChoice.GameDefault,
        [BubbleTarget.OtherPlayer] = BubbleColorChoice.GameDefault,
        [BubbleTarget.Tame] = BubbleColorChoice.GameDefault,
        [BubbleTarget.Creature] = BubbleColorChoice.GameDefault
    };

    /// <summary>Names of the known other players, in the order they were first seen.</summary>
    internal IReadOnlyList<string> PlayerNames => _playerOrder;

    /// <summary>
    ///     Sets the row of a target; for <see cref="BubbleTarget.OtherPlayer" /> it is the "Other players" default.
    /// </summary>
    internal void SetRow(BubbleTarget target, BubbleColorChoice choice)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleColorBook.SetRow", RuleLog.StatusSeconds,
                $"BubbleColorBook.SetRow(target={target}, choice={choice})");
        }

        _rows[target] = choice;
    }

    /// <summary>
    ///     The row of a target (for <see cref="BubbleTarget.OtherPlayer" /> the "Other players" default).
    /// </summary>
    internal BubbleColorChoice GetRow(BubbleTarget target)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"BubbleColorBook.GetRow(target={target})");
        }

        // Stryker disable once Block : equivalent - the braces only wrap the log call and the return, nothing else runs
        {
            BubbleColorChoice getRow = _rows[target];
            if (RuleLog.IsOn())
            {
                RuleLog.Verbose($"BubbleColorBook.GetRow: returns {getRow} (line 45)");
            }

            return getRow;
        }
    }

    /// <summary>
    ///     Adds the row of a player seen for the first time. Expected outcome: true when the row was added now; false
    ///     for a blank name or a known player (the existing row is untouched).
    /// </summary>
    internal bool EnsurePlayer(string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleColorBook.EnsurePlayer", RuleLog.StatusSeconds,
                $"BubbleColorBook.EnsurePlayer(name={name})");
        }

        bool isNew = !string.IsNullOrWhiteSpace(name) && !_players.ContainsKey(name);
        if (isNew)
        {
            _players[name] = new BubbleColorChoice(true, _rows[BubbleTarget.OtherPlayer].Color);
            _playerOrder.Add(name);
        }

        {
            bool ensurePlayer = isNew && _players.ContainsKey(name);
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleColorBook.EnsurePlayer:48", RuleLog.StatusSeconds,
                    $"BubbleColorBook.EnsurePlayer: returns {ensurePlayer} (line 71)");
            }

            {
                bool ensurePlayerResult = ensurePlayer;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleColorBook.EnsurePlayer:74", RuleLog.StatusSeconds,
                        $"BubbleColorBook.EnsurePlayer: returns {ensurePlayerResult} (line 74)");
                }

                return ensurePlayerResult;
            }
        }
    }

    /// <summary>
    ///     Sets a player's row (adds it when unknown). Expected outcome: true when the row now holds the given choice.
    /// </summary>
    internal bool SetPlayer(string name, BubbleColorChoice choice)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleColorBook.SetPlayer", RuleLog.StatusSeconds,
                $"BubbleColorBook.SetPlayer(name={name}, choice={choice})");
        }

        bool named = !string.IsNullOrWhiteSpace(name);
        if (named)
        {
            EnsurePlayer(name);
            _players[name] = choice;
        }

        {
            bool setPlayer = named && _players[name].Color.Equals(choice.Color) &&
                             _players[name].UseGameColor == choice.UseGameColor;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleColorBook.SetPlayer:62", RuleLog.StatusSeconds,
                    $"BubbleColorBook.SetPlayer: returns {setPlayer} (line 101)");
            }

            {
                bool setPlayerResult = setPlayer;
                if (RuleLog.IsOn())
                {
                    RuleLog.Every("BubbleColorBook.SetPlayer:104", RuleLog.StatusSeconds,
                        $"BubbleColorBook.SetPlayer: returns {setPlayerResult} (line 104)");
                }

                return setPlayerResult;
            }
        }
    }

    /// <summary>The row of a known player; for an unknown or blank name the "Other players" default.</summary>
    internal BubbleColorChoice GetPlayer(string name)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleColorBook.GetPlayer", RuleLog.StatusSeconds,
                $"BubbleColorBook.GetPlayer(name={name})");
        }

        return name != null && _players.TryGetValue(name, out BubbleColorChoice row)
            ? row
            : _rows[BubbleTarget.OtherPlayer];
    }

    /// <summary>
    ///     The row that applies to a bubble: the player's own row for another player, otherwise the target's row.
    /// </summary>
    internal BubbleColorChoice Resolve(BubbleTarget target, string playerName)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleColorBook.Resolve", RuleLog.StatusSeconds,
                $"BubbleColorBook.Resolve(target={target}, playerName={playerName})");
        }

        {
            BubbleColorChoice resolve = target == BubbleTarget.OtherPlayer ? GetPlayer(playerName) : _rows[target];
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleColorBook.Resolve:123", RuleLog.StatusSeconds,
                    $"BubbleColorBook.Resolve: returns {resolve} (line 123)");
            }

            return resolve;
        }
    }
}
