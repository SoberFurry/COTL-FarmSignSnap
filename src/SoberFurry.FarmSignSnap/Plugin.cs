using System;
using System.Security.Permissions;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

#pragma warning disable CS0618
[assembly: SecurityPermission(System.Security.Permissions.SecurityAction.RequestMinimum, SkipVerification = true)]
#pragma warning restore CS0618

namespace SoberFurry.FarmSignSnap;

[BepInPlugin(Guid, "SoberFurry FarmSignSnap", "1.0.0")]
public sealed class Plugin : BaseUnityPlugin
{
    public const string Guid  = "com.soberfurry.cultofthelamb.farmsignsnap";
    private const string LogP = "SoberFurry.FarmSignSnap";

    internal static ManualLogSource Log = null!;
    internal static Plugin Instance     = null!;

    private Harmony _harmony = null!;

    private void Awake()
    {
        Instance = this;
        Log = Logger;
        Log.LogInfo($"[{LogP}] starting v1.0.0");
        try
        {
            _harmony = new Harmony(Guid);
            _harmony.PatchAll(typeof(Plugin).Assembly);
            int n = 0; foreach (var _ in _harmony.GetPatchedMethods()) n++;
            Log.LogInfo($"[{LogP}] loaded. patchedMethods={n}. In move mode: R1 pins the sign's area, L1 = normal move.");
        }
        catch (Exception e) { Log.LogError($"[{LogP}] FATAL (mod inert): {e}"); }
    }

    private void OnDestroy() { try { _harmony?.UnpatchSelf(); } catch { } }

    private void Update()
    {
        try { PinController.Tick(); }
        catch (Exception e) { Log.LogWarning($"[FarmSignSnap] Update: {e.Message}"); }
    }

    internal static bool RU
    {
        get { try { return (I2.Loc.LocalizationManager.CurrentLanguageCode ?? "").StartsWith("ru", StringComparison.OrdinalIgnoreCase); } catch { return false; } }
    }
}
