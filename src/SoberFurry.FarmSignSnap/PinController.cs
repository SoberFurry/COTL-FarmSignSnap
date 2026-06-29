using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SoberFurry.FarmSignSnap;

/// <summary>
/// Runs while you are in the vanilla "move building" mode dragging a farm sign.
///   • Default (L1 / unpinned): the effect area moves with the sign (vanilla, keeping any saved offset).
///   • R1 → pin: the area stays fixed on the floor at its current spot; you keep moving only the sign,
///     constrained so it can't leave the area (cells outside light up red via vanilla validity).
///   • L1 → unpin again: area follows the sign once more, keeping the current relative position.
/// The sign itself is moved by vanilla (grid handled by MoveBuilding); we only manage the offset,
/// the pinned highlight, and the placement constraint.
/// </summary>
internal static class PinController
{
    private const int MOVING = 4; // PlacementRegion.Mode.Moving

    private static int        _signId = -1;
    private static StructureBrain.TYPES _type;
    private static bool       _pinned;
    private static Vector3    _pinnedCentre;
    private static Vector2Int _pinnedGrid;
    private static GameObject? _highlight;

    private static readonly FieldInfo? CstmField =
        AccessTools.Field(typeof(PlacementRegion), "CurrentStructureToMove");

    internal static Structure? MoveTarget(PlacementRegion pr) => CstmField?.GetValue(pr) as Structure;

    /// <summary>World point → nearest grid tile index (symmetric in tile space, unlike world distance).</summary>
    internal static Vector2Int WorldToGrid(PlacementRegion pr, Vector3 world)
    {
        try
        {
            Vector3 local = pr.transform.InverseTransformPoint(world);
            return new Vector2Int(Mathf.RoundToInt(local.x), Mathf.RoundToInt(local.y));
        }
        catch { return default; }
    }

    /// <summary>Snap a world point to the centre of the nearest grid tile (so the area aligns to cells).</summary>
    private static Vector3 SnapToTile(PlacementRegion pr, Vector3 world)
    {
        try
        {
            var tile = pr.GetTileGridTile(WorldToGrid(pr, world));
            if (tile != null) return tile.WorldPosition;
        }
        catch { }
        return world;
    }

    public static bool      Pinned         => _pinned;
    public static int       PinnedSignId   => _pinned ? _signId : -1;
    public static Vector3   PinnedCentre   => _pinnedCentre;
    public static float     PinnedHalf     => _pinned ? AreaInfo.HalfExtent(_type) : 0f;
    public static Vector2Int PinnedGrid     => _pinnedGrid;
    /// <summary>Half-size of the area in TILES (symmetric box around the centre tile).</summary>
    public static int       PinnedTileRadius => _pinned ? Mathf.FloorToInt(AreaInfo.BoxSize(_type) / 2f) : 0;

    // ── input via Rewired (the game uses Rewired, so Unity's Input doesn't see the gamepad).
    //    L1/R1 are physical button element indices (XInput/most pads: L1=4, R1=5). Keyboard
    //    fallback uses [ and ] (E/Q clash with the game's select/cancel). ──
    internal static int L1Button = 4;
    internal static int R1Button = 5;
    internal static int ResetButton = 3; // recenter the area onto the structure
    internal static bool Diagnostic;

    private static Rewired.Controller? Pad()
    {
        try
        {
            var pf = PlayerFarming.Instance;
            var p = pf != null ? pf.rewiredPlayer : null;
            if (p == null) return null;
            var c = p.controllers.GetLastActiveController(Rewired.ControllerType.Joystick);
            if (c != null) return c;
            var js = p.controllers.Joysticks;
            return js != null && js.Count > 0 ? js[0] : null;
        }
        catch { return null; }
    }

    private static bool R1Down()
    {
        if (Input.GetKeyDown(KeyCode.RightBracket)) return true;
        var pad = Pad(); return pad != null && R1Button < pad.buttonCount && pad.GetButtonDown(R1Button);
    }

    private static bool L1Down()
    {
        if (Input.GetKeyDown(KeyCode.LeftBracket)) return true;
        var pad = Pad(); return pad != null && L1Button < pad.buttonCount && pad.GetButtonDown(L1Button);
    }

    private static bool ResetDown()
    {
        if (Input.GetKeyDown(KeyCode.Backslash)) return true;
        var pad = Pad();
        return pad != null && ResetButton >= 0 && ResetButton < pad.buttonCount && pad.GetButtonDown(ResetButton);
    }

    // Actions that fire together with the place/confirm (A) button — pure noise for L1/R1 hunting.
    private static readonly System.Collections.Generic.HashSet<int> NoiseActions =
        new() { 0, 1, 2, 9, 35, 38, 64, 69, 76, 85 };
    private static readonly System.Collections.Generic.HashSet<int> _seenAction = new();

    private static void LogJoystickButtons()
    {
        try
        {
            var pf = PlayerFarming.Instance;
            var p = pf != null ? pf.rewiredPlayer : null;
            if (p == null) return;

            // (a) raw buttons on every joystick (de-noised: skip the A button index 0)
            var js = p.controllers.Joysticks;
            if (js != null)
                for (int ji = 0; ji < js.Count; ji++)
                {
                    var j = js[ji];
                    if (j == null) continue;
                    for (int b = 1; b < j.buttonCount; b++)
                        if (j.GetButtonDown(b))
                            Plugin.Log.LogInfo($"[FarmSignSnap] >>> JOY[{ji}] button {b}");
                }

            // (b) game actions — log each once per real press, skipping the confirm-button cluster.
            for (int id = 0; id < 120; id++)
            {
                bool held = p.GetButton(id);
                if (held && _seenAction.Add(id))
                {
                    if (!NoiseActions.Contains(id))
                        Plugin.Log.LogInfo($"[FarmSignSnap] >>> ACTION {id}");
                }
                else if (!held) _seenAction.Remove(id);
            }
        }
        catch (Exception e) { Plugin.Log.LogWarning($"[FarmSignSnap] diag: {e.Message}"); }
    }

    public static void Tick()
    {
        try
        {
            var pr = PlacementRegion.Instance;
            if (pr == null || (int)pr.CurrentMode != MOVING) { Leave(); return; }

            var st = MoveTarget(pr);
            if (st?.Brain?.Data == null || !AreaInfo.IsSupported((int)st.Brain.Data.Type)) { Leave(); return; }

            int id = st.Brain.Data.ID;
            if (id != _signId)
            {
                Leave();
                _signId = id;
                _type = st.Brain.Data.Type;
                _pinned = false;

                // If this structure already has a saved area offset, pin the area at its fixed world
                // spot immediately — so the area stays put and you can move the structure to its centre
                // (which zeroes the offset). Otherwise it's a plain centred structure.
                Vector3 savedOff = AreaStore.Get(id);
                if (savedOff != Vector3.zero)
                {
                    _pinnedCentre = SnapToTile(pr, st.Brain.Data.Position + savedOff);
                    _pinnedGrid = WorldToGrid(pr, _pinnedCentre);
                    _pinned = true;
                    SpawnHighlight(st);
                }
                Plugin.Log.LogInfo($"[FarmSignSnap] moving structure id={id} type={(int)_type} autoPinned={_pinned}");
            }

            if (Diagnostic) LogJoystickButtons();

            Vector3 preview = pr.PlacementPosition; preview.z = 0f;

            if (R1Down() && !_pinned)
            {
                // Pin the area where it currently is (sign preview + current offset), snapped to a cell.
                Vector3 off = AreaStore.EffectiveOffset(id);
                _pinnedCentre = SnapToTile(pr, preview + off);
                _pinnedGrid = WorldToGrid(pr, _pinnedCentre);
                _pinned = true;
                SpawnHighlight(st);
                Plugin.Log.LogInfo($"[FarmSignSnap] PIN centre={_pinnedCentre} grid={_pinnedGrid}");
            }
            else if (L1Down() || ResetDown())
            {
                // L1 / reset = NORMAL: area goes back ONTO the structure (offset → 0).
                _pinned = false;
                DestroyHighlight();
                AreaStore.Reset(id);
                AreaStore.SetLive(id, Vector3.zero);
                Plugin.Log.LogInfo("[FarmSignSnap] NORMAL (area recentred on structure)");
            }

            if (_pinned)
            {
                // Live offset keeps the area glued to the pinned centre while the sign drags.
                AreaStore.SetLive(id, _pinnedCentre - preview);
                UpdateHighlight();
            }
            else
            {
                // Area follows the sign, keeping the saved offset.
                AreaStore.SetLive(id, AreaStore.Get(id));
            }
        }
        catch (Exception e) { Plugin.Log.LogWarning($"[FarmSignSnap] PinController: {e.Message}"); Leave(); }
    }

    /// <summary>Called by MovePatch right after the sign is placed: commit the offset.</summary>
    public static void OnPlaced(int signId, Vector3 finalSignPos)
    {
        try
        {
            Vector3 off = _pinned && signId == _signId
                ? _pinnedCentre - finalSignPos      // pinned: area stayed, sign moved
                : AreaStore.EffectiveOffset(signId); // normal: keep current offset
            // Snap the resulting area centre to a grid cell so it can't sit on a fractional offset.
            var pr = PlacementRegion.Instance;
            if (off != Vector3.zero && pr != null)
                off = SnapToTile(pr, finalSignPos + off) - finalSignPos;
            // Safety: never commit an offset that would put the sign outside its own area.
            if (off != Vector3.zero && !Patches.AreaEffectPatch.AreaContains(finalSignPos + off, finalSignPos, AreaInfo.HalfExtent(_type)))
                off = Vector3.zero;
            AreaStore.Set(signId, off);
            Plugin.Log.LogInfo($"[FarmSignSnap] placed id={signId} offset={off}");
        }
        catch (Exception e) { Plugin.Log.LogWarning($"[FarmSignSnap] OnPlaced: {e.Message}"); }
        finally { Leave(); }
    }

    private static void Leave()
    {
        if (_signId == -1 && _highlight == null) return;
        AreaStore.ClearLive();
        DestroyHighlight();
        _signId = -1;
        _pinned = false;
    }

    // ── pinned-area highlight: a filled translucent green diamond (5×5 rotated -45°). The real
    //    sign's sprite is disabled during a move, so we build our own. ──
    private static Sprite? _squareSprite;

    private static Sprite SquareSprite()
    {
        if (_squareSprite != null) return _squareSprite;
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var px = new Color[16];
        for (int i = 0; i < px.Length; i++) px[i] = Color.white;
        tex.SetPixels(px);
        tex.Apply();
        // pixelsPerUnit = 4 → sprite is 1×1 world unit; we then scale to 5.
        _squareSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return _squareSprite;
    }

    private static void SpawnHighlight(Structure sign)
    {
        try
        {
            DestroyHighlight();
            var go = new GameObject("FarmSignSnap_PinnedArea");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _highlight = go;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SquareSprite();
            sr.color = new Color(0.25f, 1f, 0.4f, 0.30f); // translucent green
            sr.sortingLayerName = "Default";
            sr.sortingOrder = 32000;
            go.transform.rotation = Quaternion.Euler(0, 0, -45f);
            float size = AreaInfo.BoxSize(_type);
            if (size <= 0f) size = 5f;
            go.transform.localScale = new Vector3(size, size, 1f); // area size in world units
            UpdateHighlight();
        }
        catch (Exception e) { Plugin.Log.LogWarning($"[FarmSignSnap] SpawnHighlight: {e.Message}"); }
    }

    private static void UpdateHighlight()
    {
        if (_highlight != null)
            _highlight.transform.position = new Vector3(_pinnedCentre.x, _pinnedCentre.y, 0f);
    }

    private static void DestroyHighlight()
    {
        if (_highlight != null) { UnityEngine.Object.Destroy(_highlight); _highlight = null; }
    }

}
