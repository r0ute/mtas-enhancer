using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Pathea.SendGiftNs;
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
        static void OnCheckItem(PlayerBagForGiftPartControl __instance, int index, ref bool __result)
        {
            (__instance.UIRef.FilterMode != FilterType.CanGiveGift)
            return;

            if (!__result || index < 0)
                return;

            var item = __instance.CurItemContainer.GetDisplayInfo(index).Item;

            if (item == null)
            {
                __result = false;
                return;
            }

            var sendGift = Module<SendGiftModule>.Self;

            int likeIndex = sendGift.GetCurLikeIndex(
                __instance.CurNpc.id,
                item.PrototypeId
            );

            // Keep only liked/loved gifts.
            // Adjust these values if the game's like-index enum uses
            // different numeric values.
            __result = likeIndex == 1 || likeIndex == 2;
        }



    }
}
