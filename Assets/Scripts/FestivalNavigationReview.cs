#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace PinPop {
 public sealed partial class CarnivalUIReview {
  IEnumerator FinishNavigation(){float began=Time.unscaledTime;while(game.Hud.NavigationBusy&&Time.unscaledTime-began<3)yield return null;Check(!game.Hud.NavigationBusy,"Page transition always releases its input blocker");yield return new WaitForSecondsRealtime(.12f);}
  IEnumerator HomeMotionRecoveryChecks(){
   CrispUI.ReviewReducedMotion=false;
   foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(390,844),new Vector2Int(1170,2532)}){
    Size(size);if(size.x==390)CrispUI.ReviewSafeArea=new Rect(0,34,390,763);yield return new WaitForSecondsRealtime(.25f);Board(3);game.SetMenu(true);game.Hud.ShowHome();yield return new WaitForSecondsRealtime(.45f);
    var motion=FindFirstObjectByType<FestivalHomeMotion>();var play=GameObject.Find("PLAY").GetComponent<RectTransform>();
    Check(motion!=null&&play.TryGetComponent<CanvasGroup>(out var initial),"Play group is bound during menu construction / "+size);
    Check(GameObject.Find("Home tagline")==null,"Removed tagline is absent / "+size);
    for(int cycle=0;cycle<4;cycle++){
     var old=play.GetComponent<CanvasGroup>();DestroyImmediate(old);
     Check(old==null&&!object.ReferenceEquals(old,null),"Exercise a destroyed Unity wrapper, not a CLR null");
     yield return null;yield return null;
     Check(play.TryGetComponent<CanvasGroup>(out var replacement)&&replacement&&replacement!=old,"Missing Play group is safely recreated / "+cycle);
     Check(play.GetComponents<CanvasGroup>().Length==1,"Recovery creates exactly one group / "+cycle);
     yield return new WaitForSecondsRealtime(.1f);Check(play.GetComponent<CanvasGroup>().alpha>.99f,"Recovered group remains visible");
    }
    motion.gameObject.SetActive(false);yield return null;motion.gameObject.SetActive(true);yield return new WaitForSecondsRealtime(.45f);
    Check(play.GetComponent<CanvasGroup>().alpha>.99f&&Vector3.Distance(play.localScale,Vector3.one)<.001f,"Reopening home completes the Play entrance");
    Capture("home-fixed-"+size.x);
    Click("HOME_SHOP");yield return WaitForPopupFade(()=>game.Hud.ShopVisible);Check(game.Hud.ShopVisible&&game.Paused,"Play recovery preserves navigation to shop");Click("CLOSE_SHOP");yield return WaitForPopupFade(()=>!game.Hud.ShopVisible);Check(game.Hud.HomeVisible&&!game.Paused,"Shop closes back to the repaired home");
   }
   CrispUI.ReviewReducedMotion=true;
  }
  IEnumerator WaitForPopupFade(System.Func<bool> complete){
   float deadline=Time.unscaledTime+2;
   while(!complete()&&Time.unscaledTime<deadline)yield return null;
   yield return null;
  }
  IEnumerator FestivalNavigationChecks(){
   CrispUI.ReviewReducedMotion=false;
   new PinPopEconomy(new EconomySave{coins=300,swaps=3,highestLevel=3}).Save();game.ReloadEconomy();
   foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(390,844),new Vector2Int(1170,2532)}){
    Size(size);if(size.x==390)CrispUI.ReviewSafeArea=new Rect(0,34,390,763);yield return new WaitForSecondsRealtime(.3f);Board(3);game.SetMenu(true);game.Hud.ShowHome();yield return new WaitForSecondsRealtime(.5f);
    int coins=game.Coins,swaps=game.SwapCredits;var inventory=(int[])game.Adventure.Data.stock.Clone();
    var landscape=GameObject.Find("Dusk landscape").GetComponent<FestivalMenuGraphic>();
    var stand=GameObject.Find("Home bowling stand").GetComponent<FestivalHomeBooth>();
    var standRect=stand.GetComponent<RectTransform>();
    var titleGroup=GameObject.Find("Home title group").GetComponent<RectTransform>();
    Check(stand.GetComponent<RawImage>().texture!=null&&stand.Shot.targetTexture!=null
     &&GameObject.Find("Logo NPOP").transform.IsChildOf(titleGroup),"Home displays the rendered booth below the PINPOP title / "+size);
    var cameraPosition=stand.Shot.transform.localPosition;
    var booth=GameObject.Find("Bowling booth").transform;
    var boothRotation=booth.localRotation;
    Check(Mathf.Abs(cameraPosition.x)<.001f&&boothRotation==Quaternion.identity,"Home booth faces straight forward / "+size);
    var logoBounds=Bounds(GameObject.Find("Logo P").GetComponent<RectTransform>());
    Check(logoBounds.yMax>=size.y*.8f&&logoBounds.xMin>=size.x*.05f,"Reduced PINPOP title remains centered above the bunting / "+size);
    var star0=Bounds(GameObject.Find("Logo star 0").GetComponent<RectTransform>());var star1=Bounds(GameObject.Find("Logo star 1").GetComponent<RectTransform>());var star2=Bounds(GameObject.Find("Logo star 2").GetComponent<RectTransform>());
    var subtitleBounds=Bounds(GameObject.Find("Bowling Festival").GetComponent<RectTransform>());
    Check(star0.center.x<star1.center.x&&star1.center.x<star2.center.x&&Mathf.Abs(star1.center.x-subtitleBounds.center.x)<size.x*.03f&&star1.center.y<subtitleBounds.center.y,"Three gold stars sit below Bowling Festival / "+size);
    var roof=GameObject.Find("Lighted booth roof").GetComponent<MeshFilter>();
    float roofLeft=float.PositiveInfinity,roofRight=float.NegativeInfinity;
    foreach(var vertex in roof.sharedMesh.vertices){
     float x=stand.Shot.WorldToViewportPoint(roof.transform.TransformPoint(vertex)).x;
     roofLeft=Mathf.Min(roofLeft,x);roofRight=Mathf.Max(roofRight,x);
    }
    Check(roofLeft>.01f&&roofRight<.99f&&FullyInside(Bounds(standRect),CrispUI.SafeArea),"Home canopy and its rendered viewport fit on screen / "+size);
    var pins=stand.Pins;
    var initialAngles=new float[pins.Count];for(int i=0;i<pins.Count;i++)initialAngles[i]=pins[i].localEulerAngles.z;
    Canvas.ForceUpdateCanvases();var firstVertices=new System.Collections.Generic.List<Vector3>();landscape.canvasRenderer.GetMesh().GetVertices(firstVertices);
    yield return new WaitForSecondsRealtime(.28f);Canvas.ForceUpdateCanvases();var laterVertices=new System.Collections.Generic.List<Vector3>();landscape.canvasRenderer.GetMesh().GetVertices(laterVertices);
    bool flagsMoved=false;for(int vertex=0;vertex<Mathf.Min(firstVertices.Count,laterVertices.Count);vertex++)if((firstVertices[vertex]-laterVertices[vertex]).sqrMagnitude>.01f){flagsMoved=true;break;}
    Check(flagsMoved,"Main-menu pennants flutter while the menu is open");
    bool pinsSway=false;for(int i=0;i<pins.Count;i++)if(Mathf.Abs(Mathf.DeltaAngle(initialAngles[i],pins[i].localEulerAngles.z))>.2f)pinsSway=true;
    Check(pinsSway,"Hero pins sway independently while the menu is open");
    Check(stand.Shot.transform.localPosition==cameraPosition&&booth.localRotation==boothRotation,"Pin animation leaves the booth and camera still");
    Check(Mathf.Approximately(pins[0].localPosition.y,pins[1].localPosition.y)
     &&Mathf.Approximately(pins[1].localPosition.y,pins[2].localPosition.y)
     &&pins[1].localScale.y<pins[0].localScale.y,"All pins sit on the counter and the middle pin is smaller");
    var centerPin=pins[1];
    var crown=stand.Shot.WorldToViewportPoint(centerPin.TransformPoint(Vector3.up*Art.PinMesh().bounds.max.y));
    var centerBulb=booth.Find("Warm marquee bulb");
    foreach(Transform detail in booth)
     if(detail.name=="Warm marquee bulb"&&Mathf.Abs(detail.localPosition.x)<Mathf.Abs(centerBulb.localPosition.x))centerBulb=detail;
    float bulbBottom=stand.Shot.WorldToViewportPoint(centerBulb.TransformPoint(Vector3.down*.5f)).y;
    Check(crown.y<bulbBottom,"Middle pin has a visible gap beneath the center bulb / "+size);
    var logo=GameObject.Find("Logo NPOP").GetComponent<Image>();Check(logo.sprite!=null&&logo.sprite.texture.name=="logo-npop"&&GameObject.Find("Logo bowling ball")==null,"Home wordmark uses the original O letter");
    Check(GameObject.Find("Home current level").GetComponent<Text>().text==GameLocalization.Format("BÖLÜM {0}",4),"Home retains live current level");
    foreach(string name in new[]{"PLAY","HOME_SHOP","HOME_TAB","HOME_SETTINGS"}){
     var button=GameObject.Find(name).GetComponent<Button>();var bounds=Bounds(button.GetComponent<RectTransform>());Check(FullyInside(bounds,CrispUI.SafeArea),"Home action stays in safe area: "+name+" / "+size);Check(bounds.width>=44*size.x/390f&&bounds.height>=44*size.x/390f,"Home action keeps comfortable touch size: "+name);
    }
    Capture("home-"+size.x);
    Click("HOME_SETTINGS");Check(!game.Hud.NavigationBusy&&game.Hud.SettingsVisible&&game.Paused,"Settings opens directly over the paused scene");
    yield return new WaitForSecondsRealtime(.24f);var pointer=new PointerEventData(events){position=new Vector2(size.x*.5f,size.y*.9f)};var hits=new System.Collections.Generic.List<RaycastResult>();events.RaycastAll(pointer,hits);Check(hits.Count>0&&hits[0].gameObject.name=="Carnival Settings","Settings scrim intercepts taps outside the card");Capture("settings-"+size.x);
    Click("CLOSE_SETTINGS");Check(game.Hud.HomeVisible&&!game.Paused&&!game.Hud.SettingsVisible,"Settings cross returns immediately to home");
    Check(game.Hud.Navigate(()=>{}),"A navigation action may resolve without opening a panel");
    int duplicate=0;
    Check(!game.Hud.Navigate(()=>duplicate++)&&duplicate==0,"Repeated navigation cannot stack actions");
    yield return FinishNavigation();
    Check(!game.Paused&&game.Hud.HomeVisible,"A navigation action without a panel change restores play");
    Click("HOME_SHOP");
    var shopView=GameObject.Find("shop");
    var shopFade=shopView.GetComponent<CanvasGroup>();
    Check(game.Hud.ShopVisible&&game.Paused&&!game.Hud.NavigationBusy&&shopFade.alpha==0&&
     GameObject.Find("Festival navigation blocker")==null,"Shop opens with its local fade and no fullscreen curtain");
    yield return WaitForPopupFade(()=>shopFade.alpha==1);
    var shopEntrance=shopView.GetComponentInChildren<CarnivalPopup>().Stage.Find("Popup entrance").GetComponent<CanvasGroup>();
    Check(shopFade.alpha==1&&shopEntrance.alpha==1,"Only the shop view animates its opacity");
    Click("CLOSE_SHOP");
    Check(game.Hud.ShopVisible&&game.Paused&&!game.Hud.NavigationBusy&&!shopFade.interactable,
     "Shop closes with a local fade while input stays paused");
    yield return WaitForPopupFade(()=>!game.Hud.ShopVisible);
    Check(!game.Hud.ShopVisible&&!game.Paused,"Shop cross resumes home");
    Click("HOME_TAB");
    var adventure=game.GetComponent<AdventureHUD>();
    var mapGroup=FindFirstObjectByType<CarnivalMapView>().GetComponent<CanvasGroup>();
    var mapBlocker=GameObject.Find("Adventure fullscreen shade").GetComponent<Image>();
    Check(adventure.ModalVisible&&game.Paused&&mapGroup.alpha==0&&mapBlocker.color.a==0&&
     !game.Hud.NavigationBusy&&GameObject.Find("Festival navigation blocker")==null,
     "Map opens with its local fade and no fullscreen curtain or tint");
    yield return WaitForPopupFade(()=>mapGroup.alpha==1);
    Capture("map-"+size.x);
    Click("ADVENTURE_CLOSE");
    Check(adventure.ModalVisible&&game.Paused&&!mapGroup.interactable&&!game.Hud.NavigationBusy,
     "Map closes with its local fade while input stays paused");
    yield return WaitForPopupFade(()=>!adventure.ModalVisible);
    Check(!adventure.ModalVisible&&!game.Paused,"Map cross resumes home");
    Click("PLAY");Check(game.Transitioning&&!game.Hud.NavigationBusy&&!adventure.ModalVisible,"Play starts the chapter transition without a separate navigation wipe");
    var curtain=FindFirstObjectByType<BowlingTransition>();Check(curtain!=null&&curtain.GetComponent<CanvasRenderer>()!=null&&curtain.raycastTarget,"Level curtain remains a valid input blocker");
    var cartArtwork=curtain.GetComponentInChildren<FestivalCartTransition>().GetComponent<RawImage>();
    Check(cartArtwork.texture!=null&&GameObject.Find("Transition prompt")==null,"PLAY displays the cart scene without the old title");
    var set=GameObject.Find("Festival cart set").transform;
    var cart=set.Find("Festival cart");
    var ball=set.Find("Delivery ball");
    Check(set.Find("Festival arrival scenery/Festival pennants")!=null,"Cart transition retains its pennants");
    var cartBounds=Bounds(cartArtwork.rectTransform);
    Check(FullyInside(cartBounds,Bounds(curtain.rectTransform))&&Mathf.Abs(cartBounds.center.x-Bounds(curtain.rectTransform).center.x)<1,
     "Cart scene stays centered within the loading curtain at "+size);
    while(curtain.Progress<.27f)yield return null;
    var parked=cart.localPosition;
    Capture("level-transition-approach-"+size.x);
    while(curtain.Progress<.52f)yield return null;
    Check(ball.localPosition.z<0&&ball.localPosition.y<.30f&&cart.localPosition==parked,
     "The ball rolls along the meadow while the cart stays parked");
    Capture("level-transition-"+size.x);
    float began=Time.unscaledTime;while(game.Transitioning&&Time.unscaledTime-began<6)yield return null;
    Check(!game.Transitioning&&!game.InMenu&&game.Level==3&&!game.Paused,"Loading animation completes into the selected level");
    var world=FindFirstObjectByType<PreparedWorld>();
    int hiddenTents=0;
    foreach(Transform prop in world.transform)
     if(prop.name=="Festival tent"&&!prop.gameObject.activeSelf)hiddenTents++;
    Check(hiddenTents==3&&GameObject.Find("Gameplay festival scenery")==null,
     "Playable board hides the backdrop tents and does not create a pennant set");
    Check(GameObject.Find("level").GetComponent<Text>().text=="LEVEL 4","Persistent gameplay level header is preserved");Capture("game-"+size.x);
    var gameplay=GameObject.Find("Crisp game");
    Check(gameplay.transform.Find("GAME_HELP")==null&&gameplay.transform.Find("Game how to play")==null,"Gameplay does not contain a How to Play control");
    var dock=GameObject.Find("Control dock").GetComponent<RectTransform>();
    Check(dock.Find("Next title")==null,"The queue has no header");
    var queue=game.GetComponent<HtmlReferenceHUD>().NextBalls;
    for(int i=0;i<queue.Length;i++){
     var preview=queue[i];
     var socket=(RectTransform)preview.transform.parent;
     var number=socket.Find("Queue position "+i).GetComponent<Text>();
     var ballBounds=Bounds(preview.rectTransform);var numberBounds=Bounds(number.rectTransform);
     Check(preview.gameObject.activeInHierarchy&&preview.sprite!=null&&number.text==(i+1).ToString(),"Upcoming ball shows its position: "+i);
     Check(numberBounds.yMax<ballBounds.yMin&&Mathf.Abs(numberBounds.center.x-ballBounds.center.x)<1&&FullyInside(numberBounds,Bounds(dock)),
      "Queue number fits centered beneath its ball: "+i);
    }
    Check(game.Coins==coins&&game.SwapCredits==swaps,"Navigation does not spend coins or swap stock");for(int i=0;i<4;i++)Check(game.Adventure.Data.stock[i]==inventory[i],"Navigation preserves helper inventory "+i);
    game.Hud.ShowSwapShop();
    var swapGroup=GameObject.Find("Swap purchase").GetComponent<CanvasGroup>();
    Check(swapGroup.alpha==0&&game.Paused&&!game.Hud.NavigationBusy,"Swap opens with a local fade while gameplay is paused");
    yield return WaitForPopupFade(()=>swapGroup.alpha==1);
    Check(swapGroup.alpha==1,"Swap opening fade completes");
    Check(GameObject.Find("SWAP_USE")==null,"Swap purchase has no separate Use action");
    Click("SWAP_BUY_CANCEL");
    Check(game.Hud.SwapShopVisible&&!swapGroup.interactable&&game.Paused&&!game.Hud.NavigationBusy,"Swap starts a local close fade and blocks repeat actions");
    yield return WaitForPopupFade(()=>!game.Hud.SwapShopVisible);
    Check(!game.Hud.SwapShopVisible&&!game.Paused&&game.SwapCredits==swaps,"Swap close resumes gameplay without spending a swap");
    if(size.x==390){
     int moves=game.Moves;
     int first=game.Queue[0];
     Click("SWAP");
     Check(!game.Hud.SwapShopVisible&&!game.Paused&&game.SwapCredits==swaps-1&&game.Moves==moves
      &&game.Queue[game.Queue.Count-1]==first,"Gameplay Swap icon rotates the queue once without opening the purchase window");
     new PinPopEconomy(new EconomySave{coins=coins,swaps=swaps,highestLevel=3}).Save();
     game.ReloadEconomy();
    }
    adventure.ShowBooster(1);yield return null;
    Check(GameObject.Find("Adventure fullscreen shade").GetComponent<Image>().color==FestivalArt.NightShade(.65f),"Helper retains its purple fullscreen shade after leaving the map");
    adventure.Close();
    Click("SETTINGS");yield return FinishNavigation();Check(game.Hud.SettingsVisible&&game.Paused,"Gameplay settings opens normally");
    Check(GameObject.Find("HELP_SETTINGS")==null&&GameObject.Find("GO_HOME")!=null,"Gameplay settings replaces How to Play with Main Menu");
    Check(GameObject.Find("GO_HOME").GetComponentInChildren<Text>().text=="MAIN MENU"&&GameObject.Find("RESTART")!=null,"Main Menu label and Restart action are both present");Capture("settings-main-menu-"+size.x);
    Click("GO_HOME");yield return ReviewNavigationFade("main-menu-"+size.x);yield return FinishNavigation();Check(game.InMenu&&game.Hud.HomeVisible&&!game.Hud.SettingsVisible&&!game.Paused,"Main Menu button returns home and clears the pause");
    Check(game.Coins==coins&&game.SwapCredits==swaps&&game.Level==3,"Main Menu action preserves currency, swap stock and selected level");
    Click("HOME_SETTINGS");yield return FinishNavigation();
    var settings=GameObject.Find("Carnival Settings");
    var settingsRoot=settings.transform.parent;
    var settingsGroup=settingsRoot.GetComponent<CanvasGroup>();
    Check(settingsGroup!=null,"Settings is built with its own CanvasGroup");
    if(size.x==320&&settingsGroup!=null)DestroyImmediate(settingsGroup);
    Click("HELP_SETTINGS");
    var helpRoot=GameObject.Find("How to play");
    var helpGroup=helpRoot.GetComponent<CanvasGroup>();
    Check(helpGroup.alpha==0&&game.Paused&&!game.Hud.NavigationBusy,"How to Play opens with a local fade");
    settingsGroup=settingsRoot.GetComponent<CanvasGroup>();
    Check(settings.activeInHierarchy&&settingsGroup!=null&&!settingsGroup.interactable&&!settingsGroup.blocksRaycasts,"Settings stays visible beneath the tutorial with input disabled");
    yield return WaitForPopupFade(()=>helpGroup.alpha==1);
    Check(helpGroup.alpha==1,"How to Play opening fade completes");
    var help=helpRoot.GetComponentInChildren<CarnivalPopup>();
    Check(game.Hud.HelpVisible&&help!=null&&help.Stage.Find("Level chip")==null&&help.WalletCoin==null,"How to Play opens from home settings and hides its level and balance");
    Check(GameObject.Find("How to play").GetComponent<Image>().color==FestivalArt.NightShade(.72f),"How to Play uses the festival purple shade");
    Capture("help-"+size.x);Click("HELP_CLOSE");
    Check(!game.Hud.NavigationBusy&&game.Hud.HelpVisible&&!helpGroup.interactable&&game.Paused,"How to Play starts a local close fade while input remains paused");
    yield return WaitForPopupFade(()=>!game.Hud.HelpVisible);
    Check(!game.Hud.HelpVisible&&game.Hud.SettingsVisible&&game.Paused,"How to Play fades back to paused settings without a page transition");
    Check(settingsGroup!=null&&settingsGroup.interactable&&settingsGroup.blocksRaycasts,"Returning from How to Play restores Settings input");
    Click("CLOSE_SETTINGS");yield return FinishNavigation();
   }
   Size(new Vector2Int(390,844));
   yield return new WaitForSecondsRealtime(.3f);
   new PinPopEconomy(new EconomySave{coins=300,swaps=3,highestLevel=39}).Save();game.ReloadEconomy();
   var mapOwner=game.GetComponent<AdventureHUD>();
   mapOwner.ShowMap();
   var oldRegion=FindFirstObjectByType<CarnivalMapView>();
   yield return WaitForPopupFade(()=>oldRegion.GetComponent<CanvasGroup>().alpha==1);
   Click("MAP_REGION_0");
   Check(oldRegion.isActiveAndEnabled&&!oldRegion.GetComponent<CanvasGroup>().blocksRaycasts&&!game.Hud.NavigationBusy,
    "Region crossfade leaves the original artwork visible without accepting input");
   yield return WaitForPopupFade(()=>oldRegion==null);
   Check(FindFirstObjectByType<CarnivalMapView>()?.FocusedLevel==19,"Region switch reaches the first region");
   Capture("map-region-switch");
   Board(39);
   typeof(PinPopGame).GetProperty("Cleared").SetValue(game,game.Total);
   game.SendMessage("End",true);
   yield return new WaitForSecondsRealtime(.42f);
   Click("CONTINUE");
   float rewardDeadline=Time.unscaledTime+HtmlReferenceHUD.VictoryRewardDuration+.5f;
   while(!mapOwner.ModalVisible&&Time.unscaledTime<rewardDeadline)yield return null;
   Check(mapOwner.ModalVisible&&!game.Hud.NavigationBusy,"Campaign map opens without a fullscreen curtain");
   var campaignMap=FindFirstObjectByType<CarnivalMapView>();
   yield return WaitForPopupFade(()=>campaignMap!=null&&campaignMap.GetComponent<CanvasGroup>().alpha==1);
   Capture("campaign-to-map");
   Check(FindFirstObjectByType<CarnivalMapView>()?.FocusedLevel==39,"Campaign result opens the final map stop");
   game.GetComponent<AdventureHUD>().Close();
   CrispUI.ReviewReducedMotion=true;
  }
  IEnumerator ReviewNavigationFade(string captureName){
   var navigation=game.GetComponent<FestivalNavigation>();
   while(navigation.Busy&&navigation.Progress<.20f)yield return null;
   Canvas.ForceUpdateCanvases();
   var fade=GameObject.Find("Festival navigation blocker")?.GetComponent<Image>();
   Check(fade!=null&&fade.raycastTarget&&fade.color.a>0&&fade.color.a<1&&
    fade.color==FestivalArt.NightShade(fade.color.a)&&fade.rectTransform.anchorMin==Vector2.zero&&
    fade.rectTransform.anchorMax==Vector2.one&&GameObject.Find("Festival navigation ball")==null,
    "Navigation fades across the full screen without a rolling ball: "+captureName);
   Capture(captureName);
   while(navigation.Busy&&navigation.Progress<.48f)yield return null;
   Check(fade!=null&&Mathf.Approximately(fade.color.a,1),"Navigation covers the screen at handoff: "+captureName);
  }
 }
}
#endif
