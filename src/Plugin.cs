using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Pathea.AnimalCardFight;
using Pathea.CreationNs;
using Pathea.FrameworkNs;
using Pathea.ItemNs;
using Pathea.MuseumNs;
using Pathea.SendGiftNs;
using Pathea.UISystemV2.UI;
using Pathea.UISystemV2.UIControl;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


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

        [HarmonyPatch(typeof(LoadingMaskForStart), "DisplayWarning")]
        [HarmonyPrefix]
        static bool OnLoadingMaskForStartDisplayWarning(LoadingMaskForStart __instance)
        {
            var logoField = AccessTools.Field(typeof(LoadingMaskForStart), "logo");
            var logo = (GameObject)logoField.GetValue(__instance);
            logo?.SetActive(false);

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


        [HarmonyPatch(typeof(AnimalCardFightPartUI), "SetGroup")]
        [HarmonyPostfix]
        static void OnAnimalCardFightPartUISetGroup(AnimalCardFightPartUI __instance, bool state)
        {
            var cards = Traverse.Create(__instance)
                .Field("playerCards")
                .GetValue<List<PlayerCardElement>>();

            if (cards == null) return;

            CardType[] priority =
            {
                CardType.elephants,
                CardType.wolves,
                CardType.mice,
                CardType.cats
            };

            var bestType = priority.FirstOrDefault(type =>
                cards.Any(card => card != null && card.card == type));

            bool hasBest = cards.Any(card => card != null && card.card == bestType);

            foreach (var card in cards.Where(card => card != null))
                card.GetComponent<Image>().color =
                    hasBest && card.card == bestType ? Color.white : Color.gray;
        }

        [HarmonyPatch(typeof(AnimalCardFightPartUI), "SePlayertAnimation")]
        [HarmonyPrefix]
        static void OnAnimalCardFightPartUISePlayertAnimation(AnimalCardFightPartUI __instance, int index)
        {
            var cards = Traverse.Create(__instance)
                .Field("playerCards")
                .GetValue<List<PlayerCardElement>>();

            if (cards == null || index < 0 || index >= cards.Count) return;

            var image = cards[index]?.GetComponent<Image>();
            if (image != null)
                image.color = Color.white;
        }

    }

}
