using HarmonyLib;
using UnityEngine;
using ComfortMagicBubbles.Integrations.Valheim;

namespace ComfortMagicBubbles.Integrations.Patching;

/// <summary>Bubbles this client spawns itself (own status effects): one postfix after the start effects are created.</summary>
[HarmonyPatch(typeof(StatusEffect), "TriggerStartEffects")]
internal static class Patch_StatusEffect_TriggerStartEffects
{
    static void Postfix(StatusEffect __instance) => BubbleStyler.StyleSpawned(__instance);
}

/// <summary>Bubbles another client owns: the world creates them from synced objects (D-012).</summary>
[HarmonyPatch(typeof(ZNetScene), "CreateObject")]
internal static class Patch_ZNetScene_CreateObject
{
    static void Postfix(GameObject __result) => BubbleStyler.WatchReplicated(__result);
}
