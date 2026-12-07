using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Pathea.CreationNs;
using Pathea.FrameworkNs;
using Pathea.ItemNs;
using Pathea.MuseumNs;
using Pathea.SendGiftNs;
using Pathea.UISystemV2.UI;
using Pathea.UISystemV2.UIControl;
using TMPro;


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
        static void OnPlayerBagForGiftPartControlCheckItem(PlayerBagForGiftPartControl __instance, int index, ref bool __result)
        {
            if (index < 0)
                return;

            var ui = Traverse.Create(__instance).Property("UIRef").GetValue<StoragePartUI>();
            var item = __instance.CurItemContainer.GetDisplayInfo(index).Item;
            var npc = __instance.CurNpc;

            if (ui == null || ui.FilterMode != FilterType.CanGiveGift || item == null || npc == null)
            {
                return;
            }

            var gifts = Module<SendGiftModule>.Self;
            __result = gifts.CanSendGift(item);

            if (!__result)
                return;

            int preference = gifts.GetCurLikeIndex(npc.id, item.PrototypeId);

            __result = preference >= 2;
        }


        [HarmonyPatch(typeof(HandBookListPageBarUI), "Set")]
        [HarmonyPostfix]
        static void OnSet(HandBookListPageBarUI __instance, int index, ItemPrototype config, CreationConfig creationConfig, bool isLock)
        {
            if (isLock || config == null)
                return;

            MuseumModule museum = Module<MuseumModule>.Self;

            if (museum == null)
                return;

            bool donated = museum.HasExhibi(config.id);
            bool canDonate = museum.CanSubmit(config.id);

            if (!donated && !canDonate)
                return;

            var nameText = (TextMeshProUGUI)AccessTools.Field(typeof(HandBookListPageBarUI), "nameText")
                .GetValue(__instance);

            nameText.text += donated
                ? "<sup>D</sup>"
                : "<sup>N</sup>";
        }

    }

}
