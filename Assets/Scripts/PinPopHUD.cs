using System.Collections;
using UnityEngine;
namespace PinPop {
 public sealed class PinPopHUD:MonoBehaviour {
  public const string TutorialSeenKey="PinPop.HowTo.Seen.v1";
  PinPopGame game;HtmlReferenceHUD view;string helpReturnOverlay="";
  public Camera UICamera=>view.UICamera;
  public bool NavigationBusy=>GetComponent<FestivalNavigation>()?.Busy==true;
  public bool Navigate(System.Action action){if(game.Transitioning||PinPopSplash.Visible||game.RewardedVideo!=null&&game.RewardedVideo.Busy)return false;return (GetComponent<FestivalNavigation>()??gameObject.AddComponent<FestivalNavigation>()).Run(game,action);}
  public void NavigateHome(){if(game.RewardedVideo!=null&&game.RewardedVideo.Busy)return;(GetComponent<FestivalNavigation>()??gameObject.AddComponent<FestivalNavigation>()).Run(game,ReturnHome,quiet:true);}
  public bool HelpVisible=>view.HelpVisible;public bool ResultVisible=>view.ResultVisible;public bool HomeVisible=>view.HomeVisible;public bool SwapShopVisible=>view.SwapShopVisible;public bool ShopVisible=>view.ShopVisible;public bool SettingsVisible=>view.SettingsVisible;
  public int GetPreviewColor(int index)=>view.NextColors[index];
  public void Build(PinPopGame owner){game=owner;view=gameObject.AddComponent<HtmlReferenceHUD>();view.Build(this,owner);}
  public IEnumerator BuildAsync(PinPopGame owner){game=owner;view=gameObject.AddComponent<HtmlReferenceHUD>();yield return view.BuildAsync(this,owner);}
  internal bool CloseHelperMenu()=>view.CloseHelperMenu();
  internal void DismissHelpersOutside(GameObject hit)=>view.DismissHelpersOutside(hit);
  public void Refresh(){view.Refresh();}public void SetPower(float value){view.SetPower(value);}
  public void ShowHome(){helpReturnOverlay="";view.Home(true);view.Refresh();}public void ShowGame(){helpReturnOverlay="";view.Home(false);view.Refresh();}
  public void ShowSettings(){if(game.TrayOverflow||game.Transitioning||game.Finished||view.ResultVisible||view.ShopVisible||view.SwapShopVisible||view.HelpVisible)return;game.CancelPull();Time.timeScale=0;view.Overlay(game.InMenu?"settingsHome":"settingsGame");}
  public void ShowShop(){if(game.Transitioning||game.Busy||game.Finished||view.ResultVisible||view.SettingsVisible||view.SwapShopVisible||view.HelpVisible)return;game.CancelPull();Time.timeScale=0;view.Overlay("shop");}
  public bool TryShowFirstPlayHelp(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
   if(DevicePolishReview.Active)return false;
#endif
if(game.Level!=0||game.InMenu||game.Transitioning||game.Finished||PlayerPrefs.GetInt(TutorialSeenKey,0)==1)return false;if(game.HighestLevel>0){PlayerPrefs.SetInt(TutorialSeenKey,1);PlayerPrefs.Save();return false;}ShowHelp();if(!view.HelpVisible)return false;PlayerPrefs.SetInt(TutorialSeenKey,1);PlayerPrefs.Save();return true;}
  public void ShowHelp(){if(game.Transitioning||game.Finished||view.ResultVisible||view.ShopVisible||view.SwapShopVisible||view.HelpVisible)return;helpReturnOverlay=view.SettingsVisible?(game.InMenu?"settingsHome":"settingsGame"):"";game.CancelPull();Time.timeScale=0;view.Overlay("help");}
  public void ShowSwapShop(){if(game.InMenu||game.Transitioning||game.Busy||game.Finished||view.ResultVisible||view.SettingsVisible||view.ShopVisible||view.HelpVisible||view.SwapShopVisible)return;game.CancelPull();Time.timeScale=0;view.Overlay("swapBuy");}
  public void CloseOverlays(){if(game.Transitioning||view.ResultVisible)return;if(view.CancelRestartIfVisible())return;if(view.HelpVisible&&!string.IsNullOrEmpty(helpReturnOverlay)){string back=helpReturnOverlay;helpReturnOverlay="";Time.timeScale=0;view.Overlay(back);}else{helpReturnOverlay="";Time.timeScale=1;view.Overlay("");}if(UnityEngine.EventSystems.EventSystem.current!=null)UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);}
  public void ReturnHome(){if(game.Transitioning||game.RewardedVideo!=null&&game.RewardedVideo.Busy)return;CloseOverlays();int next=game.Won?game.Level+1:game.Level;game.SetMenu(true);game.LoadLevel(next);ShowHome();}
  public void PlayLevel(int level){if(!game.Transitioning&&(game.RewardedVideo==null||!game.RewardedVideo.Busy))StartCoroutine(Load(AdventureRules.ClampLevel(level)));}
  IEnumerator Load(int level)
  {
   bool fromMenu=game.InMenu;
   bool firstPlay=fromMenu&&level==0&&game.HighestLevel==0&&PlayerPrefs.GetInt(TutorialSeenKey,0)==0;
   bool reuseBoard=fromMenu&&game.Level==level&&!game.Finished&&!game.Busy&&game.Cleared==0
    &&game.Moves==PinPopEconomy.MoveBudget(level);
   float hold=firstPlay?BowlingTransition.CoverDuration:BowlingTransition.Duration;
   game.CancelPull();game.StopAllCoroutines();Time.timeScale=0;game.Transitioning=true;
   view.Curtain(true,level,firstPlay);
   // Present the curtain before building the next board. Reduced motion changes animation, not readability.
   yield return new WaitForEndOfFrame();
   float presentedAt=Time.realtimeSinceStartup;
   yield return new WaitForSecondsRealtime(BowlingTransition.CoverDuration);
   yield return new WaitForEndOfFrame();
   if(!reuseBoard)yield return game.LoadLevelAsync(level);
   game.SetMenu(false);
   view.Home(false);
   if(!fromMenu)game.AnimateEntrance();
   while(Time.realtimeSinceStartup-presentedAt<hold)yield return null;
   // Render the settled camera and board behind the opaque cover before revealing them.
   yield return new WaitForEndOfFrame();
   yield return view.FinishCurtain();
   if(firstPlay)yield return new WaitForSecondsRealtime(.25f);
   game.Transitioning=false;
   if(UnityEngine.EventSystems.EventSystem.current!=null)UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
   game.PlayEntryChime();view.Refresh();
   if(!TryShowFirstPlayHelp())game.GetComponent<AdventureHUD>().ShowEntryLesson();
  }
  public void RescueEffect(){view.RescueEffect();}
  public void RecoveryMessage(string text){view.RecoveryMessage(text);}
  public void CountEffect(){view.CountEffect();}public void PurchaseEffect(){view.PurchaseEffect();}
  public void ShowResult(bool won){view.Result(won);}public void HideResult(){view.HideResult();}public void AnimateQueue(){view.PopQueue();}public void ShatterQueueColor(int color){view.ShatterQueueColor(color);}public void ResetQueueEffects(){view.ResetQueueEffects();}public void Combo(string text){view.Banner(text);}public void Toast(string text,float duration=1.5f){view.Toast(text,duration);}
 }
}
