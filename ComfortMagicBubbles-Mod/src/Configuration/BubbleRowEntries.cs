// BubbleRowEntries.cs - The config entries of one colour row: "Default color" (game colour, priority 1), the ...

using BepInEx.Configuration;
using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using KydlCore.Common;

namespace ComfortMagicBubbles.Configuration;

/// <summary>
///     The config entries of one colour row: "Default color" (game colour, priority 1), the picked Red / Green / Blue
///     (0-255) and "Hex" (the same colour as #RRGGBB; user 2026-11-16: every colour setting has a hex box in the F1
///     menu, synced both ways with the three numbers).
/// </summary>
internal sealed class BubbleRowEntries
{
    private const int FourthBelowFirst = 4;
    private const int ThirdBelowFirst = 3;
    private const int SecondBelowFirst = 2;

    internal const string UseGameKey = "Default color",
        RedKey = "Red",
        GreenKey = "Green",
        BlueKey = "Blue",
        HexKey = "Hex";

    internal const int FirstOrder = 1000;

    private bool
        // true while one side is being copied to the other (the change events of the copy are not copied back)
        _syncing;

    /// <summary>
    ///     Binds (or reads the saved values of) the row in <paramref name="section" />; <paramref name="seed" /> is the
    ///     default for a new row.
    /// </summary>
    internal BubbleRowEntries(ConfigFile config, string section, string what, BubbleColorChoice seed)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleRowEntries.BubbleRowEntries", RuleLog.StatusSeconds,
                $"BubbleRowEntries.BubbleRowEntries(config={config}, section={section}, what={what}, seed={seed})");
        }

        var channel = new AcceptableValueRange<int>(BubbleRgb.Min, BubbleRgb.Max);
        // The order in every config menu (user, 2026-11-16): "Default color" first, "Hex" second, then Red / Green /
        // Blue. The F6 hub shows entries in the order they are bound; the F1 Configuration Manager sorts by the Order
        // tag (higher = further up).
        UseGame = config.Bind(section, UseGameKey, seed.UseGameColor, new ConfigDescription(
            $"ON: {what} keeps the game's own bubble colour and the Hex / Red / Green / Blue below are ignored. OFF: " +
            $"the bubble uses the colour below. Default: ON.",
            null, new ConfigurationManagerAttributes { Order = FirstOrder }));
        HexEntry = config.Bind(section, HexKey, seed.Color.ToHex(), new ConfigDescription(
            $"The bubble colour for {what} as #RRGGBB. Type a colour here or change Red / Green / Blue: the other " +
            $"side follows at once. Used only while 'Default color' is OFF.",
            null, new ConfigurationManagerAttributes { Order = FirstOrder - 1 }));
        Red = config.Bind(section, RedKey, seed.Color.R,
            new ConfigDescription(
                $"Red part (0-255) of the bubble colour for {what}. Used only while 'Default color' is OFF.", channel,
                new ConfigurationManagerAttributes { Order = FirstOrder - SecondBelowFirst }));
        Green = config.Bind(section, GreenKey, seed.Color.G,
            new ConfigDescription(
                $"Green part (0-255) of the bubble colour for {what}. Used only while 'Default color' is OFF.", channel,
                new ConfigurationManagerAttributes { Order = FirstOrder - ThirdBelowFirst }));
        Blue = config.Bind(section, BlueKey, seed.Color.B,
            new ConfigDescription(
                $"Blue part (0-255) of the bubble colour for {what}. Used only while 'Default color' is OFF.", channel,
                new ConfigurationManagerAttributes { Order = FirstOrder - FourthBelowFirst }));

        // Red / Green / Blue are the saved truth: a Hex left over from an older edit of the file is rewritten from them
        SyncHexFromChannels();
        HexEntry.SettingChanged += (s, e) => SyncChannelsFromHex();
        Red.SettingChanged += (s, e) => SyncHexFromChannels();
        Green.SettingChanged += (s, e) => SyncHexFromChannels();
        Blue.SettingChanged += (s, e) => SyncHexFromChannels();
    }

    internal ConfigEntry<bool> UseGame { get; }
    internal ConfigEntry<int> Red { get; }
    internal ConfigEntry<int> Green { get; }
    internal ConfigEntry<int> Blue { get; }
    internal ConfigEntry<string> HexEntry { get; }

    /// <summary>The picked colour as "#RRGGBB".</summary>
    internal string Hex => new BubbleRgb(Red.Value, Green.Value, Blue.Value).ToHex();

    /// <summary>
    ///     Writes the Hex entry from Red / Green / Blue. Expected outcome: Hex entry equals the colour of the three
    ///     numbers.
    /// </summary>
    internal bool SyncHexFromChannels()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleRowEntries.SyncHexFromChannels", RuleLog.StatusSeconds,
                $"BubbleRowEntries.SyncHexFromChannels: syncing={_syncing}");
        }

        if (_syncing)
        {
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleRowEntries.SyncHexFromChannels:59", RuleLog.StatusSeconds,
                        $"BubbleRowEntries.SyncHexFromChannels: returns false (line 100) - already syncing={_syncing}");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("BubbleRowEntries.SyncHexFromChannels:103", RuleLog.StatusSeconds,
                            $"BubbleRowEntries.SyncHexFromChannels: returns false (line 103) - syncing={_syncing}");
                    }

                    return false;
                }
            }
        }

        _syncing = true;
        try
        {
            if (HexEntry.Value != Hex)
            {
                HexEntry.Value = Hex;
            }
        }
        finally
        {
            _syncing = false;
        }

        {
            bool syncHexFromChannels = HexEntry.Value == Hex;
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleRowEntries.SyncHexFromChannels:75", RuleLog.StatusSeconds,
                    $"BubbleRowEntries.SyncHexFromChannels: returns {syncHexFromChannels} (line 125)");
            }

            {
                bool syncHexFromChannelsResult = syncHexFromChannels;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleRowEntries.SyncHexFromChannels:128", RuleLog.StatusSeconds,
                        $"BubbleRowEntries.SyncHexFromChannels: returns {syncHexFromChannelsResult} (line 128)");
                }

                return syncHexFromChannelsResult;
            }
        }
    }

    /// <summary>
    ///     Writes Red / Green / Blue from the Hex entry; text that is not a colour is put back to the colour of the
    ///     three numbers. Expected outcome: true when the text was a colour.
    /// </summary>
    internal bool SyncChannelsFromHex()
    {
        if (_syncing)
        {
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleRowEntries.SyncChannelsFromHex:83", RuleLog.StatusSeconds,
                        $"BubbleRowEntries.SyncChannelsFromHex: returns false (line 144) - already syncing={_syncing}");
                }

                {
                    if (RuleLog.IsOn())
                    {
                        ModLog.Every("BubbleRowEntries.SyncChannelsFromHex:147", RuleLog.StatusSeconds,
                            $"BubbleRowEntries.SyncChannelsFromHex: returns false (line 147) - syncing={_syncing}");
                    }

                    return false;
                }
            }
        }

        _syncing = true;
        try
        {
            bool ok = BubbleRgb.TryParseHex(HexEntry.Value, out BubbleRgb rgb);
            if (ok)
            {
                Red.Value = rgb.R;
                Green.Value = rgb.G;
                Blue.Value = rgb.B;
            }

            HexEntry.Value = Hex; // normalised (#RRGGBB upper case), or the old colour when the text was refused
            ModLog.Verbose(
                $"BubbleRowEntries: Hex typed in [{Red.Definition.Section}] - " +
                $"{(ok ? "row is now " + Hex : "not a #RRGGBB colour, row left at " + Hex)}");
            {
                bool syncChannelsFromHex = ok;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleRowEntries.SyncChannelsFromHex:166", RuleLog.StatusSeconds,
                        $"BubbleRowEntries.SyncChannelsFromHex: returns {syncChannelsFromHex} (line 166)");
                }

                return syncChannelsFromHex;
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    /// <summary>
    ///     Sets the picked colour from "#RRGGBB" (the hub's colour editor). Expected outcome: true when the text was a
    ///     colour.
    /// </summary>
    internal bool SetHex(string hex)
    {
        bool parsed = BubbleRgb.TryParseHex(hex, out BubbleRgb rgb);
        if (parsed)
        {
            Red.Value = rgb.R;
            Green.Value = rgb.G;
            Blue.Value = rgb.B;
        }

        ModLog.Verbose(
            $"BubbleRowEntries: SetHex('{hex}') in [{Red.Definition.Section}] - " +
            $"{(parsed ? "set, row is now " + Hex : "not a #RRGGBB colour, row left at " + Hex)}");
        {
            bool setHex = parsed && Hex == rgb.ToHex();
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubbleRowEntries.SetHex: returns {setHex} (line 191)");
            }

            return setHex;
        }
    }

    /// <summary>The row as the domain sees it.</summary>
    internal BubbleColorChoice Read()
    {
        {
            var read = new BubbleColorChoice(UseGame.Value, new BubbleRgb(Red.Value, Green.Value, Blue.Value));
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleRowEntries.Read:198", RuleLog.StatusSeconds,
                    $"BubbleRowEntries.Read: returns {read} (line 198)");
            }

            return read;
        }
    }
}
