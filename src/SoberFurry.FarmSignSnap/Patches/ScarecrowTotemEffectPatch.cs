using System;
using HarmonyLib;
using UnityEngine;

namespace SoberFurry.FarmSignSnap.Patches;

/// <summary>
/// Scarecrow and Harvest Totem decide whether they affect a plot in
/// Structures_FarmerPlot.NearbyScarecrow() / NearbyHarvestTotem(): a square area (rotated -45°)
/// around the structure's Data.Position is overlap-tested against the plot. We re-run that test
/// using the structure's stored OFFSET so the effect follows the pinned area, exactly like the sign.
/// </summary>
[HarmonyPatch]
internal static class ScarecrowTotemEffectPatch
{
    [HarmonyPatch(typeof(Structures_FarmerPlot), "NearbyScarecrow")]
    [HarmonyPostfix]
    private static void NearbyScarecrow_Post(Structures_FarmerPlot __instance, ref bool __result)
    {
        if (!AreaStore.HasAny) return;
        try
        {
            Vector3 plotPos = __instance.Data.Position;
            var list = StructureManager.GetAllStructuresOfType<Structures_Scarecrow>();
            bool any = false;
            if (list != null)
                foreach (var s in list)
                {
                    if (s?.Data == null || s.Data.IsCollapsed || s.Data.IsSnowedUnder) continue;
                    Vector3 centre = s.Data.Position + AreaStore.EffectiveOffset(s.Data.ID);
                    float half = AreaInfo.HalfExtent(s.Data.Type);
                    if (AreaEffectPatch.AreaContains(centre, plotPos, half)) { any = true; break; }
                }
            __result = any;
        }
        catch (Exception e) { Plugin.Log.LogWarning($"[FarmSignSnap] NearbyScarecrow_Post: {e.Message}"); }
    }

    [HarmonyPatch(typeof(Structures_FarmerPlot), "NearbyHarvestTotem")]
    [HarmonyPostfix]
    private static void NearbyHarvestTotem_Post(Structures_FarmerPlot __instance, ref bool __result)
    {
        if (!AreaStore.HasAny) return;
        try
        {
            Vector3 plotPos = __instance.Data.Position;
            var list = StructureManager.GetAllStructuresOfType<Structures_HarvestTotem>();
            bool any = false;
            if (list != null)
                foreach (var s in list)
                {
                    if (s?.Data == null || s.Data.IsCollapsed || s.Data.IsSnowedUnder) continue;
                    Vector3 centre = s.Data.Position + AreaStore.EffectiveOffset(s.Data.ID);
                    float half = AreaInfo.HalfExtent(s.Data.Type);
                    if (AreaEffectPatch.AreaContains(centre, plotPos, half)) { any = true; break; }
                }
            __result = any;
        }
        catch (Exception e) { Plugin.Log.LogWarning($"[FarmSignSnap] NearbyHarvestTotem_Post: {e.Message}"); }
    }

    // ── visual: keep each structure's own range highlight at the offset centre (so the green area
    //    stays pinned instead of snapping back onto the structure after placement). ──
    [HarmonyPatch(typeof(Scarecrow), "Update")]
    [HarmonyPostfix]
    private static void ScarecrowUpdate_Post(Scarecrow __instance)
        => OffsetRange(__instance.Brain?.Data, __instance.RangeSprite);

    [HarmonyPatch(typeof(HarvestTotem), "Update")]
    [HarmonyPostfix]
    private static void HarvestTotemUpdate_Post(HarvestTotem __instance)
        => OffsetRange(__instance.StructureBrain?.Data, __instance.RangeSprite);

    private static void OffsetRange(StructuresData? data, SpriteRenderer? sprite)
    {
        try
        {
            if (data == null || sprite == null) return;
            Vector3 off = AreaStore.EffectiveOffset(data.ID);
            if (off == Vector3.zero) return;
            sprite.transform.localPosition = off;
        }
        catch { }
    }
}
