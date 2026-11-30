#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 public sealed partial class CarnivalUIReview {
  IEnumerator HeaderStyleChecks(){
   foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(390,844),new Vector2Int(1170,2532)}){
    Size(size);if(size.x==390)CrispUI.ReviewSafeArea=new Rect(0,34,390,763);
    yield return new WaitForSecondsRealtime(.25f);Board(3);yield return null;
    foreach(bool home in new[]{true,false}){
     game.SetMenu(home);if(home)game.Hud.ShowHome();else game.Hud.ShowGame();yield return null;
     string prefix=home?"Home coin":"Coin",button=home?"HOME_SETTINGS":"SETTINGS";
     var plate=GameObject.Find(home?"Home coin plate":"Coin plate").GetComponent<CrispShape>();
     var gear=GameObject.Find(button).GetComponent<Button>();var coin=GameObject.Find(prefix).GetComponent<CrispIcon>();
     Check(plate.color==CrispUI.CoinPlateTint&&Mathf.Approximately(plate.color.a,.025f),"Home and gameplay share the same translucent wallet / "+size+" / "+home);
     Check(gear.targetGraphic.color.a==0&&(!home||GameObject.Find("Home settings plate")==null),"Settings has no circular background");
     var gearBounds=Bounds(gear.GetComponent<RectTransform>());Check(FullyInside(gearBounds,CrispUI.SafeArea)&&gearBounds.width>=44*size.x/390f,"Settings touch target fits safe area");
     Check(Mathf.Abs(Bounds(coin.rectTransform).center.y-Bounds(gear.targetGraphic.rectTransform).center.y)<1,"Coin and gear share a horizontal center");
     foreach(int amount in new[]{0,240,1000,12500,999999}){
      PurchaseWallet(amount);game.Hud.Refresh();yield return new WaitForSecondsRealtime(.4f);
      var value=GameObject.Find(home?"homeCoins":"coins").GetComponent<Text>();
      Check(value.text==PinPopEconomy.Compact(amount),"Wallet retains compact amount "+amount);
      Check(value.color.r>.9f&&value.color.g>.9f&&value.color.b>.8f&&FullyInside(Bounds(value.rectTransform),CrispUI.SafeArea),"Cream amount fits safe header");
      if(amount==240||amount==999999)Capture("header-"+(home?"home":"game")+"-"+size.x+"-"+amount);
     }
     int moves=game.Moves,attempt=game.AttemptId;Click(button);yield return null;
     Check(game.Hud.SettingsVisible&&game.Paused,"Restyled settings opens real settings");Click("CLOSE_SETTINGS");yield return null;
     Check(!game.Hud.SettingsVisible&&!game.Paused&&game.Moves==moves&&game.AttemptId==attempt,"Settings close preserves attempt and moves");
    }
   }
  }
 }
}
#endif
