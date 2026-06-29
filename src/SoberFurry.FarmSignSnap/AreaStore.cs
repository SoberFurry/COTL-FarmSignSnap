using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace SoberFurry.FarmSignSnap;

/// <summary>
/// Per-sign OFFSET of the effect area relative to the sign (areaCentre = signPosition + offset).
/// Offset zero = vanilla (area on the sign). Persisted per save slot.
/// </summary>
internal static class AreaStore
{
    /// <summary>Sign occupies 1 cell inside a 5×5 area → its centre may sit up to ~2 cells away.</summary>
    public const float MaxRadius = 2.0f;

    private static readonly Dictionary<int, Vector3> _offsets = new();
    private static string? _path;

    // Live offset of the sign currently being edited (not yet committed).
    private static int _liveId = -1;
    private static Vector3 _liveOffset;

    public static bool HasAny => _offsets.Count > 0 || _liveId != -1;

    public static Vector3 Get(int signId) => _offsets.TryGetValue(signId, out var o) ? o : Vector3.zero;

    /// <summary>Offset used for effect/visual: live while editing, else committed, else zero.</summary>
    public static Vector3 EffectiveOffset(int signId)
    {
        if (signId == _liveId) return _liveOffset;
        return _offsets.TryGetValue(signId, out var o) ? o : Vector3.zero;
    }

    public static bool IsLive(int signId) => signId == _liveId;

    public static void SetLive(int signId, Vector3 offset) { _liveId = signId; _liveOffset = offset; }
    public static void ClearLive() { _liveId = -1; }

    public static void Set(int signId, Vector3 offset)
    {
        if (offset.sqrMagnitude < 0.0001f) _offsets.Remove(signId);
        else _offsets[signId] = offset;
        Save();
    }

    public static void Reset(int signId) { if (_offsets.Remove(signId)) Save(); }

    // ── persistence ──────────────────────────────────────────────────────────────────────────
    public static void Load(int slot)
    {
        try
        {
            _offsets.Clear();
            _liveId = -1;
            _path = Path.Combine(Application.persistentDataPath, "saves",
                $"SoberFurry.FarmSignSnap.v2.slot{slot}.json");
            if (!File.Exists(_path)) { Plugin.Log.LogInfo("[AreaStore] no saved offsets."); return; }

            var raw = JsonConvert.DeserializeObject<Dictionary<int, float[]>>(File.ReadAllText(_path));
            if (raw != null)
                foreach (var kv in raw)
                    if (kv.Value is { Length: 3 })
                        _offsets[kv.Key] = new Vector3(kv.Value[0], kv.Value[1], kv.Value[2]);
            Plugin.Log.LogInfo($"[AreaStore] Loaded {_offsets.Count} offset(s) for slot {slot}.");
        }
        catch (System.Exception e) { Plugin.Log.LogWarning($"[AreaStore] Load failed: {e.Message}"); }
    }

    private static void Save()
    {
        try
        {
            if (_path == null) return;
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var raw = new Dictionary<int, float[]>();
            foreach (var kv in _offsets) raw[kv.Key] = new[] { kv.Value.x, kv.Value.y, kv.Value.z };
            File.WriteAllText(_path, JsonConvert.SerializeObject(raw));
        }
        catch (System.Exception e) { Plugin.Log.LogWarning($"[AreaStore] Save failed: {e.Message}"); }
    }
}
