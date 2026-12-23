// LargeCrowdTestHooks.cs - TEST ONLY: many creatures with a bubble, what does a frame cost?

using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ComfortMagicBubbles.Testing.TestHooks;

/// <summary>
///     TEST ONLY (user 2026-12-23: every mod gets a test with large amounts): a herd of tamed animals, first without
///     and then with a shield bubble, and the frame time of both.
/// </summary>
internal static class LargeCrowdTestHooks
{
    private const int Columns = 6;
    private const float FirstRowMetres = 6f;
    private const float SpacingMetres = 4f;
    private const float MillisecondsPerSecond = 1000f;

    private static readonly List<GameObject> Built = new();
    private static readonly List<float> Frames = new();

    /// Puts `count` pieces of the prefab on the ground in front of the player. Expected outcome: "built N".
    [TestHook("ComfortMagicBubbles.largeBuild")]
    private static string Build(string prefab, int count)
    {
        GameObject source = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
        for (int i = 0; source != null && i < count; i++)
        {
            int place = Built.Count;
            float dx = (place % Columns - Columns / 2f) * SpacingMetres;
            float dz = FirstRowMetres + place / Columns * SpacingMetres;
            Built.Add(Object.Instantiate(source, TestArena.InFront(dx, dz), Quaternion.identity));
        }

        string text = source != null ? "built " + count : "Failed: no prefab " + prefab;
        ModLog.Info($"LargeCrowd: {text}, {Built.Count} in all");
        return text;
    }

    /// Takes every built piece away again. Expected outcome: "cleared N".
    [TestHook("ComfortMagicBubbles.largeClear")]
    private static string Clear()
    {
        List<GameObject> left = Built.Where(go => go != null).ToList();
        left.ForEach(ZNetScene.instance.Destroy);
        Built.Clear();
        ModLog.Info($"LargeCrowd: cleared {left.Count} piece(s)");
        return "cleared " + left.Count;
    }

    /// Tames every built creature and gives it the status effect. Expected outcome: "given N".
    [TestHook("ComfortMagicBubbles.largeGive")]
    private static string Give(string effect)
    {
        int hash = effect.GetStableHashCode();
        int given = 0;
        foreach (Character creature in Living())
        {
            creature.SetTamed(true);
            given += creature.GetSEMan().AddStatusEffect(hash) != null ? 1 : 0;
        }

        ModLog.Info($"LargeCrowd: gave {effect} to {given} creature(s)");
        return "given " + given;
    }

    /// How many of the creatures have a bubble of the effect.
    [TestHook("ComfortMagicBubbles.largeBubbles")]
    private static int Bubbles(string effect)
    {
        int bubbles = Living().Count(c => BubbleProbe.SphereOf(c, effect, out string _) != null);
        ModLog.Info($"LargeCrowd: {bubbles} of {Built.Count} creature(s) have a bubble");
        return bubbles;
    }

    private static List<Character> Living()
    {
        List<Character> living = Built.Where(go => go != null).Select(go => go.GetComponent<Character>())
            .Where(c => c != null && !c.IsDead()).ToList();
        ModLog.Verbose($"LargeCrowd.Living: returns {living.Count} creature(s)");
        return living;
    }

    /// Measures the frame time for some seconds. Ask "ComfortMagicBubbles.largeFrame" afterwards. Expected outcome:
    /// "watching".
    [TestHook("ComfortMagicBubbles.largeWatch")]
    private static string Watch(int seconds)
    {
        Player.m_localPlayer.StartCoroutine(WatchFrames(seconds));
        ModLog.Verbose($"LargeCrowd.Watch: {seconds} s");
        return "watching";
    }

    /// The mean and the longest frame of the last watch, with the name of the phase for the log.
    [TestHook("ComfortMagicBubbles.largeFrame")]
    private static string Frame(string phase)
    {
        string text = Frames.Count == 0
            ? "no frames"
            : string.Format(CultureInfo.InvariantCulture, "{0}: {1:0.00} ms per frame, longest {2:0.0} ms", phase,
                Frames.Average(), Frames.Max());
        ModLog.Info("LargeCrowd result, " + text);
        return text;
    }

    private static IEnumerator WatchFrames(int seconds)
    {
        Frames.Clear();
        float end = Time.unscaledTime + seconds;
        while (Time.unscaledTime < end)
        {
            yield return null;
            Frames.Add(Time.unscaledDeltaTime * MillisecondsPerSecond);
        }

        ModLog.Verbose($"LargeCrowd.WatchFrames: {Frames.Count} frames");
    }
}
