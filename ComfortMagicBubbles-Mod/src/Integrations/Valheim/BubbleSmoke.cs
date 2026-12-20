// BubbleSmoke.cs - The smoke particles of one bubble (D-016; only the Goblin Shaman shield shows any): ...

using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Integrations.Valheim;

/// <summary>
///     The smoke particles of one bubble (D-016; only the Goblin Shaman shield shows any): new particles take the
///     bubble's colour and fade with the Opacity setting. Remembers the game's own start colour once and always starts
///     from it. Particles already in the air keep the colour they were born with and are gone after their lifetime, so
///     a change shows within a moment, not in the same frame.
/// </summary>
internal sealed class BubbleSmoke
{
    /// <summary>Where a start colour that varies (two colours / a gradient) is read: its middle.</summary>
    private const float MiddleOfRange = 0.5f;

    private readonly ParticleSystem.MinMaxGradient[] _gameColors;

    private readonly ParticleSystem[] _systems;

    /// <summary>
    ///     Reads the game's own start colour of every particle system under the bubble (inactive ones too).
    /// </summary>
    internal BubbleSmoke(GameObject bubble)
    {
        _systems = bubble.GetComponentsInChildren<ParticleSystem>(true);
        _gameColors = new ParticleSystem.MinMaxGradient[_systems.Length];
        for (int i = 0; i < _systems.Length; i++)
        {
            _gameColors[i] = _systems[i].main.startColor;
            ModLog.Verbose(
                $"BubbleSmoke: '{bubble.name}' particles '{_systems[i].name}': game start " +
                $"colour {StartColour(_systems[i])} (mode {_gameColors[i].mode}), " +
                $"active {_systems[i].gameObject.activeInHierarchy}");
        }
    }

    /// <summary>How many particle systems the bubble has.</summary>
    internal int Count => _systems.Length;

    /// <summary>
    ///     The start colour new particles of a system get right now (the middle of the range when it varies).
    /// </summary>
    internal static Color StartColour(ParticleSystem system)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSmoke.StartColour", RuleLog.StatusSeconds, $"BubbleSmoke.StartColour(system={system})");
        }

        {
            Color evaluate = system.main.startColor.Evaluate(MiddleOfRange);
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSmoke.StartColour:49", RuleLog.StatusSeconds,
                    $"BubbleSmoke.StartColour: returns {evaluate} (line 49)");
            }

            return evaluate;
        }
    }

    /// <summary>
    ///     Gives new particles the colour (the picked one, or the game's own) at the opacity of the look. Expected
    ///     outcome: the number of particle systems written (systems the game destroyed meanwhile are skipped).
    /// </summary>
    internal int Apply(bool recolour, Color colour, BubbleLook look)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSmoke.Apply", RuleLog.StatusSeconds,
                $"BubbleSmoke.Apply(recolour={recolour}, colour={colour}, look={look})");
        }

        int written = 0;
        for (int i = 0; i < _systems.Length; i++)
        {
            if (_systems[i] != null)
            {
                ParticleSystem.MainModule main = _systems[i].main;
                main.startColor = Tinted(_gameColors[i], recolour, colour, look);
                written++;
            }
        }

        {
            int apply = written;
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSmoke.Apply:79", RuleLog.StatusSeconds,
                    $"BubbleSmoke.Apply: returns {apply} (line 79)");
            }

            {
                int applyResult = apply;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("BubbleSmoke.Apply:82", RuleLog.StatusSeconds,
                        $"BubbleSmoke.Apply: returns {applyResult} (line 82)");
                }

                return applyResult;
            }
        }
    }

    /// <summary>
    ///     The start colour for the settings. With the game's colour at full opacity it is the game's own value,
    ///     untouched
    ///     (also a varying one);
    ///     otherwise one colour: the picked colour (or the middle of the game's range) with the game's alpha scaled by
    ///     the opacity.
    /// </summary>
    private static ParticleSystem.MinMaxGradient Tinted(ParticleSystem.MinMaxGradient game, bool recolour, Color colour,
        BubbleLook look)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("BubbleSmoke.Tinted", RuleLog.StatusSeconds,
                $"BubbleSmoke.Tinted(game={game}, recolour={recolour}, colour={colour}, look={look})");
        }

        Color gameColour = game.Evaluate(MiddleOfRange);
        Color tinted = recolour ? colour : gameColour;
        tinted.a = look.ScaleAlpha(gameColour.a);
        {
            ParticleSystem.MinMaxGradient tintedResult =
                !recolour && look.IsGameOpacity ? game : new ParticleSystem.MinMaxGradient(tinted);
            if (RuleLog.IsOn())
            {
                ModLog.Every("BubbleSmoke.Tinted:110", RuleLog.StatusSeconds,
                    $"BubbleSmoke.Tinted: returns {tintedResult} (line 110)");
            }

            return tintedResult;
        }
    }
}
