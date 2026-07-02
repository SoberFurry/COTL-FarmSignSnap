using System;
using HarmonyLib;
using UnityEngine;

namespace SoberFurry.FarmSignSnap.Patches;

/// <summary>
/// Propaganda Speaker. READ-ONLY: we only override the boolean result of CheckForSpeakers (the
/// follower-side proximity test) using the speaker's stored offset, and reposition the speaker's own
/// range highlight. We never modify any game data field, so this cannot affect saves.
/// </summary>
[HarmonyPatch]
internal static class SpeakerEffectPatch
{
    [HarmonyPatch(typeof(FollowerBrain), "CheckForSpeakers")]
    [HarmonyPostfix]
    private static void CheckForSpeakers_Post(FollowerBrain __instance, Structure __0, ref bool __result)
    {
        if (!AreaStore.HasAny) return;
        try
        {
            var data = __0?.Brain?.Data;
            if (data == null) return;
            Vector3 off = AreaStore.EffectiveOffset(data.ID);
            if (off == Vector3.zero) return;
            Vector3 centre = data.Position + off;
            float half = AreaInfo.HalfExtent(data.Type);
            __result = AreaEffectPatch.AreaContains(centre, __instance.LastPosition, half);
        }
        catch (Exception e) { Plugin.Log.LogWarning($"[FarmSignSnap] CheckForSpeakers_Post: {e.Message}"); }
    }

    [HarmonyPatch(typeof(PropagandaSpeaker), "Update")]
    [HarmonyPostfix]
    private static void SpeakerUpdate_Post(PropagandaSpeaker __instance)
    {
        try
        {
            var data = __instance.Structure?.Brain?.Data;
            var sprite = __instance.RangeSprite;
            if (data == null || sprite == null) return;
            Vector3 off = AreaStore.EffectiveOffset(data.ID);
            if (off == Vector3.zero) return;
            sprite.transform.localPosition = off;
        }
        catch { }
    }
}
