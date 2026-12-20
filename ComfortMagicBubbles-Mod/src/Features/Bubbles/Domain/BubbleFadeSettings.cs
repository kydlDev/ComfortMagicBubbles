// BubbleFadeSettings.cs - The auto-fade settings as plain values (D-019), read from the config by the game side ...

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     The auto-fade settings as plain values (D-019), read from the config by the game side and handed to
///     <see cref="BubbleFadeRules" />. Defaults are the user's starting values of 2026-11-13: every rule on, fade to 30
///     %, crowd = 3 bubbled characters within 20 m, camera fade starts 3 m outside the shell, blend over half a second.
/// </summary>
internal sealed class BubbleFadeSettings
{
    internal const int DefaultCrowdCount = 3, MinCrowdCount = 2, MaxCrowdCount = 20;
    internal const float DefaultCrowdRadiusMetres = 20f, MinCrowdRadiusMetres = 5f, MaxCrowdRadiusMetres = 60f;
    internal const float DefaultCameraStartMetres = 3f, MinCameraStartMetres = 0f, MaxCameraStartMetres = 10f;
    internal const float DefaultBlendSeconds = 0.5f, MinBlendSeconds = 0f, MaxBlendSeconds = 3f;

    private static readonly BubbleFadeRule DefaultRule = new(true, BubbleFadeRule.DefaultFadeToPercent);

    /// <summary>The functionality switch ([General] Enable Auto-Fade): off = no rule dims anything.</summary>
    internal bool Enabled { get; set; } = true;

    /// <summary>Three or more bubbled players / tamed animals close together: their bubbles dim.</summary>
    internal BubbleFadeRule Crowd { get; set; } = DefaultRule;

    /// <summary>How many bubbled characters make a crowd.</summary>
    internal int CrowdCount { get; set; } = DefaultCrowdCount;

    /// <summary>The radius around the local player in which bubbled characters are counted, in metres.</summary>
    internal float CrowdRadiusMetres { get; set; } = DefaultCrowdRadiusMetres;

    /// <summary>Inside a dungeon or any other interior.</summary>
    internal BubbleFadeRule Interior { get; set; } = DefaultRule;

    /// <summary>The camera is near or inside the bubble.</summary>
    internal BubbleFadeRule CameraClose { get; set; } = DefaultRule;

    /// <summary>
    ///     How far outside the shell the camera rule starts to dim, in metres (at the shell it has reached its "fade
    ///     to").
    /// </summary>
    internal float CameraStartMetres { get; set; } = DefaultCameraStartMetres;

    /// <summary>Riding: the rider's and the mount's bubble.</summary>
    internal BubbleFadeRule Mounted { get; set; } = DefaultRule;

    /// <summary>A bow is drawn or a staff is charging: the own bubble.</summary>
    internal BubbleFadeRule Aiming { get; set; } = DefaultRule;

    /// <summary>The hammer (build mode) is out.</summary>
    internal BubbleFadeRule Building { get; set; } = DefaultRule;

    /// <summary>At night: only the bubble's light dims.</summary>
    internal BubbleFadeRule Night { get; set; } = DefaultRule;

    /// <summary>How long a full change (not dimmed to gone) takes, in seconds; 0 = at once.</summary>
    internal float BlendSeconds { get; set; } = DefaultBlendSeconds;
}
