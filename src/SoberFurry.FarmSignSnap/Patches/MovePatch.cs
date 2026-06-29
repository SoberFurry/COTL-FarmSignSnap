using HarmonyLib;

namespace SoberFurry.FarmSignSnap.Patches;

/// <summary>
/// MoveBuilding finalises a relocation (sets Data.Position, re-adds to grid) and then NULLS
/// CurrentStructureToMove at its very end. So we capture the sign in a prefix (before it's cleared)
/// and commit the area offset in the postfix (when Data.Position is already the final position).
/// </summary>
[HarmonyPatch(typeof(PlacementRegion), "MoveBuilding")]
internal static class MovePatch
{
    private const int FARM_PLOT_SIGN = 138;
    private static Structure? _captured;

    [HarmonyPrefix]
    private static void Prefix(PlacementRegion __instance)
    {
        try
        {
            var st = PinController.MoveTarget(__instance);
            _captured = st?.Brain?.Data != null && (int)st.Brain.Data.Type == FARM_PLOT_SIGN ? st : null;
        }
        catch { _captured = null; }
    }

    [HarmonyPostfix]
    private static void Postfix()
    {
        try
        {
            var st = _captured;
            _captured = null;
            if (st?.Brain?.Data == null) return;
            PinController.OnPlaced(st.Brain.Data.ID, st.Brain.Data.Position);
        }
        catch (System.Exception e) { Plugin.Log.LogWarning($"[FarmSignSnap] MovePatch: {e.Message}"); }
    }
}
