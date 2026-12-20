using MelonLoader;

[assembly: MelonInfo(typeof(LMDModMenu.Mod), "LMD Mod Menu", LMDModMenu.Mod.Version, "Visual (inspired by DevdudeX)")]
[assembly: MelonGame("Megagon Industries", "Lonely Mountains: Downhill")]

namespace LMDModMenu;

/// <summary>MelonLoader entry point. Adds a Mods category to the game's Options screen for every MelonLoader mod's settings.</summary>
public class Mod : MelonMod
{
    public const string Version = "1.0.0";

    internal static MelonLogger.Instance Log { get; private set; }

    public override void OnInitializeMelon()
    {
        Log = LoggerInstance;
        LogWindow.Init();
    }

    /// <summary>Shows a camera value or view as short text when Show Values is on. Other mods call it by name, through reflection.</summary>
    public static void Show(string text) => ValueDisplay.Show(text);

    public override void OnUpdate()
    {
        ModsCategory.Guarded(ModsCategory.Update);
        ValueDisplay.Update();
    }

    public override void OnLateUpdate() => ModsCategory.Guarded(ModsCategory.LateUpdate);
}
