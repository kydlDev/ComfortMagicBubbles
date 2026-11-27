using KydlCore.Common;
using UnityEngine;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Integrations.Valheim;

/// <summary>
/// The smoke particles of one bubble (D-016; only the Goblin Shaman shield shows any): new particles take the bubble's colour and fade with the
/// Opacity setting. Remembers the game's own start colour once and always starts from it. Particles already in the air keep the colour they were
/// born with and are gone after their lifetime, so a change shows within a moment, not in the same frame.
/// </summary>
internal sealed class BubbleSmoke
{
    /// <summary>Where a start colour that varies (two colours / a gradient) is read: its middle.</summary>
    const float MiddleOfRange = 0.5f;

    readonly ParticleSystem[] _systems;
    readonly ParticleSystem.MinMaxGradient[] _gameColors;

    /// <summary>Reads the game's own start colour of every particle system under the bubble (inactive ones too).</summary>
    internal BubbleSmoke(GameObject bubble)
    {
        _systems = bubble.GetComponentsInChildren<ParticleSystem>(true);
        _gameColors = new ParticleSystem.MinMaxGradient[_systems.Length];
        for (var i = 0; i < _systems.Length; i++)
        {
            _gameColors[i] = _systems[i].main.startColor;
            ModLog.Verbose($"BubbleSmoke: '{bubble.name}' particles '{_systems[i].name}': game start colour {StartColour(_systems[i])} (mode {_gameColors[i].mode}), " +
                $"active {_systems[i].gameObject.activeInHierarchy}");
        }
    }

    /// <summary>How many particle systems the bubble has.</summary>
    internal int Count => _systems.Length;

    /// <summary>The start colour new particles of a system get right now (the middle of the range when it varies).</summary>
    internal static Color StartColour(ParticleSystem system) => system.main.startColor.Evaluate(MiddleOfRange);

    /// <summary>
    /// Gives new particles the colour (the picked one, or the game's own) at the opacity of the look.
    /// Expected outcome: the number of particle systems written (systems the game destroyed meanwhile are skipped).
    /// </summary>
    internal int Apply(bool recolour, Color colour, BubbleLook look)
    {
        if (RuleLog.IsOn()) ModLog.Every("BubbleSmoke.Apply", 2d, $"BubbleSmoke.Apply(recolour={recolour}, colour={colour}, look={look})");
        var written = 0;
        for (var i = 0; i < _systems.Length; i++)
        {
            if (_systems[i] != null)
            {
                var main = _systems[i].main;
                main.startColor = Tinted(_gameColors[i], recolour, colour, look);
                written++;
            }
        }

        { var returnedAt58 = written; if (RuleLog.IsOn()) ModLog.Every("BubbleSmoke.Apply:58", 2d, $"BubbleSmoke.Apply: returns {returnedAt58} (line 58)"); return returnedAt58; }
    }

    /// <summary>
    /// The start colour for the settings. With the game's colour at full opacity it is the game's own value, untouched (also a varying one);
    /// otherwise one colour: the picked colour (or the middle of the game's range) with the game's alpha scaled by the opacity.
    /// </summary>
    static ParticleSystem.MinMaxGradient Tinted(ParticleSystem.MinMaxGradient game, bool recolour, Color colour, BubbleLook look)
    {
        if (RuleLog.IsOn()) ModLog.Every("BubbleSmoke.Tinted", 2d, $"BubbleSmoke.Tinted(game={game}, recolour={recolour}, colour={colour}, look={look})");
        var gameColour = game.Evaluate(MiddleOfRange);
        var tinted = recolour ? colour : gameColour;
        tinted.a = look.ScaleAlpha(gameColour.a);
        { var returnedAt71 = !recolour && look.IsGameOpacity ? game : new ParticleSystem.MinMaxGradient(tinted); if (RuleLog.IsOn()) ModLog.Every("BubbleSmoke.Tinted:71", 2d, $"BubbleSmoke.Tinted: returns {returnedAt71} (line 71)"); return returnedAt71; }
    }
}
