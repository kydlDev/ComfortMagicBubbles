// BubbleColorSettings.cs - The player's colour settings (D-007, D-008, D-009): one section per bubble kind and ...

using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using KydlCore.Common;

namespace ComfortMagicBubbles.Configuration;

/// <summary>
///     The player's colour settings (D-007, D-008, D-009): one section per bubble kind and target, plus one section per
///     other player, bound to BepInEx entries. The entries are the saved truth; a <see cref="BubbleColorBook" /> per
///     kind mirrors them so the pure rules decide. Every entry change re-reads its row, so the config file,
///     Configuration Manager and the F6 hub stay in sync live.
/// </summary>
internal sealed class BubbleColorSettings
{
    private const int Number22 = 2;

    private const int Number2 = 2;

    private const string PlayerPrefix = " - Player: ";

    private static readonly BubbleKind[] Kinds =
        { BubbleKind.StaffShield, BubbleKind.FrostOrbs, BubbleKind.GoblinShield };

    private readonly Dictionary<BubbleKind, BubbleColorBook> _books = new();

    private readonly ConfigFile _config;
    private readonly Dictionary<string, BubbleRowEntries> _players = new(StringComparer.Ordinal);
    private readonly Dictionary<BubbleKind, Dictionary<BubbleTarget, BubbleRowEntries>> _rows = new();

    internal BubbleColorSettings(ConfigFile config)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubbleColorSettings.BubbleColorSettings(config={config})");
        }

        _config = config;
    }

    /// <summary>
    ///     Binds every fixed row and restores the player rows saved in the config file. <paramref name="beforeRows" />
    ///     runs per kind right before its rows are bound (the feature binds the kind's Appearance section there, so a
    ///     kind's sections follow each other in the config menus). Expected outcome: every kind has its book and its
    ///     fixed rows.
    /// </summary>
    internal bool Bind(Action<BubbleKind> beforeRows = null)
    {
        foreach (BubbleKind kind in Kinds)
        {
            beforeRows?.Invoke(kind);
            _books[kind] = new BubbleColorBook();
            _rows[kind] = new Dictionary<BubbleTarget, BubbleRowEntries>();
            foreach (BubbleTarget target in TargetsOf(kind))
            {
                BindFixedRow(kind, target);
            }
        }

        RestoreSavedPlayers();
        ModLog.Verbose($"BubbleColorSettings: bound {_rows.Count} kind(s), restored {_players.Count} player row(s)");
        return _books.Count == Kinds.Length && _rows.Count == Kinds.Length;
    }

    /// <summary>
    ///     The row that applies to a bubble. Expected outcome: the row of the kind's book (game colour when the kind is
    ///     unknown).
    /// </summary>
    internal BubbleColorChoice Resolve(BubbleKind kind, BubbleTarget target, string playerName)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleColorSettings.Resolve", RuleLog.StatusSeconds,
                $"BubbleColorSettings.Resolve(kind={kind}, target={target}, playerName={playerName})");
        }

        return _books.TryGetValue(kind, out BubbleColorBook book)
            ? book.Resolve(target, playerName)
            : BubbleColorChoice.GameDefault;
    }

    /// <summary>
    ///     Makes sure another player has a row for this kind (D-009: first seen = "Other players" colour, "Default
    ///     color" ON). Expected outcome: true when the row was added now.
    /// </summary>
    internal bool EnsurePlayer(BubbleKind kind, string playerName)
    {
        bool added = _books.TryGetValue(kind, out BubbleColorBook book) && book.EnsurePlayer(playerName);
        if (added)
        {
            BindPlayerRow(kind, playerName, book.GetPlayer(playerName));
            ModLog.Decision("bubble player row", "added",
                $"{kind}, player '{playerName}', seeded from the Other players row");
        }

        {
            bool ensurePlayer = added && _players.ContainsKey(PlayerKey(kind, playerName));
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleColorSettings.EnsurePlayer:68", RuleLog.StatusSeconds,
                    $"BubbleColorSettings.EnsurePlayer: returns {ensurePlayer} (line 95)");
            }

            {
                bool ensurePlayerResult = ensurePlayer;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleColorSettings.EnsurePlayer:98", RuleLog.StatusSeconds,
                        $"BubbleColorSettings.EnsurePlayer: returns {ensurePlayerResult} (line 98)");
                }

                return ensurePlayerResult;
            }
        }
    }

    /// <summary>
    ///     The colour rows of a kind for the hub: the fixed targets, then every known player. Expected outcome: label +
    ///     entries per row.
    /// </summary>
    internal IList<KeyValuePair<string, BubbleRowEntries>> RowsOf(BubbleKind kind)
    {
        var rows = new List<KeyValuePair<string, BubbleRowEntries>>();
        if (!_books.TryGetValue(kind, out BubbleColorBook book))
        {
            return rows;
        }

        foreach (BubbleTarget target in TargetsOf(kind))
        {
            if (_rows[kind].TryGetValue(target, out BubbleRowEntries fixedRow))
            {
                rows.Add(new KeyValuePair<string, BubbleRowEntries>(TargetLabel(target), fixedRow));
            }
        }

        foreach (string name in book.PlayerNames)
        {
            if (_players.TryGetValue(PlayerKey(kind, name), out BubbleRowEntries playerRow))
            {
                rows.Add(new KeyValuePair<string, BubbleRowEntries>("Player: " + name, playerRow));
            }
        }

        return rows;
    }

    private static IEnumerable<BubbleTarget> TargetsOf(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleColorSettings.TargetsOf", RuleLog.StatusSeconds,
                $"BubbleColorSettings.TargetsOf(kind={kind})");
        }

        // The Goblin Shaman shield is cast by a creature: one row, no Yourself / Other players / Tamed animals (user,
        // 2026-11-16).
        if (BubbleRules.HasOneRow(kind))
        {
            yield return BubbleTarget.Creature;
            yield break;
        }

        yield return BubbleTarget.Self;
        yield return BubbleTarget.OtherPlayer;
        yield return BubbleTarget.Tame;
    }

    /// <summary>The key of a player's row: rows are per bubble kind AND player.</summary>
    private static string PlayerKey(BubbleKind kind, string playerName)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleColorSettings.PlayerKey", RuleLog.StatusSeconds,
                $"BubbleColorSettings.PlayerKey(kind={kind}, playerName={playerName})");
        }

        {
            string playerKey = $"{kind}|{playerName}";
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleColorSettings.PlayerKey:157", RuleLog.StatusSeconds,
                    $"BubbleColorSettings.PlayerKey: returns {playerKey} (line 157)");
            }

            return playerKey;
        }
    }

    private static string KindLabel(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleColorSettings.KindLabel", RuleLog.StatusSeconds,
                $"BubbleColorSettings.KindLabel(kind={kind})");
        }

        {
            string kindLabel = BubbleLabels.Kind(kind);
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleColorSettings.KindLabel:163", RuleLog.StatusSeconds,
                    $"BubbleColorSettings.KindLabel: returns {kindLabel} (line 163)");
            }

            return kindLabel;
        }
    }

    private static string TargetLabel(BubbleTarget target)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleColorSettings.TargetLabel", RuleLog.StatusSeconds,
                $"BubbleColorSettings.TargetLabel(target={target})");
        }

        {
            string targetLabel = BubbleLabels.Target(target);
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleColorSettings.TargetLabel:169", RuleLog.StatusSeconds,
                    $"BubbleColorSettings.TargetLabel: returns {targetLabel} (line 169)");
            }

            return targetLabel;
        }
    }

    /// <summary>A section name must not hold = \n \t " ' [ ]; those characters of a player name become '_'.</summary>
    private static string SafeName(string name)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleColorSettings.SafeName", RuleLog.StatusSeconds,
                $"BubbleColorSettings.SafeName(name={name})");
        }

        char[] chars = name.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if ("=\n\t\"'[]".IndexOf(chars[i]) >= 0)
            {
                chars[i] = '_';
            }
        }

        {
            string safeName = new(chars);
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleColorSettings.SafeName:112", RuleLog.StatusSeconds,
                    $"BubbleColorSettings.SafeName: returns {safeName} (line 194)");
            }

            {
                string safeNameResult = safeName;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleColorSettings.SafeName:197", RuleLog.StatusSeconds,
                        $"BubbleColorSettings.SafeName: returns {safeNameResult} (line 197)");
                }

                return safeNameResult;
            }
        }
    }

    private void BindFixedRow(BubbleKind kind, BubbleTarget target)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleColorSettings.BindFixedRow", RuleLog.StatusSeconds,
                $"BubbleColorSettings.BindFixedRow(kind={kind}, target={target})");
        }

        string what = $"{TargetLabel(target)} ({KindLabel(kind)} bubble)";
        var row = new BubbleRowEntries(_config, $"{KindLabel(kind)} - {TargetLabel(target)}", what,
            BubbleColorChoice.GameDefault);
        _rows[kind][target] = row;
        _books[kind].SetRow(target, row.Read());
        Watch(row, () => _books[kind].SetRow(target, row.Read()));
    }

    private void BindPlayerRow(BubbleKind kind, string playerName, BubbleColorChoice seed)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleColorSettings.BindPlayerRow", RuleLog.StatusSeconds,
                $"BubbleColorSettings.BindPlayerRow(kind={kind}, playerName={playerName}, seed={seed})");
        }

        string what = $"player {playerName} ({KindLabel(kind)} bubble)";
        var row = new BubbleRowEntries(_config, $"{KindLabel(kind)}{PlayerPrefix}{SafeName(playerName)}", what, seed);
        _players[PlayerKey(kind, playerName)] = row;
        _books[kind].SetPlayer(playerName, row.Read());
        Watch(row, () => _books[kind].SetPlayer(playerName, row.Read()));
    }

    /// <summary>
    ///     Re-creates the rows of players saved in an earlier session: BepInEx keeps unbound sections out of reach, so
    ///     the file's headers are read.
    /// </summary>
    private void RestoreSavedPlayers()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleColorSettings.RestoreSavedPlayers", RuleLog.StatusSeconds,
                $"BubbleColorSettings.RestoreSavedPlayers: reading the saved player sections of the config " +
                $"file, {Kinds.Length} bubble kind(s)");
        }

        foreach (string section in SavedSections())
        {
            foreach (BubbleKind kind in Kinds)
            {
                string prefix = KindLabel(kind) + PlayerPrefix;
                if (BubbleRules.HasOneRow(kind) || !section.StartsWith(prefix, StringComparison.Ordinal))
                {
                    continue;
                }

                string name = section.Substring(prefix.Length);
                if (_books[kind].EnsurePlayer(name))
                {
                    BindPlayerRow(kind, name, BubbleColorChoice.GameDefault);
                }
            }
        }
    }

    private IEnumerable<string> SavedSections()
    {
        var sections = new List<string>();
        try
        {
            if (!File.Exists(_config.ConfigFilePath))
            {
                List<string> savedSections = sections;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleColorSettings.SavedSections:156", RuleLog.StatusSeconds,
                        $"BubbleColorSettings.SavedSections: returns {savedSections} (line 275)");
                }

                {
                    List<string> savedSectionsValue = savedSections;
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("BubbleColorSettings.SavedSections:278", RuleLog.StatusSeconds,
                            $"BubbleColorSettings.SavedSections: returns {savedSectionsValue} (line 278)");
                    }

                    return savedSectionsValue;
                }
            }

            foreach (string line in File.ReadAllLines(_config.ConfigFilePath))
            {
                string text = line.Trim();
                // a header written by version 1.0.0 carries the old kind name: the player's row is restored under
                // today's name
                if (text.Length > Number2 && text[0] == '[' && text[text.Length - 1] == ']')
                {
                    sections.Add(BubbleSections.Migrate(text.Substring(1, text.Length - Number22)));
                }
            }
        }
        catch (IOException e)
        {
            ModLog.Warn(
                $"BubbleColorSettings: reading the section headers of '{Path.GetFileName(_config.ConfigFilePath)}' " +
                $"failed - {e.GetType().FullName}: {e.Message}. " +
                $"Player rows of earlier sessions are not restored now ({sections.Count} header(s) read); a player's " +
                $"row comes back when the player is seen again.");
        }
        catch (UnauthorizedAccessException e)
        {
            ModLog.Warn(
                $"BubbleColorSettings: no read access to '{Path.GetFileName(_config.ConfigFilePath)}' " +
                $"- {e.GetType().FullName}: {e.Message}. " +
                "Player rows of earlier sessions are not restored now; check that the config file is not " +
                "read-protected.");
        }

        {
            List<string> savedSectionsResult = sections;
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleColorSettings.SavedSections:175", RuleLog.StatusSeconds,
                    $"BubbleColorSettings.SavedSections: returns {savedSectionsResult} (line 314)");
            }

            {
                List<string> savedSections2 = savedSectionsResult;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleColorSettings.SavedSections:317", RuleLog.StatusSeconds,
                        $"BubbleColorSettings.SavedSections: returns {savedSections2} (line 317)");
                }

                return savedSections2;
            }
        }
    }

    /// <summary>
    ///     Raised after a colour row changed AND the colour book took the new value (so a restyle sees the new colour).
    /// </summary>
    internal event EventHandler Changed;

    private void Watch(BubbleRowEntries row, Action reread)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleColorSettings.Watch", RuleLog.StatusSeconds,
                $"BubbleColorSettings.Watch(row={row}, reread={reread})");
        }

        void Handler(object sender, EventArgs e)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleColorSettings.Handler", RuleLog.StatusSeconds,
                    $"BubbleColorSettings.Handler(sender={sender}, e={e})");
            }

            reread();
            Changed?.Invoke(this, EventArgs.Empty);
        }

        row.UseGame.SettingChanged += Handler;
        row.Red.SettingChanged += Handler;
        row.Green.SettingChanged += Handler;
        row.Blue.SettingChanged += Handler;
    }
}
