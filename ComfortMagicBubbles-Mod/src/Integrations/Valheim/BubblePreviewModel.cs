// BubblePreviewModel.cs - The bubble of the hub's 3D preview (T-012, user 2026-11-27: people should see the ...

using System;
using ComfortMagicBubbles.Core;
using ComfortMagicBubbles.Features.Bubbles.Domain;
using KydlCore.Common;
using UnityEngine;

namespace ComfortMagicBubbles.Integrations.Valheim;

/// <summary>
///     The bubble of the hub's 3D preview (T-012, user 2026-11-27: people should see the DESIGN of the bubbles). Builds
///     an inert picture from the game's bubble prefab - only its Sphere (mesh + material) is copied, nothing of the
///     game's scripts, network view, audio, lights or particles - and a <see cref="StyledBubble" /> in preview mode
///     paints it from the settings, so the picture follows the pattern, reflection, opacity and distortion-free
///     settings like a real bubble does (the colour is the design's own). Main thread only.
/// </summary>
internal static class BubblePreviewModel
{
    /// <summary>
    ///     The model for a ModelViewerRig: `modelId` is the BubbleKind name. Expected outcome: the bubble, or null when
    ///     the game's prefab is not there.
    /// </summary>
    internal static GameObject Make(string modelId)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubblePreviewModel.Make(modelId={modelId})");
        }

        GameObject made = null;
        if (Enum.TryParse(modelId, out BubbleKind kind))
        {
            made = Build(kind);
        }
        else
        {
            ModLog.Warn($"BubblePreviewModel: '{modelId}' is no bubble kind - no preview");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubblePreviewModel.Make: returns {made} - inputs (modelId={modelId})");
        }

        return made;
    }

    /// The preview of one kind made from the game's prefab; null while the game has no prefab with a sphere mesh.
    private static GameObject Build(BubbleKind kind)
    {
        GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(PrefabOf(kind)) : null;
        Transform source = prefab != null ? prefab.transform.Find(StyledBubble.SphereName) : null;
        MeshFilter sourceFilter = source != null ? source.GetComponent<MeshFilter>() : null;
        MeshRenderer sourceRenderer = source != null ? source.GetComponent<MeshRenderer>() : null;
        GameObject root = null;
        if (sourceFilter != null && sourceRenderer != null)
        {
            root = new GameObject("CMB_Preview_" + kind);
            var sphere = new GameObject(StyledBubble.SphereName);
            sphere.transform.SetParent(root.transform, false);
            sphere.transform.localPosition = source.localPosition;
            sphere.transform.localRotation = source.localRotation;
            sphere.transform.localScale = source.localScale;
            sphere.AddComponent<MeshFilter>().sharedMesh = sourceFilter.sharedMesh;
            sphere.AddComponent<MeshRenderer>().sharedMaterial = sourceRenderer.sharedMaterial;
            StyledBubble styled = root.AddComponent<StyledBubble>();
            bool ready = styled.InitialisePreview(kind) && styled.Apply();
            ModLog.Verbose(
                $"BubblePreviewModel: preview of {kind} made from '{prefab.name}' (mesh " +
                $"'{sourceFilter.sharedMesh.name}', styled {ready})");
        }
        else
        {
            ModLog.Warn(
                $"BubblePreviewModel: the game has no '{PrefabOf(kind)}' with a '{StyledBubble.SphereName}' mesh yet " +
                $"(prefab {prefab != null}) - no preview");
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubblePreviewModel.Build: kind={kind}, returns {root}");
        }

        return root;
    }

    private static string PrefabOf(BubbleKind kind)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"BubblePreviewModel.PrefabOf(kind={kind})");
        }

        string name;
        switch (kind)
        {
            case BubbleKind.FrostOrbs:
                name = BubbleRules.FrostOrbsPrefab;
                break;
            case BubbleKind.GoblinShield:
                name = BubbleRules.GoblinShieldPrefab;
                break;
            default:
                name = BubbleRules.StaffShieldPrefab;
                break;
        }

        {
            string prefabOf = name;
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"BubblePreviewModel.PrefabOf: returns {prefabOf} (line 106)");
            }

            {
                string prefabOfResult = prefabOf;
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"BubblePreviewModel.PrefabOf: returns {prefabOfResult} (line 109)");
                }

                return prefabOfResult;
            }
        }
    }
}
