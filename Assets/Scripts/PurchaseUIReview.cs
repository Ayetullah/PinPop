#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace PinPop {
 public sealed partial class CarnivalUIReview {
  void PurchaseWallet(int coins,int swaps=3){new PinPopEconomy(new EconomySave{coins=coins,swaps=swaps,highestLevel=40}).Save();game.ReloadEconomy();}
  void InspectPurchase(Button button,bool small,string context){
   Canvas.ForceUpdateCanvases();var view=button.GetComponent<CarnivalPurchaseButton>();var surface=(Image)button.targetGraphic;var label=button.GetComponentInChildren<Text>();
   Check(view!=null&&view.IsPurchase&&surface.sprite.name=="button-green",context+": shared green purchase artwork");
   Check(button.GetComponent<HtmlButtonFeedback>()!=null&&button.GetComponent<PopupControlState>()!=null,context+": shared press and disabled feedback");
   Check(label.text==GameLocalization.Text("SATIN AL")+" · "+PinPopEconomy.Compact(view.Price)&&label.cachedTextGenerator.lineCount==1,context+": localized purchase caption and price fit one line");
   var icon=button.GetComponentInChildren<CrispIcon>();Check(icon!=null&&icon.Symbol==CrispIcon.Kind.Coin&&!icon.raycastTarget,context+": live coin icon follows the price");
   var visible=Bounds(surface.rectTransform);var text=Bounds(label.rectTransform);var currency=Bounds(icon.rectTransform);Check(text.xMin>=visible.xMin-1&&currency.xMax<=visible.xMax+1&&text.xMax<=currency.xMin+1,context+": label and currency do not overlap or escape artwork");
   if(!small){var popup=button.GetComponentInParent<CarnivalPopup>();Check(FullyInside(visible,Bounds(popup.Content)),context+": purchase is inside its adaptive panel");}
   if(button.name=="BOOSTER_BUY"||button.name=="SWAP_BUY_CONFIRM"){
    var popup=button.GetComponentInParent<CarnivalPopup>();
    var hit=Bounds((RectTransform)button.transform);
    var panel=Bounds(popup.Content);
    float scale=panel.height/popup.Content.rect.height;
    Check(visible.yMin-panel.yMin>=48*scale-1&&hit.yMin-panel.yMin>=48*scale-1,context+": artwork and touch area are clear of the bottom frame");
    Check(Mathf.Abs(visible.center.x-panel.center.x)<1,context+": Buy is centered on the panel");
    var use=(RectTransform)popup.Content.Find("BOOSTER_USE");
    Check(use==null||!use.gameObject.activeInHierarchy||hit.yMax<=Bounds(use).yMin+1,context+": visible Buy and Use touch targets do not overlap");
   }
  }
  void InspectPurchaseCoins(string context){
   var popup=FindPopup("Custom");
   var chip=popup.transform.Find("Purchase wallet");
   var symbol=chip?.GetComponentInChildren<CrispIcon>();
   var amount=chip?.GetComponentInChildren<Text>();
   Check(chip!=null&&chip.gameObject.activeInHierarchy&&symbol!=null&&symbol.Symbol==CrispIcon.Kind.Coin
    &&amount!=null&&amount.text==PinPopEconomy.Compact(game.Coins),context+": coin icon and current coin amount are visible");
   var gameWallet=GameObject.Find("Crisp game").transform;
   var gamePlate=gameWallet.Find("Coin plate").GetComponent<CrispShape>();
   var plate=chip.Find("Coin plate").GetComponent<CrispShape>();
   var gameCoin=(RectTransform)gameWallet.Find("Coin");
   var gameAmount=(RectTransform)gameWallet.Find("coins");
   var actual=Bounds(symbol.rectTransform);
   Check(Vector2.Distance(actual.center,Bounds(gameCoin).center)<1
    &&Vector2.Distance(Bounds(amount.rectTransform).center,Bounds(gameAmount).center)<1
    &&FullyInside(actual,CrispUI.SafeArea),context+": wallet aligns with the gameplay header inside the safe area");
   Check(plate.color==gamePlate.color&&Vector2.Distance(Bounds(plate.rectTransform).size,Bounds(gamePlate.rectTransform).size)<1
    &&Vector2.Distance(actual.size,Bounds(gameCoin).size)<1,context+": coin and wallet background match gameplay");
   Check(popup.Content.GetComponentsInChildren<Text>(true).Length>0&&popup.Content.Find("Purchase coin chip")==null
    &&popup.Stage.Find("Balance chip")==null,context+": only the top-left wallet is shown");
  }
  IEnumerator PurchaseChecks(){
   var adventure=game.GetComponent<AdventureHUD>();
   foreach(string language in new[]{"tr","en"})foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(390,844),new Vector2Int(1170,2532)}){
    GameLocalization.SetPreference(language);Size(size);yield return new WaitForSecondsRealtime(.2f);PurchaseWallet(1000);PlayerPrefs.SetString(PinPopAdventure.SaveKey,JsonUtility.ToJson(new AdventureSave{lessons=511}));game.Adventure.Reload();Board(11);yield return null;
    string suffix=language+"-"+size.x;
    game.Hud.ShowSwapShop();yield return null;FindPopup("Custom").Settle();yield return null;Inspect("Custom");var swap=GameObject.Find("SWAP_BUY_CONFIRM").GetComponent<Button>();InspectPurchase(swap,false,"Swap / "+suffix);Capture("swap-"+suffix);
    InspectPurchaseCoins("Swap / "+suffix);
    Check(swap.GetComponentInParent<CarnivalPopup>().Content.Find("SWAP_USE")==null,"Swap panel offers no Use action / "+suffix);
    int moves=game.Moves,attempt=game.AttemptId;Click("SWAP_BUY_CONFIRM");yield return null;Check(game.Coins==990&&game.SwapCredits==4&&game.Hud.SwapShopVisible&&game.Paused&&game.Moves==moves&&game.AttemptId==attempt,"Swap purchase charges once, preserves turn and leaves popup open / "+suffix);InspectPurchaseCoins("Swap after purchase / "+suffix);Click("SWAP_BUY_CANCEL");Check(!game.Paused,"Swap cross resumes gameplay / "+suffix);
    for(int id=0;id<4;id++){
     game.Adventure.Data.stock[id]=0;adventure.ShowBooster(id);yield return null;FindPopup("Custom").Settle();yield return null;Inspect("Custom");var buy=GameObject.Find("BOOSTER_BUY").GetComponent<Button>();InspectPurchase(buy,false,"Helper "+id+" / "+suffix);Capture("helper-"+id+"-"+suffix);
     InspectPurchaseCoins("Helper "+id+" / "+suffix);
     int balance=game.Coins,stock=game.Adventure.Data.stock[id];Click("BOOSTER_BUY");yield return null;Check(adventure.ModalVisible&&game.Paused&&game.Coins==balance-AdventureRules.Prices[id]&&game.Adventure.Data.stock[id]==stock+1,"Helper purchase charges once, adds inventory and stays open: "+id+" / "+suffix);Check(GameObject.Find("BOOSTER_BUY")==null&&GameObject.Find("BOOSTER_USE")!=null,"Restocked helper switches to Use / "+suffix);Click("ADVENTURE_CLOSE");
    }
    for(int item=0;item<9;item++)game.MatchTray.Items.Add(new PinPopMatchTray.Item{Id=200+item,Color=item%PinPopPalette.Count,Arrived=true,Presented=true,Age=1});
    adventure.ShowBooster(2);yield return null;FindPopup("Custom").Settle();yield return null;Inspect("Custom");Check(GameObject.Find("BOOSTER_BUY")==null,"Full pocket grid uses owned stock / "+suffix);Capture("pocket-full-grid-"+suffix);var last=GameObject.Find("POCKET_CHOICE_208").GetComponent<Button>();Check(Bounds(last.GetComponent<RectTransform>()).yMin>Bounds(FindPopup("Custom").Content).yMin,"Last row of a nine-item pocket choice fits inside the shared panel / "+suffix);Click("POCKET_CHOICE_208");Click("BOOSTER_USE");Check(!adventure.ModalVisible&&!game.Paused&&game.Adventure.PocketColor==0,"Last-row pocket selection stays reachable and closes after use / "+suffix);game.MatchTray.Clear();
    game.Hud.ShowShop();yield return null;var catalog=FindPopup("Custom");catalog.Settle();yield return null;Inspect("Custom");
    var first=Bounds((RectTransform)catalog.Content.Find("Ball card 0"));
    var right=Bounds((RectTransform)catalog.Content.Find("Ball card 1"));
    var below=Bounds((RectTransform)catalog.Content.Find("Ball card 2"));
    Check(right.xMin-first.xMax>3&&first.yMin-below.yMax>3,"Catalog cards have distinct horizontal and vertical gutters / "+suffix);
    var selected=GameObject.Find("BALL_BUY_0").GetComponent<Button>();
    Check(!selected.interactable&&!selected.targetGraphic.enabled&&selected.GetComponentInChildren<CrispIcon>().Symbol==CrispIcon.Kind.Check
     &&selected.GetComponentInChildren<Text>().text==GameLocalization.Text("SEÇİLİ"),"Equipped ball has a flat checkmarked status / "+suffix);
    for(int i=1;i<4;i++){
     var purchase=GameObject.Find("BALL_BUY_"+i).GetComponent<Button>();
     InspectPurchase(purchase,true,"Catalog "+i+" / "+suffix);
     Check(FullyInside(Bounds((RectTransform)purchase.transform),Bounds((RectTransform)purchase.transform.parent)),"Catalog purchase stays inside its compact card / "+suffix);
     Check(purchase.transform.parent.Find("Ball price "+i)==null,"Catalog only shows the price on the purchase button / "+suffix);
    }Capture("catalog-"+suffix);
    InspectPurchaseCoins("Catalog / "+suffix);
    int before=game.Coins;Click("BALL_BUY_1");yield return null;Check(game.OwnsBall(1)&&game.SelectedBall==1&&game.Coins==before-PinPopEconomy.BallPrices[1]&&game.Hud.ShopVisible&&game.Paused,"Catalog purchase equips style and keeps catalog open / "+suffix);InspectPurchaseCoins("Catalog after purchase / "+suffix);
    Check(!GameObject.Find("BALL_BUY_1").GetComponent<CarnivalPurchaseButton>().IsPurchase&&!GameObject.Find("BALL_BUY_1").GetComponent<Button>().interactable,"Owned selected style switches to neutral selected state / "+suffix);
    Check(selected.interactable&&selected.GetComponentInChildren<Text>().text==GameLocalization.Text("SEÇ")
     &&selected.GetComponentInChildren<CrispIcon>()==null,"Previously equipped ball becomes a selectable style / "+suffix);
    Click("BALL_BUY_0");Check(game.SelectedBall==0&&game.Coins==before-PinPopEconomy.BallPrices[1],"Selecting owned style does not charge again / "+suffix);Click("CLOSE_SHOP");
   }
   Size(new Vector2Int(390,844));yield return new WaitForSecondsRealtime(.2f);Board(11);PurchaseWallet(0);game.Hud.ShowSwapShop();yield return null;var blocked=GameObject.Find("SWAP_BUY_CONFIRM").GetComponent<Button>();Check(!blocked.interactable&&!game.BuySwap()&&game.Coins==0,"Zero balance disables and rejects swap purchase");Check(GameObject.Find("Swap purchase note")==null,"Insufficient funds show no swap shortage message");Capture("swap-insufficient");game.Hud.CloseOverlays();
   PurchaseWallet(PinPopEconomy.SwapCost,998);game.Hud.ShowSwapShop();yield return null;Click("SWAP_BUY_CONFIRM");yield return null;Check(game.Coins==0&&game.SwapCredits==999&&!GameObject.Find("SWAP_BUY_CONFIRM").GetComponent<Button>().interactable&&game.Hud.SwapShopVisible,"Exact swap price purchases the last stock slot and disables further purchase");game.Hud.CloseOverlays();
   PurchaseWallet(1000,999);game.Hud.ShowSwapShop();yield return null;blocked=GameObject.Find("SWAP_BUY_CONFIRM").GetComponent<Button>();Check(!blocked.interactable&&!game.BuySwap()&&game.Coins==1000&&game.SwapCredits==999,"Full swap stock blocks purchase without charging");Capture("swap-full");game.Hud.CloseOverlays();
   for(int id=0;id<4;id++){
    PurchaseWallet(0);game.Adventure.Data.stock[id]=0;adventure.ShowBooster(id);yield return null;blocked=GameObject.Find("BOOSTER_BUY").GetComponent<Button>();Check(!blocked.interactable&&!game.Adventure.Buy(id)&&game.Coins==0&&game.Adventure.Data.stock[id]==0,"Insufficient helper purchase is disabled and rejected: "+id);Check(Mathf.Abs(blocked.targetGraphic.GetComponent<CanvasGroup>().alpha-1)<.001f&&blocked.GetComponentInChildren<Text>().color.grayscale<.35f,"Disabled helper retains readable price: "+id);Capture("helper-empty-"+id);adventure.Close();
    PurchaseWallet(AdventureRules.Prices[id]);adventure.ShowBooster(id);yield return null;Click("BOOSTER_BUY");yield return null;Check(game.Coins==0&&game.Adventure.Data.stock[id]==1&&GameObject.Find("BOOSTER_BUY")==null&&adventure.ModalVisible,"Exact helper price buys one item and refreshes the use panel: "+id);adventure.Close();
    PurchaseWallet(1000);game.Adventure.Data.stock[id]=999;adventure.ShowBooster(id);yield return null;Check(GameObject.Find("BOOSTER_BUY")==null&&!game.Adventure.Buy(id)&&game.Coins==1000&&game.Adventure.Data.stock[id]==999,"Full helper stock blocks purchase without charging: "+id);Capture("helper-full-"+id);adventure.Close();game.Adventure.Data.stock[id]=3;
   }
   PurchaseWallet(100);game.Hud.ShowShop();yield return null;FindPopup("Custom").Settle();yield return null;
   var affordable=GameObject.Find("BALL_BUY_1").GetComponent<Button>();
   Check(affordable.interactable&&affordable.targetGraphic.enabled,"Affordable catalog offer keeps the standard green action");
   for(int i=2;i<4;i++){
    var unavailable=GameObject.Find("BALL_BUY_"+i).GetComponent<Button>();
    Check(!unavailable.interactable&&!unavailable.targetGraphic.enabled
     &&unavailable.GetComponentInChildren<CrispIcon>().Symbol==CrispIcon.Kind.Coin
     &&unavailable.GetComponentInChildren<Text>().text.EndsWith(PinPopEconomy.Compact(PinPopEconomy.BallPrices[i])),
     "Unaffordable offer uses a muted flat button and retains the price: "+i);
   }
   Capture("catalog-mixed");game.Hud.CloseOverlays();
   PurchaseWallet(0);game.Hud.ShowShop();yield return null;for(int i=1;i<4;i++)Check(!GameObject.Find("BALL_BUY_"+i).GetComponent<Button>().interactable&&!game.BuyBall(i)&&game.Coins==0,"Unowned catalog style blocks insufficient purchase: "+i);Capture("catalog-insufficient");game.Hud.CloseOverlays();
   PurchaseWallet(1000);CrispUI.ReviewReducedMotion=false;game.Hud.ShowSwapShop();yield return new WaitForSecondsRealtime(.7f);var press=GameObject.Find("SWAP_BUY_CONFIRM").GetComponent<HtmlButtonFeedback>();var pointer=new PointerEventData(events);press.OnPointerDown(pointer);yield return new WaitForSecondsRealtime(.12f);Check(press.Artwork.localScale.x<1&&game.Paused,"Purchase artwork responds to a press while gameplay is paused");press.OnPointerExit(pointer);yield return new WaitForSecondsRealtime(.2f);Check(Vector3.Distance(press.Artwork.localScale,Vector3.one)<.001f,"Interrupted purchase press restores the shared artwork");game.Hud.CloseOverlays();CrispUI.ReviewReducedMotion=true;
   yield return HelperUseChecks();
  }
 }
}
#endif
