using UnityEngine;
using UnityEngine.UI;

namespace PinPop {
 public sealed partial class HtmlReferenceHUD {
  bool crispReady;bool settingsPrivacyVisible;readonly int[] shownStock={-1,-1,-1,-1};float unit,logicalHeight,safeTop,safeBottom,controlTop;
  RectTransform nativeGame,nativeHome;Text homeLevelLabel;int shownHomeLevel=-1;Text winChest;readonly Text[] boosterCounts=new Text[4];readonly Button[] boosterButtons=new Button[4];Button queueSwap;CrispShape swapStockBadge;CrispIcon swapBadgeArrows;Text swapBadgePlus;int shownSwapStock=-1;
  readonly RectTransform[] queueEffectSlots=new RectTransform[3];
  const float QueueBallSize=38, QueueStep=52;
  Coroutine queueAdvance,swapFlight;
  System.Action revealSwapBall;
  Image swapToBoard,swapToTail;
  RectTransform queueMotionLayer;
  Image departingBall;
  readonly Image[] movingQueueBalls=new Image[3];
  readonly QueueBallShatterFX[] queueFractures=new QueueBallShatterFX[3];
  RectTransform helperTools,helperRail;
  Button helperToggle;
  CrispIcon helperSparkle,helperChevron;
  CanvasGroup helperFade;
  Coroutine helperReveal;
  public bool CrispReady=>crispReady;
  public float GameplayWidthFraction=>.92f;
  public float GameplayProjectionOffsetX=>0;
  RectTransform NativeRoot(string name,Transform parent){var r=CrispUI.Rect(name,parent,AppRect.x,CrispUI.Height-AppRect.yMax,AppRect.width,AppRect.height);return r;}
  RectTransform NRect(string name,Transform p,float x,float y,float w,float h)=>CrispUI.Rect(name,p,x*unit,y*unit,w*unit,h*unit);
  CrispShape NPanel(string name,Transform p,float x,float y,float w,float h,string hex,float radius=12)=>CrispUI.Panel(name,p,x*unit,y*unit,w*unit,h*unit,Art.Hex(hex),radius*unit);
  Text NText(string name,Transform p,float x,float y,float w,float h,string value,float size,string hex="FFF4DB",bool bold=true)=>CrispUI.Text(name,p,x*unit,y*unit,w*unit,h*unit,value,size*unit,Art.Hex(hex),bold);
  CrispIcon NIcon(string name,Transform p,float x,float y,float size,CrispIcon.Kind kind,string hex="FFF4DB")=>CrispUI.Icon(name,p,x*unit,y*unit,size*unit,size*unit,kind,Art.Hex(hex));
  void HideOld(string view){foreach(Transform child in views[view])child.gameObject.SetActive(false);}
  Text NativeField(string key,Transform p,float x,float y,float w,float h,float size,string hex="FFF4DB"){if(fields.TryGetValue(key,out var old))old.gameObject.SetActive(false);var t=NText(key.Substring(key.IndexOf('/')+1),p,x,y,w,h,"",size,hex);fields[key]=t;return t;}
  Button NButton(string name,Transform p,float x,float y,float w,float h,string label,UnityEngine.Events.UnityAction click,string hex="517D65",CrispIcon.Kind? icon=null){NPanel(name+" shadow",p,x,y+3,w,h,"203E4A",10);var art=NPanel(name,p,x,y,w,h,hex,10);art.raycastTarget=true;GameObject hit=art.gameObject;{float hw=Mathf.Max(54,w),hh=Mathf.Max(54,h);var hr=NRect(name,p,x-(hw-w)/2,y-(hh-h)/2,hw,hh);hit=hr.gameObject;var image=hit.AddComponent<Image>();image.color=Color.clear;image.raycastTarget=true;art.name=name+" artwork";art.transform.SetParent(hr,false);art.rectTransform.anchoredPosition=new Vector2((hw-w)/2,-(hh-h)/2)*unit;}var b=hit.AddComponent<Button>();b.targetGraphic=art;var colors=b.colors;colors.highlightedColor=Color.white;colors.pressedColor=new Color(.78f,.88f,.9f);colors.disabledColor=new Color(.65f,.7f,.74f,1);b.colors=colors;b.onClick.AddListener(click);if(icon.HasValue)NIcon(name+" icon",art.transform,8,(h-26)/2,26,icon.Value);var t=NText(name+" label",art.transform,icon.HasValue?38:5,0,w-(icon.HasValue?43:10),h,label,17);b.gameObject.AddComponent<HtmlButtonFeedback>().Artwork=art.rectTransform;return b;}
  Button ReplaceButton(string view,string id,Transform p,float x,float y,float w,float h,string label,string hex="517D65",CrispIcon.Kind? icon=null){string key=view+"/"+id;if(buttons.TryGetValue(key,out var old))old.gameObject.SetActive(false);var b=NButton(Names.ContainsKey(id)?Names[id]:id,p,x,y,w,h,label,()=>Act(id),hex,icon);buttons[key]=b;buttonImages[key]=(Image)b.targetGraphic;if(!buttonSpecs.ContainsKey(key))buttonSpecs[key]=new ButtonData{id=id,rect=new RectData()};fields[key]=b.GetComponentInChildren<Text>();return b;}
  System.Collections.IEnumerator BuildCrispInterfaceRoutine(bool spread){
   settingsPrivacyVisible=rewardedVideo.RewardedPrivacyRequired;shownSwapStock=-1;for(int i=0;i<4;i++)shownStock[i]=-1;unit=AppRect.width/390f;logicalHeight=AppRect.height/unit;safeTop=Mathf.Max(12,(CrispUI.Height-CrispUI.SafeArea.yMax)/unit);safeBottom=Mathf.Max(12,CrispUI.SafeArea.yMin/unit);controlTop=logicalHeight-safeBottom-76;
   foreach(string id in new[]{"home","game","win","settingsHome","settingsGame"})HideOld(id);
   nativeHome=NativeRoot("Crisp home",views["home"]);nativeGame=NativeRoot("Crisp game",views["game"]);
   nativeHome.gameObject.AddComponent<RectMask2D>();
   StartupTiming.Begin("BuildNativeHome");BuildNativeHome();StartupTiming.End();if(spread)yield return null;StartupTiming.Begin("BuildNativeGame");BuildNativeGame();StartupTiming.End();if(spread)yield return null;StartupTiming.Begin("BuildNativeWin");BuildNativeWin();StartupTiming.End();if(spread)yield return null;StartupTiming.Begin("BuildNativeSettings(settingsHome)");BuildNativeSettings("settingsHome");StartupTiming.End();if(spread)yield return null;StartupTiming.Begin("BuildNativeSettings(settingsGame)");BuildNativeSettings("settingsGame");StartupTiming.End();
   // Shared overlays keep live text and use the same smooth panel edges.
   foreach(var image in root.GetComponentsInChildren<Image>(true))if(image.gameObject.name=="HTML raster")image.gameObject.SetActive(false);
   if(walletImages.TryGetValue("game/coins",out var wallet))wallet.gameObject.SetActive(false);foreach(string key in new[]{"home/homeCoins","home/homeSwaps"})if(walletImages.TryGetValue(key,out var w))w.gameObject.SetActive(false);
   // The UI is composed by a separate camera after all scene effects.
   UICamera.allowMSAA=true;crispReady=true;if(overlay=="win")NativeResult();RefreshCrispUI();
  }
  void BuildHeaderWallet(string view,Transform parent){
   bool home=view=="home";
   string key=home?"home/homeCoins":"game/coins";
   if(fields.TryGetValue(key,out var old))old.gameObject.SetActive(false);
   var origin=CrispUI.CoinHeaderOrigin(AppRect,CrispUI.SafeArea);
   fields[key]=home?CrispUI.CoinHeader(parent,unit,origin,"Home coin plate","Home coin","homeCoins"):CrispUI.CoinHeader(parent,unit,origin);
  }
  void BuildHeaderSettings(string view,string id,Transform parent){
   bool home=view=="home";
   float safeRight=Mathf.Max(0,AppRect.xMax-CrispUI.SafeArea.xMax)/unit;
   var button=ReplaceButton(view,id,parent,336-safeRight,safeTop+9,38,38,"","FFFFFF",CrispIcon.Kind.Gear);
   button.targetGraphic.color=Color.clear;
   var icon=button.GetComponentInChildren<CrispIcon>();icon.color=Art.Hex("FFF1D5");icon.rectTransform.anchoredPosition=home?new Vector2(5,-5)*unit:Vector2.zero;icon.rectTransform.sizeDelta=Vector2.one*(home?28:38)*unit;
   parent.Find((view=="home"?"HOME_SETTINGS":"SETTINGS")+" shadow").gameObject.SetActive(false);
  }
  Image MenuImage(string name,Transform parent,string asset,float x,float y,float w,float h){
   var image=NRect(name,parent,x,y,w,h).gameObject.AddComponent<Image>();image.sprite=FestivalArt.Sprite(asset);image.preserveAspect=true;image.raycastTarget=false;return image;
  }
  Image MenuSprite(string name,Transform parent,Sprite sprite,float x,float y,float w,float h){
   var image=NRect(name,parent,x,y,w,h).gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;return image;
  }
  RectTransform MenuHeroPin(Transform parent,string name,string asset,float x,float bottom,float w,float h){
   var rect=MenuImage(name,parent,asset,x,bottom-h,w,h).rectTransform;
   rect.pivot=new Vector2(.5f,0);rect.anchoredPosition=new Vector2(x+w*.5f,-bottom)*unit;
   return rect;
  }
  RectTransform MenuGroup(string name,float centerX,float centerY,float scale){
   var group=NRect(name,nativeHome,0,0,390,logicalHeight);
   group.pivot=new Vector2(.5f,1-centerY/logicalHeight);
   group.anchoredPosition=new Vector2(centerX,-centerY)*unit;
   group.localScale=Vector3.one*scale;
   return group;
  }
  FestivalMenuGraphic MenuLayer(Transform parent,string name,FestivalMenuGraphic.Layer part){
   var image=NRect(name,parent,0,0,390,((RectTransform)parent).rect.height/unit).gameObject.AddComponent<FestivalMenuGraphic>();image.Part=part;image.raycastTarget=false;return image;
  }
  internal RectTransform HomeTitle {get;private set;}
  void BuildNativeHome(){
   MenuLayer(nativeHome,"Dusk landscape",FestivalMenuGraphic.Layer.Landscape);
   const float designHeight=SplashStrike.Height;
   const float standTop=designHeight*.35f,standHeight=designHeight*.43f;
   float compactTitle=Mathf.Clamp01((designHeight-logicalHeight)/276f);
   float logoY=Mathf.Max(safeTop+55,logicalHeight*.12f-20*compactTitle);
   float playY=logicalHeight-safeBottom-130,nav=logicalHeight-safeBottom-47;
   float boothStart=logoY+121,boothEnd=playY-14;
   float boothScale=Mathf.Min(.86f,Mathf.Max(1,boothEnd-boothStart)/(standHeight+6));
   float boothCenter=(boothStart+boothEnd)*.5f;
   var stand=NRect("Home bowling stand",nativeHome,0,0,390,designHeight);
   stand.pivot=new Vector2(.5f,1-(standTop+(standHeight+6)*.5f)/designHeight);
   stand.anchoredPosition=new Vector2(195,-boothCenter)*unit;
   stand.localScale=Vector3.one*boothScale;
   MenuLayer(stand,"Bowling booth",FestivalMenuGraphic.Layer.Booth);
   float pinBottom=standTop+standHeight*.63f;
   var heroPins=new[]{MenuHeroPin(stand,"Purple hero pin","menu-pin-purple",94,pinBottom,65,88),MenuHeroPin(stand,"Cyan hero pin","menu-pin-cyan",160,pinBottom,70,95),MenuHeroPin(stand,"Pink hero pin","menu-pin-pink",241,pinBottom,65,88)};
   MenuLayer(stand,"Lighted booth roof",FestivalMenuGraphic.Layer.Roof);
   float logoCenter=logoY+45;
   var logo=HomeTitle=MenuGroup("Home title group",195,logoCenter,.84f);
   float titleShift=logoCenter+SplashStrike.OpeningP.y;
   void Letter(string name,string asset,Vector2 center,Vector2 size)=>
    MenuImage(name,logo,asset,center.x-size.x/2,-center.y-size.y/2+titleShift,size.x,size.y);
   Letter("Logo P","logo-p",SplashStrike.OpeningP,SplashStrike.OpeningPSize);
   Letter("Logo pin","menu-pin-pink",SplashStrike.OpeningI,SplashStrike.OpeningISize);
   Letter("Logo NPOP","logo-npop",SplashStrike.OpeningNpop,SplashStrike.OpeningNpopSize);
   NText("Bowling Festival",logo,55,239+titleShift,280,23,"BOWLING FESTIVAL",16,"FFF2D7");
   for(int i=0;i<3;i++)
    NIcon("Logo star "+i,logo,155+i*32,263+titleShift,15,CrispIcon.Kind.Sparkle,"FFD78B");
   BuildHeaderWallet("home",nativeHome);BuildHeaderSettings("home","homeSettings",nativeHome);
   NPanel("Current level rim",stand,127,standTop+standHeight*.83f,136,30,"C58C5B",10);
   NPanel("Current level surface",stand,130,standTop+standHeight*.835f,130,25,"FCE4AD",9);
   shownHomeLevel=-1;homeLevelLabel=NText("Home current level",stand,132,standTop+standHeight*.835f,126,25,"",13,"654366");
   var play=ReplaceButton("home","play",nativeHome,80,playY,230,60,"PLAY","F4B65D");
   nativeHome.Find("PLAY shadow").gameObject.SetActive(false);
   var artwork=(RectTransform)play.targetGraphic.transform;((CrispShape)play.targetGraphic).Radius=18*unit;
   var surface=NPanel("Play orange surface",artwork,3,12,224,44,"EC8739",15);surface.transform.SetAsFirstSibling();
   var shine=NPanel("Play gloss",artwork,5,3,220,11,"FFE696",8);shine.color=new Color(1,.9f,.59f,.7f);shine.transform.SetSiblingIndex(1);
   var label=play.GetComponentInChildren<Text>();label.fontSize=Mathf.RoundToInt(25*unit);
   ReplaceButton("home","homeShop",nativeHome,81,nav,107,38,"STORE","4A3B58",CrispIcon.Kind.Shop);
   ReplaceButton("home","homeTab",nativeHome,202,nav,107,38,"MAP","4A3B58",CrispIcon.Kind.Map);
   var motion=nativeHome.gameObject.AddComponent<FestivalHomeMotion>();motion.Configure(game,null,play.GetComponent<RectTransform>(),heroPins);
  }
  void BuildNativeGame(){
   NativeField("game/level",nativeGame,83,safeTop+1,224,29,18,"FFF1D5");
   NPanel("Moves card",nativeGame,135,safeTop+46,120,36,"342942",12);
   NText("Move caption",nativeGame,142,safeTop+51,62,25,"HAMLE",12);
   NativeField("game/moves",nativeGame,204,safeTop+47,44,34,14);
   BuildHeaderSettings("game","settings",nativeGame);
   BuildHeaderWallet("game",nativeGame);

   float dockGap=Mathf.Lerp(6,12,Mathf.InverseLerp(615,810,logicalHeight));
   BuildHelperMenu();
   NPanel("Dock shadow",nativeGame,108,controlTop+3,174,68,"6E8065",18).color=new Color(.2f,.3f,.22f,.14f);
   NPanel("Dock rim",nativeGame,107,controlTop,176,68,"DCCA9F",18);
   var panel=NPanel("Control dock",nativeGame,108,controlTop+1,174,66,"FFF3D9",17);
   ResetQueueEffects();
   var effects=NRect("Queue effects",panel.transform,0,0,174,66);
   NextBalls=new Image[3];NextColors=new int[3];
   for(int i=0;i<3;i++){
    float x=15+i*QueueStep;
    queueEffectSlots[i]=NRect("Queue fracture clip "+i,effects,x-5,0,QueueStep,66);
    queueEffectSlots[i].gameObject.AddComponent<RectMask2D>();
    var plate=NPanel("Next ball socket "+i,panel.transform,x,8,40,40,i==0?"E7C977":"FFF3D9",20);
    var image=NRect("Next bowling ball preview "+i,plate.transform,1,1,QueueBallSize,QueueBallSize).gameObject.AddComponent<Image>();
    image.preserveAspect=true;image.raycastTarget=false;NextBalls[i]=image;
    NText("Queue position "+i,plate.transform,-5,42,50,15,(i+1).ToString(),12,"51344C");
    if(i!=0)continue;
    var hit=NRect("SWAP",panel.transform,8,-13,54,78).gameObject;
    hit.AddComponent<Image>().color=Color.clear;
    queueSwap=hit.AddComponent<Button>();
    queueSwap.targetGraphic=plate;
    queueSwap.transition=Selectable.Transition.None;
    queueSwap.onClick.AddListener(()=>Act("swap"));
    RegisterCarnivalButton("game","swap",queueSwap);
   }
   queueMotionLayer=NRect("Queue motion",panel.transform,0,0,174,49);
   queueMotionLayer.gameObject.AddComponent<RectMask2D>();
   departingBall=CreateQueueMotionIcon("Departing queue ball");
   for(int i=0;i<movingQueueBalls.Length;i++)movingQueueBalls[i]=CreateQueueMotionIcon("Moving queue ball "+i);
   effects.SetAsLastSibling();
   swapStockBadge=NPanel("Swap stock badge",panel.transform,41,2,21,21,"654780",11);
   swapBadgeArrows=CrispUI.Icon("Swap arrows",swapStockBadge.transform,4*unit,4*unit,13*unit,13*unit,CrispIcon.Kind.Swap,Art.Hex("FFF2D9"));
   swapBadgePlus=NText("Swap plus",swapStockBadge.transform,0,-1,21,22,"+",17,"4B3B67");
   shownSwapStock=-1;
   swapToBoard=CreateQueueMotionIcon("Swap ball to board",nativeGame);
   swapToTail=CreateQueueMotionIcon("Swap ball to tail",nativeGame);
   instructions=NText("Instructions",nativeGame,55,controlTop-70-dockGap,280,22,"",14,"FFF1D5",false);
   toast.gameObject.SetActive(false);toast=NText("Toast",nativeGame,55,controlTop-76-dockGap,280,28,"",14,"FFF1D5");
  }
  void BuildHelperMenu(){
   const float hitSize=54,step=59;
   var coin=(RectTransform)nativeGame.Find("Coin");
   float toggleSize=coin.rect.width*CrispIcon.CoinFaceDiameterFraction/unit;
   float inset=(hitSize-toggleSize)*.5f;
   float scale=toggleSize/44;
   float x=(coin.anchoredPosition.x+coin.rect.width*.5f)/unit-hitSize*.5f;
   float y=(-coin.anchoredPosition.y+coin.rect.height)/unit+5;
   helperTools=NRect("Helper menu",nativeGame,x,y,hitSize,hitSize+4*step);
   helperToggle=NButton("TOGGLE_HELPERS",helperTools,inset,inset,toggleSize,toggleSize,"",()=>SetHelperMenu(!helperRail.gameObject.activeSelf),"F5E1BD");
   helperSparkle=NIcon("Helper menu sparkle",helperToggle.targetGraphic.transform,7*scale,10*scale,21*scale,CrispIcon.Kind.Sparkle,"51344C");
   helperChevron=NIcon("Helper menu chevron",helperToggle.targetGraphic.transform,28*scale,17*scale,10*scale,CrispIcon.Kind.ChevronDown,"51344C");
   helperChevron.rectTransform.pivot=Vector2.one*.5f;
   helperChevron.rectTransform.anchoredPosition=new Vector2(33,-22)*(unit*scale);
   helperRail=NRect("Helper rail",helperTools,0,step,hitSize,4*step);
   helperFade=helperRail.gameObject.AddComponent<CanvasGroup>();
   string[] iconColors={"EFACDA","FFE29B","A6E2EC","E2DBFF"};
   for(int i=0;i<boosterButtons.Length;i++){
    int id=i;
    var button=NButton("BOOSTER_"+id,helperRail,5,id*step+5,44,44,"",()=>{
     SetHelperMenu(false);
     adventure.ShowBooster(id);
    },"35556A");
    boosterButtons[id]=button;
    var artwork=button.targetGraphic.transform;
    NIcon("Helper symbol "+id,artwork,9,7,24,(CrispIcon.Kind)id,iconColors[id]);
    NPanel("Helper stock badge "+id,artwork,20,28,22,14,"26374F",5);
    boosterCounts[id]=NText("Booster stock "+id,artwork,20,28,22,14,"",9,"FFE5A3");
   }
   SetHelperMenu(false);
  }
  void SetHelperMenu(bool open){
   if(helperRail==null)return;
   if(helperReveal!=null){StopCoroutine(helperReveal);helperReveal=null;}
   helperRail.gameObject.SetActive(open);
   helperToggle.targetGraphic.color=Art.Hex(open?"513B60":"F5E1BD");
   helperSparkle.color=helperChevron.color=Art.Hex(open?"FFF3DA":"51344C");
   helperChevron.rectTransform.localRotation=Quaternion.Euler(0,0,open?180:0);
   if(open)helperReveal=StartCoroutine(Fade(helperFade));
  }
  internal bool CloseHelperMenu(){
   if(helperRail==null||!helperRail.gameObject.activeSelf)return false;
   SetHelperMenu(false);
   return true;
  }
  internal void DismissHelpersOutside(GameObject hit){
   if(helperTools!=null&&(hit==null||!hit.transform.IsChildOf(helperTools)))CloseHelperMenu();
  }

  CarnivalPopup victoryPopup;readonly System.Collections.Generic.Dictionary<string,CarnivalPopup> settingsPopups=new System.Collections.Generic.Dictionary<string,CarnivalPopup>();
  void RegisterCarnivalButton(string view,string id,Button button){string key=view+"/"+id;buttons[key]=button;buttonImages[key]=(Image)button.targetGraphic;if(!buttonSpecs.ContainsKey(key))buttonSpecs[key]=new ButtonData{id=id,rect=new RectData()};fields[key]=button.GetComponentInChildren<Text>();}
  void BuildNativeWin(){
   victoryPopup=CarnivalPopup.CreateSuccess(views["win"],game,ContinueCarnivalResult);
   RegisterCarnivalButton("win","continue",victoryPopup.Primary);
   winChest=victoryPopup.Chest;
   fireworks=CreateResultFX(views["win"],new Rect(40,305,520,480));
  }
  void BuildNativeSettings(string id){
   GetFadeGroup(views[id]);
   var popup=CarnivalPopup.CreateSettings(views[id],game,audioSettings,owner.CloseOverlays,owner.ShowHelp);settingsPopups[id]=popup;popup.CloseButton.name="CLOSE_SETTINGS";RegisterCarnivalButton(id,"closeSettings",popup.CloseButton);
   RegisterCarnivalButton(id,"sound",popup.Sound);
   bool playing=id=="settingsGame";popup.Restart.gameObject.SetActive(playing);popup.Restart.onClick.AddListener(ShowCarnivalRestart);if(playing){popup.Help.gameObject.SetActive(false);popup.Home=popup.Choice("GO_HOME",popup.Content,23,304,140,44,"MAIN MENU",owner.NavigateHome);popup.Home.GetComponentInChildren<Text>().fontSize=11;RegisterCarnivalButton(id,"goHome",popup.Home);}if(!playing){popup.Help.gameObject.SetActive(false);popup.Help=popup.Choice("HELP_SETTINGS",popup.Content,23,304,276,44,"NASIL OYNANIR?",owner.ShowHelp);popup.Help.GetComponentInChildren<Text>().fontSize=13;}
   int privacyIndex=adPrivacyButtons.FindIndex(b=>b.name=="AD_PRIVACY_"+id);if(privacyIndex>=0){adPrivacyButtons[privacyIndex].gameObject.SetActive(false);adPrivacyButtons[privacyIndex]=popup.Choice("AD_PRIVACY_"+id,popup.Stage,72,680,246,44,"REKLAM TERCİHLERİ",()=>rewardedVideo.ShowRewardedPrivacy());}

  }
  void RefreshCrispUI(){if(!crispReady)return;
   victoryPopup.Primary.interactable=!victoryRewardPlaying;
   int current=AdventureRules.ClampLevel(adventure.HighestLevel);
   if(homeLevelLabel!=null&&shownHomeLevel!=current){shownHomeLevel=current;homeLevelLabel.text=GameLocalization.Format("BÖLÜM {0}",current+1);}
   foreach(var popup in settingsPopups.Values)if(popup!=null)popup.RefreshSettings();
   foreach(var ball in NextBalls)
    ball.transform.parent.gameObject.SetActive(ball.gameObject.activeSelf);
   bool canSwap=NextBalls[0].gameObject.activeSelf&&!home&&string.IsNullOrEmpty(overlay)&&!game.Paused&&!game.Busy&&!game.IsPulling&&!game.Finished&&!game.Transitioning;
   queueSwap.gameObject.SetActive(NextBalls[0].gameObject.activeSelf);
   queueSwap.interactable=canSwap;
   swapStockBadge.gameObject.SetActive(NextBalls[0].gameObject.activeSelf);
   if(shownSwapStock!=purchases.SwapCredits){
    shownSwapStock=purchases.SwapCredits;
    bool empty=shownSwapStock<=0;
    swapStockBadge.color=Art.Hex(empty?"FFD15B":"654780");
    swapBadgeArrows.gameObject.SetActive(!empty);
    swapBadgePlus.gameObject.SetActive(empty);
   }
   bool showHelpers=!home&&string.IsNullOrEmpty(overlay)&&!game.Paused&&!game.Finished&&!game.Transitioning;
   if(!showHelpers)CloseHelperMenu();
   helperTools.gameObject.SetActive(showHelpers);
   helperToggle.interactable=!game.IsPulling;
   bool canUse=showHelpers&&!game.Busy&&!game.IsPulling;
   for(int i=0;i<boosterButtons.Length;i++){
    if(adventure.HelpersReady&&shownStock[i]!=adventure.BoosterStock(i)){
     shownStock[i]=adventure.BoosterStock(i);
     boosterCounts[i].text="×"+shownStock[i];
    }
    boosterButtons[i].interactable=canUse;
   }
  }
  public void ShatterQueueColor(int color){
   if(NextBalls==null||home||!views.TryGetValue("game",out var gameView)||!gameView.gameObject.activeInHierarchy)return;
   if(queueAdvance!=null)StopQueueAdvance();
   for(int i=0;i<NextBalls.Length;i++){
    var image=NextBalls[i];
    if(image==null||!image.gameObject.activeInHierarchy||NextColors[i]!=color||image.sprite==null)continue;
    var objectFx=new GameObject("Queue ball fracture "+i,typeof(RectTransform),typeof(CanvasRenderer),typeof(QueueBallShatterFX));
    var rect=objectFx.GetComponent<RectTransform>();
    rect.SetParent(queueEffectSlots[i],false);
    rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;
    rect.sizeDelta=image.rectTransform.rect.size;
    rect.position=image.rectTransform.TransformPoint(image.rectTransform.rect.center);
    var effect=objectFx.GetComponent<QueueBallShatterFX>();
    effect.Build(image.sprite);
    queueFractures[i]=effect;
    image.gameObject.SetActive(false);
    StartCoroutine(RevealQueueAfterFracture(i,effect));
   }
  }
  System.Collections.IEnumerator RevealQueueAfterFracture(int slot,QueueBallShatterFX effect){
   while(effect!=null&&ReferenceEquals(queueFractures[slot],effect))yield return null;
   if(!ReferenceEquals(queueFractures[slot],effect))yield break;
   queueFractures[slot]=null;
   Refresh();
  }
  Image CreateQueueMotionIcon(string name,RectTransform parent=null){
   var rect=NRect(name,parent!=null?parent:queueMotionLayer,0,0,QueueBallSize,QueueBallSize);
   rect.pivot=Vector2.one*.5f;
   var image=rect.gameObject.AddComponent<Image>();
   image.raycastTarget=false;
   image.preserveAspect=true;
   image.gameObject.SetActive(false);
   return image;
  }
  readonly struct QueueIconPose {
   public readonly Sprite Sprite;
   public readonly Vector2 Center;
   public readonly float Alpha;
   public QueueIconPose(Sprite sprite,Vector2 center,float alpha){
    Sprite=sprite;Center=center;Alpha=alpha;
   }
  }
  Vector2 QueueIconCenter(Image icon){
   var rect=icon.rectTransform;
   return queueMotionLayer.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
  }
  static void SetQueueIconAlpha(Image icon,float alpha){
   var color=icon.color;color.a=alpha;icon.color=color;
  }
  internal void AdvanceQueue(bool sendFirstToBoard=false){
   if(NextBalls==null||queueMotionLayer==null||!queueMotionLayer.gameObject.activeInHierarchy||game.ReducedMotion){Refresh();return;}
   var previous=new QueueIconPose[NextBalls.Length];
   for(int i=0;i<previous.Length;i++){
    var icon=movingQueueBalls[i].gameObject.activeSelf?movingQueueBalls[i]:NextBalls[i];
    if(icon.gameObject.activeInHierarchy&&icon.color.a>0)
     previous[i]=new QueueIconPose(icon.sprite,QueueIconCenter(icon),icon.color.a);
   }
   StopQueueAdvance();
   Refresh();
   queueAdvance=StartCoroutine(SlideQueue(previous,sendFirstToBoard));
  }
  System.Collections.IEnumerator SlideQueue(QueueIconPose[] previous,bool sendFirstToBoard){
   const float duration=.30f;
   var sources=new QueueIconPose[NextBalls.Length];
   var destinations=new Vector2[NextBalls.Length];
   for(int i=0;i<NextBalls.Length;i++){
    var slot=NextBalls[i];
    var moving=movingQueueBalls[i];
    if(!slot.gameObject.activeInHierarchy)continue;
    destinations[i]=QueueIconCenter(slot);
    int source=i+1;
    sources[i]=source<previous.Length&&previous[source].Sprite==slot.sprite
     ?previous[source]:new QueueIconPose(slot.sprite,destinations[i]+Vector2.right*18*unit,0);
    moving.sprite=slot.sprite;
    moving.gameObject.SetActive(true);
    SetQueueIconAlpha(slot,0);
   }
   var departing=previous[0];
   if(!sendFirstToBoard&&departing.Sprite!=null&&queueFractures[0]==null){
    departingBall.sprite=departing.Sprite;
    departingBall.gameObject.SetActive(true);
   }
   for(float age=0;age<duration;age+=Time.unscaledDeltaTime){
    float t=age/duration;
    float travel=Mathf.SmoothStep(0,1,t);
    for(int i=0;i<movingQueueBalls.Length;i++){
     var moving=movingQueueBalls[i];
     if(!moving.gameObject.activeSelf)continue;
     moving.rectTransform.anchoredPosition=Vector2.Lerp(sources[i].Center,destinations[i],travel);
     SetQueueIconAlpha(moving,Mathf.Lerp(sources[i].Alpha,1,Mathf.SmoothStep(0,1,Mathf.Clamp01(t*1.5f))));
    }
    if(departingBall.gameObject.activeSelf){
     float exit=Mathf.SmoothStep(0,1,Mathf.Clamp01(t*2));
     departingBall.rectTransform.anchoredPosition=departing.Center+new Vector2(-14,8)*unit*exit;
     SetQueueIconAlpha(departingBall,departing.Alpha*(1-exit));
    }
    yield return null;
   }
   queueAdvance=null;
   StopQueueAdvance();
  }
  void StopQueueAdvance(){
   if(queueAdvance!=null)StopCoroutine(queueAdvance);
   queueAdvance=null;
   if(departingBall!=null)departingBall.gameObject.SetActive(false);
   foreach(var icon in movingQueueBalls)if(icon!=null)icon.gameObject.SetActive(false);
   if(NextBalls!=null)foreach(var icon in NextBalls)if(icon!=null)SetQueueIconAlpha(icon,1);
  }
  internal bool AnimateSwap(Vector2 boardScreen,float diameter,Sprite previousBall,System.Action reveal){
   if(NextBalls==null||game.ReducedMotion||!NextBalls[0].gameObject.activeInHierarchy||nativeGame==null||
    !RectTransformUtility.ScreenPointToWorldPointInRectangle(nativeGame,boardScreen,UICamera,out var board)){
    AdvanceQueue();
    return false;
   }
   var source=movingQueueBalls[0].gameObject.activeSelf?movingQueueBalls[0]:NextBalls[0];
   var start=source.rectTransform.TransformPoint(source.rectTransform.rect.center);
   var next=source.sprite;
   var tail=nativeGame.TransformPoint(nativeGame.InverseTransformPoint(queueMotionLayer.position)+new Vector3(166*unit,-24*unit));
   FinishSwapFlight();
   revealSwapBall=reveal;
   AdvanceQueue(true);
   swapToBoard.sprite=next;
   swapToTail.sprite=previousBall;
   swapToBoard.gameObject.SetActive(true);
   swapToTail.gameObject.SetActive(true);
   swapFlight=StartCoroutine(SwapFlight(start,board,tail,diameter));
   return true;
  }
  System.Collections.IEnumerator SwapFlight(Vector3 start,Vector3 board,Vector3 tail,float diameter){
   const float duration=.38f;
   float previewSize=QueueBallSize*unit;
   var arc=nativeGame.TransformVector(Vector3.right*28*unit);
   for(float age=0;age<duration;age+=Time.unscaledDeltaTime){
    float progress=Mathf.SmoothStep(0,1,age/duration);
    float bend=4*progress*(1-progress);
    swapToBoard.rectTransform.position=Vector3.Lerp(start,board,progress)-arc*bend;
    swapToBoard.rectTransform.sizeDelta=Vector2.one*Mathf.Lerp(previewSize,diameter,progress);
    swapToTail.rectTransform.position=Vector3.Lerp(board,tail,progress)+arc*bend;
    swapToTail.rectTransform.sizeDelta=Vector2.one*Mathf.Lerp(diameter,previewSize,progress);
    SetQueueIconAlpha(swapToTail,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.60f,1,progress)));
    yield return null;
   }
   swapFlight=null;
   FinishSwapFlight();
  }
  internal void FinishSwapFlight(){
   if(swapFlight!=null)StopCoroutine(swapFlight);
   swapFlight=null;
   if(swapToBoard!=null)swapToBoard.gameObject.SetActive(false);
   if(swapToTail!=null)swapToTail.gameObject.SetActive(false);
   var reveal=revealSwapBall;
   revealSwapBall=null;
   reveal?.Invoke();
  }
  public void ResetQueueEffects(){
   FinishSwapFlight();
   StopQueueAdvance();
   for(int i=0;i<queueFractures.Length;i++){
    var effect=queueFractures[i];
    queueFractures[i]=null;
    if(effect==null)continue;
    effect.gameObject.SetActive(false);
    Destroy(effect.gameObject);
   }
  }
  void NativeResult(){if(!crispReady||!resultWin||victoryPopup==null)return;
   int earned=result.BonusMoves>=2?3:result.BonusMoves==1?2:1;for(int i=0;i<3;i++)victoryPopup.Stars[i].color=i<earned?Color.white:new Color(.45f,.39f,.5f,1);
   bool final=AdventureRules.FinalLevel(game.Level);
   bool chest=adventure.LastChest>0;
   victoryPopup.SetVictoryPresentation(final,result.LastReward>0,game.Level+1,!final&&!chest&&game.Level<6&&!adventure.LinkedTrioIntroduced);
   victoryPopup.Reward.text="+"+PinPopEconomy.Compact(result.LastReward);
   victoryPopup.SetWalletDisplay(victoryWalletAmount);
   winChest.gameObject.SetActive(chest);
   if(chest){
    string[] names={"Color Picker","Rainbow Roll","Tray Pocket","Extra Moves"};
    winChest.text="Chest reward: +"+adventure.LastChestCoins+" coins\n1 "+names[(adventure.LastChest-1)%4]+" booster";
   }
  }
 }
}
