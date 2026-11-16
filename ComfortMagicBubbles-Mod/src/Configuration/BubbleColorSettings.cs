using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using KydlCore.Common;
using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.Configuration;

/// <summary>
/// The player's colour settings (D-007, D-008, D-009): one section per bubble kind and target, plus one section per other player, bound to
/// BepInEx entries. The entries are the saved truth; a <see cref="BubbleColorBook"/> per kind mirrors them so the pure rules decide. Every entry
/// change re-reads its row, so the config file, Configuration Manager and the F6 hub stay in sync live.
/// </summary>
internal sealed class BubbleColorSettings
{
    const string PlayerPrefix = " - Player: ";
    static readonly BubbleKind[] Kinds = { BubbleKind.StaffShield, BubbleKind.FrostOrbs, BubbleKind.GoblinShield };

    readonly ConfigFile _config;
    readonly Dictionary<BubbleKind, BubbleColorBook> _books = new Dictionary<BubbleKind, BubbleColorBook>();
    readonly Dictionary<string, BubbleRowEntries> _players = new Dictionary<string, BubbleRowEntries>(StringComparer.Ordinal);
    readonly Dictionary<BubbleKind, Dictionary<BubbleTarget, BubbleRowEntries>> _rows = new Dictionary<BubbleKind, Dictionary<BubbleTarget, BubbleRowEntries>>();

    internal BubbleColorSettings(ConfigFile config)
    {
        _config = config;
    }

    /// <summary>
    /// Binds every fixed row and restores the player rows saved in the config file. <paramref name="beforeRows"/> runs per kind right before its
    /// rows are bound (the feature binds the kind's Appearance section there, so a kind's sections follow each other in the config menus).
    /// Expected outcome: every kind has its book and its fixed rows.
    /// </summary>
    internal bool Bind(Action<BubbleKind> beforeRows = null)
    {
        foreach (var kind in Kinds)
        {
            beforeRows?.Invoke(kind);
            _books[kind] = new BubbleColorBook();
            _rows[kind] = new Dictionary<BubbleTarget, BubbleRowEntries>();
            foreach (var target in TargetsOf(kind)) BindFixedRow(kind, target);
        }
        RestoreSavedPlayers();
        ModLog.Verbose($"BubbleColorSettings: bound {_rows.Count} kind(s), restored {_players.Count} player row(s)");
        return _books.Count == Kinds.Length && _rows.Count == Kinds.Length;
    }

    /// <summary>The row that applies to a bubble. Expected outcome: the row of the kind's book (game colour when the kind is unknown).</summary>
    internal BubbleColorChoice Resolve(BubbleKind kind, BubbleTarget target, string playerName) =>
        _books.TryGetValue(kind, out var book) ? book.Resolve(target, playerName) : BubbleColorChoice.GameDefault;

    /// <summary>
    /// Makes sure another player has a row for this kind (D-009: first seen = "Other players" colour, "Default color" ON).
    /// Expected outcome: true when the row was added now.
    /// </summary>
    internal bool EnsurePlayer(BubbleKind kind, string playerName)
    {
        var added = _books.TryGetValue(kind, out var book) && book.EnsurePlayer(playerName);
        if (added)
        {
            BindPlayerRow(kind, playerName, book.GetPlayer(playerName));
            ModLog.Decision("bubble player row", "added", $"{kind}, player '{playerName}', seeded from the Other players row");
        }

        return added && _players.ContainsKey(PlayerKey(kind, playerName));
    }

    /// <summary>The colour rows of a kind for the hub: the fixed targets, then every known player. Expected outcome: label + entries per row.</summary>
    internal IList<KeyValuePair<string, BubbleRowEntries>> RowsOf(BubbleKind kind)
    {
        var rows = new List<KeyValuePair<string, BubbleRowEntries>>();
        if (!_books.TryGetValue(kind, out var book)) return rows;
        foreach (var target in TargetsOf(kind))
            if (_rows[kind].TryGetValue(target, out var fixedRow)) rows.Add(new KeyValuePair<string, BubbleRowEntries>(TargetLabel(target), fixedRow));
        foreach (var name in book.PlayerNames)
            if (_players.TryGetValue(PlayerKey(kind, name), out var playerRow)) rows.Add(new KeyValuePair<string, BubbleRowEntries>("Player: " + name, playerRow));
        return rows;
    }

    static IEnumerable<BubbleTarget> TargetsOf(BubbleKind kind)
    {
        // The Goblin Shaman shield is cast by a creature: one row, no Yourself / Other players / Tamed animals (user, 2026-11-16).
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
    static string PlayerKey(BubbleKind kind, string playerName) => $"{kind}|{playerName}";

    static string KindLabel(BubbleKind kind) => BubbleLabels.Kind(kind);

    static string TargetLabel(BubbleTarget target) => BubbleLabels.Target(target);

    /// <summary>A section name must not hold = \n \t " ' [ ]; those characters of a player name become '_'.</summary>
    static string SafeName(string name)
    {
        var chars = name.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
            if ("=\n\t\"'[]".IndexOf(chars[i]) >= 0) chars[i] = '_';
        return new string(chars);
    }

    void BindFixedRow(BubbleKind kind, BubbleTarget target)
    {
        var what = $"{TargetLabel(target)} ({KindLabel(kind)} bubble)";
        var row = new BubbleRowEntries(_config, $"{KindLabel(kind)} - {TargetLabel(target)}", what, BubbleColorChoice.GameDefault);
        _rows[kind][target] = row;
        _books[kind].SetRow(target, row.Read());
        Watch(row, () => _books[kind].SetRow(target, row.Read()));
    }

    void BindPlayerRow(BubbleKind kind, string playerName, BubbleColorChoice seed)
    {
        var what = $"player {playerName} ({KindLabel(kind)} bubble)";
        var row = new BubbleRowEntries(_config, $"{KindLabel(kind)}{PlayerPrefix}{SafeName(playerName)}", what, seed);
        _players[PlayerKey(kind, playerName)] = row;
        _books[kind].SetPlayer(playerName, row.Read());
        Watch(row, () => _books[kind].SetPlayer(playerName, row.Read()));
    }

    /// <summary>Re-creates the rows of players saved in an earlier session: BepInEx keeps unbound sections out of reach, so the file's headers are read.</summary>
    void RestoreSavedPlayers()
    {
        foreach (var section in SavedSections())
        {
            foreach (var kind in Kinds)
            {
                var prefix = KindLabel(kind) + PlayerPrefix;
                if (BubbleRules.HasOneRow(kind) || !section.StartsWith(prefix, StringComparison.Ordinal)) continue;
                var name = section.Substring(prefix.Length);
                if (_books[kind].EnsurePlayer(name)) BindPlayerRow(kind, name, BubbleColorChoice.GameDefault);
            }
        }
    }

    IEnumerable<string> SavedSections()
    {
        var sections = new List<string>();
        try
        {
            if (!File.Exists(_config.ConfigFilePath)) return sections;
            foreach (var line in File.ReadAllLines(_config.ConfigFilePath))
            {
                var text = line.Trim();
                // a header written by version 1.0.0 carries the old kind name: the player's row is restored under today's name
                if (text.Length > 2 && text[0] == '[' && text[text.Length - 1] == ']') sections.Add(BubbleSections.Migrate(text.Substring(1, text.Length - 2)));
            }
        }
        catch (IOException e)
        {
            ModLog.Warn($"BubbleColorSettings: reading the section headers of '{Path.GetFileName(_config.ConfigFilePath)}' failed - {e.GetType().FullName}: {e.Message}. " +
                $"Player rows of earlier sessions are not restored now ({sections.Count} header(s) read); a player's row comes back when the player is seen again.");
        }
        catch (UnauthorizedAccessException e)
        {
            ModLog.Warn($"BubbleColorSettings: no read access to '{Path.GetFileName(_config.ConfigFilePath)}' - {e.GetType().FullName}: {e.Message}. " +
                "Player rows of earlier sessions are not restored now; check that the config file is not read-protected.");
        }

        return sections;
    }

    /// <summary>Raised after a colour row changed AND the colour book took the new value (so a restyle sees the new colour).</summary>
    internal event Action Changed;

    void Watch(BubbleRowEntries row, Action reread)
    {
        void Handler(object sender, EventArgs e)
        {
            reread();
            Changed?.Invoke();
        }
        row.UseGame.SettingChanged += Handler;
        row.Red.SettingChanged += Handler;
        row.Green.SettingChanged += Handler;
        row.Blue.SettingChanged += Handler;
    }
}
