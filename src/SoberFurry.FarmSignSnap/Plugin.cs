using System;
using System.Security.Permissions;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

#pragma warning disable CS0618
[assembly: SecurityPermission(System.Security.Permissions.SecurityAction.RequestMinimum, SkipVerification = true)]
#pragma warning restore CS0618

namespace SoberFurry.FarmSignSnap;

[BepInPlugin(Guid, "SoberFurry FarmSignSnap", "1.1.0")]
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
        Log.LogInfo($"[{LogP}] starting v1.1.0");
        try
        {
            // Gamepad button indices differ by controller/connection (wired XInput: L1=4, R1=5).
            // Configurable so wireless/other pads work; keyboard [ and ] always work too.
            var cR1 = Config.Bind("Input", "R1Button", 5, "Gamepad button index that PINS the area (R1). Wired XInput = 5. Enable DiagnosticInput to find yours.");
            var cL1 = Config.Bind("Input", "L1Button", 4, "Gamepad button index for NORMAL move (L1). Wired XInput = 4.");
            var cReset = Config.Bind("Input", "ResetButton", 3, "Gamepad button index that RECENTRES the area onto the structure (offset → 0). XInput Y = 3. Keyboard: backslash. Set -1 to disable.");
            var cDiag = Config.Bind("Input", "DiagnosticInput", false, "While moving a structure, log every gamepad button index pressed (to discover L1/R1 on your controller).");
            PinController.R1Button = cR1.Value;
            PinController.L1Button = cL1.Value;
            PinController.ResetButton = cReset.Value;
            PinController.Diagnostic = cDiag.Value;

            _harmony = new Harmony(Guid);
            _harmony.PatchAll(typeof(Plugin).Assembly);
            int n = 0; foreach (var _ in _harmony.GetPatchedMethods()) n++;
            Log.LogInfo($"[{LogP}] loaded. patchedMethods={n}. Move mode: R1(btn {cR1.Value})/] pins area, L1(btn {cL1.Value})/[ normal. diag={cDiag.Value}");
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
