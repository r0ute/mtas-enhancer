
using System.Collections.Generic;
using System.Linq;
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
        private static HashSet<int> museumSubmittedItemsCache;

        private static void RebuildMuseumSubmittedItemsCache(MuseumModule museum)
        {
            museumSubmittedItemsCache = [.. museum.submitExhibitionItem
                .Where(item => item?.itemInstance != null)
                .Select(item => item.itemInstance.PrototypeId)];

            Logger.LogDebug($"RebuildMuseumSubmittedItemsCache: {museumSubmittedItemsCache.Count} items");
        }

        [HarmonyPatch(typeof(MuseumModule), "Deserialize")]
        [HarmonyPostfix]
        static void OnMuseumModuleInit(MuseumModule __instance)
        {
            RebuildMuseumSubmittedItemsCache(__instance);
        }

        [HarmonyPatch(typeof(MuseumModule), "AddSubmitItem")]
        [HarmonyPostfix]
        static void OnAddSubmitItem(ItemInstance item)
        {
            if (item == null)
                return;

            museumSubmittedItemsCache?.Add(item.PrototypeId);
            Logger.LogDebug($"OnAddSubmitItem: {museumSubmittedItemsCache.Count} items");
        }

        [HarmonyPatch(typeof(MuseumModule), nameof(MuseumModule.CanSubmit))]
        [HarmonyPrefix]
        static bool OnMuseumModuleCanSubmit(MuseumModule __instance, int itemId, ref bool __result)
        {
            if (ExhibitionItemBaseData.Get(itemId) == null)
            {
                __result = false;
                return false;
            }

            if (museumSubmittedItemsCache == null)
                RebuildMuseumSubmittedItemsCache(__instance);

            Logger.LogDebug($"OnMuseumModuleCanSubmit: {museumSubmittedItemsCache.Count} items");
            __result = !museumSubmittedItemsCache.Contains(itemId);
            return false;
        }

        [HarmonyPatch(typeof(PlayerBagForGiftPartControl), "CheckItem")]
        [HarmonyPostfix]
        static void OnPlayerBagForGiftPartControlCheckItem(PlayerBagForGiftPartControl __instance, int index, ref bool __result)
        {
            if (index < 0)
                return;

            var ui = Traverse.Create(__instance).Property("UIRef").GetValue<StoragePartUI>();

            if (ui == null || ui.FilterMode != FilterType.CanGiveGift)
                return;

            var npc = __instance.CurNpc;

            if (npc == null)
                return;

            var item = __instance.CurItemContainer.GetDisplayInfo(index).Item;

            if (item == null)
                return;

            var gifts = Module<SendGiftModule>.Self;

            if (gifts == null)
            {
                __result = false;
                return;
            }

            if (!gifts.CanSendGift(item))
            {
                __result = false;
                return;
            }

            __result = gifts.GetCurLikeIndex(npc.id, item.PrototypeId) >= 2;
        }

        [HarmonyPatch(typeof(HandBookListPageBarUI), "Set")]
        [HarmonyPostfix]
        static void OnSet(HandBookListPageBarUI __instance, int index, ItemPrototype config, CreationConfig creationConfig, bool isLock)
        {
            if (isLock || config == null)
                return;

            var museum = Module<MuseumModule>.Self;

            if (museum == null || !museum.CanSubmit(config.id))
                return;

            Traverse.Create(__instance)
                .Field("nameText")
                .GetValue<TextMeshProUGUI>()
                .text += "<b><sup>N</sup></b>";
        }
    }
}
