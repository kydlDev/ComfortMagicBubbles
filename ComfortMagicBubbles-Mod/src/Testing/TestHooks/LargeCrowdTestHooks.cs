// LargeCrowdTestHooks.cs - TEST ONLY: many creatures with a bubble, what does a frame cost?

using System.Linq;
using KydlCore.Common;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>
///     TEST ONLY (user 2026-12-23: every mod gets a test with large amounts): a herd of tamed animals, first without
///     and then with a shield bubble, and the frame time of both.
/// </summary>
internal static class LargeCrowdTestHooks
{
    private static readonly TestCrowd Crowd = new(6, 4f, 6f);

    /// Puts `count` pieces of the prefab on the ground in front of the player. Expected outcome: "built N".
    [TestHook("ComfortMagicBubbles.largeBuild")]
    private static string Build(string prefab, int count)
    {
        return Crowd.Build(prefab, count);
    }

    /// Takes every built piece away again. Expected outcome: "cleared N".
    [TestHook("ComfortMagicBubbles.largeClear")]
    private static string Clear()
    {
        return Crowd.Clear();
    }

    /// Tames every built creature and gives it the status effect. Expected outcome: "given N".
    [TestHook("ComfortMagicBubbles.largeGive")]
    private static string Give(string effect)
    {
        int hash = effect.GetStableHashCode();
        int given = 0;
        foreach (Character creature in Crowd.Living())
        {
            creature.SetTamed(true);
            StatusEffect added = creature.GetSEMan().AddStatusEffect(hash, false, BubbleProbe.StaffLevel);
            given += added != null ? 1 : 0;
        }

        ModLog.Info($"LargeCrowd: gave {effect} to {given} creature(s)");
        return "given " + given;
    }

    /// How many of the creatures have a bubble of the effect.
    [TestHook("ComfortMagicBubbles.largeBubbles")]
    private static int Bubbles(string effect)
    {
        int bubbles = Crowd.Living().Count(c => BubbleProbe.SphereOf(c, effect, out string _) != null);
        ModLog.Info($"LargeCrowd: {bubbles} of {Crowd.Built().Count} creature(s) have a bubble");
        return bubbles;
    }

    /// Measures the frame time for some seconds. Ask "ComfortMagicBubbles.largeFrame" afterwards. Expected outcome:
    /// "watching".
    [TestHook("ComfortMagicBubbles.largeWatch")]
    private static string Watch(int seconds)
    {
        return Crowd.Watch(seconds);
    }

    /// The mean and the longest frame of the last watch, with the name of the phase for the log.
    [TestHook("ComfortMagicBubbles.largeFrame")]
    private static string Frame(string phase)
    {
        return Crowd.Frames(phase);
    }
}
