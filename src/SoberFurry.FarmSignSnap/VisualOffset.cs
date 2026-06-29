using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SoberFurry.FarmSignSnap;

/// <summary>
/// Shifts a structure's range highlight (RangeSprite) by its stored area offset, so the green area
/// stays where it was pinned. The structure reference is found by reflection so this works for any
/// Interaction subclass (each stores it under a slightly different field name).
/// </summary>
internal static class VisualOffset
{
    public static void Apply(Component interaction, SpriteRenderer? sprite)
    {
        try
        {
            if (interaction == null || sprite == null) return;
            var data = FindData(interaction);
            if (data == null) return;
            Vector3 off = AreaStore.EffectiveOffset(data.ID);
            if (off == Vector3.zero) return;
            sprite.transform.localPosition = off;
        }
        catch { }
    }

    private static StructuresData? FindData(Component c)
    {
        var t = c.GetType();
        FieldInfo? f = AccessTools.Field(t, "Structure")
                    ?? AccessTools.Field(t, "structure")
                    ?? AccessTools.Field(typeof(Interaction), "structure");
        var st = f?.GetValue(c) as Structure;
        return st?.Brain?.Data;
    }
}
