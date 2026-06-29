using System;
using HarmonyLib;
using UnityEngine;

namespace SoberFurry.FarmSignSnap.Patches;

/// <summary>
/// Propaganda Speaker: FollowerBrain.CheckForSpeakers(speaker) tests whether the follower sits inside
/// a square area (rotated -45°, side Structures_PropagandaSpeaker.EFFECTIVE_DISTANCE) around the
/// speaker's Data.Position. We re-run that test using the speaker's stored OFFSET so the effect
/// follows the pinned area; and we shift the speaker's own range highlight to match.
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
            if (off == Vector3.zero) return; // no custom area → leave vanilla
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
