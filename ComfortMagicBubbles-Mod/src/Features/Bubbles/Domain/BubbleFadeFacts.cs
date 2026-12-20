// BubbleFadeFacts.cs - What the game side read about ONE bubble in this frame - plain numbers and flags, so ...

using System;
using ComfortMagicBubbles.Core;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     What the game side read about ONE bubble in this frame - plain numbers and flags, so the rules need no game
///     type. A fact that is not set means "does not apply" (false / 0), which dims nothing.
/// </summary>
internal struct BubbleFadeFacts : IEquatable<BubbleFadeFacts>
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

    private const int HashFactor = 31;

    /// <summary>The same values (every part is compared).</summary>
    public bool Equals(BubbleFadeFacts other)
    {
        bool part1 = BubbledCharactersNearby == other.BubbledCharactersNearby && InCrowdArea == other.InCrowdArea &&
                     Indoors == other.Indoors;
        bool part2 = CameraDistanceMetres.CompareTo(other.CameraDistanceMetres) == 0 &&
                     BubbleRadiusMetres.CompareTo(other.BubbleRadiusMetres) == 0 && Mounted == other.Mounted;
        bool part3 = Aiming == other.Aiming && Building == other.Building && Night == other.Night;
        bool equal = part1 && part2 && part3;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFadeFacts.Equals", RuleLog.StatusSeconds,
                $"BubbleFadeFacts.Equals(other={other}): returns {equal}");
        }

        return equal;
    }

    /// <summary>The same values as another object of this type.</summary>
    public override bool Equals(object obj)
    {
        bool equal = obj is BubbleFadeFacts other && Equals(other);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("BubbleFadeFacts.Equals", RuleLog.StatusSeconds,
                $"BubbleFadeFacts.Equals(obj={obj}): returns {equal}");
        }

        return equal;
    }

    /// <summary>A hash that is the same for the same values.</summary>
    // Stryker disable all : hash mixing - any mix of the compared parts is a valid hash
    public override int GetHashCode()
    {
        unchecked
        {
            int hash = BubbledCharactersNearby.GetHashCode();
            hash = (hash * HashFactor) ^ InCrowdArea.GetHashCode();
            hash = (hash * HashFactor) ^ Indoors.GetHashCode();
            hash = (hash * HashFactor) ^ CameraDistanceMetres.GetHashCode();
            hash = (hash * HashFactor) ^ BubbleRadiusMetres.GetHashCode();
            hash = (hash * HashFactor) ^ Mounted.GetHashCode();
            hash = (hash * HashFactor) ^ Aiming.GetHashCode();
            hash = (hash * HashFactor) ^ Building.GetHashCode();
            hash = (hash * HashFactor) ^ Night.GetHashCode();
            if (RuleLog.IsOn())
            {
                RuleLog.Every("BubbleFadeFacts.GetHashCode", RuleLog.StatusSeconds,
                    $"BubbleFadeFacts.GetHashCode: returns {hash}");
            }

            return hash;
        }
    }
    // Stryker restore all
}
