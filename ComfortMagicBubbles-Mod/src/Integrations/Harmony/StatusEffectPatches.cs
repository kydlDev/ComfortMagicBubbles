// StatusEffectPatches.cs - Bubbles this client spawns itself (own status effects): one postfix after the start ...

using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Integrations.Valheim;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Integrations.Patching;

/// <summary>
///     Bubbles this client spawns itself (own status effects): one postfix after the start effects are created.
/// </summary>
[HarmonyPatch(typeof(StatusEffect), "TriggerStartEffects")]
internal static class Patch_StatusEffect_TriggerStartEffects
{
    internal static void Postfix(StatusEffect __instance)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Patch_StatusEffect_TriggerStartEffects.Postfix", RuleLog.StatusSeconds,
                $"Patch_StatusEffect_TriggerStartEffects.Postfix(__instance={__instance})");
        }

        BubbleStyler.StyleSpawned(__instance);
    }
}

/// <summary>Bubbles another client owns: the world creates them from synced objects (D-012).</summary>
[HarmonyPatch(typeof(ZNetScene), "CreateObject")]
internal static class Patch_ZNetScene_CreateObject
{
    internal static void Postfix(GameObject __result)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("Patch_ZNetScene_CreateObject.Postfix", RuleLog.StatusSeconds,
                $"Patch_ZNetScene_CreateObject.Postfix(__result={__result})");
        }

        BubbleStyler.WatchReplicated(__result);
    }
}
