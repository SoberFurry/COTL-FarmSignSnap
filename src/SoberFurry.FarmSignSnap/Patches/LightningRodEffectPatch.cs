using System;
using HarmonyLib;
using UnityEngine;

namespace SoberFurry.FarmSignSnap.Patches;

/// <summary>
/// Lightning Rod: StructureManager.IsWithinLightningRod(pos) returns the rod whose square area covers
/// pos. We recompute it using each rod's stored OFFSET so the protected area follows the pinned area.
/// </summary>
[HarmonyPatch]
internal static class LightningRodEffectPatch
{
    [HarmonyPatch(typeof(StructureManager), "IsWithinLightningRod")]
    [HarmonyPostfix]
    private static void IsWithin_Post(Vector3 position, ref Structures_LightningRod __result)
    {
        if (!AreaStore.HasAny) return;
        try
        {
            var list = StructureManager.GetAllStructuresOfType<Structures_LightningRod>();
            if (list == null) return;
            foreach (var rod in list)
            {
                if (rod?.Data == null || rod.Data.IsCollapsed) continue;
                Vector3 centre = rod.Data.Position + AreaStore.EffectiveOffset(rod.Data.ID);
                if (AreaEffectPatch.AreaContains(centre, position, AreaInfo.HalfExtent(rod.Data.Type)))
                {
                    __result = rod;
                    return;
                }
            }
            __result = null;
        }
        catch (Exception e) { Plugin.Log.LogWarning($"[FarmSignSnap] IsWithinLightningRod_Post: {e.Message}"); }
    }

    [HarmonyPatch(typeof(Interaction_LightningRod), "Update")]
    [HarmonyPostfix]
    private static void Update_Post(Interaction_LightningRod __instance)
        => VisualOffset.Apply(__instance, __instance.RangeSprite);
}
