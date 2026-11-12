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
/// screen follows the config / hub live. With the feature off it restores the game's own values.
/// </summary>
internal sealed class StyledBubble : MonoBehaviour
{
    const string SphereName = "Sphere";
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int TintId = Shader.PropertyToID("_TintColor");
    static readonly int RefractionId = Shader.PropertyToID("_RefractionIntensity");
    static readonly HashSet<StyledBubble> Live = new HashSet<StyledBubble>();

    BubbleKind _kind;
    Character _wearer;
    Material _material;
    Color _gameColor, _gameTint;
    float _gameRefraction;
    BubbleLights _lights;
    BubbleSmoke _smoke;

    /// <summary>The bubble kind (set by <see cref="Initialise"/>).</summary>
    internal BubbleKind Kind => _kind;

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

    /// <summary>Remembers what the game set, once: restoring and opacity scaling both start from these values.</summary>
    void ReadGameValues(MeshRenderer meshRenderer)
    {
        _material = meshRenderer.material;
        _gameColor = _material.HasProperty(ColorId) ? _material.GetColor(ColorId) : Color.white;
        _gameTint = _material.HasProperty(TintId) ? _material.GetColor(TintId) : Color.white;
        _gameRefraction = _material.HasProperty(RefractionId) ? _material.GetFloat(RefractionId) : 0f;
        _lights = new BubbleLights(gameObject);
        _smoke = new BubbleSmoke(gameObject);
        ModLog.Verbose($"StyledBubble: '{name}' ({_kind}) material '{_material.name}' shader '{_material.shader.name}', game colour {_gameColor}, tint {_gameTint}, " +
            $"refraction {_gameRefraction}, {_lights.Count} light(s), {_smoke.Count} particle system(s)");
    }

    /// <summary>Writes look and colour into the material; the lights and the smoke particles follow (D-016). Expected outcome: true when the bubble colour carries the configured opacity.</summary>
    bool Paint()
    {
        var feature = BubblesFeature.Instance;
        var running = feature != null && feature.Running;
        var look = running ? feature.LookOf(_kind) : BubbleLook.Game;
        var choice = running ? feature.Choose(_kind, Target(out var playerName), playerName) : BubbleColorChoice.GameDefault;
        var recolour = running && !choice.UseGameColor;
        var rgb = recolour ? new Color(choice.Color.R / 255f, choice.Color.G / 255f, choice.Color.B / 255f) : Color.white;

        Write(ColorId, _gameColor, rgb, recolour, look);
        Write(TintId, _gameTint, rgb, recolour, look);
        if (_material.HasProperty(RefractionId)) _material.SetFloat(RefractionId, look.DistortionFree ? 0f : _gameRefraction);
        var lights = _lights.Apply(recolour, rgb, look);
        var smoke = _smoke.Apply(recolour, rgb, look);
        ModLog.Verbose($"StyledBubble: '{name}' ({_kind}) opacity {look.OpacityPercent}%, distortion-free {look.DistortionFree}, colour {(recolour ? choice.Color.ToHex() : "game")}, " +
            $"{lights} light(s) and {smoke} particle system(s) follow");
        return !_material.HasProperty(ColorId) || Mathf.Approximately(_material.GetColor(ColorId).a, look.ScaleAlpha(_gameColor.a));
    }

    /// <summary>Re-applies the settings to every bubble on screen.</summary>
    internal static void RestyleAll()
    {
        foreach (var bubble in new List<StyledBubble>(Live))
            if (bubble != null) bubble.Apply();
    }

    BubbleTarget Target(out string playerName)
    {
        var player = _wearer as Player;
        playerName = player != null ? player.GetPlayerName() : null;
        return BubbleRules.Classify(player != null, player != null && player == Player.m_localPlayer, _wearer.IsTamed());
    }

    void Write(int propertyId, Color gameValue, Color rgb, bool recolour, BubbleLook look)
    {
        if (!_material.HasProperty(propertyId)) return;
        var colour = recolour ? rgb : gameValue;
        colour.a = look.ScaleAlpha(gameValue.a);
        _material.SetColor(propertyId, colour);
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
