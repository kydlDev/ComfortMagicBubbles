// BubbleFadeCauses.cs - Which auto-fade rules apply to one bubble right now (D-019). The log reports changes ...

using System;

namespace ComfortMagicBubbles.Features.Bubbles.Domain;

/// <summary>
///     Which auto-fade rules apply to one bubble right now (D-019). The log reports changes of this set instead of
///     changes of the factors, because the camera rule moves its factor every frame while the set stays the same.
/// </summary>
[Flags]
internal enum BubbleFadeCauses
{
    None = 0,
    Crowd = 1,
    Interior = 2,
    CameraClose = 4,
    Mounted = 8,
    Aiming = 16,
    Building = 32,
    Night = 64
}
