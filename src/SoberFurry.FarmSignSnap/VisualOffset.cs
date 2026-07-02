using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SoberFurry.FarmSignSnap;

/// <summary>
/// Shifts a structure's range highlight (RangeSprite) by its stored area offset, so the green area
/// stays where it was pinned. Visual only — never touches game data, so it cannot affect saves.
///
/// The structure reference is found per type via a cached accessor (property OR field). Using plain
/// System.Reflection (not Harmony's AccessTools) and caching the result — including "not found" — so a
/// missing accessor is resolved once and never spams warnings every frame.
/// </summary>
internal static class VisualOffset
{
    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly Dictionary<Type, Func<Component, StructuresData?>?> _cache = new();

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
        if (!_cache.TryGetValue(t, out var getter))
        {
            getter = BuildGetter(t);
            _cache[t] = getter;
        }
        return getter?.Invoke(c);
    }

    private static Func<Component, StructuresData?>? BuildGetter(Type t)
    {
        try
        {
            // Property "Structure" (e.g. Interaction_AddFuel.Structure).
            var prop = t.GetProperty("Structure", Flags);
            if (prop != null && typeof(Structure).IsAssignableFrom(prop.PropertyType))
                return c => (prop.GetValue(c) as Structure)?.Brain?.Data;

            // Field "Structure" / "structure" on the type or the Interaction base.
            FieldInfo? f = t.GetField("Structure", Flags)
                        ?? t.GetField("structure", Flags)
                        ?? typeof(Interaction).GetField("structure", Flags);
            if (f != null && typeof(Structure).IsAssignableFrom(f.FieldType))
                return c => (f.GetValue(c) as Structure)?.Brain?.Data;
        }
        catch { }
        return null; // cached: never retried, no per-frame reflection / warnings
    }
}
