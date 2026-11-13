// kydl:read-only-observer - only reads creatures (name, tamed, position) to style a bubble; never moves, commands or spawns one
using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using ComfortMagicBubbles.Features.Bubbles.Infrastructure;

namespace ComfortMagicBubbles.Integrations.Valheim;

/// <summary>
/// One bubble the mod looks after. Remembers the game's own values once, then (re)applies the settings: the main look (opacity, distortion-free -
/// every bubble, D-011) and the colour extra (only while "Default color" is off, D-008). Called again when a setting changes, so the bubble on
/// screen follows the config / hub live. Every frame it blends towards what the auto-fade rules ask for (D-019) and repaints only while that
/// value moves. With the feature off it restores the game's own values.
/// </summary>
internal sealed class StyledBubble : MonoBehaviour
{
    const string SphereName = "Sphere";
    const string StatusKey = "bubble-auto-fade";
    const double StatusSeconds = 5d;
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int TintId = Shader.PropertyToID("_TintColor");
    static readonly int RefractionId = Shader.PropertyToID("_RefractionIntensity");
    static readonly int MetallicId = Shader.PropertyToID("_Metallic");
    static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");
    static readonly HashSet<StyledBubble> Live = new HashSet<StyledBubble>();

    BubbleKind _kind;
    Character _wearer;
    Material _material;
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

        return meshRenderer != null && _material != null;
    }

    /// <summary>Applies the current settings to this bubble. Expected outcome: true when the material holds the configured opacity afterwards.</summary>
    internal bool Apply()
    {
        var ready = _material != null && _wearer != null;
        if (!ready)
        {
            ModLog.Verbose($"StyledBubble: '{name}' ({_kind}) not restyled - material {(_material != null ? "ok" : "gone")}, wearer {(_wearer != null ? "ok" : "gone")}");
        }

        return ready && Paint();
    }

    /// <summary>Re-applies the settings to every bubble on screen.</summary>
    internal static void RestyleAll()
    {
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
        var choice = running ? feature.Choose(_kind, Target(out var playerName), playerName) : BubbleColorChoice.GameDefault;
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
        ModLog.Verbose($"StyledBubble: '{name}' ({_kind}) opacity {_look.OpacityPercent}%, distortion-free {_look.DistortionFree}, reflection {_look.ReflectionPercent}%, colour {(_recolour ? choice.Color.ToHex() : "game")}, " +
            $"auto-fade {_fade}, {_lights.Count} light(s) and {_smoke.Count} particle system(s) follow");
        return !_material.HasProperty(ColorId) || Mathf.Approximately(_material.GetColor(ColorId).a, shown.ScaleAlpha(_gameColor.a));
    }

    /// <summary>Writes the remembered look, dimmed by the auto-fade as it is now, into material, lights and smoke. Expected outcome: the look written.</summary>
    BubbleLook Render()
    {
        var shown = _look.WithFade(_fade);
        Write(ColorId, _gameColor, shown);
        Write(TintId, _gameTint, shown);
        if (_material.HasProperty(RefractionId)) _material.SetFloat(RefractionId, shown.DistortionFree ? 0f : _gameRefraction);
        if (_material.HasProperty(MetallicId)) _material.SetFloat(MetallicId, shown.ScaleReflection(_gameMetallic));
        if (_material.HasProperty(GlossinessId)) _material.SetFloat(GlossinessId, shown.ScaleReflection(_gameGlossiness));
        _lights.Apply(_recolour, _colour, shown);
        _smoke.Apply(_recolour, _colour, shown);
        return shown;
    }

    BubbleTarget Target(out string playerName)
    {
        var player = _wearer as Player;
        playerName = player != null ? player.GetPlayerName() : null;
        return BubbleRules.Classify(player != null, player != null && player == Player.m_localPlayer, _wearer.IsTamed());
    }

    void Write(int propertyId, Color gameValue, BubbleLook shown)
    {
        if (!_material.HasProperty(propertyId)) return;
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
        if (_material == null || _wearer == null || feature == null || !feature.Running) return;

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
        var camera = Camera.main;
        if (_sphere == null || camera == null) return;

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
    }
}
