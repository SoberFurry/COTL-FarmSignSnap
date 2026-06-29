using HarmonyLib;

namespace SoberFurry.FarmSignSnap.Patches;

[HarmonyPatch]
internal static class SaveLoadPatch
{
    [HarmonyPatch(typeof(SaveAndLoad), nameof(SaveAndLoad.Load), new[] { typeof(int) })]
    [HarmonyPostfix]
    private static void Load_Post(int saveSlot) => AreaStore.Load(saveSlot);
}
