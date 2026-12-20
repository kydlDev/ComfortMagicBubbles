// BubbleFadeFacts.cs - What the game side read about ONE bubble in this frame - plain numbers and flags, so ...

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     What the game side read about ONE bubble in this frame - plain numbers and flags, so the rules need no game
///     type. A fact that is not set means "does not apply" (false / 0), which dims nothing.
/// </summary>
internal struct BubbleFadeFacts
{
    /// <summary>
    ///     How many players and tamed animals wear a bubble within the crowd radius of the local player (the local
    ///     player included when bubbled).
    /// </summary>
    internal int BubbledCharactersNearby { get; set; }

    /// <summary>This bubble's wearer is one of those counted characters.</summary>
    internal bool InCrowdArea { get; set; }

    /// <summary>The local player is inside an interior (dungeon, cave, hall).</summary>
    internal bool Indoors { get; set; }

    /// <summary>Distance from the camera to the bubble's centre, in metres.</summary>
    internal float CameraDistanceMetres { get; set; }

    /// <summary>Radius of the bubble's shell, in metres.</summary>
    internal float BubbleRadiusMetres { get; set; }

    /// <summary>This bubble is worn by the riding local player or by the mount under him.</summary>
    internal bool Mounted { get; set; }

    /// <summary>This bubble is the local player's and he draws a bow or charges a staff.</summary>
    internal bool Aiming { get; set; }

    /// <summary>This bubble is the local player's and he has the hammer out (build mode).</summary>
    internal bool Building { get; set; }

    /// <summary>It is night in the game.</summary>
    internal bool Night { get; set; }
}
