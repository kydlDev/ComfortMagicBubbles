using BepInEx.Configuration;
using KydlCore.Common;
using ComfortMagicBubbles.Features.Bubbles.Domain;

namespace ComfortMagicBubbles.Configuration;

/// <summary>The four config entries of one colour row: "Default color" (game colour, priority 1) and the picked Red / Green / Blue (0-255).</summary>
internal sealed class BubbleRowEntries
{
    internal const string UseGameKey = "Default color", RedKey = "Red", GreenKey = "Green", BlueKey = "Blue";

    internal ConfigEntry<bool> UseGame { get; }
    internal ConfigEntry<int> Red { get; }
    internal ConfigEntry<int> Green { get; }
    internal ConfigEntry<int> Blue { get; }

    /// <summary>Binds (or reads the saved values of) the row in <paramref name="section"/>; <paramref name="seed"/> is the default for a new row.</summary>
    internal BubbleRowEntries(ConfigFile config, string section, string what, BubbleColorChoice seed)
    {
        var channel = new AcceptableValueRange<int>(BubbleRgb.Min, BubbleRgb.Max);
        UseGame = config.Bind(section, UseGameKey, seed.UseGameColor,
            $"ON: {what} keeps the game's own bubble colour and the Red / Green / Blue below are ignored. OFF: the bubble uses the colour below. Default: ON.");
        Red = config.Bind(section, RedKey, seed.Color.R,
            new ConfigDescription($"Red part (0-255) of the bubble colour for {what}. Used only while 'Default color' is OFF.", channel));
        Green = config.Bind(section, GreenKey, seed.Color.G,
            new ConfigDescription($"Green part (0-255) of the bubble colour for {what}. Used only while 'Default color' is OFF.", channel));
        Blue = config.Bind(section, BlueKey, seed.Color.B,
            new ConfigDescription($"Blue part (0-255) of the bubble colour for {what}. Used only while 'Default color' is OFF.", channel));
    }

    /// <summary>The picked colour as "#RRGGBB".</summary>
    internal string Hex => new BubbleRgb(Red.Value, Green.Value, Blue.Value).ToHex();

    /// <summary>Sets the picked colour from "#RRGGBB" (the hub's colour editor). Expected outcome: true when the text was a colour.</summary>
    internal bool SetHex(string hex)
    {
        var parsed = BubbleRgb.TryParseHex(hex, out var rgb);
        if (parsed)
        {
            Red.Value = rgb.R;
            Green.Value = rgb.G;
            Blue.Value = rgb.B;
        }

        ModLog.Verbose($"BubbleRowEntries: SetHex('{hex}') in [{Red.Definition.Section}] - {(parsed ? "set, row is now " + Hex : "not a #RRGGBB colour, row left at " + Hex)}");
        return parsed && Hex == rgb.ToHex();
    }

    /// <summary>The row as the domain sees it.</summary>
    internal BubbleColorChoice Read() => new BubbleColorChoice(UseGame.Value, new BubbleRgb(Red.Value, Green.Value, Blue.Value));
}
