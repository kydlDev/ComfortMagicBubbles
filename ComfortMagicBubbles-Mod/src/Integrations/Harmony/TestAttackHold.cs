// TestAttackHold.cs - TEST ONLY: keeps the attack button held for the local player (the TestLab's pressKey ...

using ComfortMagicBubbles.Core;
using HarmonyLib;
using KydlCore.Common;

namespace ComfortMagicBubbles.Integrations.Harmony;

/// <summary>
///     TEST ONLY: keeps the attack button held for the local player (the TestLab's pressKey is a single tap). Patched
///     on first use, inert while off.
/// </summary>
internal static class TestAttackHold
{
    private static bool _force;
    private static HarmonyLib.Harmony _patch;

    internal static void Set(bool on)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"TestAttackHold.Set(on={on})");
        }

        if (_patch == null)
        {
            _patch = new HarmonyLib.Harmony("com.kydldev.ComfortMagicBubbles.testhold");
            _patch.Patch(AccessTools.Method(typeof(Player), "SetControls"),
                new HarmonyMethod(typeof(TestAttackHold), nameof(ForceHoldPrefix)));
        }

        _force = on;
    }

    private static void ForceHoldPrefix(Player __instance, ref bool attackHold)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"TestAttackHold.ForceHoldPrefix(__instance={__instance}, attackHold={attackHold})");
        }

        if (_force && __instance == Player.m_localPlayer)
        {
            attackHold = true;
        }
    }
}
