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
internal sealed partial class StyledBubble : MonoBehaviour
{
    private const float PercentScale = 100f;
    private const double LogSeconds = 5d;
    private const float GlassCheckDelay = 0.1f;
    private const float ByteMax = 255f;

    internal const string SphereName = "Sphere";
    private const string StatusKey = "bubble-auto-fade";
    private const double StatusSeconds = 5d;

    /// <summary>The pattern shader's reflection at 100 % (its default); the Reflection setting scales it.</summary>
    private const float PatternReflection = 0.5f;

    /// <summary>
    ///     The clear glass's tint strength and glow (2026-11-14, photos
    ///     Photos\ComfortMagicBubbles\20261114-0120_glass-variants.jpg and -0127_glass-variants-2.jpg): a strong tint
    ///     (0.85) made the Staff of Shield's pure red a dark red bubble (average colour inside the bubble 144,106,53 vs
    ///     the game's 194,159,90); an almost clear tint plus a soft glow in the colour matches the game's look
    ///     (193,162,89, luminance within 0.01).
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

    // The auto-fade: where the blend is now and where it is going.
    private readonly BubbleFadeTracker _fader = new();

    private Color _colour = Color.white;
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
    internal BubbleFade Fade => _fader.Fade;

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

            if (RuleLog.IsOn())
            {
                ModLog.Every("StyledBubble.Update:125", RuleLog.StatusSeconds,
                    $"StyledBubble.Update: returns (line 125) - _material={_material}, _wearer={Wearer}");
            }

            return;
        }

        if (_fader.Advance(Wearer, _sphere, feature.FadeSettings, $"'{name}' ({Kind}) on {Wearer.name}"))
        {
            Render();
        }

        WatchGlass();

        if (RuleLog.IsOn() && ModLog.IsDue(StatusKey, StatusSeconds))
        {
            ModLog.Every(StatusKey, StatusSeconds,
                $"StyledBubble: {LiveBubbles.Count} bubble(s) on screen; '{name}' ({Kind}) on {Wearer.name}: " +
                $"auto-fade {Fade} (target {_fader.Target}); {BubbleSituation.Describe()}");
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

        bool initialise = meshRenderer != null && _material != null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.Initialise:96", RuleLog.StatusSeconds,
                $"StyledBubble.Initialise: returns {initialise} (line 220)");
        }

        return initialise;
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
        bool initialise = Initialise(kind, null);
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"StyledBubble.InitialisePreview: returns {initialise} (line 244)");
        }

        return initialise;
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

        bool applyResult = ready && Paint();
        if (RuleLog.IsOn())
        {
            ModLog.Every("StyledBubble.Apply:269", RuleLog.StatusSeconds,
                $"StyledBubble.Apply: returns {applyResult} (line 269)");
        }

        return applyResult;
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
            $"colour {_gameColor}, tint {_gameTint}, refraction {_gameRefraction}, metallic {_gameMetallic}, " +
            $"glossiness {_gameGlossiness}, {_lights.Count} light(s), {_smoke.Count} particle system(s)");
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
            _fader.Reset();
        }

        BubbleLook shown = Render();
        ModLog.Verbose(
            $"StyledBubble: '{name}' ({Kind}) opacity {_look.OpacityPercent}%, distortion-free " +
            $"{_look.DistortionFree}, reflection {_look.ReflectionPercent}%, pattern {_look.Pattern.Pattern} (shown " +
            $"{_patternShown}), colour {(_recolour ? choice.Color.ToHex() : "game")}, auto-fade {Fade}, " +
            $"{_lights.Count} light(s) and {_smoke.Count} particle system(s) follow");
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
            choice = BubblesFeature.Instance.Choose(Kind, BubbleWearer.Target(Wearer, out string playerName),
                playerName);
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
        var colour = new Color(rgb.R / ByteMax, rgb.G / ByteMax, rgb.B / ByteMax);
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
}
