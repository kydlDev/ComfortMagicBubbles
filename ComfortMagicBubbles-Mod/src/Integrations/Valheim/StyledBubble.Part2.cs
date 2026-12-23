// StyledBubble.Part2.cs - more members of StyledBubble (class split: no class over 500 lines)

using System.Collections.Generic;
using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Features.Bubbles.Infrastructure;
using ComfortMagicBubbles.Integrations.Unity;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Integrations.Valheim;

internal sealed partial class StyledBubble
{
    /// Writes the pattern or the game's look; gives the colour that light and smoke follow.
    private void WriteSurface(BubbleLook shown, out bool lightsRecolour, out Color lightsColour)
    {
        lightsRecolour = _recolour;
        lightsColour = _colour;
        if (_patternShown)
        {
            WritePattern(shown);
            if (!_recolour && !shown.Pattern.IsGame)
            {
                // The pattern's own colour also tints the bubble's light and smoke while the player keeps the game
                // colour.
                lightsRecolour = true;
                lightsColour = ToColor(BubblePatterns.Info(shown.Pattern.Pattern).Colour);
            }
        }
        else
        {
            GlassLevel = 0;
            ShowMaterial(_material);
            WriteGameLook(shown);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.WriteSurface", RuleLog.StatusSeconds,
                $"StyledBubble.WriteSurface: shown={shown}, pattern {_patternShown}, lights recolour {lightsRecolour}");
        }
    }

    /// <summary>
    ///     Writes the game's own look (its colour, tint, refraction and shine, with the opacity setting) into the
    ///     game's material.
    /// </summary>
    private void WriteGameLook(BubbleLook shown)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.WriteGameLook", RuleLog.StatusSeconds,
                $"StyledBubble.WriteGameLook(shown={shown})");
        }

        Write(ColorId, _gameColor, shown);
        Write(TintId, _gameTint, shown);
        if (_material.HasProperty(RefractionId))
        {
            _material.SetFloat(RefractionId, shown.DistortionFree ? 0f : _gameRefraction);
        }

        // The game's material is only shown at Reflection 100 % (below it the clear glass takes over): its own shine,
        // untouched.
        if (_material.HasProperty(MetallicId))
        {
            _material.SetFloat(MetallicId, _gameMetallic);
        }

        if (_material.HasProperty(GlossinessId))
        {
            _material.SetFloat(GlossinessId, _gameGlossiness);
        }
    }

    /// <summary>
    ///     The glass guard (user, 2026-11-30): while the clear glass is shown, measures on screen how much whiter it
    ///     looks than the game's own bubble in the same scene (the game's look is rendered off-screen for one shot,
    ///     then the glass is put back) and lowers its glow when that is too much (<see cref="GlassGlowGuard" />).
    ///     Skipped for the preview, for a colour the player chose (the game's look is no fair reference then) and while
    ///     another bubble was checked a moment ago.
    /// </summary>
    private void WatchGlass()
    {
        float now = Time.unscaledTime;
        Camera camera = Camera.main;
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.WatchGlass", RuleLog.StatusSeconds,
                $"StyledBubble.WatchGlass: now={now}, glass level {GlassLevel}, camera {camera != null}");
        }

        if (GlassCheckDue(now, camera))
        {
            _nextGuard = now + GlassGlowGuard.SlowSeconds;
            DelayAnyGlassCheck(now + GlassCheckDelay);
            if (TryMeasureGlass(camera, out float glass, out float game))
            {
                ApplyGlassLevel(now, glass, game);
            }
        }
    }

    /// This bubble is the mod's own (not a preview, not recoloured) and shows the clear-glass pattern.
    private bool OwnClearGlassShown()
    {
        bool own = !IsPreview && !_recolour && _sphere != null;
        bool glassShown = _patternShown && _look.UsesClearGlass && _patternMaterial != null;
        bool shown = own && glassShown;
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.OwnClearGlassShown", RuleLog.StatusSeconds,
                $"StyledBubble.OwnClearGlassShown: own {own}, glass shown {glassShown}, returns {shown}");
        }

        return shown;
    }

    /// The glass check is wanted now (applicable and neither this bubble nor any other was checked a moment ago).
    private bool GlassCheckDue(float now, Camera camera)
    {
        bool applicable = camera != null && OwnClearGlassShown();
        bool due = applicable && now >= _nextGuard && now >= _nextGuardAny;
        if (!due && RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.WatchGlass:skip", LogSeconds,
                $"StyledBubble.WatchGlass: nothing to check (applicable {applicable}, next check in " +
                $"{_nextGuard - now:0.0} s, any bubble in {_nextGuardAny - now:0.0} s)");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.GlassCheckDue", RuleLog.StatusSeconds,
                $"StyledBubble.GlassCheckDue: now={now}, returns {due}");
        }

        return due;
    }

    /// No other bubble is checked before this time.
    private static void DelayAnyGlassCheck(float until)
    {
        _nextGuardAny = until;
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.DelayAnyGlassCheck", RuleLog.StatusSeconds,
                $"StyledBubble.DelayAnyGlassCheck: until={until}");
        }
    }

    /// Measures the glass and the game's look on screen; false when one could not be measured.
    private bool TryMeasureGlass(Camera camera, out float glass, out float game)
    {
        game = 0f;
        bool measured = BubbleScreenMeter.Measure(camera, _sphere, GuardShotWidth, out glass, out _,
            out string whyGlass, out _);
        if (measured)
        {
            measured = MeasureGameLook(camera, out game);
        }
        else
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("StyledBubble.WatchGlass:glass", LogSeconds,
                    $"StyledBubble.WatchGlass: the glass could not be measured ({whyGlass})");
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.TryMeasureGlass", RuleLog.StatusSeconds,
                $"StyledBubble.TryMeasureGlass: glass={glass}, game={game}, returns {measured}");
        }

        return measured;
    }

    /// The game's look is rendered for one shot, then the glass is put back.
    private bool MeasureGameLook(Camera camera, out float game)
    {
        BubbleLook shown = _look.WithFade(Fade);
        bool measured;
        string whyGame;
        game = 0f;
        ShowMaterial(_material);
        try
        {
            WriteGameLook(shown);
            measured = BubbleScreenMeter.Measure(camera, _sphere, GuardShotWidth, out game, out _, out whyGame, out _);
        }
        finally
        {
            ShowMaterial(_patternMaterial);
        }

        if (RuleLog.IsOn() && !measured)
        {
            ModLog.Every("StyledBubble.WatchGlass:game", LogSeconds,
                $"StyledBubble.WatchGlass: the game's look could not be measured ({whyGame})");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.MeasureGameLook", RuleLog.StatusSeconds,
                $"StyledBubble.MeasureGameLook: game={game}, returns {measured}");
        }

        return measured;
    }

    /// Lowers or raises the glass glow by what the measured rise says and schedules the next check.
    private void ApplyGlassLevel(float now, float glass, float game)
    {
        float rise = glass - game;
        int level = GlassGlowGuard.NextLevel(rise, GlassLevel);
        _nextGuard = now + GlassGlowGuard.CheckSeconds(rise, level);
        if (level == GlassLevel)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("StyledBubble.WatchGlass:same", LogSeconds,
                    $"StyledBubble.WatchGlass: rise {rise:+0.000;-0.000} (glass {glass:0.000}, game {game:0.000}) " +
                    $"keeps level {GlassLevel}");
            }
        }
        else
        {
            ModLog.Info(
                $"StyledBubble: '{name}' ({Kind}) clear glass {rise:+0.000;-0.000} whiter than the game's bubble " +
                $"(early {GlassGlowGuard.Early:0.000}, limit {GlassGlowGuard.Limit:0.000}) - glow " +
                $"{GlassGlowGuard.GlowOf(GlassLevel):0.00} -> {GlassGlowGuard.GlowOf(level):0.00}");
            GlassLevel = level;
            _patternMaterial.SetFloat(GlassGlowId, GlassGlowGuard.GlowOf(level));
        }
    }

    /// <summary>
    ///     Draws the chosen pattern with the player's settings (D-028): the colour is the colour row (or the pattern's
    ///     own colour), opacity and the auto-fade are folded into the shader's opacity, reflection scales the shader's
    ///     reflection, distortion-free switches the refraction off.
    /// </summary>
    private void WritePattern(BubbleLook shown)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.WritePattern", RuleLog.StatusSeconds,
                $"StyledBubble.WritePattern(shown={shown})");
        }

        if (_patternMaterial == null)
        {
            _patternMaterial = new Material(PatternShader.Shader) { name = "CMB pattern " + name };
        }

        BubblePatternSettings settings = shown.Pattern;
        BubblePatternInfo info = BubblePatterns.Info(settings.Pattern);
        bool glass = shown.UsesClearGlass;
        // Clear glass keeps what the game's bubble had: its colour (or the player's colour row) and its opacity (x the
        // Opacity setting).
        Color own = glass
            ? new Color(_gameColor.r, _gameColor.g, _gameColor.b)
            : ToColor(info.Colour);
        Color colour = _recolour ? _colour : own;
        _patternMaterial.SetFloat(PatternId, glass ? BubblePatterns.GlassShaderId : info.ShaderId);
        _patternMaterial.SetColor(ColorId, colour);
        _patternMaterial.SetFloat(OpacityId, PatternOpacity(shown));
        _patternMaterial.SetFloat(StrengthId, settings.StrengthPercent / PercentScale);
        _patternMaterial.SetFloat(SpeedId, settings.SpeedPercent / PercentScale);
        _patternMaterial.SetFloat(DensityId, info.Density * settings.DensityPercent / PercentScale);
        _patternMaterial.SetFloat(ReflectionId, PatternReflection * shown.ReflectionPercent / BubbleLook.MaxReflection);
        _patternMaterial.SetFloat(DistortionId, shown.DistortionFree ? 0f : _gameRefraction);
        _patternMaterial.SetFloat(GlassTintId, GlassTint);
        _patternMaterial.SetFloat(GlassGlowId, GlassGlowGuard.GlowOf(GlassLevel));
        ShowMaterial(_patternMaterial);
    }

    /// <summary>
    ///     The pattern shader's opacity: full for a pattern, the game's own alpha for the clear glass (both x the
    ///     Opacity setting and the auto-fade).
    /// </summary>
    private float PatternOpacity(BubbleLook shown)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.PatternOpacity", RuleLog.StatusSeconds,
                $"StyledBubble.PatternOpacity(shown={shown})");
        }

        float patternOpacity = shown.ScaleAlpha(shown.UsesClearGlass ? _gameColor.a : 1f);
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.PatternOpacity:594", RuleLog.StatusSeconds,
                $"StyledBubble.PatternOpacity: returns {patternOpacity} (line 594)");
        }

        return patternOpacity;
    }

    /// <summary>Puts a material on the Sphere (only when it is not already there).</summary>
    private void ShowMaterial(Material material)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.ShowMaterial", RuleLog.StatusSeconds,
                $"StyledBubble.ShowMaterial(material={material})");
        }

        if (_sphere != null && _sphere.sharedMaterial != material)
        {
            _sphere.sharedMaterial = material;
        }
    }

    private void Write(int propertyId, Color gameValue, BubbleLook shown)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.Write", RuleLog.StatusSeconds,
                $"StyledBubble.Write(propertyId={propertyId}, gameValue={gameValue}, shown={shown})");
        }

        if (!_material.HasProperty(propertyId))
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("StyledBubble.Write:247", RuleLog.StatusSeconds,
                    $"StyledBubble.Write: returns (line 646) - inputs (propertyId={propertyId}, " +
                    $"gameValue={gameValue}, shown={shown})");
            }

            if (RuleLog.IsOn())
            {
                ModLog.Every("StyledBubble.Write:650", RuleLog.StatusSeconds,
                    $"StyledBubble.Write: returns (line 650) - inputs (propertyId={propertyId}, " +
                    $"gameValue={gameValue}, shown={shown})");
            }

            return;
        }

        Color colour = _recolour ? _colour : gameValue;
        colour.a = shown.ScaleAlpha(gameValue.a);
        _material.SetColor(propertyId, colour);
    }
}
