using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Pathea.UISystemV2.UIControl;


namespace MTAS.src;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;

    private void Awake()
    {
        // Plugin startup logic
        Logger = base.Logger;

        Harmony harmony = new(MyPluginInfo.PLUGIN_GUID);
        harmony.PatchAll();

        Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");
    }

    [HarmonyPatch]
    class Patch
    {

        [HarmonyPatch(typeof(PlayerBagForGiftPartControl), "CheckItem")]
        [HarmonyPostfix]
        static void OnCheckItem()
        {

        }



    }
}
