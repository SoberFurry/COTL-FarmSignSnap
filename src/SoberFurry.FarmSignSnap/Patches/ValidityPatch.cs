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
            // Constrain in TILE space (symmetric) — world distance is asymmetric on the iso grid.
            var g = PinController.PinnedGrid;
            int n = PinController.PinnedTileRadius;
            int gx = Mathf.RoundToInt(Position.x);
            int gy = Mathf.RoundToInt(Position.y);
            if (Mathf.Abs(gx - g.x) > n || Mathf.Abs(gy - g.y) > n)
                __result = false;
        }
        catch { }
    }
}
