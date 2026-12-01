using System.Collections;
using UnityEngine;

namespace PinPop {
 public sealed partial class HtmlReferenceHUD {
  CarnivalPopup restartPopup,featureProgressPopup;
  int victoryWalletAmount;
  bool victoryRewardPlaying;
  const float CoinFlightTime=.50f,CoinFlightDelay=.054f;
  internal const float VictoryRewardDuration=.86f;
  void BuildCarnivalFlow(){
   var restart=Frame("Restart confirmation",root);views["restart"]=restart;
   restartPopup=CarnivalPopup.Create(restart,game,CarnivalPopup.ScreenKind.Restart,CancelCarnivalRestart,()=>owner.PlayLevel(game.Level));
   restartPopup.CloseButton.name="RESTART_CLOSE";
   var progress=Frame("Feature progress",root);views["featureProgress"]=progress;
   featureProgressPopup=CarnivalPopup.Create(progress,game,CarnivalPopup.ScreenKind.Progress,()=>{overlay="win";UpdateVisible();},()=>owner.PlayLevel(game.Level+1));
   featureProgressPopup.CloseButton.name="FEATURE_PROGRESS_CLOSE";featureProgressPopup.SetProgress(Mathf.Clamp01((game.Level+1)/6f));
  }
  void ShowCarnivalRestart(){if(game.InMenu||game.Finished||game.Transitioning)return;game.CancelPull();Time.timeScale=0;Overlay("restart");}
  public bool CancelRestartIfVisible(){if(overlay!="restart")return false;CancelCarnivalRestart();return true;}
  void CancelCarnivalRestart(){if(overlay!="restart")return;Time.timeScale=0;Overlay("settingsGame");}
  void ContinueCarnivalResult(){
   if(game.Transitioning||victoryRewardPlaying)return;
   if(resultWin&&game.Coins>victoryWalletAmount&&!game.ReducedMotion){
    victoryRewardPlaying=true;
    victoryPopup.Primary.interactable=false;
    StartCoroutine(PlayVictoryReward());
    return;
   }
   AdvanceAfterResult();
  }
  void AdvanceAfterResult(){
   if(resultWin&&AdventureRules.FinalLevel(game.Level)){owner.Navigate(()=>{owner.ReturnHome();game.GetComponent<AdventureHUD>().ShowMap();});return;}
   owner.PlayLevel(resultWin?game.Level+1:game.Level);
  }
  IEnumerator PlayVictoryReward(){
   int attempt=game.AttemptId,from=victoryWalletAmount,target=game.Coins;
   var coins=new RectTransform[Mathf.Min(6,target-from)];
   float started=Time.unscaledTime;
   while(overlay=="win"&&attempt==game.AttemptId&&!game.ReducedMotion){
    float elapsed=Time.unscaledTime-started;
    var layer=views["win"];
    var source=victoryPopup.VictoryRewardSource;
    var wallet=victoryPopup.WalletCoin;
    Vector2 start=layer.InverseTransformPoint(source.TransformPoint(source.rect.center));
    Vector2 end=layer.InverseTransformPoint(wallet.TransformPoint(wallet.rect.center));
    int arrived=0;
    for(int i=0;i<coins.Length;i++){
     float progress=(elapsed-i*CoinFlightDelay)/CoinFlightTime;
     if(progress<0)continue;
     if(progress>=1){
      arrived++;
      if(coins[i]!=null)coins[i].gameObject.SetActive(false);
      continue;
     }
     if(coins[i]==null)
      coins[i]=CrispUI.Icon("Flying victory coin",layer,0,0,28*unit,28*unit,CrispIcon.Kind.Coin,Art.Hex("FFF4DB")).rectTransform;
     var coin=coins[i];
     float t=Mathf.SmoothStep(0,1,progress);
     Vector2 arc=Vector2.Lerp(start,end,t)+new Vector2((55+i*6)*unit,55*unit)*(4*t*(1-t));
     coin.localScale=Vector3.one*Mathf.Lerp(1,.7f,t);
     coin.position=layer.TransformPoint(arc)-coin.TransformVector(coin.rect.center);
    }
    int amount=from+(target-from)*arrived/coins.Length;
    if(victoryWalletAmount!=amount){
     victoryWalletAmount=amount;
     victoryPopup.SetWalletDisplay(amount);
    }
    if(elapsed>=VictoryRewardDuration)break;
    yield return null;
   }
   foreach(var coin in coins)if(coin!=null)Destroy(coin.gameObject);
   victoryRewardPlaying=false;
   if(overlay!="win"||attempt!=game.AttemptId)yield break;
   victoryWalletAmount=game.Coins;
   victoryPopup.SetWalletDisplay(victoryWalletAmount);
   AdvanceAfterResult();
  }
 }
}
