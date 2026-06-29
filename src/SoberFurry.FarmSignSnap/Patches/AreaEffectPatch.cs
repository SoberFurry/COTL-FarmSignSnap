using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace SoberFurry.FarmSignSnap.Patches;

/// <summary>
/// The effect area uses centre = sign.Position + storedOffset instead of the sign position itself.
///   • GetPrioritisedSeedType — which sign covers a plot, using the offset centres.
///   • Interaction_FarmPlotSign.Update — moves the range highlight to the offset centre so the area
///     visibly sits where it was pinned, not on the sign.
/// </summary>
[HarmonyPatch]
internal static class AreaEffectPatch
{
    /// <summary>Farm-sign area half (5×5).</summary>
    private const float SignHalf = 2.5f;

    /// <summary>
    /// True if <paramref name="point"/> is inside the square area (rotated -45°) of half-size
    /// <paramref name="half"/> centred at <paramref name="centre"/>. Pure math, no physics.
    /// </summary>
    internal static bool AreaContains(Vector3 centre, Vector3 point, float half)
    {
        float dx = point.x - centre.x;
        float dy = point.y - centre.y;
        const float c = 0.70710678f; // cos45 = sin45
        float lx = c * dx - c * dy;
        float ly = c * dx + c * dy;
        return Mathf.Abs(lx) <= half && Mathf.Abs(ly) <= half;
    }

    /// <summary>Farm-sign convenience overload (half = 2.5).</summary>
    internal static bool AreaContains(Vector3 centre, Vector3 point) => AreaContains(centre, point, SignHalf);

    [HarmonyPatch(typeof(Structures_FarmerPlot), nameof(Structures_FarmerPlot.GetPrioritisedSeedType))]
    [HarmonyPostfix]
    private static void GetSeed_Post(Structures_FarmerPlot __instance, List<StructureBrain> signs,
        ref InventoryItem.ITEM_TYPE __result)
    {
        if (!AreaStore.HasAny) return; // no custom offsets anywhere → leave vanilla
        try
        {
            var allSigns = signs ?? StructureManager.GetAllStructuresOfType(
                StructureBrain.TYPES.FARM_PLOT_SIGN, false, false);
            if (allSigns == null) return;

            Vector3 plotPos = __instance.Data.Position;
            StructureBrain? best = null;
            float bestDist = 5f;
            foreach (var sign in allSigns)
            {
                if (sign?.Data == null || sign.Data.IsCollapsed) continue;
                if (sign.Data.SignPostItem == InventoryItem.ITEM_TYPE.NONE) continue;

                Vector3 centre = sign.Data.Position + AreaStore.EffectiveOffset(sign.Data.ID);
                float dist = Vector3.Distance(plotPos, centre);
                if (dist >= bestDist) continue;
                if (AreaContains(centre, plotPos)) { bestDist = dist; best = sign; }
            }

            __result = best != null
                ? InventoryItem.GetSeedType(best.Data.SignPostItem)
                : InventoryItem.ITEM_TYPE.NONE;
        }
        catch (Exception e) { Plugin.Log.LogWarning($"[FarmSignSnap] GetSeed_Post: {e.Message}"); }
    }

    [HarmonyPatch(typeof(Interaction_FarmPlotSign), "Update")]
    [HarmonyPostfix]
    private static void SignUpdate_Post(Interaction_FarmPlotSign __instance)
    {
        try
        {
            var s = __instance.structure;
            if (s?.Brain?.Data == null) return;
            int id = s.Brain.Data.ID;
            Vector3 off = AreaStore.EffectiveOffset(id);
            if (off == Vector3.zero) return; // on the sign → vanilla

            var sprite = __instance.RangeSprite;
            if (sprite == null) return;
            sprite.transform.localPosition = off; // shift the highlight to the offset centre
        }
        catch { }
    }
}
