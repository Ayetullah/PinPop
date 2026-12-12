using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace PinPop {
 public sealed partial class HtmlReferenceHUD : MonoBehaviour, ILevelTravelView {
  [Serializable] public class RectData{public float x,y,w,h;}
  [Serializable] public class FieldData{public string id,color,align,text;public RectData rect;public float size;public int weight;}
  [Serializable] public class ButtonData{public string id,normal,disabled,alt;public RectData rect;}
  [Serializable] public class ViewData{public string id,png;public ButtonData[] buttons;public FieldData[] fields;}
  [Serializable] public class AssetData{public string id,png;public RectData rect;public float pad;}
  [Serializable] public class Profile{public int width,height;public RectData app;public ViewData[] views;public AssetData[] assets;}
  [Serializable] class Bundle{public Profile[] profiles;}
  public Camera UICamera {get;private set;} public Rect AppRect {get;private set;}
  Bundle bundle;Profile profile;Canvas canvas;RectTransform root;Font font;PinPopHUD owner;IHudSession game;
  readonly Dictionary<string,RectTransform> views=new Dictionary<string,RectTransform>();
  readonly Dictionary<string,Text> fields=new Dictionary<string,Text>();
  readonly Dictionary<string,Button> buttons=new Dictionary<string,Button>();
  readonly Dictionary<string,Image> buttonImages=new Dictionary<string,Image>();
  readonly Dictionary<string,ButtonData> buttonSpecs=new Dictionary<string,ButtonData>();
  readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
  public Image[] NextBalls {get;private set;} public int[] NextColors {get;private set;}
  Text instructions,toast,banner;BowlingTransition curtain;int transitionLevel;bool curtainShown,quietCurtain;float curtainStarted;string overlay="";bool home=true,resultWin;float toastUntil;
  Rect lastSafeArea;int width,height;float sx,sy,ox,oy;readonly Dictionary<string,Image> walletImages=new Dictionary<string,Image>();readonly Dictionary<string,int> coinDisplayed=new Dictionary<string,int>();readonly Dictionary<string,int> coinTargets=new Dictionary<string,int>();readonly Dictionary<string,Coroutine> coinAnimations=new Dictionary<string,Coroutine>();readonly Dictionary<string,Text[]> stars=new Dictionary<string,Text[]>();HtmlResultFX fireworks;
  static readonly Dictionary<string,string> Names=new Dictionary<string,string>{{"play","PLAY"},{"homeShop","HOME_SHOP"},{"homeTab","HOME_TAB"},{"homeSettings","HOME_SETTINGS"},{"settings","SETTINGS"},{"buySwap","BUY_SWAP"},{"gameShop","GAME_SHOP"},{"swap","SWAP"},{"closeSettings","CLOSE_SETTINGS"},{"sound","SOUND"},{"resume","RESUME"},{"restart","RESTART"},{"goHome","GO_HOME"},{"closeShop","CLOSE_SHOP"},{"shopBuy","SHOP_BUY"},{"continue","CONTINUE"},{"resultHome","RESULT_HOME"}};
  public bool HelpVisible=>overlay=="help";public bool ResultVisible=>overlay=="win"||overlay=="fail"||overlay=="featureProgress";public bool HomeVisible=>home;public bool SwapShopVisible=>overlay=="swapBuy";public bool ShopVisible=>overlay=="shop";public bool SettingsVisible=>overlay.StartsWith("settings")||overlay=="restart";
  readonly Dictionary<string,Action> actions=new Dictionary<string,Action>();
  bool building,languageDirty;
  const float PopupFadeDuration=.18f;
  string helpBackdrop="";
  float popupFadeStarted,popupFadeFrom,popupFadeTo;
  bool popupFading;
  Action afterPopupFade;
  internal void Build(PinPopHUD controller,IHudSession model){Initialize(controller,model);Rebuild();}
  internal IEnumerator BuildAsync(PinPopHUD controller,IHudSession model){Initialize(controller,model);yield return RebuildRoutine(true);}
  void Initialize(PinPopHUD controller,IHudSession model){StartupTiming.Begin("HUD initialize");owner=controller;game=model;BindActions();GameLocalization.Changed+=LanguageChanged;bundle=JsonUtility.FromJson<Bundle>(Resources.Load<TextAsset>("HtmlReference/ui").text);font=CrispUI.Regular;
   UICamera=new GameObject("HTML UI camera").AddComponent<Camera>();UICamera.depth=10;UICamera.clearFlags=CameraClearFlags.Depth;UICamera.cullingMask=1<<5;UICamera.orthographic=true;UICamera.orthographicSize=5;UICamera.nearClipPlane=.1f;UICamera.farClipPlane=10;UICamera.transform.position=new Vector3(0,0,-5);UICamera.allowHDR=false;game.Camera.cullingMask&=~(1<<5);
   var obj=new GameObject("HTML pixel layout",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));obj.layer=5;canvas=obj.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=UICamera;canvas.planeDistance=1;obj.GetComponent<CanvasScaler>().uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
   if(EventSystem.current==null)new GameObject("UI Event System",typeof(EventSystem),typeof(StandaloneInputModule));root=obj.GetComponent<RectTransform>();StartupTiming.End();
  }
  void LanguageChanged(){languageDirty=true;EventSystem.current?.SetSelectedGameObject(null);}
  void OnDestroy(){GameLocalization.Changed-=LanguageChanged;}
  void Update(){if(building)return;if(languageDirty||width!=CrispUI.Width||height!=CrispUI.Height||lastSafeArea!=CrispUI.SafeArea||settingsPrivacyVisible!=(game.RewardedPrivacyRequired)){bool changed=languageDirty;languageDirty=false;Rebuild();if(changed){game.RefreshLanguage();}}UpdatePopupFade();RefreshCrispUI();if(toast!=null&&Time.unscaledTime>toastUntil)toast.text="";}
  public static Rect FitViewport(int screenWidth,int screenHeight){float w=Mathf.Min(screenWidth,screenHeight*.6f);return new Rect((screenWidth-w)/2,0,w,screenHeight);}
  void Rebuild(){var work=RebuildRoutine(false);while(work.MoveNext()){} }
  IEnumerator RebuildRoutine(bool spread){building=true;lastSafeArea=CrispUI.SafeArea;crispReady=false;int helpStep=-1;float helpElapsed=0;if(overlay=="help"&&views.TryGetValue("help",out var priorHelp)){var priorDemo=priorHelp.GetComponent<AnimatedHowTo>();if(priorDemo!=null){helpStep=priorDemo.Step;helpElapsed=priorDemo.DemoTime;}}width=CrispUI.Width;height=CrispUI.Height;var viewport=FitViewport(width,height);float referenceScale=Mathf.Max(1,Mathf.Min(viewport.width/600f,viewport.height/1000f));float referenceWidth=width/referenceScale,referenceHeight=height/referenceScale,best=float.MaxValue;foreach(var p in bundle.profiles){float aspectError=Mathf.Abs(Mathf.Log((viewport.width/viewport.height)/(p.app.w/p.app.h)));float score=aspectError*4+.1f*(Mathf.Abs(Mathf.Log(referenceWidth/p.width))+Mathf.Abs(Mathf.Log(referenceHeight/p.height)));if(score<best){best=score;profile=p;}}float appHeight=viewport.height,appWidth=viewport.width;sx=appWidth/profile.app.w;sy=appHeight/profile.app.h;ox=viewport.x-profile.app.x*sx;oy=-profile.app.y*sy;
   foreach(var animation in coinAnimations.Values)if(animation!=null)StopCoroutine(animation);foreach(Transform child in root){child.gameObject.SetActive(false);Destroy(child.gameObject);}views.Clear();fields.Clear();buttons.Clear();buttonImages.Clear();buttonSpecs.Clear();walletImages.Clear();coinDisplayed.Clear();coinTargets.Clear();coinAnimations.Clear();stars.Clear();
   AppRect=new Rect(ox+profile.app.x*sx,height-oy-(profile.app.y+profile.app.h)*sy,profile.app.w*sx,profile.app.h*sy);game.Camera.rect=new Rect(AppRect.x/width,AppRect.y/height,AppRect.width/width,AppRect.height/height);
   OutsideBackground();
   // Build the shipped native screens directly. The former HTML controls were
   // being constructed, rasterized and then hidden, stalling the startup frame.
   foreach(var view in profile.views){var frame=Frame(view.id,root);views[view.id]=frame;foreach(var spec in view.buttons)buttonSpecs[view.id+"/"+spec.id]=spec;}
   StartupTiming.Begin("help construction");BuildHelp();StartupTiming.End();if(spread)yield return null;
   toast=Label("Toast",root,new RectData{x=profile.app.x+profile.app.w*.1f,y=profile.app.y+profile.app.h*.735f,w=profile.app.w*.8f,h=25},Mathf.RoundToInt(11*sx),Art.Hex("F7F2E4"),true);toast.alignment=TextAnchor.MiddleCenter;
   banner=Label("Banner",root,new RectData{x=profile.app.x,y=profile.app.y+profile.app.h*.28f,w=profile.app.w,h=70},Mathf.RoundToInt(36*sx),Art.Hex("FFF6DD"),true);banner.alignment=TextAnchor.MiddleCenter;
   StartupTiming.Begin("shop construction");BuildEconomyUI();StartupTiming.End();if(spread)yield return null;var trayFrame=Frame("Smash Match collection",views["game"]);trayFrame.gameObject.AddComponent<HtmlMatchTrayUI>().Build(game,this,font,PanelSprite());if(spread)yield return null;StartupTiming.Begin("recovery construction");BuildRecoveryUI();StartupTiming.End();BuildAdPrivacyUI();BuildCarnivalFlow();if(spread)yield return null;curtain=CreateInactiveGraphic<BowlingTransition>("Loading curtain",root);curtain.rectTransform.anchorMin=Vector2.zero;curtain.rectTransform.anchorMax=Vector2.one;curtain.rectTransform.offsetMin=curtain.rectTransform.offsetMax=Vector2.zero;curtain.Build(font);var native=BuildCrispInterfaceRoutine(spread);while(native.MoveNext())yield return native.Current;views["game"].Find("Smash Match collection").gameObject.SetActive(true);if(curtainShown)curtain.Show(transitionLevel,game.ReducedMotion,curtainStarted,quietCurtain);UpdateVisible();Refresh();if(helpStep>=0)views["help"].GetComponent<AnimatedHowTo>().RestoreProgress(helpStep,helpElapsed);if(overlay=="win"||overlay=="fail")Result(resultWin);building=false;
  }
  readonly List<Button> adPrivacyButtons=new List<Button>();
  void BuildAdPrivacyUI(){adPrivacyButtons.Clear();foreach(string id in new[]{"settingsHome","settingsGame"}){var button=EconomyButton("AD_PRIVACY_"+id,views[id],InApp(160,id=="settingsHome"?680:735,280,44),"REKLAM TERCİHLERİ",()=>game.ShowRewardedPrivacy());button.targetGraphic.color=Art.Hex("466C82");adPrivacyButtons.Add(button);}}
  CarnivalPopup failurePopup;
  string recoveryMessage="";
  void BuildRecoveryUI(){
   failurePopup=CarnivalPopup.Create(views["fail"],game,CarnivalPopup.ScreenKind.Failure,null,()=>owner.PlayLevel(game.Level));
   if(failurePopup.Secondary!=null)failurePopup.Secondary.onClick.AddListener(()=>game.WatchRewardedVideo());
  }
  public void RecoveryMessage(string text){recoveryMessage=text;RefreshRecoveryUI();}
  void RefreshRecoveryUI(){
   if(failurePopup==null)return;
   bool busy=game.RewardedVideoBusy;
   failurePopup.Primary.interactable=!busy;
   failurePopup.Title.text=game.TrayOverflow?"TOPLAMA ALANI DOLDU":CarnivalPopup.NoMovesTitle;
   failurePopup.Body.gameObject.SetActive(game.TrayOverflow);
   if(game.TrayOverflow)failurePopup.Body.text="All 10 slots are occupied.\nUse Pocket or complete a trio before the last slot fills.";
   if(!CarnivalPopup.RewardedRetryVisible){
    var retry=(RectTransform)failurePopup.Primary.transform;
    retry.anchoredPosition=new Vector2(retry.anchoredPosition.x,game.TrayOverflow?-282:-254);
   }
   if(failurePopup.Secondary!=null){
    failurePopup.Secondary.gameObject.SetActive(!game.VideoRescueUsed&&!game.TrayOverflow);
    failurePopup.Secondary.interactable=game.CanWatchForMoves&&!busy;
    failurePopup.Detail.text=busy?"Video hazırlanıyor…":recoveryMessage;
   }
  }
  Text swapInventory,swapMessage;Button swapPlus,swapConfirm,swapUse;readonly Button[] ballBuy=new Button[4];
  RectData EconomyRect(float x,float y,float w,float h,bool compact=false){var rect=InApp(x,y,w,h);float full=compact?500:810;y+=compact?45:40;float scale=Mathf.Min(Mathf.Max(.75f,height/1000f),(height-24)/full);rect.y=profile.app.y+(height/2+(y-500)*scale)/sy;rect.h=h*scale/sy;return rect;}
  Button EconomyButton(string name,Transform parent,RectData rect,string value,UnityEngine.Events.UnityAction action){rect.h=Mathf.Max(rect.h,44/sy);var hit=Panel(name,parent,rect,Color.clear);hit.raycastTarget=true;var art=Frame("Button artwork",hit.transform,false);art.anchorMin=Vector2.zero;art.anchorMax=Vector2.one;art.offsetMin=art.offsetMax=Vector2.zero;var image=art.gameObject.AddComponent<CrispShape>();image.Radius=10*AppRect.width/390;image.color=Art.Hex("77A067");image.raycastTarget=false;var button=hit.gameObject.AddComponent<Button>();button.targetGraphic=image;var colors=button.colors;colors.disabledColor=new Color(1,1,1,.5f);button.colors=colors;button.onClick.AddListener(action);hit.gameObject.AddComponent<HtmlButtonFeedback>().Artwork=art;var text=HelpText(name+" label",art,new RectData{x=0,y=0,w=rect.w,h=rect.h},value,17,Art.Hex("FFF4DB"),true);text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;text.rectTransform.offsetMin=text.rectTransform.offsetMax=Vector2.zero;text.alignment=TextAnchor.MiddleCenter;return button;}

  Button PopupClose(string name,Transform parent,RectData at,UnityEngine.Events.UnityAction close){
   var hit=Frame(name,parent,false);var touch=hit.gameObject.AddComponent<Image>();touch.color=Color.clear;touch.raycastTarget=true;
   var art=Frame("Close artwork",hit,false);art.anchorMin=art.anchorMax=art.pivot=Vector2.one*.5f;art.anchoredPosition=Vector2.zero;var surface=art.gameObject.AddComponent<CrispShape>();surface.Radius=10*AppRect.width/390;surface.color=Art.Hex("416B7A");surface.raycastTarget=false;
   var icon=CrispUI.Icon("Close cross",art,0,0,1,1,CrispIcon.Kind.Close,Art.Hex("FFF4DB"));icon.rectTransform.anchorMin=Vector2.one*.25f;icon.rectTransform.anchorMax=Vector2.one*.75f;icon.rectTransform.offsetMin=icon.rectTransform.offsetMax=Vector2.zero;
   var button=hit.gameObject.AddComponent<Button>();button.targetGraphic=surface;button.onClick.AddListener(close);hit.gameObject.AddComponent<HtmlButtonFeedback>().Artwork=art;PlacePopupClose(button,at);return button;
  }
  void PlacePopupClose(Button button,RectData at){var hit=button.GetComponent<RectTransform>();Place(hit,at);var art=button.targetGraphic.rectTransform;art.sizeDelta=hit.sizeDelta;float minimum=Mathf.Max(44,84*AppRect.width/600);hit.sizeDelta=new Vector2(Mathf.Max(hit.sizeDelta.x,minimum),Mathf.Max(hit.sizeDelta.y,minimum));}
  readonly Image[] catalogBorders=new Image[4];
  void BuildEconomyUI(){
   var catalog=CarnivalPopup.Custom(views["shop"],game,"TOP MAĞAZASI",480,()=>owner.Navigate(owner.CloseOverlays));catalog.HideLevelHeader();catalog.CloseButton.name="CLOSE_SHOP";catalog.Content.name="Catalog card";catalog.Body.text="Güçleri aynı, görünümleri farklı. Seçtiğin stil her renge uygulanır.";
   catalog.Body.rectTransform.sizeDelta=new Vector2(274,40);
   for(int i=0;i<4;i++){int id=i;float x=19+i%2*147,y=145+i/2*156;var border=catalog.Plate("Ball card "+i,catalog.Content,x,y,137,153,"D9BA77",13);catalogBorders[i]=border;var tile=catalog.Plate("Ball card inset "+i,border.transform,1.5f,1.5f,134,150,"FFF8E5",11);
    catalog.Picture("Catalog ball "+i,tile.transform,40,5,54,54,BallLooks.Icon(i,0));catalog.Copy("Ball name "+i,tile.transform,4,59,126,27,PinPopEconomy.BallNames[i],16);
    ballBuy[i]=catalog.PurchaseButton("BALL_BUY_"+i,tile.transform,8,87,118,39,PinPopEconomy.BallPrices[i],()=>{if(game.OwnsBall(id))game.EquipBall(id);else game.BuyBall(id);});
   }
   var sheet=Frame("Swap purchase",root);views["swapBuy"]=sheet;var swap=CarnivalPopup.Custom(sheet,game,"SWAP HAKKI",492,()=>DismissPopup(owner.CloseOverlays));swap.UseExternalFade=true;swap.HideLevelHeader();swap.CloseButton.name="SWAP_BUY_CANCEL";swap.Content.name="Swap card";
   swap.Plate("Swap emblem rim",swap.Content,126,104,70,70,"D9BA77",35);swap.Plate("Swap emblem",swap.Content,129,107,64,64,"EADAF2",32);CrispUI.Icon("Swap emblem arrows",swap.Content,143,122,36,36,CrispIcon.Kind.Swap,Art.Hex("79589C"));
   swapInventory=swap.Copy("Swap current",swap.Content,24,183,274,34,"",15);
   swap.Plate("Swap offer border",swap.Content,28,229,266,54,"D9BA77",12);swap.Plate("Swap offer",swap.Content,30,231,262,50,"FFF8E5",10);swap.Copy("Swap price",swap.Content,35,232,252,48,"1 SWAP  ·  10 COIN",20);
   swapMessage=swap.Copy("Swap purchase note",swap.Content,28,284,266,30,"",13,false);
   swapUse=swap.Button("SWAP_USE",swap.Content,37,318,248,44,"USE SWAP",()=>DismissPopup(()=>{owner.CloseOverlays();game.Swap();}));
   swapConfirm=swap.PurchaseFooter("SWAP_BUY_CONFIRM",44,PinPopEconomy.SwapCost,()=>game.BuySwap());
   var plus=Frame("SWAP_PLUS",views["game"],false);var hit=plus.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=false;swapPlus=plus.gameObject.AddComponent<Button>();swapPlus.targetGraphic=hit;plus.gameObject.SetActive(false);
  }
  void RefreshEconomyUI(){if(swapInventory==null)return;
   for(int i=0;i<4;i++){bool owned=game.OwnsBall(i),selected=game.SelectedBall==i;if(catalogBorders[i]!=null)catalogBorders[i].color=Art.Hex(selected?"7F9E50":"D9BA77");var buy=ballBuy[i].GetComponent<CarnivalPurchaseButton>();if(owned)buy.SetSelection(selected?"SEÇİLİ":"SEÇ");else buy.SetOffer(PinPopEconomy.BallPrices[i]);ballBuy[i].interactable=!selected&&(owned||game.Coins>=PinPopEconomy.BallPrices[i])&&!game.Busy&&!game.Finished&&!game.Transitioning;}
   swapUse.interactable=game.SwapCredits>0&&game.Queue.Count>1&&!game.Busy&&!game.Finished&&!game.Transitioning;
   swapPlus.interactable=!game.IsPulling&&!game.Busy&&!game.Finished&&!game.Transitioning;swapInventory.text="SWAPS "+PinPopEconomy.Compact(game.SwapCredits);bool full=game.SwapCredits>=PinPopEconomy.MaxSwaps;swapConfirm.interactable=!full&&game.Coins>=PinPopEconomy.SwapCost&&!game.Busy&&!game.Finished&&!game.Transitioning;
   swapMessage.text=full?"En fazla 999 hak biriktirebilirsin.":game.Coins<10?GameLocalization.Format("{0} coin eksik. Yeni bölümleri tamamla.",10-game.Coins):GameLocalization.Text("Satın alma hamle harcamaz.");swapConfirm.GetComponent<CarnivalPurchaseButton>().SetOffer(PinPopEconomy.SwapCost,full?"LİMİTE ULAŞILDI":null);
  }
  public float CollectionTop {get{if(crispReady){float back=game.Camera.WorldToScreenPoint(new Vector3(0,0,PinPopGame.VisualTableBack)).y;float projected=(AppRect.yMax-back)*1000/AppRect.height-198f/1792f*1000;float unitHeight=unit*1000/AppRect.height;return Mathf.Min(projected,Mathf.Max((safeTop+116)*unitHeight,projected-34*unitHeight));}var wallet=Asset("wallet");var shop=buttonSpecs["game/gameShop"].rect;float bottom=Mathf.Max(oy+(wallet.rect.y+wallet.rect.h+wallet.pad)*sy,oy+(shop.y+shop.h)*sy);return (bottom+24*AppRect.width/600)*1000/AppRect.height;}}
  RectData NextQueueRect(float x,float offset,float w,float h){var swap=buttonSpecs["game/swap"].rect;float scale=AppRect.width/600;var r=InApp(x,0,w,h);r.y=(oy+swap.y*sy-28-(78-offset)*scale-oy)/sy;r.h=h*scale/sy;return r;}
  RectData InApp(float x,float y,float w,float h)=>new RectData{x=profile.app.x+x*profile.app.w/600,y=profile.app.y+y*profile.app.h/1000,w=w*profile.app.w/600,h=h*profile.app.h/1000};
  RectData HelpRect(float x,float y,float w,float h){var rect=InApp(x,y,w,h);float scale=Mathf.Min(Mathf.Max(.8f,height/1000f),(height-24)/624f);rect.y=profile.app.y+(height/2+(y-510)*scale)/sy;rect.h=h*scale/sy;return rect;}
  Sprite PanelSprite(bool circle=false){string key=circle?"native-circle":"native-rounded";if(!sprites.TryGetValue(key,out var sprite)){var texture=new Texture2D(64,64,TextureFormat.RGBA32,false);var pixels=new Color32[4096];for(int y=0;y<64;y++)for(int x=0;x<64;x++){float dx=Mathf.Max(12-x,Mathf.Max(0,x-51)),dy=Mathf.Max(12-y,Mathf.Max(0,y-51));pixels[y*64+x]=new Color32(255,255,255,(byte)(255*Mathf.Clamp01(circle?31.5f-Mathf.Sqrt((x-31.5f)*(x-31.5f)+(y-31.5f)*(y-31.5f)):12.5f-Mathf.Sqrt(dx*dx+dy*dy))));}texture.SetPixels32(pixels);texture.Apply();sprite=Sprite.Create(texture,new Rect(0,0,64,64),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,circle?Vector4.zero:new Vector4(16,16,16,16));sprites[key]=sprite;}return sprite;}
  Image Panel(string name,Transform parent,RectData rect,Color color){var r=Frame(name,parent,false);Place(r,rect);var image=r.gameObject.AddComponent<CrispShape>();image.Radius=12*AppRect.width/390;image.color=color;image.raycastTarget=false;return image;}
  Text HelpText(string name,Transform parent,RectData rect,string value,int size,Color color,bool bold=false){var t=Label(name,parent,rect,Mathf.Max(Mathf.CeilToInt((size>=17?14:12)*AppRect.width/390f),Mathf.RoundToInt(size*AppRect.width/600)),color,bold);t.text=value;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;}
  void HelpButton(string name,Transform parent,RectData rect,string value,UnityEngine.Events.UnityAction action){var image=Panel(name,parent,rect,Art.Hex("466C82"));image.sprite=PanelSprite(true);image.type=Image.Type.Simple;image.raycastTarget=true;var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(action);var t=HelpText(name+" label",image.transform,new RectData{x=0,y=0,w=rect.w,h=rect.h},value,20,Art.Hex("FFF4DB"),true);t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;t.rectTransform.offsetMin=t.rectTransform.offsetMax=Vector2.zero;t.alignment=TextAnchor.MiddleCenter;t.fontSize=22;}
  void BuildHelp(){
   var frame=Frame("How to play",root);views["help"]=frame;var blocker=frame.gameObject.AddComponent<Image>();blocker.color=FestivalArt.NightShade(.72f);
   frame.gameObject.AddComponent<CanvasGroup>();
   frame.gameObject.AddComponent<AnimatedHowTo>().Build(game,this,font,PanelSprite(),()=>DismissPopup(owner.CloseOverlays));
  }

  static bool UsesLocalFade(string screen)=>screen=="help"||screen=="swapBuy";
  static CanvasGroup GetFadeGroup(RectTransform view){
   // In the Editor, a missing native component can still have a managed wrapper.
   if(view.TryGetComponent<CanvasGroup>(out var group)&&group!=null)return group;
   return view.gameObject.AddComponent<CanvasGroup>();
  }

  void DismissPopup(Action close){
   if(!UsesLocalFade(overlay)||afterPopupFade!=null)return;
   StartPopupFade(GetFadeGroup(views[overlay]).alpha,0,close);
  }

  void StartPopupFade(float from,float to,Action completed=null){
   popupFadeFrom=from;
   popupFadeTo=to;
   popupFadeStarted=Time.unscaledTime;
   afterPopupFade=completed;
   popupFading=true;
   UpdatePopupFade();
  }

  void UpdatePopupFade(){
   if(!popupFading)return;
   float progress=game.ReducedMotion?1:Mathf.Clamp01((Time.unscaledTime-popupFadeStarted)/PopupFadeDuration);
   var group=GetFadeGroup(views[overlay]);
   group.alpha=Mathf.SmoothStep(popupFadeFrom,popupFadeTo,progress);
   group.interactable=afterPopupFade==null;
   if(progress<1)return;
   popupFading=false;
   var completed=afterPopupFade;
   afterPopupFade=null;
   completed?.Invoke();
  }

  void ResetPopupFade(){
   if(UsesLocalFade(overlay)){
    var group=GetFadeGroup(views[overlay]);
    group.alpha=1;
    group.interactable=true;
   }
   popupFading=false;
   afterPopupFade=null;
  }

  void OutsideBackground(){
   // Sidebars use one small reusable gradient, rather than retaining a full-screen texture per window size.
   if(AppRect.x<=.5f)return;const string key="outside-gradient";
   if(!sprites.TryGetValue(key,out var sprite)){var texture=new Texture2D(32,128,TextureFormat.RGBA32,false);var pixels=new Color32[32*128];Color a=Art.Hex("5A8495"),b=Art.Hex("28495D"),c=Art.Hex("1D3448");for(int y=0;y<128;y++)for(int x=0;x<32;x++){float t=Mathf.Sqrt(Mathf.Pow((x/31f-.5f)*.55f,2)+Mathf.Pow((1-y/127f-.25f)/1.06066f,2));pixels[y*32+x]=t<.75f?Color.Lerp(a,b,t/.75f):Color.Lerp(b,c,(t-.75f)/.25f);}texture.SetPixels32(pixels);texture.Apply();sprite=Sprite.Create(texture,new Rect(0,0,32,128),new Vector2(.5f,.5f),100);sprites[key]=sprite;}
   foreach(bool right in new[]{false,true}){float w=AppRect.x;var frame=Frame(right?"Right sidebar":"Left sidebar",root,false);frame.sizeDelta=new Vector2(w,height);frame.anchoredPosition=new Vector2((right?1:-1)*(width-w)/2,0);var image=frame.gameObject.AddComponent<Image>();image.sprite=sprite;image.raycastTarget=false;}
  }
  static bool FieldAllowed(string view,string id){if(view=="game")return id!="hint"&&id!="powerLabel"&&id!="powerValue"&&id!="pullInstructions"&&id!="coins";if(view=="home")return id=="homeCoins"||id=="homeSwaps";if(view=="shop")return id=="shopNote";if(view=="win"||view=="fail")return id=="resultBody"||id=="resultReward"||id=="stars";return false;}
  static bool Allowed(string view,string id){if(view=="home")return id=="play"||id=="homeShop"||id=="homeTab"||id=="homeSettings";if(view=="game")return id=="settings"||id=="gameShop"||id=="swap";if(view.StartsWith("settings"))return id=="closeSettings"||id=="sound"||id=="resume"||(view=="settingsGame"&&(id=="restart"||id=="goHome"));if(view=="shop")return id=="closeShop"||id=="shopBuy";return id=="continue"||id=="resultHome";}
  void MakeButton(string view,Transform parent,ButtonData spec){var r=Frame(Names.ContainsKey(spec.id)?Names[spec.id]:spec.id,parent,false);Place(r,spec.rect);var hit=r.gameObject.AddComponent<Image>();hit.color=Color.clear;var b=r.gameObject.AddComponent<Button>();var bg=ImageAt("CSS button",r,new RectData{x=0,y=0,w=spec.rect.w+16,h=spec.rect.h+16},null);bg.rectTransform.anchorMin=bg.rectTransform.anchorMax=new Vector2(.5f,.5f);bg.rectTransform.anchoredPosition=Vector2.zero;bg.rectTransform.sizeDelta=new Vector2((spec.rect.w+16)*sx,(spec.rect.h+16)*sy);b.targetGraphic=bg;b.transition=Selectable.Transition.SpriteSwap;b.spriteState=new SpriteState{disabledSprite=null};b.onClick.AddListener(()=>Act(spec.id));buttons[view+"/"+spec.id]=b;buttonImages[view+"/"+spec.id]=bg;buttonSpecs[view+"/"+spec.id]=spec;b.gameObject.AddComponent<HtmlButtonFeedback>().Artwork=bg.rectTransform;if(view=="win"&&spec.id=="continue"){bg.sprite=PanelSprite(true);bg.type=Image.Type.Sliced;bg.color=Art.Hex("70935E");var o=new GameObject("Campaign continue label",typeof(RectTransform),typeof(CanvasRenderer),typeof(CrispText));o.layer=5;o.transform.SetParent(bg.transform,false);var lr=o.GetComponent<RectTransform>();lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=lr.offsetMax=Vector2.zero;var label=o.GetComponent<Text>();label.font=font;label.fontSize=Mathf.Max(12,Mathf.RoundToInt(22*sx));label.fontStyle=FontStyle.Bold;label.color=Art.Hex("FFF1CE");label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;label.text="SONRAKİ BÖLÜM";fields[view+"/continue"]=label;}}
  void BindActions()
  {
   actions.Add("play",()=>owner.PlayLevel(AdventureRules.ClampLevel(game.HighestLevel)));
   actions.Add("homeTab",()=>owner.Navigate(()=>game.ShowMap()));
   Action openShop=()=>owner.Navigate(owner.ShowShop);
   actions.Add("homeShop",openShop);
   actions.Add("gameShop",openShop);
   actions.Add("homeSettings",owner.ShowSettings);
   actions.Add("settings",owner.ShowSettings);
   actions.Add("closeSettings",owner.CloseOverlays);
   actions.Add("closeShop",owner.CloseOverlays);
   actions.Add("resume",owner.CloseOverlays);
   actions.Add("sound",game.ToggleSound);
   actions.Add("restart",ShowCarnivalRestart);
   actions.Add("goHome",owner.NavigateHome);
   actions.Add("resultHome",owner.NavigateHome);
   actions.Add("swap",UseSwap);
   actions.Add("continue",ContinueGame);
  }

  void Act(string id)
  {
   if(!PinPopSplash.Visible&&!owner.NavigationBusy&&actions.TryGetValue(id,out var action))action();
  }

  void UseSwap()
  {
   if(game.SwapCredits>0)game.Swap();
   else owner.ShowSwapShop();
  }

  void ContinueGame()
  {
   if(game.Won&&AdventureRules.FinalLevel(game.Level)){
    owner.ReturnHome();
    game.ShowMap();
   }
   else owner.PlayLevel(game.Won?game.Level+1:game.Level);
  }
  public void Refresh(){if(profile==null)return;foreach(var privacy in adPrivacyButtons)privacy.gameObject.SetActive(game.RewardedPrivacyRequired);if(game.ReducedMotion)foreach(var view in views.Values){var group=view.GetComponent<CanvasGroup>();if(group!=null)group.alpha=1;}Set("game/level",GameLocalization.Format("BÖLÜM {0}",game.Level+1));Set("game/moves",game.Moves.ToString());SetCoin("game/coins",game.Coins);SetCoin("home/homeCoins",game.Coins);SetCoin("shop/shopCoins",game.Coins);Set("shop/shopSwaps",GameLocalization.Format("Swap: <b>{0}</b>",game.SwapCredits));ReflowShop();Set("shop/shopNote",game.Coins<10?"Her zafer 30 coin kazandırır. Bir swap hakkı 10 coin.":"Haklar oyunu kapatsan da seninle kalır.");Set("game/swapCount",GameLocalization.Format("{0} hak",game.SwapCredits));fields["game/moves"].color=game.Moves<=2?Art.Hex("FFDB61"):Parse(FindField("game","moves").color);
   foreach(var kv in buttons){string id=kv.Value.name;bool active=true;if(id=="BUY_SWAP"||id=="SHOP_BUY")active=!game.IsPulling&&!game.Busy&&!game.Finished&&!game.Transitioning&&game.Coins>=10;if(id=="SWAP")active=!game.IsPulling&&!game.Busy&&!game.Finished&&!game.Transitioning&&game.Moves>0;if(id=="GAME_SHOP")active=!game.Busy&&!game.Finished;kv.Value.interactable=active;var spec=buttonSpecs[kv.Key];if(!crispReady&&spec.id=="sound"){bool on=!game.Muted;buttonImages[kv.Key].sprite=SpriteFor(on&&!string.IsNullOrEmpty(spec.alt)?spec.alt:spec.normal);}}
   int nextOffset=game.Busy?0:1;
   for(int i=0;i<NextBalls.Length;i++){
    int index=i+nextOffset;
    bool queued=game.Moves>index&&game.Queue.Count>index&&!game.Finished;
    if(queued){
     NextColors[i]=game.Queue[index];
     NextBalls[i].sprite=BallLooks.Icon(game.SelectedBall,NextColors[i],Mathf.CeilToInt(NextBalls[i].rectTransform.rect.width));
    }
    NextBalls[i].gameObject.SetActive(queued&&queueFractures[i]==null);
   }
   RefreshEconomyUI();RefreshRecoveryUI();SetPower(game.PullPower);RefreshCrispUI();
  }
  public void SetPower(float value){if(instructions==null)return;instructions.text="";}
  public void Home(bool value){home=value;if(toast!=null)toast.text="";Overlay("");}
  public void Overlay(string value,string backdrop=""){
   ResetPopupFade();
   overlay=value;
   helpBackdrop=backdrop;
   UpdateVisible();
   Refresh();
   if(UsesLocalFade(value))StartPopupFade(0,1);
   else if(!string.IsNullOrEmpty(value)&&value!="settingsHome"&&value!="settingsGame")FadeOverlay(views[value]);
  }
  void HelpHeader(Transform parent,bool visible,params string[] names){if(parent==null)return;foreach(var name in names){var item=parent.Find(name);if(item!=null)item.gameObject.SetActive(visible);}}
  void UpdateVisible(){
   bool settings=overlay=="settingsHome"||overlay=="settingsGame";
   game.SetModalBlur(string.IsNullOrEmpty(overlay)?0:settings?.5f:1.5f);
   foreach(var pair in views){
    bool behindHelp=overlay=="help"&&pair.Key==helpBackdrop;
    bool current=pair.Key==overlay;
    pair.Value.gameObject.SetActive(pair.Key==(home?"home":"game")||current||behindHelp);
    if((current||behindHelp)&&(pair.Key=="settingsHome"||pair.Key=="settingsGame")){
     var group=GetFadeGroup(pair.Value);
     group.interactable=!behindHelp;
     group.blocksRaycasts=!behindHelp;
    }
   }
   bool showHeader=overlay!="help";
   HelpHeader(nativeGame,showHeader,"level","Coin plate","Coin","coins");
   HelpHeader(nativeHome,showHeader,"Home bowling stand/Current level rim","Home bowling stand/Current level surface","Home bowling stand/Home current level","Home coin plate","Home coin","homeCoins");
   if(!string.IsNullOrEmpty(overlay)&&views.ContainsKey(overlay))views[overlay].SetAsLastSibling();
  }
  public void Result(bool won){ResetPopupFade();recoveryMessage="";resultWin=won;if(won)victoryWalletAmount=game.Finished&&game.Won?game.CoinsBeforeVictory:game.Coins;overlay=won?"win":"fail";UpdateVisible();Set(overlay+"/continue",won&&AdventureRules.FinalLevel(game.Level)?"HARİTAYA DÖN":won?"SONRAKİ BÖLÜM":"TEKRAR DENE");RefreshRecoveryUI();int earned=won?(game.BonusMoves>=2?3:game.BonusMoves==1?2:1):0;if(stars.TryGetValue(overlay,out var list))for(int i=0;i<3;i++){list[i].text=i<earned?"★":"☆";StartCoroutine(StarReveal(list[i].transform,i));}FadeOverlay(views[overlay]);if(won){NativeResult();fireworks.Restart();}}
  public void HideResult(){if(overlay=="win"||overlay=="fail"||overlay=="featureProgress")overlay="";UpdateVisible();}public void Toast(string text,float seconds){toast.text=text;toastUntil=Time.unscaledTime+seconds;}public void Banner(string text){if(game.ReducedMotion)return;banner.text=text;StartCoroutine(ClearBanner());}IEnumerator ClearBanner(){yield return new WaitForSecondsRealtime(.7f);banner.text="";}
  public System.Collections.IEnumerator FinishCurtain(){if(curtain!=null)yield return curtain.Finish();curtainShown=false;if(curtain!=null)curtain.gameObject.SetActive(false);}
  public void Curtain(bool show,int level=-1,bool quietEntry=false){if(show&&!curtainShown){curtainStarted=Time.unscaledTime;quietCurtain=quietEntry;}curtainShown=show;if(level>=0)transitionLevel=level;if(show)curtain.Show(transitionLevel,game.ReducedMotion,curtainStarted,quietCurtain);else curtain.gameObject.SetActive(false);}public void PopQueue(){if(game.ReducedMotion)return;foreach(var b in NextBalls)if(b.gameObject.activeSelf)StartCoroutine(Pop(b.transform));}IEnumerator Pop(Transform t){for(float x=0;x<.18f;x+=Time.unscaledDeltaTime){if(t==null)yield break;if(game.ReducedMotion)break;t.localScale=Vector3.one*(1+Mathf.Sin(x/.18f*Mathf.PI)*.12f);yield return null;}if(t!=null)t.localScale=Vector3.one;}
  HtmlResultFX CreateResultFX(Transform parent,Rect card){
   var fx=CreateInactiveGraphic<HtmlResultFX>("Victory fireworks",parent);
   Place(fx.rectTransform,profile.app);
   fx.Build(game,card);
   fx.gameObject.SetActive(true);
   return fx;
  }
  Image WalletImage(string id,Transform parent){var image=ImageAt(id,parent,Asset(id).rect,null);image.raycastTarget=false;return image;}
  void LayoutWallet(string id,int value){if(crispReady)return;if(!walletImages.TryGetValue(id,out var image)||!fields.TryGetValue(id,out var label))return;string view=id.StartsWith("game/")?"game":"home",field=id.Substring(id.IndexOf('/')+1);var data=FindField(view,field);var settings=label.GetGenerationSettings(Vector2.zero);float numericWidth=label.cachedTextGeneratorForLayout.GetPreferredWidth(PinPopEconomy.Compact(value),settings)/label.pixelsPerUnit;float extra=Mathf.Max(0,numericWidth/sx-data.rect.w);string assetId=id=="game/coins"?"wallet":id=="home/homeCoins"?"home-wallet":"home-swaps";var asset=Asset(assetId);bool right=id=="home/homeSwaps";var rect=new RectData{x=asset.rect.x-(right?extra:0),y=asset.rect.y,w=asset.rect.w+extra,h=asset.rect.h};Place(image.rectTransform,Expand(rect,asset.pad));Place(label.rectTransform,new RectData{x=data.rect.x-(right?extra:0),y=data.rect.y,w=Mathf.Max(data.rect.w,label.preferredWidth/sx),h=data.rect.h});}
  void BuildShopMeta(){var asset=Asset("shop-meta");var coin=FindField("shop","shopCoins");var swap=FindField("shop","shopSwaps");fields["shop/shopCoins"]=Label("Shop coin total",views["shop"],asset.rect,Mathf.RoundToInt(coin.size*sx),Parse(coin.color),false);fields["shop/shopSwaps"]=Label("Shop swap total",views["shop"],asset.rect,Mathf.RoundToInt(swap.size*sx),Parse(swap.color),false);}
  void ReflowShop(){if(!fields.TryGetValue("shop/shopCoins",out var coin)||!fields.TryGetValue("shop/shopSwaps",out var swap))return;var rect=Asset("shop-meta").rect;float a=coin.preferredWidth/sx,b=swap.preferredWidth/sx,start=rect.x+(rect.w-a-b-18)/2;Place(coin.rectTransform,new RectData{x=start,y=rect.y,w=a,h=rect.h});Place(swap.rectTransform,new RectData{x=start+a+18,y=rect.y,w=b,h=rect.h});}
  void DisplayCoin(string id,Text label,int value){coinDisplayed[id]=value;label.text=id=="shop/shopCoins"?GameLocalization.Format("Coin: <b>{0}</b>",PinPopEconomy.Compact(value)):PinPopEconomy.Compact(value);if(id=="shop/shopCoins")ReflowShop();else LayoutWallet(id,value);}
  void SetCoin(string id,int target){if(!fields.TryGetValue(id,out var label))return;if(!coinDisplayed.ContainsKey(id)){coinTargets[id]=target;DisplayCoin(id,label,target);return;}if(coinTargets.TryGetValue(id,out int previous)&&previous==target)return;coinTargets[id]=target;if(coinAnimations.TryGetValue(id,out var old)&&old!=null)StopCoroutine(old);if(game.ReducedMotion){DisplayCoin(id,label,target);return;}coinDisplayed.TryGetValue(id,out int from);coinAnimations[id]=StartCoroutine(Counter(id,label,from,target));}
  IEnumerator Counter(string id,Text label,int from,int target){for(float t=0;t<.45f;t+=Time.unscaledDeltaTime){if(label==null)yield break;if(game.ReducedMotion)break;DisplayCoin(id,label,Mathf.RoundToInt(Mathf.Lerp(from,target,1-Mathf.Pow(1-t/.45f,3))));yield return null;}if(label!=null)DisplayCoin(id,label,target);}
  void FadeOverlay(RectTransform view)=>StartCoroutine(Fade(GetFadeGroup(view)));
  IEnumerator Fade(CanvasGroup group){if(!game.ReducedMotion)for(float t=0;t<.18f;t+=Time.unscaledDeltaTime){if(group==null)yield break;if(game.ReducedMotion)break;group.alpha=t/.18f;yield return null;}if(group!=null)group.alpha=1;}
  IEnumerator StarReveal(Transform star,int index){if(game.ReducedMotion){star.localScale=Vector3.one;yield break;}star.localScale=Vector3.zero;yield return new WaitForSecondsRealtime(.15f+index*.15f);for(float t=0;t<.5f;t+=Time.unscaledDeltaTime){if(star==null)yield break;if(game.ReducedMotion)break;float p=t/.5f;star.localScale=Vector3.one*(1+2.18f*Mathf.Pow(p-1,3)+1.18f*Mathf.Pow(p-1,2));yield return null;}if(star!=null)star.localScale=Vector3.one;}
  public void RescueEffect(){if(!game.ReducedMotion&&fields.TryGetValue("game/moves",out var moves))StartCoroutine(Pop(moves.transform));Banner("+3 HAMLE!");}
  public void CountEffect(){if(!game.ReducedMotion&&fields.TryGetValue("game/count",out var count))StartCoroutine(Pop(count.transform));}
  public void PurchaseEffect(){if(!game.ReducedMotion&&ShopVisible&&buttons.TryGetValue("shop/shopBuy",out var buy))StartCoroutine(Pop(buy.transform));}
  FieldData FindField(string view,string id){return Array.Find(Array.Find(profile.views,v=>v.id==view).fields,f=>f.id==id);}AssetData Asset(string id){return Array.Find(profile.assets,a=>a.id==id);}void Set(string id,string value){if(fields.TryGetValue(id,out var t))t.text=value;}
  Sprite SpriteFor(string name){if(string.IsNullOrEmpty(name))return null;if(!sprites.TryGetValue(name,out var sprite)){var texture=Resources.Load<Texture2D>("HtmlReference/"+name);sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=name;sprites[name]=sprite;}return sprite;}
  // Build custom graphics while inactive so GraphicRegistry never sees an unfinished UI object.
  T CreateInactiveGraphic<T>(string name,Transform parent) where T:Graphic {
   var obj=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer));obj.SetActive(false);obj.layer=5;
   obj.transform.SetParent(parent,false);return obj.AddComponent<T>();
  }
  RectTransform Frame(string name,Transform parent,bool full=true){var obj=new GameObject(name,typeof(RectTransform));obj.layer=5;var r=obj.GetComponent<RectTransform>();r.SetParent(parent,false);if(full){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}return r;}
  void Place(RectTransform r,RectData at){r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(at.w*sx,at.h*sy);r.anchoredPosition=new Vector2(ox+(at.x+at.w/2)*sx-width/2,height/2-oy-(at.y+at.h/2)*sy);}
  Image ImageAt(string name,Transform parent,RectData rect,Sprite sprite){var r=Frame(name,parent,false);Place(r,rect);var image=r.gameObject.AddComponent<Image>();image.sprite=sprite;image.raycastTarget=false;return image;}
  void FullImage(string name,Transform parent){var r=Frame("HTML raster",parent,false);Place(r,new RectData{x=0,y=0,w=profile.width,h=profile.height});var image=r.gameObject.AddComponent<Image>();image.sprite=SpriteFor(name);image.raycastTarget=false;}
  Text Label(string name,Transform parent,RectData rect,int size,Color color,bool bold){var r=Frame(name,parent,false);Place(r,rect);var text=r.gameObject.AddComponent<CrispText>();text.font=bold?CrispUI.Bold:CrispUI.Regular;text.fontSize=Mathf.Max(8,size);text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;text.color=color;text.alignment=TextAnchor.MiddleLeft;text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;return text;}
  static RectData Expand(RectData r,float pad){return new RectData{x=r.x-pad,y=r.y-pad,w=r.w+pad*2,h=r.h+pad*2};}static Color Parse(string css){var values=System.Text.RegularExpressions.Regex.Matches(css,"[0-9.]+");return values.Count>=3?new Color(float.Parse(values[0].Value,System.Globalization.CultureInfo.InvariantCulture)/255,float.Parse(values[1].Value,System.Globalization.CultureInfo.InvariantCulture)/255,float.Parse(values[2].Value,System.Globalization.CultureInfo.InvariantCulture)/255,values.Count>3?float.Parse(values[3].Value,System.Globalization.CultureInfo.InvariantCulture):1):Color.white;}
  static Sprite RoundedSprite(){var texture=Texture2D.whiteTexture;return Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);}
 }
}
