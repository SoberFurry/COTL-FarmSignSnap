using HarmonyLib;
using UnityEngine;

namespace SoberFurry.FarmSignSnap.Patches;

/// <summary>
/// While the area is pinned (R1), the sign may only be placed inside that area. We force the vanilla
/// validity check false for any tile whose WORLD position is outside the area, so the game refuses
/// placement there (and tints the preview red).
///
/// Note: IsValidPlacement's <c>Position</c> is a GRID index (it is cast to Vector2Int for the tile
/// lookup), NOT a world position — so we resolve the tile and compare its WorldPosition against the
/// (world-space) pinned centre.
/// </summary>
[HarmonyPatch(typeof(PlacementRegion), "IsValidPlacement")]
internal static class ValidityPatch
{
    [HarmonyPostfix]
    private static void Postfix(PlacementRegion __instance, Vector3 Position, ref bool __result)
    {
        if (!__result) return;             // already invalid
        if (!PinController.Pinned) return; // only constrain in pinned mode
        try
        {
            var gridPos = new Vector2Int((int)Position.x, (int)Position.y);
            var tile = __instance.GetTileGridTile(gridPos);
            Vector3 world = tile != null ? tile.WorldPosition : Position;
            if (!AreaEffectPatch.AreaContains(PinController.PinnedCentre, world, PinController.PinnedHalf))
                __result = false;
        }
        catch { }
    }
}
