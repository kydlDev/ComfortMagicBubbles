// kydl:read-only-observer - only reads creatures (name, tamed, position) to style a bubble; never moves, commands or spawns one
using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Features.Bubbles.Infrastructure;
using ComfortMagicBubbles.Integrations.Unity;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Integrations.Valheim;

/// <summary>
/// One bubble the mod looks after. Remembers the game's own values once, then (re)applies the settings: the main look (opacity, distortion-free -
/// every bubble, D-011) and the colour extra (only while "Default color" is off, D-008). Called again when a setting changes, so the bubble on
/// screen follows the config / hub live. Every frame it blends towards what the auto-fade rules ask for (D-019) and repaints only while that
/// value moves. With the feature off it restores the game's own values.
/// </summary>
internal sealed class StyledBubble : MonoBehaviour
{
    internal const string SphereName = "Sphere";
    const string StatusKey = "bubble-auto-fade";
    const double StatusSeconds = 5d;
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int TintId = Shader.PropertyToID("_TintColor");
    static readonly int RefractionId = Shader.PropertyToID("_RefractionIntensity");
    static readonly int MetallicId = Shader.PropertyToID("_Metallic");
    static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");
    static readonly int PatternId = Shader.PropertyToID("_Pattern");
    static readonly int OpacityId = Shader.PropertyToID("_Opacity");
    static readonly int StrengthId = Shader.PropertyToID("_Strength");
    static readonly int SpeedId = Shader.PropertyToID("_Speed");
    static readonly int DensityId = Shader.PropertyToID("_Density");
    static readonly int ReflectionId = Shader.PropertyToID("_Reflection");
    static readonly int DistortionId = Shader.PropertyToID("_Distortion");
    /// <summary>The pattern shader's reflection at 100 % (its default); the Reflection setting scales it.</summary>
    const float PatternReflection = 0.5f;
    static readonly int GlassTintId = Shader.PropertyToID("_GlassTint");
    static readonly int GlassGlowId = Shader.PropertyToID("_GlassGlow");
    /// <summary>
    /// The clear glass's tint strength and glow (2026-11-14, photos Photos\ComfortMagicBubbles\20261114-0120_glass-variants.jpg and -0127_glass-variants-2.jpg):
    /// a strong tint (0.85) made the Staff of Shield's pure red a dark red bubble (average colour inside the bubble 144,106,53 vs the game's 194,159,90);
    /// an almost clear tint plus a soft glow in the colour matches the game's look (193,162,89, luminance within 0.01).
    /// </summary>
    const float GlassTint = 0.05f;
    /// <summary>The glass guard (2026-11-30): pixels across of its off-screen shot - small, it runs every second or two.</summary>
    const int GuardShotWidth = 240;
    /// <summary>Next time (unscaled seconds) any bubble may run the guard: one check at a time, whatever the number of bubbles.</summary>
    static float _nextGuardAny;
    int _glassLevel;
    float _nextGuard;
    static readonly HashSet<StyledBubble> Live = new HashSet<StyledBubble>();

    BubbleKind _kind;
    Character _wearer;
    bool _preview;
    Material _material;
    Material _patternMaterial;
    bool _patternShown;
    Color _gameColor, _gameTint;
    float _gameRefraction, _gameMetallic, _gameGlossiness;
    BubbleLights _lights;
    BubbleSmoke _smoke;

    // What the settings asked for at the last Apply (kept so the per-frame blend repaints without asking the settings again).
    BubbleLook _look = BubbleLook.Game;
    bool _recolour;
    Color _colour = Color.white;

    // The auto-fade: where the blend is now and where it is going.
    BubbleFade _fade = BubbleFade.None;
    BubbleFade _fadeTarget = BubbleFade.None;
    BubbleFadeCauses _causes = BubbleFadeCauses.None;
    MeshRenderer _sphere;

    /// <summary>True for the hub's 3D preview bubble (no wearer, not a world object).</summary>
    internal bool IsPreview => _preview;

    /// <summary>The bubble kind (set by <see cref="Initialise"/>).</summary>
    internal BubbleKind Kind => _kind;

    /// <summary>The character the bubble is on (null once that character is gone).</summary>
    internal Character Wearer => _wearer;

    /// <summary>The auto-fade factors the bubble shows right now (mid-blend values included).</summary>
    internal BubbleFade Fade => _fade;

    /// <summary>Every bubble the mod looks after that is on screen now. Read-only for callers.</summary>
    internal static HashSet<StyledBubble> LiveBubbles => Live;

    /// <summary>Reads the game's own values and ties the bubble to its wearer. Expected outcome: true when the bubble has a usable sphere material.</summary>
    internal bool Initialise(BubbleKind kind, Character wearer)
    {
        _kind = kind;
        _wearer = wearer;
        var sphere = transform.Find(SphereName);
        var meshRenderer = sphere != null ? sphere.GetComponent<MeshRenderer>() : null;
        if (meshRenderer == null)
        {
            ModLog.Warn($"StyledBubble: '{name}' has no '{SphereName}' MeshRenderer - the game changed the bubble prefab? The bubble is left as the game made it.");
        }
        else
        {
            ReadGameValues(meshRenderer);
        }

        { var returnedAt96 = meshRenderer != null && _material != null; if (RuleLog.IsOn()) ModLog.Every("StyledBubble.Initialise:96", 2d, $"StyledBubble.Initialise: returns {returnedAt96} (line 96)"); return returnedAt96; }
    }

    /// <summary>
    /// Ties a bubble that is only a PICTURE (the 3D preview of the hub, T-012) to its kind: no wearer, no auto-fade, no colour row - the design the
    /// settings give (pattern, reflection, opacity, distortion-free). Expected outcome: true when the bubble has a usable sphere material.
    /// </summary>
    internal bool InitialisePreview(BubbleKind kind)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"StyledBubble.InitialisePreview(kind={kind})");
        _preview = true;
        { var returnedAt85 = Initialise(kind, null); if (RuleLog.IsOn()) ModLog.Verbose($"StyledBubble.InitialisePreview: returns {returnedAt85} (line 85)"); return returnedAt85; }
    }

    /// <summary>Applies the current settings to this bubble. Expected outcome: true when the material holds the configured opacity afterwards.</summary>
    internal bool Apply()
    {
        var ready = _material != null && (_wearer != null || _preview);
        if (!ready)
        {
            ModLog.Verbose($"StyledBubble: '{name}' ({_kind}) not restyled - material {(_material != null ? "ok" : "gone")}, wearer {(_wearer != null ? "ok" : "gone")}");
        }

        { var returnedAt108 = ready && Paint(); if (RuleLog.IsOn()) ModLog.Every("StyledBubble.Apply:108", 2d, $"StyledBubble.Apply: returns {returnedAt108} (line 108)"); return returnedAt108; }
    }

    /// <summary>Re-applies the settings to every bubble on screen.</summary>
    internal static void RestyleAll()
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"StyledBubble.RestyleAll: {Live.Count} live bubble(s)");
        foreach (var bubble in new List<StyledBubble>(Live))
            if (bubble != null) bubble.Apply();
    }

    /// <summary>Remembers what the game set, once: restoring and opacity scaling both start from these values.</summary>
    void ReadGameValues(MeshRenderer meshRenderer)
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
        ModLog.Verbose($"StyledBubble: '{name}' ({_kind}) material '{_material.name}' shader '{_material.shader.name}', game colour {_gameColor}, tint {_gameTint}, " +
            $"refraction {_gameRefraction}, metallic {_gameMetallic}, glossiness {_gameGlossiness}, {_lights.Count} light(s), {_smoke.Count} particle system(s)");
    }

    /// <summary>
    /// Asks the settings what this bubble should look like, remembers the answer and writes it (D-016: the lights and the smoke follow).
    /// Expected outcome: true when the bubble colour carries the configured opacity.
    /// </summary>
    bool Paint()
    {
        var feature = BubblesFeature.Instance;
        var running = feature != null && feature.Running;
        var choice = running && !_preview ? feature.Choose(_kind, Target(out var playerName), playerName) : BubbleColorChoice.GameDefault;
        _look = running ? feature.LookOf(_kind) : BubbleLook.Game;
        _recolour = running && !choice.UseGameColor;
        _colour = _recolour ? new Color(choice.Color.R / 255f, choice.Color.G / 255f, choice.Color.B / 255f) : Color.white;
        if (!running)
        {
            // Feature off: the game's own look at once, no fade left over.
            _fade = BubbleFade.None;
            _fadeTarget = BubbleFade.None;
        }

        var shown = Render();
        ModLog.Verbose($"StyledBubble: '{name}' ({_kind}) opacity {_look.OpacityPercent}%, distortion-free {_look.DistortionFree}, reflection {_look.ReflectionPercent}%, pattern {_look.Pattern.Pattern} (shown {_patternShown}), colour {(_recolour ? choice.Color.ToHex() : "game")}, " +
            $"auto-fade {_fade}, {_lights.Count} light(s) and {_smoke.Count} particle system(s) follow");
        if (_patternShown) { var returnedAt157 = Mathf.Approximately(_patternMaterial.GetFloat(OpacityId), PatternOpacity(shown)); if (RuleLog.IsOn()) ModLog.Every("StyledBubble.Paint:157", 2d, $"StyledBubble.Paint: returns {returnedAt157} (line 157)"); return returnedAt157; }
        { var returnedAt158 = !_material.HasProperty(ColorId) || Mathf.Approximately(_material.GetColor(ColorId).a, shown.ScaleAlpha(_gameColor.a)); if (RuleLog.IsOn()) ModLog.Every("StyledBubble.Paint:158", 2d, $"StyledBubble.Paint: returns {returnedAt158} (line 158)"); return returnedAt158; }
    }

    /// <summary>Writes the remembered look, dimmed by the auto-fade as it is now, into material, lights and smoke. Expected outcome: the look written.</summary>
    BubbleLook Render()
    {
        if (RuleLog.IsOn()) ModLog.Every("StyledBubble.Render", 2d, $"StyledBubble.Render: wearer={(_wearer != null ? _wearer.name : "none")}, sphere={(_sphere != null)}");
        var shown = _look.WithFade(_fade);
        var invisible = shown.Pattern.IsInvisible;
        if (invisible) shown = shown.Hidden();
        if (_sphere != null) _sphere.enabled = !invisible;
        // A pattern, or the clear glass that replaces the game's bubble below 100 % reflection (BubbleLook.UsesClearGlass), is drawn by the mod's shader.
        _patternShown = (!shown.Pattern.IsGame || shown.UsesClearGlass) && !invisible && PatternShader.Available && _sphere != null;
        var lightsRecolour = _recolour;
        var lightsColour = _colour;
        if (_patternShown)
        {
            WritePattern(shown);
            if (!_recolour && !shown.Pattern.IsGame)
            {
                // The pattern's own colour also tints the bubble's light and smoke while the player keeps the game colour.
                var own = BubblePatterns.Info(shown.Pattern.Pattern).Colour;
                lightsRecolour = true;
                lightsColour = new Color(own.R / 255f, own.G / 255f, own.B / 255f);
            }
        }
        else
        {
            _glassLevel = 0;
            ShowMaterial(_material);
            WriteGameLook(shown);
        }

        _lights.Apply(lightsRecolour, lightsColour, shown);
        _smoke.Apply(lightsRecolour, lightsColour, shown);
        { var returnedAt197 = shown; if (RuleLog.IsOn()) ModLog.Every("StyledBubble.Render:197", 2d, $"StyledBubble.Render: returns {returnedAt197} (line 197)"); return returnedAt197; }
    }

    /// <summary>Writes the game's own look (its colour, tint, refraction and shine, with the opacity setting) into the game's material.</summary>
    void WriteGameLook(BubbleLook shown)
    {
        if (RuleLog.IsOn()) ModLog.Every("StyledBubble.WriteGameLook", 2d, $"StyledBubble.WriteGameLook(shown={shown})");
        Write(ColorId, _gameColor, shown);
        Write(TintId, _gameTint, shown);
        if (_material.HasProperty(RefractionId)) _material.SetFloat(RefractionId, shown.DistortionFree ? 0f : _gameRefraction);
        // The game's material is only shown at Reflection 100 % (below it the clear glass takes over): its own shine, untouched.
        if (_material.HasProperty(MetallicId)) _material.SetFloat(MetallicId, _gameMetallic);
        if (_material.HasProperty(GlossinessId)) _material.SetFloat(GlossinessId, _gameGlossiness);
    }

    /// <summary>The glass guard's level (0 = normal glow; see <see cref="GlassGlowGuard"/>). Read by the test hooks.</summary>
    internal int GlassLevel => _glassLevel;

    /// <summary>
    /// The glass guard (user, 2026-11-30): while the clear glass is shown, measures on screen how much whiter it looks than the game's own bubble in
    /// the same scene (the game's look is rendered off-screen for one shot, then the glass is put back) and lowers its glow when that is too much
    /// (<see cref="GlassGlowGuard"/>). Skipped for the preview, for a colour the player chose (the game's look is no fair reference then) and while
    /// another bubble was checked a moment ago.
    /// </summary>
    void WatchGlass()
    {
        var now = Time.unscaledTime;
        var camera = Camera.main;
        var applicable = !_preview && !_recolour && _sphere != null && _patternShown && _look.UsesClearGlass && _patternMaterial != null && camera != null;
        if (!applicable || now < _nextGuard || now < _nextGuardAny) { if (RuleLog.IsOn()) ModLog.Every("StyledBubble.WatchGlass:skip", 5d, $"StyledBubble.WatchGlass: nothing to check (applicable {applicable}, next check in {_nextGuard - now:0.0} s, any bubble in {_nextGuardAny - now:0.0} s)"); return; }
        _nextGuard = now + GlassGlowGuard.SlowSeconds;
        _nextGuardAny = now + 0.1f;
        if (!BubbleScreenMeter.Measure(camera, _sphere, GuardShotWidth, out var glass, out _, out var whyGlass, out _)) { if (RuleLog.IsOn()) ModLog.Every("StyledBubble.WatchGlass:glass", 5d, $"StyledBubble.WatchGlass: the glass could not be measured ({whyGlass})"); return; }

        var shown = _look.WithFade(_fade);
        float game;
        bool measured;
        string whyGame;
        ShowMaterial(_material);
        try
        {
            WriteGameLook(shown);
            measured = BubbleScreenMeter.Measure(camera, _sphere, GuardShotWidth, out game, out _, out whyGame, out _);
        }
        finally { ShowMaterial(_patternMaterial); }
        if (!measured) { if (RuleLog.IsOn()) ModLog.Every("StyledBubble.WatchGlass:game", 5d, $"StyledBubble.WatchGlass: the game's look could not be measured ({whyGame})"); return; }

        var rise = glass - game;
        var level = GlassGlowGuard.NextLevel(rise, _glassLevel);
        _nextGuard = now + GlassGlowGuard.CheckSeconds(rise, level);
        if (level == _glassLevel) { if (RuleLog.IsOn()) ModLog.Every("StyledBubble.WatchGlass:same", 5d, $"StyledBubble.WatchGlass: rise {rise:+0.000;-0.000} (glass {glass:0.000}, game {game:0.000}) keeps level {_glassLevel}"); return; }
        ModLog.Info($"StyledBubble: '{name}' ({_kind}) clear glass {rise:+0.000;-0.000} whiter than the game's bubble (early {GlassGlowGuard.Early:0.000}, limit {GlassGlowGuard.Limit:0.000}) - glow {GlassGlowGuard.GlowOf(_glassLevel):0.00} -> {GlassGlowGuard.GlowOf(level):0.00}");
        _glassLevel = level;
        _patternMaterial.SetFloat(GlassGlowId, GlassGlowGuard.GlowOf(level));
    }

    /// <summary>
    /// Draws the chosen pattern with the player's settings (D-028): the colour is the colour row (or the pattern's own colour), opacity and the
    /// auto-fade are folded into the shader's opacity, reflection scales the shader's reflection, distortion-free switches the refraction off.
    /// </summary>
    void WritePattern(BubbleLook shown)
    {
        if (RuleLog.IsOn()) ModLog.Every("StyledBubble.WritePattern", 2d, $"StyledBubble.WritePattern(shown={shown})");
        if (_patternMaterial == null) _patternMaterial = new Material(PatternShader.Shader) { name = "CMB pattern " + name };
        var settings = shown.Pattern;
        var info = BubblePatterns.Info(settings.Pattern);
        var glass = shown.UsesClearGlass;
        // Clear glass keeps what the game's bubble had: its colour (or the player's colour row) and its opacity (x the Opacity setting).
        var own = glass ? new Color(_gameColor.r, _gameColor.g, _gameColor.b) : new Color(info.Colour.R / 255f, info.Colour.G / 255f, info.Colour.B / 255f);
        var colour = _recolour ? _colour : own;
        _patternMaterial.SetFloat(PatternId, glass ? BubblePatterns.GlassShaderId : info.ShaderId);
        _patternMaterial.SetColor(ColorId, colour);
        _patternMaterial.SetFloat(OpacityId, PatternOpacity(shown));
        _patternMaterial.SetFloat(StrengthId, settings.StrengthPercent / 100f);
        _patternMaterial.SetFloat(SpeedId, settings.SpeedPercent / 100f);
        _patternMaterial.SetFloat(DensityId, info.Density * settings.DensityPercent / 100f);
        _patternMaterial.SetFloat(ReflectionId, PatternReflection * shown.ReflectionPercent / BubbleLook.MaxReflection);
        _patternMaterial.SetFloat(DistortionId, shown.DistortionFree ? 0f : _gameRefraction);
        _patternMaterial.SetFloat(GlassTintId, GlassTint);
        _patternMaterial.SetFloat(GlassGlowId, GlassGlowGuard.GlowOf(_glassLevel));
        ShowMaterial(_patternMaterial);
    }

    /// <summary>The pattern shader's opacity: full for a pattern, the game's own alpha for the clear glass (both x the Opacity setting and the auto-fade).</summary>
    float PatternOpacity(BubbleLook shown) => shown.ScaleAlpha(shown.UsesClearGlass ? _gameColor.a : 1f);

    /// <summary>Puts a material on the Sphere (only when it is not already there).</summary>
    void ShowMaterial(Material material)
    {
        if (RuleLog.IsOn()) ModLog.Every("StyledBubble.ShowMaterial", 2d, $"StyledBubble.ShowMaterial(material={material})");
        if (_sphere != null && _sphere.sharedMaterial != material) _sphere.sharedMaterial = material;
    }
    BubbleTarget Target(out string playerName)
    {
        if (RuleLog.IsOn()) ModLog.Every("StyledBubble.Target", 2d, $"StyledBubble.Target: wearer={(_wearer != null ? _wearer.name : "none")}");
        var player = _wearer as Player;
        playerName = player != null ? player.GetPlayerName() : null;
        { var returnedAt241 = BubbleRules.Classify(player != null, player != null && player == Player.m_localPlayer, _wearer.IsTamed()); if (RuleLog.IsOn()) ModLog.Every("StyledBubble.Target:241", 2d, $"StyledBubble.Target: returns {returnedAt241} (line 241)"); return returnedAt241; }
    }

    void Write(int propertyId, Color gameValue, BubbleLook shown)
    {
        if (RuleLog.IsOn()) ModLog.Every("StyledBubble.Write", 2d, $"StyledBubble.Write(propertyId={propertyId}, gameValue={gameValue}, shown={shown})");
        if (!_material.HasProperty(propertyId)) { if (RuleLog.IsOn()) ModLog.Every("StyledBubble.Write:247", 2d, $"StyledBubble.Write: returns (line 247) - inputs (propertyId={propertyId}, gameValue={gameValue}, shown={shown})"); return; }
        var colour = _recolour ? _colour : gameValue;
        colour.a = shown.ScaleAlpha(gameValue.a);
        _material.SetColor(propertyId, colour);
    }

    /// <summary>
    /// Auto-fade (D-019): asks the rules where this bubble should be, moves one blend step towards it and repaints only when the value moved.
    /// No allocation while nothing changes; the log lines are built only when a rule starts or stops, and every few seconds for the status.
    /// </summary>
    void Update()
    {
        var feature = BubblesFeature.Instance;
        if (_material == null || _wearer == null || feature == null || !feature.Running) { if (RuleLog.IsOn()) ModLog.Every("StyledBubble.Update:260", 2d, $"StyledBubble.Update: returns (line 260) - when _material == null || _wearer == null || feature == null || !feature.Running: _material={(_material)}, _wearer={(_wearer)}, feature={(feature)}"); return; }

        var settings = feature.FadeSettings;
        var facts = BubbleSituation.FactsFor(_wearer, settings);
        MeasureCamera(ref facts);
        var target = BubbleFadeRules.Target(settings, facts);

        // The log follows the rules that apply, not the factors: the camera rule moves its factor every frame.
        var causes = BubbleFadeRules.Causes(settings, facts);
        if (causes != _causes)
        {
            ModLog.State($"auto-fade rules of '{name}' ({_kind}) on {_wearer.name}", _causes.ToString(), causes.ToString(),
                $"target {target}, camera {facts.CameraDistanceMetres:0.0} m from the centre, radius {facts.BubbleRadiusMetres:0.0} m; {BubbleSituation.Describe()}");
            _causes = causes;
        }

        _fadeTarget = target;

        var next = BubbleFadeRules.Step(_fade, target, Time.deltaTime, settings.BlendSeconds);
        if (!next.Equals(_fade))
        {
            _fade = next;
            Render();
        }

        WatchGlass();

        if (ModLog.IsDue(StatusKey, StatusSeconds))
        {
            ModLog.Every(StatusKey, StatusSeconds, $"StyledBubble: {Live.Count} bubble(s) on screen; '{name}' ({_kind}) on {_wearer.name}: auto-fade {_fade} (target {_fadeTarget}); {BubbleSituation.Describe()}");
        }
    }

    /// <summary>
    /// Camera rule facts: the distance from the camera to the shell's centre and the shell's radius, both measured from the Sphere renderer's
    /// world bounds (so a bubble that grows or shrinks is followed). Without a camera or sphere the radius stays 0 and the rule does not apply.
    /// </summary>
    void MeasureCamera(ref BubbleFadeFacts facts)
    {
        if (RuleLog.IsOn()) ModLog.Every("StyledBubble.MeasureCamera", 2d, $"StyledBubble.MeasureCamera(facts={facts})");
        var camera = Camera.main;
        if (_sphere == null || camera == null) { if (RuleLog.IsOn()) ModLog.Every("StyledBubble.MeasureCamera:299", 2d, $"StyledBubble.MeasureCamera: returns (line 299) - inputs (facts={facts})"); return; }

        var bounds = _sphere.bounds;
        facts.BubbleRadiusMetres = bounds.extents.x;
        facts.CameraDistanceMetres = Vector3.Distance(camera.transform.position, bounds.center);
    }

    void OnEnable() => Live.Add(this);

    void OnDisable() => Live.Remove(this);

    /// <summary>The Sphere's material is this bubble's own copy (Renderer.material makes one): Unity does not free it with the object.</summary>
    void OnDestroy()
    {
        if (_material != null)
        {
            ModLog.Verbose($"StyledBubble: '{name}' ({_kind}) is gone - its material copy '{_material.name}' is destroyed");
            Destroy(_material);
        }

        if (_patternMaterial != null) Destroy(_patternMaterial);
    }
}
