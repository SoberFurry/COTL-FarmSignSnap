using UnityEngine;

namespace SoberFurry.FarmSignSnap;

/// <summary>
/// Per-structure-type info about its effect area (all areas are squares rotated -45°, like the farm
/// sign). Centralises which structure types this mod supports and how big their area is, so the pin
/// UX, the constraint and the highlight all share one source of truth.
/// </summary>
internal static class AreaInfo
{
    // Type ids
    public const int FARM_PLOT_SIGN = 138;
    public const int SCARECROW      = 136;
    public const int SCARECROW_2    = 174;
    public const int HARVEST_TOTEM  = 137;
    public const int HARVEST_TOTEM_2 = 175;
    public const int PROPAGANDA_SPEAKER = 165;
    public const int LIGHTNING_ROD   = 410;
    public const int LIGHTNING_ROD_2 = 415;

    public static bool IsSupported(int type) => BoxSize((StructureBrain.TYPES)type) > 0f;

    /// <summary>Full side length of the (square) effect area in world units, matching vanilla.</summary>
    public static float BoxSize(StructureBrain.TYPES type)
    {
        switch ((int)type)
        {
            case FARM_PLOT_SIGN: return 5f;
            case SCARECROW:
            case SCARECROW_2:
                try { return Scarecrow.EFFECTIVE_DISTANCE(type); } catch { return 9f; }
            case HARVEST_TOTEM:
            case HARVEST_TOTEM_2:
                try { return HarvestTotem.EFFECTIVE_DISTANCE; } catch { return 7f; }
            case PROPAGANDA_SPEAKER:
                try { return Structures_PropagandaSpeaker.EFFECTIVE_DISTANCE; } catch { return 7f; }
            case LIGHTNING_ROD:
                try { return Interaction_LightningRod.EFFECTIVE_DISTANCE_LVL1; } catch { return 5f; }
            case LIGHTNING_ROD_2:
                try { return Interaction_LightningRod.EFFECTIVE_DISTANCE_LVL2; } catch { return 7f; }
            default: return 0f;
        }
    }

    /// <summary>Half-extent of the area (along each rotated axis).</summary>
    public static float HalfExtent(StructureBrain.TYPES type) => BoxSize(type) * 0.5f;

    /// <summary>How far the structure's cell may sit from the area centre (leaves a half-cell margin).</summary>
    public static float MoveLimit(StructureBrain.TYPES type)
    {
        float h = HalfExtent(type) - 0.5f;
        return h < 0f ? 0f : h;
    }
}
