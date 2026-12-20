// StyledBubble.cs - One bubble the mod looks after. Remembers the game's own values once, then (re)applies ...

// kydl:read-only-observer - only reads creatures (name, tamed, position) to style a bubble; never moves, commands or
// spawns one

using System.Collections.Generic;
using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Features.Bubbles.Infrastructure;
using ComfortMagicBubbles.Integrations.Unity;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Integrations.Valheim;

/// <summary>
///     One bubble the mod looks after. Remembers the game's own values once, then (re)applies the settings: the main
///     look (opacity, distortion-free - every bubble, D-011) and the colour extra (only while "Default color" is off,
///     D-008). Called again when a setting changes, so the bubble on screen follows the config / hub live. Every frame
///     it blends towards what the auto-fade rules ask for (D-019) and repaints only while that value moves. With the
///     feature off it restores the game's own values.
/// </summary>
internal sealed class StyledBubble : MonoBehaviour
{
    private const float Number1002 = 100f;
    private const double Number5 = 5d;
    private const float Number0p1 = 0.1f;
    private const float Number255 = 255f;

    private const float Number100 = 100f;

    internal const string SphereName = "Sphere";
    private const string StatusKey = "bubble-auto-fade";
    private const double StatusSeconds = 5d;

    /// <summary>The pattern shader's reflection at 100 % (its default); the Reflection setting scales it.</summary>
    private const float PatternReflection = 0.5f;

    /// <summary>
    ///     The clear glass's tint strength and glow (2026-11-14, photos
    ///     Photos\ComfortMagicBubbles\20261114-0120_glass-variants.jpg and -0127_glass-variants-2.jpg): a strong tint
    ///     (0.85) made the Staff of Shield's pure red a dark red bubble (average colour inside the bubble
    ///     144,106,53 vs the game's 194,159,90);
    ///     an almost clear tint plus a soft glow in the colour matches the game's look (193,162,89, luminance within
    ///     0.01).
    /// </summary>
    private const float GlassTint = 0.05f;

    /// <summary>
    ///     The glass guard (2026-11-30): pixels across of its off-screen shot - small, it runs every second or two.
    /// </summary>
    private const int GuardShotWidth = 240;

    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int TintId = Shader.PropertyToID("_TintColor");
    private static readonly int RefractionId = Shader.PropertyToID("_RefractionIntensity");
    private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
    private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");
    private static readonly int PatternId = Shader.PropertyToID("_Pattern");
    private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
    private static readonly int StrengthId = Shader.PropertyToID("_Strength");
    private static readonly int SpeedId = Shader.PropertyToID("_Speed");
    private static readonly int DensityId = Shader.PropertyToID("_Density");
    private static readonly int ReflectionId = Shader.PropertyToID("_Reflection");
    private static readonly int DistortionId = Shader.PropertyToID("_Distortion");

    private static readonly int GlassTintId = Shader.PropertyToID("_GlassTint");
    private static readonly int GlassGlowId = Shader.PropertyToID("_GlassGlow");

    /// <summary>
    ///     Next time (unscaled seconds) any bubble may run the guard: one check at a time, whatever the number of
    ///     bubbles.
    /// </summary>
    private static float _nextGuardAny;

    private BubbleFadeCauses _causes = BubbleFadeCauses.None;
    private Color _colour = Color.white;

    // The auto-fade: where the blend is now and where it is going.
    private BubbleFade _fadeTarget = BubbleFade.None;
    private Color _gameColor, _gameTint;
    private float _gameRefraction, _gameMetallic, _gameGlossiness;

    private BubbleLights _lights;

    // What the settings asked for at the last Apply (kept so the per-frame blend repaints without asking the settings
    // again).
    private BubbleLook _look = BubbleLook.Game;
    private Material _material;
    private float _nextGuard;
    private Material _patternMaterial;
    private bool _patternShown;
    private bool _recolour;
    private BubbleSmoke _smoke;
    private MeshRenderer _sphere;

    /// <summary>True for the hub's 3D preview bubble (no wearer, not a world object).</summary>
    internal bool IsPreview { get; private set; }

    /// <summary>The bubble kind (set by <see cref="Initialise" />).</summary>
    internal BubbleKind Kind { get; private set; }

    /// <summary>The character the bubble is on (null once that character is gone).</summary>
    internal Character Wearer { get; private set; }

    /// <summary>The auto-fade factors the bubble shows right now (mid-blend values included).</summary>
    internal BubbleFade Fade { get; private set; } = BubbleFade.None;

    /// <summary>Every bubble the mod looks after that is on screen now. Read-only for callers.</summary>
    internal static HashSet<StyledBubble> LiveBubbles { get; } = new();

    /// <summary>
    ///     The glass guard's level (0 = normal glow; see <see cref="GlassGlowGuard" />). Read by the test hooks.
    /// </summary>
    internal int GlassLevel { get; private set; }

    /// <summary>
    ///     Auto-fade (D-019): asks the rules where this bubble should be, moves one blend step towards it and repaints
    ///     only when the value moved. No allocation while nothing changes; the log lines are built only when a rule
    ///     starts or stops, and every few seconds for the status.
    /// </summary>
    private void Update()
    {
        BubblesFeature feature = BubblesFeature.Instance;
        if (_material == null || Wearer == null || feature == null || !feature.Running)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("StyledBubble.Update:260", RuleLog.StatusSeconds,
                    $"StyledBubble.Update: returns (line 121) - when _material == null || _wearer == null || feature " +
                    $"== null || !feature.Running: _material={_material}, _wearer={Wearer}, feature={feature}");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("StyledBubble.Update:125", RuleLog.StatusSeconds,
                        $"StyledBubble.Update: returns (line 125) - _material={_material}, _wearer={Wearer}");
                }

                return;
            }
        }

        BubbleFadeSettings settings = feature.FadeSettings;
        BubbleFadeFacts facts = BubbleSituation.FactsFor(Wearer, settings);
        MeasureCamera(ref facts);
        BubbleFade target = BubbleFadeRules.Target(settings, facts);

        // The log follows the rules that apply, not the factors: the camera rule moves its factor every frame.
        BubbleFadeCauses causes = BubbleFadeRules.Causes(settings, facts);
        if (causes != _causes)
        {
            ModLog.State($"auto-fade rules of '{name}' ({Kind}) on {Wearer.name}", _causes.ToString(),
                causes.ToString(),
                $"target {target}, camera {facts.CameraDistanceMetres:0.0} m from the centre, " +
                $"radius {facts.BubbleRadiusMetres:0.0} m; {BubbleSituation.Describe()}");
            _causes = causes;
        }

        _fadeTarget = target;

        BubbleFade next = BubbleFadeRules.Step(Fade, target, Time.deltaTime, settings.BlendSeconds);
        if (!next.Equals(Fade))
        {
            Fade = next;
            Render();
        }

        WatchGlass();

        if (ModLog.IsDue(StatusKey, StatusSeconds))
        {
            ModLog.Every(StatusKey, StatusSeconds,
                $"StyledBubble: {LiveBubbles.Count} bubble(s) on screen; '{name}' ({Kind}) on {Wearer.name}: " +
                $"auto-fade {Fade} (target {_fadeTarget}); {BubbleSituation.Describe()}");
        }
    }

    private void OnEnable()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StyledBubble.OnEnable: live bubbles before {LiveBubbles.Count}");
        }

        LiveBubbles.Add(this);
    }

    private void OnDisable()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StyledBubble.OnDisable: live bubbles before {LiveBubbles.Count}");
        }

        LiveBubbles.Remove(this);
    }

    /// <summary>
    ///     The Sphere's material is this bubble's own copy (Renderer.material makes one): Unity does not free it with
    ///     the object.
    /// </summary>
    private void OnDestroy()
    {
        if (_material != null)
        {
            ModLog.Verbose(
                $"StyledBubble: '{name}' ({Kind}) is gone - its material copy '{_material.name}' is destroyed");
            Destroy(_material);
        }

        if (_patternMaterial != null)
        {
            Destroy(_patternMaterial);
        }
    }

    /// <summary>
    ///     Reads the game's own values and ties the bubble to its wearer. Expected outcome: true when the bubble has a
    ///     usable sphere material.
    /// </summary>
    internal bool Initialise(BubbleKind kind, Character wearer)
    {
        Kind = kind;
        Wearer = wearer;
        Transform sphere = transform.Find(SphereName);
        MeshRenderer meshRenderer = sphere != null ? sphere.GetComponent<MeshRenderer>() : null;
        if (meshRenderer == null)
        {
            ModLog.Warn(
                $"StyledBubble: '{name}' has no '{SphereName}' MeshRenderer - the game changed the bubble prefab? " +
                $"The bubble is left as the game made it.");
        }
        else
        {
            ReadGameValues(meshRenderer);
        }

        {
            bool initialise = meshRenderer != null && _material != null;
            if (RuleLog.IsOn())
            {
                ModLog.Every("StyledBubble.Initialise:96", RuleLog.StatusSeconds,
                    $"StyledBubble.Initialise: returns {initialise} (line 220)");
            }

            {
                bool initialiseResult = initialise;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("StyledBubble.Initialise:223", RuleLog.StatusSeconds,
                        $"StyledBubble.Initialise: returns {initialiseResult} (line 223)");
                }

                return initialiseResult;
            }
        }
    }

    /// <summary>
    ///     Ties a bubble that is only a PICTURE (the 3D preview of the hub, T-012) to its kind: no wearer, no
    ///     auto-fade, no colour row - the design the settings give (pattern, reflection, opacity, distortion-free).
    ///     Expected outcome: true when the bubble has a usable sphere material.
    /// </summary>
    internal bool InitialisePreview(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StyledBubble.InitialisePreview(kind={kind})");
        }

        IsPreview = true;
        {
            bool initialise = Initialise(kind, null);
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"StyledBubble.InitialisePreview: returns {initialise} (line 244)");
            }

            {
                bool initialisePreview = initialise;
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"StyledBubble.InitialisePreview: returns {initialisePreview} (line 247)");
                }

                return initialisePreview;
            }
        }
    }

    /// <summary>
    ///     Applies the current settings to this bubble. Expected outcome: true when the material holds the configured
    ///     opacity afterwards.
    /// </summary>
    internal bool Apply()
    {
        bool ready = _material != null && (Wearer != null || IsPreview);
        if (!ready)
        {
            ModLog.Verbose(
                $"StyledBubble: '{name}' ({Kind}) not restyled - material {(_material != null ? "ok" : "gone")}, " +
                $"wearer {(Wearer != null ? "ok" : "gone")}");
        }

        {
            bool applyResult = ready && Paint();
            if (RuleLog.IsOn())
            {
                ModLog.Every("StyledBubble.Apply:269", RuleLog.StatusSeconds,
                    $"StyledBubble.Apply: returns {applyResult} (line 269)");
            }

            {
                bool applyValue = applyResult;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("StyledBubble.Apply:272", RuleLog.StatusSeconds,
                        $"StyledBubble.Apply: returns {applyValue} (line 272)");
                }

                return applyValue;
            }
        }
    }

    /// <summary>Re-applies the settings to every bubble on screen.</summary>
    internal static void RestyleAll()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StyledBubble.RestyleAll: {LiveBubbles.Count} live bubble(s)");
        }

        foreach (StyledBubble bubble in new List<StyledBubble>(LiveBubbles))
        {
            if (bubble != null)
            {
                bubble.Apply();
            }
        }
    }

    /// <summary>
    ///     Remembers what the game set, once: restoring and opacity scaling both start from these values.
    /// </summary>
    private void ReadGameValues(MeshRenderer meshRenderer)
    {
        _sphere = meshRenderer;
        _material = meshRenderer.material;
        _gameColor = _material.HasProperty(ColorId) ? _material.GetColor(ColorId) : Color.white;
        _gameTint = _material.HasProperty(TintId) ? _material.GetColor(TintId) : Color.white;
        _gameRefraction = _material.HasProperty(RefractionId) ? _material.GetFloat(RefractionId) : 0f;
        _gameMetallic = _material.HasProperty(MetallicId) ? _material.GetFloat(MetallicId) : 0f;
        _gameGlossiness = _material.HasProperty(GlossinessId) ? _material.GetFloat(GlossinessId) : 0f;
        _lights = new BubbleLights(gameObject);
        _smoke = new BubbleSmoke(gameObject);
        ModLog.Verbose(
            $"StyledBubble: '{name}' ({Kind}) material '{_material.name}' shader '{_material.shader.name}', game " +
            $"colour {_gameColor}, tint {_gameTint}, " +
            $"refraction {_gameRefraction}, metallic {_gameMetallic}, glossiness {_gameGlossiness}, {_lights.Count} " +
            $"light(s), {_smoke.Count} particle system(s)");
    }

    /// <summary>
    ///     Asks the settings what this bubble should look like, remembers the answer and writes it (D-016: the lights
    ///     and the smoke follow). Expected outcome: true when the bubble colour carries the configured opacity.
    /// </summary>
    private bool Paint()
    {
        bool running = FeatureRunning();
        BubbleColorChoice choice = ChooseColour(running);
        _look = running ? BubblesFeature.Instance.LookOf(Kind) : BubbleLook.Game;
        _recolour = running && !choice.UseGameColor;
        _colour = _recolour ? ToColor(choice.Color) : Color.white;
        if (!running)
        {
            // Feature off: the game's own look at once, no fade left over.
            Fade = BubbleFade.None;
            _fadeTarget = BubbleFade.None;
        }

        BubbleLook shown = Render();
        ModLog.Verbose(
            $"StyledBubble: '{name}' ({Kind}) opacity {_look.OpacityPercent}%, " +
            $"distortion-free {_look.DistortionFree}, reflection {_look.ReflectionPercent}%, " +
            $"pattern {_look.Pattern.Pattern} (shown {_patternShown}), " +
            $"colour {(_recolour ? choice.Color.ToHex() : "game")}, " +
            $"auto-fade {Fade}, {_lights.Count} light(s) and {_smoke.Count} particle system(s) follow");
        bool painted = PaintMatches(shown);
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.Paint", RuleLog.StatusSeconds,
                $"StyledBubble.Paint: returns {painted}");
        }

        return painted;
    }

    /// The bubbles feature exists and is switched on.
    private static bool FeatureRunning()
    {
        BubblesFeature feature = BubblesFeature.Instance;
        bool running = feature != null && feature.Running;
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.FeatureRunning", RuleLog.StatusSeconds,
                $"StyledBubble.FeatureRunning: returns {running}");
        }

        return running;
    }

    /// The colour the settings choose for this bubble (the game's own while the feature is off or in the preview).
    private BubbleColorChoice ChooseColour(bool running)
    {
        BubbleColorChoice choice = BubbleColorChoice.GameDefault;
        if (running && !IsPreview)
        {
            choice = BubblesFeature.Instance.Choose(Kind, Target(out string playerName), playerName);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.ChooseColour", RuleLog.StatusSeconds,
                $"StyledBubble.ChooseColour: running={running}, returns {choice}");
        }

        return choice;
    }

    /// The colour of a stored 0-255 colour as a Unity colour.
    private static Color ToColor(BubbleRgb rgb)
    {
        var colour = new Color(rgb.R / Number255, rgb.G / Number255, rgb.B / Number255);
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.ToColor", RuleLog.StatusSeconds,
                $"StyledBubble.ToColor: rgb={rgb}, returns {colour}");
        }

        return colour;
    }

    /// The bubble material (or the pattern material) carries the opacity that was just written.
    private bool PaintMatches(BubbleLook shown)
    {
        bool matches = _patternShown
            ? Mathf.Approximately(_patternMaterial.GetFloat(OpacityId), PatternOpacity(shown))
            : !_material.HasProperty(ColorId) ||
              Mathf.Approximately(_material.GetColor(ColorId).a, shown.ScaleAlpha(_gameColor.a));
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.PaintMatches", RuleLog.StatusSeconds,
                $"StyledBubble.PaintMatches: shown={shown}, returns {matches}");
        }

        return matches;
    }

    /// <summary>
    ///     Writes the remembered look, dimmed by the auto-fade as it is now, into material, lights and smoke. Expected
    ///     outcome: the look written.
    /// </summary>
    private BubbleLook Render()
    {
        BubbleLook shown = _look.WithFade(Fade);
        bool invisible = shown.Pattern.IsInvisible;
        if (invisible)
        {
            shown = shown.Hidden();
        }

        if (_sphere != null)
        {
            _sphere.enabled = !invisible;
        }

        _patternShown = ShowsPattern(shown, invisible);
        WriteSurface(shown, out bool lightsRecolour, out Color lightsColour);
        _lights.Apply(lightsRecolour, lightsColour, shown);
        _smoke.Apply(lightsRecolour, lightsColour, shown);
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.Render", RuleLog.StatusSeconds,
                $"StyledBubble.Render: wearer={(Wearer != null ? Wearer.name : "none")}, sphere={_sphere != null}, " +
                $"returns {shown}");
        }

        return shown;
    }

    /// A pattern, or the clear glass that replaces the game's bubble below 100 % reflection
    /// (BubbleLook.UsesClearGlass), is drawn by the mod's shader.
    private bool ShowsPattern(BubbleLook shown, bool invisible)
    {
        bool wanted = !shown.Pattern.IsGame || shown.UsesClearGlass;
        bool possible = !invisible && PatternShader.Available && _sphere != null;
        bool drawn = wanted && possible;
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.ShowsPattern", RuleLog.StatusSeconds,
                $"StyledBubble.ShowsPattern: invisible={invisible}, returns {drawn}");
        }

        return drawn;
    }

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
            DelayAnyGlassCheck(now + Number0p1);
            if (TryMeasureGlass(camera, out float glass, out float game))
            {
                ApplyGlassLevel(now, glass, game);
            }
        }
    }

    /// The glass check is wanted now (applicable and neither this bubble nor any other was checked a moment ago).
    private bool GlassCheckDue(float now, Camera camera)
    {
        bool own = !IsPreview && !_recolour && _sphere != null;
        bool glassShown = _patternShown && _look.UsesClearGlass && _patternMaterial != null;
        bool applicable = own && glassShown && camera != null;
        bool due = applicable && now >= _nextGuard && now >= _nextGuardAny;
        if (!due && RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.WatchGlass:skip", Number5,
                $"StyledBubble.WatchGlass: nothing to check (applicable {applicable}, next check " +
                $"in {_nextGuard - now:0.0} s, any bubble in {_nextGuardAny - now:0.0} s)");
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
            ModLog.Every("StyledBubble.WatchGlass:glass", Number5,
                $"StyledBubble.WatchGlass: the glass could not be measured ({whyGlass})");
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

        if (!measured)
        {
            ModLog.Every("StyledBubble.WatchGlass:game", Number5,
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
            ModLog.Every("StyledBubble.WatchGlass:same", Number5,
                $"StyledBubble.WatchGlass: rise {rise:+0.000;-0.000} (glass {glass:0.000}, game {game:0.000}) " +
                $"keeps level {GlassLevel}");
        }
        else
        {
            ModLog.Info(
                $"StyledBubble: '{name}' ({Kind}) clear glass {rise:+0.000;-0.000} whiter than the game's bubble " +
                $"(early {GlassGlowGuard.Early:0.000}, limit {GlassGlowGuard.Limit:0.000}) - " +
                $"glow {GlassGlowGuard.GlowOf(GlassLevel):0.00} -> {GlassGlowGuard.GlowOf(level):0.00}");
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
        _patternMaterial.SetFloat(StrengthId, settings.StrengthPercent / Number100);
        _patternMaterial.SetFloat(SpeedId, settings.SpeedPercent / Number1002);
        _patternMaterial.SetFloat(DensityId, info.Density * settings.DensityPercent / Number1002);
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

        {
            float patternOpacity = shown.ScaleAlpha(shown.UsesClearGlass ? _gameColor.a : 1f);
            if (RuleLog.IsOn())
            {
                ModLog.Every("StyledBubble.PatternOpacity:594", RuleLog.StatusSeconds,
                    $"StyledBubble.PatternOpacity: returns {patternOpacity} (line 594)");
            }

            return patternOpacity;
        }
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

    private BubbleTarget Target(out string playerName)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.Target", RuleLog.StatusSeconds,
                $"StyledBubble.Target: wearer={(Wearer != null ? Wearer.name : "none")}");
        }

        var player = Wearer as Player;
        playerName = player != null ? player.GetPlayerName() : null;
        {
            BubbleTarget classify = BubbleRules.Classify(player != null,
                player != null && player == Player.m_localPlayer, Wearer.IsTamed());
            if (RuleLog.IsOn())
            {
                ModLog.Every("StyledBubble.Target:626", RuleLog.StatusSeconds,
                    $"StyledBubble.Target: returns {classify} (line 626)");
            }

            {
                BubbleTarget targetResult = classify;
                if (RuleLog.IsOn())
                {
                    ModLog.Every("StyledBubble.Target:629", RuleLog.StatusSeconds,
                        $"StyledBubble.Target: returns {targetResult} (line 629)");
                }

                return targetResult;
            }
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

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("StyledBubble.Write:650", RuleLog.StatusSeconds,
                        $"StyledBubble.Write: returns (line 650) - inputs (propertyId={propertyId}, " +
                        $"gameValue={gameValue}, shown={shown})");
                }

                return;
            }
        }

        Color colour = _recolour ? _colour : gameValue;
        colour.a = shown.ScaleAlpha(gameValue.a);
        _material.SetColor(propertyId, colour);
    }

    /// <summary>
    ///     Camera rule facts: the distance from the camera to the shell's centre and the shell's radius, both measured
    ///     from the Sphere renderer's world bounds (so a bubble that grows or shrinks is followed). Without a camera or
    ///     sphere the radius stays 0 and the rule does not apply.
    /// </summary>
    private void MeasureCamera(ref BubbleFadeFacts facts)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.MeasureCamera", RuleLog.StatusSeconds,
                $"StyledBubble.MeasureCamera(facts={facts})");
        }

        Camera camera = Camera.main;
        if (_sphere == null || camera == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("StyledBubble.MeasureCamera:299", RuleLog.StatusSeconds,
                    $"StyledBubble.MeasureCamera: returns (line 676) - inputs (facts={facts})");
            }

            {
                if (RuleLog.IsOn())
                {
                    ModLog.Every("StyledBubble.MeasureCamera:679", RuleLog.StatusSeconds,
                        $"StyledBubble.MeasureCamera: returns (line 679) - inputs (facts={facts})");
                }

                return;
            }
        }

        Bounds bounds = _sphere.bounds;
        facts.BubbleRadiusMetres = bounds.extents.x;
        facts.CameraDistanceMetres = Vector3.Distance(camera.transform.position, bounds.center);
    }
}
