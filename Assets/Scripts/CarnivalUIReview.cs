#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace PinPop {
 public sealed partial class CarnivalUIReview:MonoBehaviour {
  [Serializable]class Report{public bool complete,restored;public int passed,failed;public List<string> checks=new List<string>();}
  [Serializable]class Saved{public string key,value;public bool integer,exists;}
  Report report=new Report();readonly List<Saved> saved=new List<Saved>();PinPopGame game;EventSystem events;bool restored;RenderTexture screen;string folder;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-carnival-ui-test")>=0)new GameObject("Carnival UI verification").AddComponent<CarnivalUIReview>();}
  void Check(bool pass,string text){if(pass)report.passed++;else report.failed++;report.checks.Add((pass?"PASS: ":"FAIL: ")+text);Debug.Log(report.checks[report.checks.Count-1]);Save();}
  void Remember(string key,bool integer){saved.Add(new Saved{key=key,integer=integer,exists=PlayerPrefs.HasKey(key),value=integer?PlayerPrefs.GetInt(key).ToString():PlayerPrefs.GetString(key)});}
  IEnumerator Start(){
   folder=Environment.GetEnvironmentVariable("PINPOP_QA_DIR")??"/tmp/pinpop-carnival-qa";Directory.CreateDirectory(folder);Application.logMessageReceived+=OnLog;
   while((game=FindFirstObjectByType<PinPopGame>())==null||!game.Initialized||PinPopSplash.Visible)yield return null;
   events=EventSystem.current;events.enabled=false;PlayerPrefs.SetInt("ReducedMotion",1);game.ReloadSettings();Check(!PlayerPrefs.HasKey("ReducedMotion"),"Legacy game motion preference is removed");
   foreach(string key in new[]{PinPopEconomy.SaveKey,PinPopAdventure.SaveKey,GameLocalization.PreferenceKey})Remember(key,false);foreach(string key in new[]{"Level","Coins","SwapCredits","Muted","ReducedMotion","PinPop.Music","PinPop.Vibration",PinPopHUD.TutorialSeenKey})Remember(key,true);
   PlayerPrefs.SetInt(PinPopHUD.TutorialSeenKey,1);CrispUI.ReviewReducedMotion=true;new PinPopEconomy(new EconomySave{coins=300,swaps=3,highestLevel=0}).Save();game.ReloadEconomy();PlayerPrefs.SetString(PinPopAdventure.SaveKey,JsonUtility.ToJson(new AdventureSave{lessons=511}));game.Adventure.Reload();
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-home-motion-recovery-test")>=0){yield return HomeMotionRecoveryChecks();Restore();report.complete=true;Save();Application.Quit(report.failed==0?0:1);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-festival-navigation-test")>=0){yield return FestivalNavigationChecks();yield return AudioSettingsChecks();Restore();report.complete=true;Save();Application.Quit(report.failed==0?0:1);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-help-header-test")>=0){yield return HelpHeaderChecks();Restore();report.complete=true;Save();Application.Quit(report.failed==0?0:1);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-audio-settings-test")>=0){yield return AudioSettingsChecks();Restore();report.complete=true;Save();Application.Quit(report.failed==0?0:1);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-header-style-test")>=0){yield return HeaderStyleChecks();Restore();report.complete=true;Save();Application.Quit(report.failed==0?0:1);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-map-fullscreen-test")>=0){yield return MapFullscreenChecks();Restore();report.complete=true;Save();Application.Quit(report.failed==0?0:1);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-popup-entrance-test")>=0){yield return PopupEntranceChecks();Restore();report.complete=true;Save();Application.Quit(report.failed==0?0:1);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-popup-safe-area-test")>=0){yield return PopupSafeAreaChecks();Restore();report.complete=true;Save();Application.Quit(report.failed==0?0:1);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-purchase-ui-test")>=0){yield return PurchaseChecks();Restore();report.complete=true;Save();Application.Quit(report.failed==0?0:1);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-ball-despawn-test")>=0){yield return BallDespawnChecks();Restore();report.complete=true;Save();Application.Quit(report.failed==0?0:1);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-polish-results-test")>=0){yield return PolishResultsChecks();Restore();report.complete=true;Save();Application.Quit(report.failed==0?0:1);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-helper-tap-test")>=0){yield return HelperTapChecks();Restore();report.complete=true;Save();Application.Quit(report.failed==0?0:1);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-helper-use-test")>=0){yield return HelperUseChecks();Restore();report.complete=true;Save();Application.Quit(report.failed==0?0:1);yield break;}
   foreach(string language in new[]{"tr","en"}){
    GameLocalization.SetPreference(language);yield return null;
    foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(390,844),new Vector2Int(1170,2532)}){
     Size(size);yield return new WaitForSecondsRealtime(.3f);Board(3);yield return null;
     int attempt=game.AttemptId,moves=game.Moves,coins=game.Coins,swaps=game.SwapCredits;var stock=(int[])game.Adventure.Data.stock.Clone();
     game.Hud.ShowSettings();yield return new WaitForSecondsRealtime(.2f);Inspect("Settings");Check(GameObject.Find("LANGUAGE_DROPDOWN")==null,"Settings has no language selector");Capture("settings-"+language+"-"+size.x);
     bool muted=game.Muted;Click("SOUND");Check(game.Muted!=muted&&game.Paused,"Sound switch changes real preference while paused");Click("SOUND");Check(GameObject.Find("MOTION")==null,"Settings do not expose a motion reduction feature");
     Click("RESTART");yield return new WaitForSecondsRealtime(.2f);Inspect("Restart");Capture("restart-"+language+"-"+size.x);Check(GameObject.Find("KEEP_PLAYING")==null,"Restart has no alternate dismiss button");Click("RESTART_CLOSE");yield return null;
     Check(game.Hud.SettingsVisible&&game.Paused&&game.AttemptId==attempt&&game.Moves==moves,"Cancel restart returns to settings without changing attempt");
     Check(GameLocalization.LanguageCode=="en","All UI uses English");
     Click("CLOSE_SETTINGS");Check(!game.Paused&&!game.Hud.SettingsVisible,"Settings cross resumes gameplay");
     game.Hud.ShowResult(false);yield return new WaitForSecondsRealtime(.25f);Inspect("Failure");Capture("failure-"+language+"-"+size.x);game.Hud.HideResult();Time.timeScale=1;
     game.Hud.ShowResult(true);yield return new WaitForSecondsRealtime(.25f);Inspect("Success");Capture("success-"+language+"-"+size.x);game.Hud.HideResult();Time.timeScale=1;
     game.GetComponent<HtmlReferenceHUD>().Overlay("featureProgress");yield return new WaitForSecondsRealtime(.2f);Inspect("Progress");Capture("progress-"+language+"-"+size.x);game.Hud.ShowGame();
     Check(game.Coins==coins&&game.SwapCredits==swaps&&game.AttemptId==attempt&&game.Moves==moves,"Six screens preserve wallet, moves and attempt");for(int i=0;i<4;i++)Check(game.Adventure.Data.stock[i]==stock[i],"Helper inventory preserved "+i);
    }
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-all-popups-test")>=0)yield return AllPopupChecks();
   // Exercise the real result route with the inline progress indicator.
   GameLocalization.SetPreference("en");Size(new Vector2Int(390,844));yield return null;
   Board(5);game.Adventure.Data.lessons=127;game.Adventure.Save();int prior=game.Coins;
   typeof(PinPopGame).GetProperty("Cleared").SetValue(game,game.Total);game.SendMessage("End",true);
   yield return new WaitForSecondsRealtime(.25f);
   int reward=game.LastReward;
   Check(GameObject.Find("Completed level")==null,"Victory omits the numbered level badge");
   Check(GameObject.Find("Linked trio progress").GetComponent<Text>().text=="LINKED TRIO · 100%","Feature progress is inline on the victory card");
   Check(game.Won&&game.Coins==prior+reward,"Victory credits its reward once");
   Capture("success-real");Click("CONTINUE");
   yield return new WaitForSecondsRealtime(HtmlReferenceHUD.VictoryRewardDuration);
   while(game.Transitioning)yield return null;
   Check(game.Level==6&&!game.Transitioning&&game.Coins==prior+reward&&FindPopup("Progress")==null,"Next Level goes directly to level 7 without a teaser or duplicate reward");
   game.Hud.ShowSettings();yield return null;Click("RESTART");yield return null;int beforeAttempt=game.AttemptId;Click("CONFIRM_RESTART");yield return new WaitForSecondsRealtime(BowlingTransition.Duration+BowlingTransition.ExitDuration+.5f);Check(game.AttemptId==beforeAttempt+1&&game.Level==6&&!game.Paused,"Confirmed restart starts exactly one new attempt");
   Board(3);typeof(PinPopGame).GetProperty("Moves").SetValue(game,0);game.SendMessage("End",false);yield return new WaitForSecondsRealtime(.2f);Check(game.Finished&&!game.Won&&GameObject.Find("WATCH_VIDEO")==null,"Real failure hides the rewarded offer");int failureCoins=game.Coins;game.RewardedVideo.Watch();yield return null;Check(game.RewardedVideo.Busy&&!FindPopup("Failure").Primary.interactable,"The reward provider still locks retry while preparing");game.RewardedVideo.Cancel();yield return null;Check(!game.RewardedVideo.Busy&&game.Finished&&game.Moves==0&&game.Coins==failureCoins&&!game.VideoRescueUsed,"Cancelling video grants nothing and restores failure controls");beforeAttempt=game.AttemptId;Click("CONTINUE");yield return new WaitForSecondsRealtime(BowlingTransition.Duration+BowlingTransition.ExitDuration+.5f);Check(!game.Finished&&!game.Transitioning&&game.Level==3&&game.AttemptId==beforeAttempt+1,"Failure retry starts one fresh attempt");
   CrispUI.ReviewReducedMotion=false;game.Hud.ShowSettings();
   yield return CheckPopupEntrance(FindPopup("Settings"),"Gameplay settings");
   game.Hud.CloseOverlays();
   CrispUI.ReviewReducedMotion=true;game.Hud.ShowSettings();
   Check(FindPopup("Settings").Stage.Find("Popup entrance").localScale==Vector3.one,"Reduced motion has no entrance tween");
   Restore();report.complete=true;Save();Application.Quit(report.failed==0?0:1);
  }
  IEnumerator HelperTapChecks(){
   Size(new Vector2Int(390,844));yield return new WaitForSecondsRealtime(.3f);
   var adventure=game.GetComponent<AdventureHUD>();
   string[] titles={"COLOR PICKER","RAINBOW ROLL","TRAY POCKET","EXTRA MOVES"};
   for(int id=0;id<titles.Length;id++){
    Board(0);
    game.Adventure.Data.stock[id]=0;
    game.Hud.Refresh();
    yield return null;
    Check(game.Shoot(new Vector3(-24,.4f,0),1),"Live shot starts before tapping "+titles[id]);
    yield return null;
    Click("TOGGLE_HELPERS");
    yield return null;
    var button=GameObject.Find("BOOSTER_"+id)?.GetComponent<Button>();
    var badge=GameObject.Find("Helper stock badge "+id)?.GetComponent<RectTransform>();
    Check(button!=null&&badge!=null,"The helper rail opens during the shot: "+titles[id]);
    if(button==null||badge==null)continue;
    Check(game.Busy&&button.IsInteractable(),"The plus can accept a tap while a shot is resolving: "+titles[id]);
    int coins=game.Coins,moves=game.Moves;
    TapAt(Bounds(badge).center,button.gameObject);
    Check(!adventure.ModalVisible&&game.Busy&&!button.IsInteractable(),"One badge tap is acknowledged without pausing the current shot");
    float deadline=Time.realtimeSinceStartup+4;
    while(!adventure.ModalVisible&&Time.realtimeSinceStartup<deadline)yield return null;
    var popup=FindPopup("Custom");
    Check(popup!=null&&popup.Title.text==titles[id]&&game.Paused&&!game.Busy
     &&GameObject.Find("BOOSTER_BUY")!=null,"The requested purchase popup opens automatically after a single tap: "+titles[id]);
    Check(game.Coins==coins&&game.Moves==moves&&game.Adventure.Data.stock[id]==0,"The first tap never buys stock or spends a move");
    if(popup!=null)adventure.Close();
   }

   Board(0);game.Adventure.Data.stock[1]=0;game.Hud.Refresh();
   yield return null;
   game.Shoot(new Vector3(-24,.4f,0),1);
   yield return null;
   Click("TOGGLE_HELPERS");yield return null;Click("BOOSTER_1");
   Click("TOGGLE_HELPERS");
   float end=Time.realtimeSinceStartup+4;
   while(game.Busy&&Time.realtimeSinceStartup<end)yield return null;
   Check(!game.Busy&&!adventure.ModalVisible,"Closing the rail cancels the pending helper request");
   Click("TOGGLE_HELPERS");Click("BOOSTER_1");
   Check(adventure.ModalVisible&&FindPopup("Custom")?.Title.text=="RAINBOW ROLL","An idle rainbow badge opens its popup immediately");
   adventure.Close();
  }

  IEnumerator PopupEntranceChecks(){
   CrispUI.ReviewReducedMotion=false;
   Size(new Vector2Int(390,844));
   yield return new WaitForSecondsRealtime(.3f);
   Board(5);
   var adventure=game.GetComponent<AdventureHUD>();
   var view=game.GetComponent<HtmlReferenceHUD>();
   for(int id=0;id<4;id++){
    for(int stock=0;stock<=1;stock++){
     game.Adventure.Data.stock[id]=stock;
     adventure.ShowBooster(id);
     yield return CheckPopupEntrance(FindPopup("Custom"),"Helper "+id+" stock "+stock,id==1&&stock==0);
     adventure.Close();
    }
   }

   game.Hud.ShowSettings();
   yield return CheckPopupEntrance(FindPopup("Settings"),"Gameplay settings");
   Click("RESTART");
   yield return CheckPopupEntrance(FindPopup("Restart"),"Restart");
   game.Hud.CloseOverlays();game.Hud.CloseOverlays();

   game.SetMenu(true);game.Hud.ShowHome();game.Hud.ShowSettings();
   yield return CheckPopupEntrance(FindPopup("Settings"),"Home settings");
   game.Hud.CloseOverlays();game.SetMenu(false);game.Hud.ShowGame();

   game.Hud.ShowHelp();
   yield return CheckPopupEntrance(FindPopup("Custom"),"How to Play",viewFade:true);
   game.Hud.CloseOverlays();
   game.Hud.ShowShop();
   yield return CheckPopupEntrance(FindPopup("Custom"),"Ball shop",viewFade:true);
   game.Hud.CloseOverlays();
   game.Hud.ShowSwapShop();
   yield return CheckPopupEntrance(FindPopup("Custom"),"Get Swaps",viewFade:true);
   game.Hud.CloseOverlays();

   game.Hud.ShowResult(true);
   yield return CheckPopupEntrance(FindPopup("Success"),"Level completed");
   game.Hud.HideResult();
   view.Overlay("featureProgress");
   yield return CheckPopupEntrance(FindPopup("Progress"),"Feature progress");
   game.Hud.HideResult();

   Board(5);typeof(PinPopGame).GetProperty("Moves").SetValue(game,0);game.SendMessage("End",false);
   yield return CheckPopupEntrance(FindPopup("Failure"),"No moves left");
   game.RewardedVideo.Watch();
   yield return CheckPopupEntrance(FindPopup("Custom"),"Rewarded video");
   game.RewardedVideo.Cancel();
   Board(5);

   adventure.ShowMap();yield return new WaitForSecondsRealtime(.25f);
   var map=FindFirstObjectByType<CarnivalMapView>();
   Check(map!=null&&map.GetComponent<CanvasGroup>().alpha==1,"The map completes its own short view fade");
   adventure.Close();
  }

  IEnumerator CheckPopupEntrance(CarnivalPopup popup,string context,bool capture=false,bool viewFade=false){
   Check(popup!=null,"Popup opens: "+context);
   if(popup==null)yield break;
   var entrance=popup.Stage.Find("Popup entrance").GetComponent<CanvasGroup>();
   var parent=popup.transform.parent.GetComponent<CanvasGroup>();
   float startScale=entrance.transform.localScale.x;
   Check(entrance.alpha==1&&(viewFade||startScale<1),"Panel starts opaque: "+context);
   yield return new WaitForEndOfFrame();
   Check(entrance.alpha==1,"Panel stays opaque on the first rendered frame: "+context);
   if(capture)Capture("rainbow-buy-first-frame");
   yield return new WaitForSecondsRealtime(CarnivalPopup.EntranceDuration+.06f);
   Check(entrance.alpha==1&&entrance.transform.localScale==Vector3.one
    &&(!viewFade||parent!=null&&parent.alpha==1),"Entrance completes without layered opacity: "+context);
  }

  IEnumerator PolishResultsChecks(){
   CrispUI.ReviewReducedMotion=false;
   Size(new Vector2Int(390,844));
   yield return new WaitForSecondsRealtime(.3f);
   Board(0);
   game.Adventure.Data.lessons=0;
   int balanceBeforeWin=game.Coins;
   typeof(PinPopGame).GetProperty("Cleared").SetValue(game,game.Total);
   game.SendMessage("End",true);
   yield return new WaitForSecondsRealtime(.3f);
   var result=FindPopup("Success");
   Check(result!=null&&result.Stage.Find("Level chip")==null&&result.Content.Find("Completed level")==null,"Victory has no numbered level badge");
   Check(result!=null&&result.Stage.Find("Popup entrance").GetComponent<CanvasGroup>().alpha>.8f,
    "Victory content is readable halfway through its entrance");
   Check(GameObject.Find("Linked trio progress")!=null,"Victory displays inline progress");
   Check(result.Title.text=="LEVEL COMPLETED"&&result.CloseButton==null&&result.Body==null&&result.Detail==null,"Victory shows the new headline without stats, breakdown or close action");
   Check(GameObject.Find("Reward coin").GetComponent<CrispIcon>().Symbol==CrispIcon.Kind.Coin,"Victory uses the HUD coin icon");
   var wallet=result.transform.Find("Result wallet");
   var gameplayWallet=GameObject.Find("Crisp game").transform;
   foreach(string name in new[]{"Coin plate","Coin","coins"}){
    var expected=Bounds((RectTransform)gameplayWallet.Find(name));
    var actual=Bounds((RectTransform)wallet.Find(name));
    Check(Vector2.Distance(expected.center,actual.center)<1&&Vector2.Distance(expected.size,actual.size)<1,"Victory wallet matches gameplay geometry: "+name);
   }
   Check(result.Stage.Find("Balance chip")==null&&wallet.Find("Coin plate").GetComponent<CrispShape>().color==CrispUI.CoinPlateTint,"Victory uses the gameplay plate tint and hides its old right-hand wallet");
   Check(Quaternion.Angle(result.Stage.Find("Popup entrance/Celebration ribbon").localRotation,Quaternion.identity)<.01f,"The Amazing ribbon is horizontal");
   var walletAmount=wallet.Find("coins").GetComponent<Text>();
   string initialAmount=PinPopEconomy.Compact(balanceBeforeWin);
   string finalAmount=PinPopEconomy.Compact(game.Coins);
   Check(walletAmount.text==initialAmount&&GameObject.Find("Flying victory coin")==null&&game.Coins>balanceBeforeWin,"Opening victory defers the wallet presentation while saving the earned reward");
   Capture("victory");
   float advanceStarted=Time.realtimeSinceStartup;
   Click("CONTINUE");
   result.Primary.onClick.Invoke();
   yield return new WaitForSecondsRealtime(.20f);
   Check(!game.Transitioning&&walletAmount.text==initialAmount&&!result.Primary.interactable&&GameObject.Find("Flying victory coin")!=null,"Next Level starts the flight without an early count or duplicate transition");
   Capture("victory-coin-flight");
   float counterDeadline=Time.unscaledTime+.5f;
   while(walletAmount.text==initialAmount&&Time.unscaledTime<counterDeadline)yield return null;
   Check(walletAmount.text!=initialAmount&&walletAmount.text!=finalAmount&&!game.Transitioning,"Wallet counts up as coins arrive before the level transition");
   while(!game.Transitioning&&Time.unscaledTime<counterDeadline+.6f)yield return null;
   Check(game.Transitioning&&walletAmount.text==finalAmount&&GameObject.Find("Flying victory coin")==null,"The completed flight shows the exact new balance before advancing");
   float travelLimit=HtmlReferenceHUD.VictoryRewardDuration+FestivalCartTransition.Duration+BowlingTransition.ExitDuration+.75f;
   bool teaserOpened=false;
   while(game.Transitioning&&Time.realtimeSinceStartup-advanceStarted<travelLimit){
    teaserOpened|=FindPopup("Progress")!=null;
    yield return null;
   }
   float advanceSeconds=Time.realtimeSinceStartup-advanceStarted;
   Check(advanceSeconds<travelLimit&&game.Level==1&&!game.Transitioning,"Reward flight and cart transition reach gameplay in "+advanceSeconds.ToString("F2")+" seconds");
   Check(!teaserOpened&&FindPopup("Progress")==null,"Next Level does not open a teaser");
   Board(0);game.Hud.ShowResult(true);
   yield return null;
   Check(GameObject.Find("Reward coin")==null&&FindPopup("Success").Detail==null,"A replay shows neither an extra coin nor a reward note");
   Capture("replay");
   Board(0);
   typeof(PinPopGame).GetProperty("Cleared").SetValue(game,game.Total-1);
   game.Hud.ShowResult(false);yield return new WaitForSecondsRealtime(.3f);
   var failure=FindPopup("Failure");
   Check(failure.Title.text=="No Moves Left!","The last-pin failure uses the same no-moves headline");
   foreach(string name in new[]{"Level chip","Popup level","Balance chip","Popup coin","Popup balance"})
    Check(failure.Stage.Find(name)==null,"Failure hides "+name);
   Check(failure.WalletCoin==null,"Failure has no screen wallet");
   Check(failure.Stage.Find("Popup entrance").GetComponent<CanvasGroup>().alpha>.8f,
    "Retry content is readable halfway through its entrance");
   Check(failure.CloseButton==null&&failure.Secondary==null&&failure.Detail==null&&!failure.Body.gameObject.activeSelf,"Failure has no close action, video offer, status or pin summary");
   Check(FullyInside(Bounds((RectTransform)failure.Primary.transform),Bounds(failure.Content)),"Retry touch area fits inside the compact failure card");
   Capture("failure");
   Board(39);
   typeof(PinPopGame).GetProperty("Cleared").SetValue(game,game.Total);
   game.SendMessage("End",true);
   yield return new WaitForSecondsRealtime(.3f);
   result=FindPopup("Success");
   Check(result!=null&&result.Title.text=="CAMPAIGN\nCOMPLETE"&&GameObject.Find("Campaign trophy")!=null,"Final win displays the campaign trophy");
   Check(result.Chest.text.Contains("Extra Moves booster"),"Final chest names the awarded booster");
   Check(FullyInside(Bounds(result.Primary.targetGraphic.rectTransform),Bounds(result.Content)),"Final map action fits inside the result frame");
   Capture("campaign-complete");
   Click("CONTINUE");yield return new WaitForSecondsRealtime(HtmlReferenceHUD.VictoryRewardDuration+1);
   var map=FindFirstObjectByType<CarnivalMapView>();
   Check(map!=null&&map.FocusedLevel==39&&game.InMenu,"Final continues to the last map node");
   Capture("final-map");
  }
  CarnivalPopup FindPopup(string kind)=>Array.Find(FindObjectsByType<CarnivalPopup>(FindObjectsSortMode.None),p=>p.Kind.ToString()==kind);
  void Inspect(string kind){Canvas.ForceUpdateCanvases();var popup=FindPopup(kind);Check(popup!=null,"Native "+kind+" is active");if(popup==null)return;InspectSafeFrame(popup,kind);Check(GameObject.Find("KEEP_PLAYING")==null&&GameObject.Find("FEATURE_PLAY")==null,"No dismiss-only text button: "+kind);var point=new PointerEventData(events){position=new Vector2(CrispUI.Width*.5f,CrispUI.SafeArea.yMax-20),button=PointerEventData.InputButton.Left};var outsideHits=new List<RaycastResult>();events.RaycastAll(point,outsideHits);var outsideTarget=outsideHits.Count==0?null:ExecuteEvents.GetEventHandler<IPointerClickHandler>(outsideHits[0].gameObject);if(outsideTarget!=null)ExecuteEvents.Execute(outsideTarget,point,ExecuteEvents.pointerClickHandler);ExecuteEvents.Execute((popup.CloseButton??popup.Primary).gameObject,new BaseEventData(events),ExecuteEvents.cancelHandler);Check(popup.gameObject.activeInHierarchy,"Outside/cancel do not dismiss "+kind);float minTouchSize=43.9f*Mathf.Max(1,game.GetComponent<HtmlReferenceHUD>().AppRect.width/390f);foreach(var button in popup.GetComponentsInChildren<Button>()){if(!button.IsActive())continue;var b=Bounds(button.GetComponent<RectTransform>());var safe=CrispUI.SafeArea;Check(b.xMin>=safe.xMin-1&&b.xMax<=safe.xMax+1&&b.yMin>=safe.yMin-1&&b.yMax<=safe.yMax+1,kind+" action fits safe area: "+button.name);Check(b.width>=minTouchSize&&b.height>=minTouchSize,kind+" touch target: "+button.name);}foreach(var image in popup.GetComponentsInChildren<Image>())if(image.name=="Bowling emblem"||image.name=="Broken heart"||image.name=="Restart arrow")Check(image.sprite!=null,"Decorative sprite exists: "+image.name);foreach(var text in popup.GetComponentsInChildren<Text>()){if(!string.IsNullOrEmpty(text.text)&&!text.name.Contains("state")){Check(text.preferredHeight<=text.rectTransform.rect.height+2,"Text fits: "+kind+" / "+text.name);var mesh=text.canvasRenderer.GetMesh();Check(mesh!=null&&mesh.vertexCount>0,"Text renders glyphs: "+kind+" / "+text.name);}}}
  Rect Bounds(RectTransform r){var c=new Vector3[4];r.GetWorldCorners(c);Vector2 a=RectTransformUtility.WorldToScreenPoint(game.Hud.UICamera,c[0]),b=RectTransformUtility.WorldToScreenPoint(game.Hud.UICamera,c[2]);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);}
  bool Tap(GameObject expected){Canvas.ForceUpdateCanvases();var p=new PointerEventData(events){position=Bounds(expected.GetComponent<RectTransform>()).center,button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();events.RaycastAll(p,hits);var target=hits.Count==0?null:ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);Check(target==expected,"Raycast reaches "+expected.name);if(target==expected)ExecuteEvents.Execute(target,p,ExecuteEvents.pointerClickHandler);return target==expected;}
  bool TapAt(Vector2 position,GameObject expected){Canvas.ForceUpdateCanvases();var p=new PointerEventData(events){position=position,button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();events.RaycastAll(p,hits);var target=hits.Count==0?null:ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);Check(target==expected,"Pointer reaches "+expected.name);if(target==expected)ExecuteEvents.Execute(target,p,ExecuteEvents.pointerClickHandler);return target==expected;}
  void Click(string name){var o=GameObject.Find(name);Check(o!=null,"Action exists: "+name);if(o!=null)Tap(o);}
  void Board(int level){game.GetComponent<AdventureHUD>().Close();game.Hud.HideResult();game.SetMenu(false);game.LoadLevel(level);game.Hud.ShowGame();Time.timeScale=1;}
  void Size(Vector2Int s){CrispUI.ReviewSize=s;CrispUI.ReviewSafeArea=s.x==1170?new Rect(0,102,s.x,s.y-243):new Rect(0,0,s.x,s.y);if(screen!=null){screen.Release();Destroy(screen);}screen=new RenderTexture(s.x,s.y,24);screen.Create();game.Camera.targetTexture=screen;game.Hud.UICamera.targetTexture=screen;}
  void Capture(string name){Canvas.ForceUpdateCanvases();var old=RenderTexture.active;game.Camera.Render();game.Hud.UICamera.Render();RenderTexture.active=screen;var t=new Texture2D(screen.width,screen.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,screen.width,screen.height),0,0);t.Apply();File.WriteAllBytes(Path.Combine(folder,name+".png"),t.EncodeToPNG());Destroy(t);RenderTexture.active=old;}
  void OnLog(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error){Check(false,message+"\n"+stack);Restore();Application.Quit(1);}}
  void Save(){if(folder!=null)File.WriteAllText(Path.Combine(folder,"verification.json"),JsonUtility.ToJson(report,true));}
  void Restore(){if(restored)return;restored=true;foreach(var s in saved)if(!s.exists)PlayerPrefs.DeleteKey(s.key);else if(s.integer)PlayerPrefs.SetInt(s.key,int.Parse(s.value));else PlayerPrefs.SetString(s.key,s.value);PlayerPrefs.Save();report.restored=true;}
  void OnApplicationQuit(){Restore();}void OnDestroy(){Application.logMessageReceived-=OnLog;Restore();CrispUI.ReviewSize=null;CrispUI.ReviewSafeArea=null;CrispUI.ReviewReducedMotion=null;if(events!=null)events.enabled=true;}
 }
}
#endif
