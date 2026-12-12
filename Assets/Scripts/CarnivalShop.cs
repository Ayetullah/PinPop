using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PinPop
{
    internal sealed class CarnivalShop
    {
        readonly IHudPurchases purchases;
        readonly Image[] catalogBorders = new Image[PinPopEconomy.BallPrices.Length];
        readonly CarnivalPurchaseButton[] ballOffers = new CarnivalPurchaseButton[PinPopEconomy.BallPrices.Length];
        readonly Button[] ballButtons = new Button[PinPopEconomy.BallPrices.Length];
        readonly Text swapInventory, swapMessage;
        readonly Button swapConfirm, swapUse;
        readonly CarnivalPurchaseButton swapOffer;

        public CarnivalShop(Transform store, Transform sheet, IPopupPresentation presentation, IHudPurchases purchases,
            UnityAction closeStore, UnityAction closeSwap, UnityAction useSwap)
        {
            this.purchases = purchases;
            var catalog = CarnivalPopup.Custom(store,presentation,"TOP MAĞAZASI",480,closeStore);
            catalog.UseExternalFade = true;
            catalog.HideLevelHeader();
            catalog.CloseButton.name = "CLOSE_SHOP";
            catalog.Content.name = "Catalog card";
            catalog.Body.text = "Güçleri aynı, görünümleri farklı. Seçtiğin stil her renge uygulanır.";
            catalog.Body.rectTransform.sizeDelta = new Vector2(274,40);
            for (int i = 0; i < ballButtons.Length; i++)
            {
                int id = i;
                float x = 19 + i % 2 * 147, y = 145 + i / 2 * 156;
                var border = catalog.Plate("Ball card " + i,catalog.Content,x,y,137,153,"D9BA77",13);
                catalogBorders[i] = border;
                var tile = catalog.Plate("Ball card inset " + i,border.transform,1.5f,1.5f,134,150,"FFF8E5",11);
                catalog.Picture("Catalog ball " + i,tile.transform,40,5,54,54,BallLooks.Icon(i,0));
                catalog.Copy("Ball name " + i,tile.transform,4,59,126,27,PinPopEconomy.BallNames[i],16);
                var button = catalog.PurchaseButton("BALL_BUY_" + i,tile.transform,8,87,118,39,PinPopEconomy.BallPrices[i],()=>SelectBall(id));
                ballButtons[i] = button;
                ballOffers[i] = button.GetComponent<CarnivalPurchaseButton>();
            }

            var swap = CarnivalPopup.Custom(sheet,presentation,"SWAP HAKKI",492,closeSwap);
            swap.UseExternalFade = true;
            swap.HideLevelHeader();
            swap.CloseButton.name = "SWAP_BUY_CANCEL";
            var card = swap.Content;
            card.name = "Swap card";
            swap.Plate("Swap emblem rim",card,126,104,70,70,"D9BA77",35);
            swap.Plate("Swap emblem",card,129,107,64,64,"EADAF2",32);
            CrispUI.Icon("Swap emblem arrows",card,143,122,36,36,CrispIcon.Kind.Swap,Art.Hex("79589C"));
            swapInventory = swap.Copy("Swap current",card,24,183,274,34,"",15);
            swap.Plate("Swap offer border",card,28,229,266,54,"D9BA77",12);
            swap.Plate("Swap offer",card,30,231,262,50,"FFF8E5",10);
            swap.Copy("Swap price",card,35,232,252,48,"1 SWAP  ·  10 COIN",20);
            swapMessage = swap.Copy("Swap purchase note",card,28,284,266,30,"",13,false);
            swapUse = swap.Button("SWAP_USE",card,37,318,248,44,"USE SWAP",useSwap);
            swapConfirm = swap.PurchaseFooter("SWAP_BUY_CONFIRM",44,PinPopEconomy.SwapCost,()=>purchases.BuySwap());
            swapOffer = swapConfirm.GetComponent<CarnivalPurchaseButton>();
        }

        public void Refresh(int coins, int queuedBalls, bool canAct)
        {
            for (int i = 0; i < ballButtons.Length; i++)
            {
                bool owned = purchases.OwnsBall(i), selected = purchases.SelectedBall == i;
                int price = PinPopEconomy.BallPrices[i];
                catalogBorders[i].color = Art.Hex(selected ? "7F9E50" : "D9BA77");
                if (owned) ballOffers[i].SetSelection(selected ? "SEÇİLİ" : "SEÇ");
                else ballOffers[i].SetOffer(price);
                ballButtons[i].interactable = canAct && !selected && (owned || coins >= price);
            }
            int credits = purchases.SwapCredits;
            int cost = PinPopEconomy.SwapCost;
            bool full = credits >= PinPopEconomy.MaxSwaps;
            swapInventory.text = "SWAPS " + PinPopEconomy.Compact(credits);
            swapUse.interactable = canAct && credits > 0 && queuedBalls > 1;
            swapConfirm.interactable = canAct && !full && coins >= cost;
            swapMessage.text = full ? "En fazla 999 hak biriktirebilirsin."
                : coins < cost ? GameLocalization.Format("{0} coin eksik. Yeni bölümleri tamamla.",cost-coins)
                : GameLocalization.Text("Satın alma hamle harcamaz.");
            swapOffer.SetOffer(cost,full ? "LİMİTE ULAŞILDI" : null);
        }

        void SelectBall(int id)
        {
            if (purchases.OwnsBall(id)) purchases.EquipBall(id);
            else purchases.BuyBall(id);
        }
    }
}
