using System.Collections;
using UnityEngine;
namespace PinPop {
 public sealed class PinPopHUD:MonoBehaviour {
  public const string TutorialSeenKey="PinPop.HowTo.Seen.v1";
  IHudNavigationSession game;ISessionPreferences preferences;HtmlReferenceHUD view;LevelTravel travel;FestivalNavigation navigation;System.Func<IEnumerator> playEntryLessons;string helpReturnOverlay="";
  public Camera UICamera=>view.UICamera;
  internal float GameplayProjectionOffset=>view.GameplayProjectionOffsetX;
  internal Rect PopupViewport=>view==null?default:view.AppRect;
  public bool NavigationBusy=>navigation!=null&&navigation.Busy;
  public bool Navigate(System.Action action){if(game.Transitioning||PinPopSplash.Visible||game.RewardedVideoBusy)return false;return navigation.Run(game,UICamera,action);}
  public void NavigateHome()=>Navigate(ReturnHome);
  public bool HelpVisible=>view.HelpVisible;public bool ResultVisible=>view.ResultVisible;public bool HomeVisible=>view.HomeVisible;public bool SwapShopVisible=>view.SwapShopVisible;public bool ShopVisible=>view.ShopVisible;public bool SettingsVisible=>view.SettingsVisible;
  public int GetPreviewColor(int index)=>view.NextColors[index];
  internal IEnumerator BuildAsync(IHudNavigationSession session,IHudSession model,ISessionPreferences settings,System.Func<IEnumerator> entryLessons){
   game=session;preferences=settings;playEntryLessons=entryLessons;
   navigation=gameObject.AddComponent<FestivalNavigation>();
   view=gameObject.AddComponent<HtmlReferenceHUD>();
   yield return view.BuildAsync(this,model);
   travel=new LevelTravel(session,view,()=>preferences.TutorialSeen);
  }
  internal bool CloseHelperMenu()=>view.CloseHelperMenu();
  internal void DismissHelpersOutside(GameObject hit)=>view.DismissHelpersOutside(hit);
  internal bool AnimateSwap(Vector2 center,float diameter,Sprite previous,System.Action reveal)=>view.AnimateSwap(center,diameter,previous,reveal);
  internal void FinishSwapFlight()=>view.FinishSwapFlight();
  public void Refresh(){view.Refresh();}public void SetPower(float value){view.SetPower(value);}
  public void ShowHome(){helpReturnOverlay="";view.Home(true);view.Refresh();}public void ShowGame(){helpReturnOverlay="";view.Home(false);view.Refresh();}
  public void ShowSettings(){if(game.TrayOverflow||game.Transitioning||game.Finished||view.ResultVisible||view.ShopVisible||view.SwapShopVisible||view.HelpVisible)return;game.CancelPull();Time.timeScale=0;view.Overlay(game.InMenu?"settingsHome":"settingsGame");}
  public void ShowShop(){if(NavigationBusy||PinPopSplash.Visible||game.RewardedVideoBusy||view.ShopVisible||game.Transitioning||game.Busy||game.Finished||view.ResultVisible||view.SettingsVisible||view.SwapShopVisible||view.HelpVisible)return;game.CancelPull();Time.timeScale=0;view.Overlay("shop");}
  public bool TryShowFirstPlayHelp(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
   if(DevicePolishReview.Active)return false;
#endif
if(game.Level!=0||game.InMenu||game.Transitioning||game.Finished||preferences.TutorialSeen)return false;if(game.HighestLevel>0){preferences.RememberTutorial();return false;}ShowHelp();if(!view.HelpVisible)return false;preferences.RememberTutorial();return true;}
  public void ShowHelp(){if(NavigationBusy||PinPopSplash.Visible||game.RewardedVideoBusy||game.Transitioning||game.Finished||view.ResultVisible||view.ShopVisible||view.SwapShopVisible||view.HelpVisible)return;helpReturnOverlay=view.SettingsVisible?(game.InMenu?"settingsHome":"settingsGame"):"";game.CancelPull();Time.timeScale=0;view.Overlay("help",helpReturnOverlay);UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);}
  public void ShowSwapShop(){if(game.InMenu||game.Transitioning||game.Busy||game.Finished||view.ResultVisible||view.SettingsVisible||view.ShopVisible||view.HelpVisible||view.SwapShopVisible)return;game.CancelPull();Time.timeScale=0;view.Overlay("swapBuy");}
  public void CloseOverlays(){if(game.Transitioning||view.ResultVisible)return;if(view.CancelRestartIfVisible())return;if(view.HelpVisible&&!string.IsNullOrEmpty(helpReturnOverlay)){string back=helpReturnOverlay;helpReturnOverlay="";Time.timeScale=0;view.Overlay(back);}else{helpReturnOverlay="";Time.timeScale=1;view.Overlay("");}if(UnityEngine.EventSystems.EventSystem.current!=null)UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);}
  public void ReturnHome(){if(game.Transitioning||game.RewardedVideoBusy)return;CloseOverlays();int next=game.Won?game.Level+1:game.Level;game.SetMenu(true);game.LoadLevel(next);ShowHome();}
  public void PlayLevel(int level)=>BeginLevelTravel(level,false);
  internal void PlayMapLevel(int level)=>BeginLevelTravel(level,true);
  void BeginLevelTravel(int level,bool fromMap){
   if(!game.Transitioning&&!game.RewardedVideoBusy)
    StartCoroutine(travel.Run(AdventureRules.ClampLevel(level),ShowEntryHelp,playEntryLessons,fromMap));
  }
  void ShowEntryHelp()=>TryShowFirstPlayHelp();
  public void RescueEffect(){view.RescueEffect();}
  public void RecoveryMessage(string text){view.RecoveryMessage(text);}
  public void CountEffect(){view.CountEffect();}public void PurchaseEffect(){view.PurchaseEffect();}
  public void ShowResult(bool won){view.Result(won);}public void HideResult(){view.HideResult();}public void AnimateQueue(){view.PopQueue();}internal void AdvanceQueue(){view.AdvanceQueue();}public void ShatterQueueColor(int color){view.ShatterQueueColor(color);}public void ResetQueueEffects(){view.ResetQueueEffects();}public void Combo(string text){view.Banner(text);}public void Toast(string text,float duration=1.5f){view.Toast(text,duration);}
 }
}
