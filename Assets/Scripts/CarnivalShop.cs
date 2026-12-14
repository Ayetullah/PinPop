using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PinPop
{
    internal sealed class CarnivalShop
    {
        static readonly string[] PreviewColors = { "F3E0DB", "F1DFCE", "E9DEF1", "E2DCEF" };
        readonly IHudPurchases purchases;
        readonly Image[] catalogBorders = new Image[PinPopEconomy.BallPrices.Length];
        readonly CarnivalPurchaseButton[] ballOffers = new CarnivalPurchaseButton[PinPopEconomy.BallPrices.Length];
        readonly Button[] ballButtons = new Button[PinPopEconomy.BallPrices.Length];
        readonly Text swapInventory, swapMessage;
        readonly Button swapConfirm;
        readonly CarnivalPurchaseButton swapOffer;

        public CarnivalShop(Transform store, Transform sheet, IPopupPresentation presentation, IHudPurchases purchases,
            UnityAction closeStore, UnityAction closeSwap)
        {
            this.purchases = purchases;
            var catalog = CarnivalPopup.Custom(store,presentation,"TOP MAĞAZASI",480,closeStore);
            catalog.UseExternalFade = true;
            catalog.CloseButton.name = "CLOSE_SHOP";
            catalog.Content.name = "Catalog card";
            catalog.Body.text = "Her renk için kozmetik stiller.";
            catalog.Body.fontSize = 12;
            catalog.Body.rectTransform.anchoredPosition = new Vector2(24,-88);
            catalog.Body.rectTransform.sizeDelta = new Vector2(274,26);
            for (int i = 0; i < ballButtons.Length; i++)
            {
                int id = i;
                float x = 22 + i % 2 * 145, y = 130 + i / 2 * 168;
                var border = catalog.Plate("Ball card " + i,catalog.Content,x,y,133,156,"DDC9A2",14);
                catalogBorders[i] = border;
                var tile = catalog.Plate("Ball card inset " + i,border.transform,1.5f,1.5f,130,153,"FFFAEF",12);
                catalog.Plate("Ball display " + i,tile.transform,9,8,112,71,PreviewColors[i],11);
                var shadow = catalog.Plate("Ball display shadow " + i,tile.transform,43,64,44,7,"000000",4);
                shadow.color = new Color(.25f,.13f,.22f,.18f);
                catalog.Picture("Catalog ball " + i,tile.transform,36,11,58,58,BallLooks.Icon(i,0));
                catalog.Copy("Ball name " + i,tile.transform,7,79,116,20,PinPopEconomy.BallNames[i],15);
                var button = catalog.PurchaseButton("BALL_BUY_" + i,tile.transform,9,92,112,35,PinPopEconomy.BallPrices[i],()=>SelectBall(id));
                button.targetGraphic.rectTransform.anchoredPosition = Vector2.down*8;
                ballButtons[i] = button;
                ballOffers[i] = button.GetComponent<CarnivalPurchaseButton>();
            }

            var swap = CarnivalPopup.Custom(sheet,presentation,"SWAP HAKKI",370,closeSwap);
            swap.UseExternalFade = true;
            swap.CloseButton.name = "SWAP_BUY_CANCEL";
            var card = swap.Content;
            card.name = "Swap card";
            swap.Plate("Swap emblem rim",card,126,104,70,70,"D9BA77",35);
            swap.Plate("Swap emblem",card,129,107,64,64,"EADAF2",32);
            CrispUI.Icon("Swap emblem arrows",card,143,122,36,36,CrispIcon.Kind.Swap,Art.Hex("79589C"));
            swapInventory = swap.Copy("Swap current",card,24,183,274,34,"",15);
            swapMessage = swap.Copy("Swap purchase note",card,28,224,266,30,"",13,false);
            swapConfirm = swap.PurchaseFooter("SWAP_BUY_CONFIRM",44,PinPopEconomy.SwapCost,()=>purchases.BuySwap());
            swapOffer = swapConfirm.GetComponent<CarnivalPurchaseButton>();
        }

        public void Refresh(int coins, bool canAct)
        {
            for (int i = 0; i < ballButtons.Length; i++)
            {
                bool owned = purchases.OwnsBall(i), selected = purchases.SelectedBall == i;
                int price = PinPopEconomy.BallPrices[i];
                catalogBorders[i].color = Art.Hex(selected ? "83976E" : "DDC9A2");
                if (owned) ballOffers[i].SetSelection(selected);
                else ballOffers[i].SetOffer(price);
                ballButtons[i].interactable = canAct && !selected && (owned || coins >= price);
            }
            int credits = purchases.SwapCredits;
            int cost = PinPopEconomy.SwapCost;
            bool full = credits >= PinPopEconomy.MaxSwaps;
            swapInventory.text = "SWAPS " + PinPopEconomy.Compact(credits);
            swapConfirm.interactable = canAct && !full && coins >= cost;
            swapMessage.gameObject.SetActive(full || coins >= cost);
            swapMessage.text = GameLocalization.Text(full ? "En fazla 999 hak biriktirebilirsin." : "Satın alma hamle harcamaz.");
            swapOffer.SetOffer(cost,full ? "LİMİTE ULAŞILDI" : null);
        }

        void SelectBall(int id)
        {
            if (purchases.OwnsBall(id)) purchases.EquipBall(id);
            else purchases.BuyBall(id);
        }
    }
}
