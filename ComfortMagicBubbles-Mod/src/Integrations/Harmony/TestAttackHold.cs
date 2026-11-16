using HarmonyLib;
using UnityEngine;

namespace ComfortMagicBubbles.Integrations.Harmony;

/// <summary>TEST ONLY: keeps the attack button held for the local player (the TestLab's pressKey is a single tap). Patched on first use, inert while off.</summary>
internal static class TestAttackHold
{
    static bool _force;
    static HarmonyLib.Harmony _patch;

    internal static void Set(bool on)
    {
        if (_patch == null)
        {
            _patch = new HarmonyLib.Harmony("com.kydldev.ComfortMagicBubbles.testhold");
            _patch.Patch(AccessTools.Method(typeof(Player), "SetControls"), prefix: new HarmonyMethod(typeof(TestAttackHold), nameof(ForceHoldPrefix)));
        }

        _force = on;
    }

    static void ForceHoldPrefix(Player __instance, ref bool attackHold)
    {
        if (_force && __instance == Player.m_localPlayer) attackHold = true;
    }
}
