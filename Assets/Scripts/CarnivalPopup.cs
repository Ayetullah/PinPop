using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PinPop {
 // Shared native implementation of Design/CarnivalUI. Only decorative artwork is
 // raster art (3x); all copy, buttons, switches, progress and layout remain live UI.
 public sealed class CarnivalPopup : MonoBehaviour {
  // Keep the reward video flow available while its result-screen offer is paused.
  internal static readonly bool RewardedRetryVisible=false;
  internal const string NoMovesTitle="No Moves Left!";
  public enum ScreenKind { Success, Failure, Restart, Settings, Unlock, Progress, Custom }
  public ScreenKind Kind {get;private set;}
  public RectTransform Stage {get;private set;}
  public RectTransform Content=>card;
  public float CardTop=>-card.anchoredPosition.y;
  public bool CustomCream {get;private set;}
  public Button Primary,Secondary,CloseButton,Sound,Music,Vibration,Help,Home,Restart;
  public Text Title,Body,Reward,Detail,Chest,Percentage;
  Text screenWalletCoins;
  RectTransform screenWallet;
  internal RectTransform WalletCoin {get;private set;}
  internal RectTransform VictoryRewardSource=>rewardCoin.gameObject.activeSelf?rewardCoin.rectTransform:Chest.rectTransform;
  int? walletDisplayOverride;
  public readonly Image[] Stars=new Image[3];
  internal bool UseExternalFade {get;set;}
  public readonly RectTransform[] Pins=new RectTransform[3];

  IPopupPresentation game;IAudioSettings audioSettings;RectTransform viewport,card,emblem,hero,progressMask;readonly List<RectTransform> colorPins=new List<RectTransform>();Image soundTrack,musicTrack,vibrationTrack;RectTransform soundKnob,musicKnob,vibrationKnob,fill;Text soundState,musicState,vibrationState;CanvasGroup entrance;float began,progressTarget;bool soundOn;int shownLevel=-1,shownCoins=-1;Text level,coins,completedLevel,inlineFeature; CrispIcon rewardCoin; Image trophy,ribbonArt; RectTransform inlineProgress;readonly List<Image> bulbs=new List<Image>();readonly List<Vector2> pinOrigins=new List<Vector2>();static readonly Dictionary<string,Sprite> art=new Dictionary<string,Sprite>();
  readonly struct Layout {
   public readonly ScreenKind Kind;
   public readonly string Name;
   public readonly float Top,Height,EntranceDuration,EntranceScale,EntranceOffset,HeroTilt;
   public readonly bool ShowBackdrop,ShowClose,EaseOpacity;

   public Layout(ScreenKind kind,string name,float top,float height,bool showBackdrop=true,bool showClose=true,
    float entranceDuration=.65f,float entranceScale=.94f,float entranceOffset=-19,float heroTilt=8,bool easeOpacity=false){
    Kind=kind;Name=name;Top=top;Height=height;ShowBackdrop=showBackdrop;ShowClose=showClose;
    EntranceDuration=entranceDuration;EntranceScale=entranceScale;EntranceOffset=entranceOffset;HeroTilt=heroTilt;EaseOpacity=easeOpacity;
   }
  }
  Layout layout;

  public static CarnivalPopup CreateSuccess(Transform parent,IPopupPresentation owner,UnityAction action)
   =>CreatePopup(parent,owner,new Layout(ScreenKind.Success,"Victory card",250,370,showClose:false,easeOpacity:true),null,p=>p.BuildSuccess(action));

  public static CarnivalPopup CreateFailure(Transform parent,IPopupPresentation owner,UnityAction retry)
   =>CreatePopup(parent,owner,new Layout(ScreenKind.Failure,"Recovery card",RewardedRetryVisible?200:248,RewardedRetryVisible?490:350,showClose:false,easeOpacity:true),null,p=>p.BuildRetry(retry,true));

  public static CarnivalPopup CreateRestart(Transform parent,IPopupPresentation owner,UnityAction close,UnityAction restart)
   =>CreatePopup(parent,owner,new Layout(ScreenKind.Restart,"Carnival card",234,405,heroTilt:70),close,p=>p.BuildRetry(restart,false));

  public static CarnivalPopup CreateUnlock(Transform parent,IPopupPresentation owner,UnityAction close)
   =>CreatePopup(parent,owner,new Layout(ScreenKind.Unlock,"Carnival card",241,400),close,p=>p.BuildFeature(null,false));

  public static CarnivalPopup CreateProgress(Transform parent,IPopupPresentation owner,UnityAction close,UnityAction next)
   =>CreatePopup(parent,owner,new Layout(ScreenKind.Progress,"Carnival card",241,400),close,p=>p.BuildFeature(next,true));

  public static CarnivalPopup CreateSettings(Transform parent,IPopupPresentation owner,IAudioSettings settings,UnityAction close,UnityAction help)
   =>CreatePopup(parent,owner,new Layout(ScreenKind.Settings,"Settings card",245,380,showBackdrop:false,
    entranceDuration:.19f,entranceScale:.98f,entranceOffset:0,easeOpacity:true),close,p=>p.BuildSettings(settings,help));

  static CarnivalPopup CreatePopup(Transform parent,IPopupPresentation owner,Layout layout,UnityAction close,Action<CarnivalPopup> content=null){
   var r=CrispUI.Rect("Carnival "+layout.Kind,parent,0,0,1,1);
   r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
   var popup=r.gameObject.AddComponent<CarnivalPopup>();
   popup.Build(owner,layout,close,content);
   return popup;
  }
  static Sprite ArtSprite(string name){if(!art.TryGetValue(name,out var sprite)){sprite=Resources.Load<Sprite>("CarnivalUI/"+name);if(sprite==null)throw new InvalidOperationException("Missing CarnivalUI sprite: "+name);art[name]=sprite;}return sprite;}
  RectTransform R(string name,Transform p,float x,float y,float w,float h)=>CrispUI.Rect(name,p,x,y,w,h);
  Image Image(string name,Transform p,float x,float y,float w,float h,string asset){var i=R(name,p,x,y,w,h).gameObject.AddComponent<Image>();i.sprite=ArtSprite(asset);i.raycastTarget=false;return i;}
  CrispShape Panel(string name,Transform p,float x,float y,float w,float h,string color,float radius=12)=>CrispUI.Panel(name,p,x,y,w,h,Art.Hex(color),radius);
  Text Text(string name,Transform p,float x,float y,float w,float h,string value,float size,string color="FFF4DB",bool bold=true)=>CrispUI.Text(name,p,x,y,w,h,value,size,Art.Hex(color),bold);
  Text Heading(string name,Transform p,float x,float y,float w,float h,string value,float size,string color="FFF4DB"){
   var text=Text(name,p,x,y,w,h,value,size,color);var shadow=text.gameObject.AddComponent<Shadow>();shadow.effectColor=p==card?new Color(1,.98f,.88f,.75f):new Color(.15f,.05f,.2f,.8f);shadow.effectDistance=new Vector2(0,p==card?-1:-2);return text;
  }
  void Build(IPopupPresentation owner,Layout configuration,UnityAction close,Action<CarnivalPopup> content){
   game=owner;layout=configuration;Kind=layout.Kind;var blocker=gameObject.AddComponent<Image>();blocker.color=layout.ShowBackdrop?Art.Hex("302443"):FestivalArt.NightShade(.56f);blocker.raycastTarget=true;
   var backdrop=Image("Bowling backdrop",transform,0,0,1,1,"backdrop-bowling");
   backdrop.color=Art.Hex("BA91B4");
   backdrop.gameObject.SetActive(layout.ShowBackdrop);
   backdrop.rectTransform.pivot=Vector2.one*.5f;
   var backgroundFit=backdrop.gameObject.AddComponent<AspectRatioFitter>();
   backgroundFit.aspectRatio=backdrop.sprite.rect.width/backdrop.sprite.rect.height;
   backgroundFit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
   viewport=R("Carnival viewport",transform,0,0,1,1);viewport.gameObject.AddComponent<RectMask2D>();Stage=R("Carnival stage",viewport,0,0,390,780);
   Panel("Level chip",Stage,24,30,78,30,"291C3B",15);level=Text("Popup level",Stage,26,30,74,30,"",11,"D7C1E0");
   coins=CrispUI.CoinHeader(Stage,1,new Vector2(264,30),"Balance chip","Popup coin","Popup balance");
   var brand=Text("Festival brand",Stage,20,737,350,32,"PINPOP\nBOWLING FESTİVALİ",10,"88788F");brand.lineSpacing=1.3f;brand.gameObject.SetActive(layout.ShowBackdrop);
   entrance=R("Popup entrance",Stage,0,0,390,780).gameObject.AddComponent<CanvasGroup>();
   bool cream=true;CustomCream=true;
   float panelHeight=layout.Height,panelTop=layout.Top;
   card=Image(layout.Name,entrance.transform,34,panelTop,322,panelHeight,"panel-settings").rectTransform;
   var panelImage=card.GetComponent<Image>();panelImage.sprite=SlicedArt("panel-settings");panelImage.type=UnityEngine.UI.Image.Type.Sliced;
   for(int side=0;side<2;side++)for(int i=0;i<11;i++){var glow=Panel("Light glow",card,side==0?-1:313,23+i*(panelHeight-54)/10,10,10,"FFCC56",5);glow.color=new Color(1,.75f,.3f,.13f);var lamp=Panel("Marquee light",card,side==0?2:316,26+i*(panelHeight-54)/10,4,4,"FFF0AE",2);bulbs.Add(lamp);}
   if(layout.ShowClose){
    CloseButton=Button("CARNIVAL_CLOSE",card,258,0,64,64,"",close,false,true);CloseButton.targetGraphic.color=Color.clear;
    Panel("Close circle",CloseButton.targetGraphic.transform,18,17,29,29,cream?"E3CBA3":"432653",15);
    CrispUI.Icon("Close cross",CloseButton.targetGraphic.transform,25,24,15,15,CrispIcon.Kind.Close,Art.Hex(cream?"745E4A":"F9EAC9"));
   }
   emblem=Image("Bowling emblem",entrance.transform,50,panelTop-98,290,106,"bowling-emblem").rectTransform;
   content?.Invoke(this);
   // The close target is always above artwork and never obscured by the canopy.
   if(CloseButton!=null)CloseButton.transform.SetAsLastSibling();Fit();RefreshHeader();began=Time.unscaledTime;
  }
  public Button Button(string name,Transform parent,float x,float y,float w,float h,string value,UnityAction click,bool coral=false,bool secondary=false,bool purchase=false){
   var r=R(name,parent,x,y,w,Mathf.Max(61,h));var hit=r.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
   Image surface;if(secondary){bool plain=string.IsNullOrEmpty(value);surface=Panel(name+" artwork",r,0,0,w,h,plain?"FFFFFF":"D9BA77",12);if(plain)surface.color=Color.clear;else Panel(name+" inset",surface.transform,1.5f,1.5f,w-3,h-3,"FFF8E5",10);}else if(purchase)surface=Image(name+" artwork",r,0,0,w,h+7,"button-green");else surface=Panel(name+" artwork",r,0,0,w,h,coral?"EDA44E":"FFC176",12);
   var button=r.gameObject.AddComponent<Button>();button.targetGraphic=surface;var colors=button.colors;colors.highlightedColor=Color.white;colors.pressedColor=new Color(.8f,.83f,.88f);colors.disabledColor=new Color(.45f,.45f,.45f,.75f);button.colors=colors;if(click!=null)button.onClick.AddListener(click);
   var label=Text(name+" label",surface.transform,secondary?4:10,0,w-(secondary?8:20),h,value,secondary?13:22,secondary?"79583E":purchase?"FFFBEA":"482637");if(!secondary){var shadow=label.gameObject.AddComponent<Shadow>();shadow.effectDistance=new Vector2(0,-2);shadow.effectColor=purchase?new Color(.2f,.16f,.15f,.55f):Color.clear;}
   r.gameObject.AddComponent<HtmlButtonFeedback>().Artwork=surface.rectTransform;r.gameObject.AddComponent<PopupControlState>().Bind(button,surface.rectTransform);return button;
  }
  void BuildSuccess(UnityAction action){
   HideLevelHeader();
   EnsureScreenWallet("Result wallet");
   var ribbon=ribbonArt=Image("Celebration ribbon",entrance.transform,81,70,225,57,"ribbon");Heading("Celebration",ribbon.transform,4,0,217,51,"HARİKASIN!",25);Image("Ribbon star",ribbon.transform,-25,0,49,49,"star");
   trophy=Picture("Campaign trophy",entrance.transform,142,137,106,99,Resources.Load<Sprite>("MapArt/Icons/trophy"));trophy.gameObject.SetActive(false);
   Panel("Completed level plate",card,116,38,90,25,"E9D7AE",13);completedLevel=Text("Completed level",card,116,38,90,25,GameLocalization.Format("BÖLÜM {0}",game.Level+1),11,"79583E");
   Title=Heading("Victory title",card,17,65,288,70,"LEVEL COMPLETED",27,"79583E");
   for(int i=0;i<3;i++){float size=i==1?37:28;Stars[i]=Image("Earned star "+i,card,109+i*37-(size-28)/2,146-(size-28)/2,size,size,"star");}
   rewardCoin=CrispUI.Icon("Reward coin",card,103,188,31,31,CrispIcon.Kind.Coin,Art.Hex("FFF4DB"));
   Reward=Heading("resultReward",card,135,184,87,39,"",27,"8A5A20");
   Reward.alignment=TextAnchor.MiddleLeft;
   Chest=Text("Chest rewards",card,24,223,274,48,"",11,"79583E");
   inlineFeature=Text("Linked trio progress",card,32,230,258,23,"",12,"725238");
   var track=Panel("Linked trio track",card,48,258,226,8,"54364D",4);
   inlineProgress=Panel("Linked trio fill",track.transform,0,0,0,8,"EDAA60",4).rectTransform;
   Primary=Button("CONTINUE",card,45,289,232,54,"SONRAKİ BÖLÜM",action);
  }
  public void SetVictoryPresentation(bool final,bool paid,int chapter,bool showFeature){
   Title.text=final?"CAMPAIGN\nCOMPLETE":"LEVEL COMPLETED";
   ribbonArt.gameObject.SetActive(!final);
   emblem.gameObject.SetActive(!final);
   trophy.gameObject.SetActive(final);
   completedLevel.text=final?AdventureRules.Chapters+" / "+AdventureRules.Chapters+" LEVELS":"LEVEL "+chapter;
   Reward.gameObject.SetActive(paid);
   rewardCoin.gameObject.SetActive(paid);
   inlineFeature.gameObject.SetActive(showFeature);
   inlineProgress.parent.gameObject.SetActive(showFeature);
   if(showFeature){
    float percent=Mathf.Clamp01(chapter/6f);
    inlineFeature.text="LINKED TRIO · "+Mathf.RoundToInt(percent*100)+"%";
    inlineProgress.sizeDelta=new Vector2(226*percent,8);
   }
  }
  void BuildRetry(UnityAction action,bool retry){
   if(retry){HideLevelHeader();HideBalanceHeader();}
   bool compact=retry&&!RewardedRetryVisible;
   hero=Image(retry?"Broken heart":"Restart arrow",card,93,34,136,139,retry?"heart":"restart").rectTransform;
   Title=Heading(retry?"Recovery title":"Restart title",card,23,compact?171:187,276,64,retry?NoMovesTitle:"YENİDEN BAŞLAT?",26,"79583E");
   Body=Text("resultBody",card,28,compact?231:251,266,compact?44:61,retry?"":"Bu bölüme baştan başlayacaksın.\nMevcut denemen sıfırlanacak.",14,"725238");
   Primary=Button(retry?"CONTINUE":"CONFIRM_RESTART",card,45,compact?263:322,232,55,retry?"TEKRAR DENE":"YENİDEN BAŞLAT",action,true);
   if(retry&&RewardedRetryVisible){
    Secondary=Button("WATCH_VIDEO",card,24,385,274,44,"VİDEO İZLE · +3 HAMLE",null,false,true);
    var video=Image("Reward video icon",Secondary.targetGraphic.transform,30,14,16,16,"video");video.color=Art.Hex("79583E");
    Detail=Text("Recovery status",card,24,448,274,25,"",12,"79583E");
   }
  }
  void BuildSettings(IAudioSettings settings,UnityAction showHelp){
   audioSettings=settings;
   HideLevelHeader();HideBalanceHeader();
   Title=Text("Settings title",card,30,28,262,45,"AYARLAR",25,"79583E");
   Sound=Switch("SOUND",card,27,87,"Ses efektleri",CrispIcon.Kind.Speaker,()=>audioSettings.ToggleSound(),out soundTrack,out soundKnob,out soundState);
   Music=Switch("MUSIC",card,27,154,"Müzik",CrispIcon.Kind.Music,()=>audioSettings.ToggleMusic(),out musicTrack,out musicKnob,out musicState);
   Vibration=Switch("VIBRATION",card,27,221,"Titreşim",CrispIcon.Kind.Vibration,()=>audioSettings.ToggleVibration(),out vibrationTrack,out vibrationKnob,out vibrationState);
   Help=Button("HELP_SETTINGS",card,23,304,140,44,"NASIL OYNANIR?",showHelp,false,true);Help.GetComponentInChildren<Text>().color=Art.Hex("897050");Help.GetComponentInChildren<Text>().fontSize=11;
   Restart=Button("RESTART",card,164,304,140,44,"YENİDEN BAŞLAT",null,false,true);Restart.GetComponentInChildren<Text>().color=Art.Hex("897050");Restart.GetComponentInChildren<Text>().fontSize=11;
   RefreshSettings();
  }
  Button Switch(string name,Transform p,float x,float y,string label,CrispIcon.Kind icon,UnityAction action,out Image track,out RectTransform knob,out Text state){
   Panel(name+" shadow",p,x,y+3,268,61,"C7AE7B",14);var row=Panel(name,p,x,y,268,61,"D9BA77",14);Panel(name+" inset",row.transform,1.5f,1.5f,265,58,"F7ECD0",12);Panel(name+" emblem",row.transform,9,12.5f,36,36,"FFF8E5",18);row.raycastTarget=true;var button=row.gameObject.AddComponent<Button>();button.targetGraphic=row;button.onClick.AddListener(action);
   CrispUI.Icon(name+" symbol",row.transform,17,20,20,20,icon,Art.Hex("8B745D"));var text=Text(name+" caption",row.transform,53,0,132,61,label,14,"725B48");text.alignment=TextAnchor.MiddleLeft;
   track=Panel(name+" track",row.transform,192,16,64,29,"89CA49",15);state=Text(name+" state",track.transform,3,0,31,29,"",8,"FFFBEA");knob=Panel(name+" knob",track.transform,36,3,23,23,"FFFBEA",12).rectTransform;return button;
  }
  void BuildFeature(UnityAction action,bool progress){
   Title=Heading("Feature title",card,21,30,280,52,progress?"YENİ BİR SÜRPRİZ":"YENİ ÖZELLİK AÇILDI!",23,"79583E");
   if(!progress)Text("Unlock milestone",card,32,76,258,24,"BÖLÜM 7’DE AÇILDI",10,"79583E");
   float top=progress?92:108;var group=R("Linked triple",card,65,top,192,150);
   for(int i=0;i<3;i++){var pin=R("Linked pin "+i,group,i*62-25,0,112.5f,150).gameObject.AddComponent<Image>();pin.sprite=Resources.Load<Sprite>("PinIcons/pin-0");pin.preserveAspect=true;pin.raycastTarget=false;Pins[i]=pin.rectTransform;Pins[i].localEulerAngles=new Vector3(0,0,(1-i)*8);pinOrigins.Add(Pins[i].anchoredPosition);if(progress)pin.color=Art.Hex("8E7D96");}
   Image("Golden band",group,7,102,178,34,"binding");
   if(progress){
    // Reveal full-color artwork upward as real chapter progress increases.
    foreach(var pin in Pins)pin.GetComponent<Image>().color=Art.Hex("74667C");
    var clip=R("Colored reveal",group,0,150,192,0);clip.pivot=new Vector2(0,0);clip.anchoredPosition=new Vector2(0,-150);clip.gameObject.AddComponent<RectMask2D>();progressMask=clip;
    var reveal=R("Colored linked triple",clip,0,0,192,150);reveal.anchorMin=reveal.anchorMax=Vector2.zero;reveal.pivot=Vector2.zero;reveal.anchoredPosition=Vector2.zero;
    for(int i=0;i<3;i++){var pin=Instantiate(Pins[i],reveal,false);pin.name="Color reveal pin "+i;pin.GetComponent<Image>().color=Color.white;colorPins.Add(pin);}
    Image("Colored golden band",reveal,7,102,178,34,"binding");
    Panel("Feature lock",group,80,82,32,32,"76409E",10);var lockArt=Image("Lock",group,87,88,18,20,"lock");lockArt.color=Art.Hex("FFE5A3");
    Percentage=Heading("Feature percentage",card,70,230,182,58,"0%",40,"79583E");var track=Panel("Feature progress track",card,45,289,232,8,"2F193D",4);fill=Panel("Feature progress fill",track.transform,0,0,0,8,"E9B748",4).rectTransform;
   }
   float labelY=progress?307:270;Image("Feature name plaque",card,39,labelY-3,244,51,"plaque");Text("Feature name",card,44,labelY-3,234,48,"BAĞLI ÜÇLÜ",17,"79553D");
   Body=Text("Feature explanation",card,31,progress?358:326,260,44,progress?"Her bölüm seni yeni bir özelliğe yaklaştırır.":"Aynı renkte bir top bağı koparır.\nÜç duba sonraki atışta serbest kalır.",12,"725238");
   if(progress){Body.rectTransform.anchoredPosition=new Vector2(31,-356);Body.rectTransform.sizeDelta=new Vector2(260,32);}
   if(progress)Primary=Button("FEATURE_CONTINUE",entrance.transform,79,661,232,61,"CONTINUE",action);
  }
  public static CarnivalPopup Custom(Transform parent,IPopupPresentation owner,string title,float height,UnityAction close,bool cream=true){
   var popup=CreatePopup(parent,owner,new Layout(ScreenKind.Custom,"Carnival card",241,370),close);popup.ConfigureCustom(title,height,cream);return popup;
  }
  public void HideLevelHeader(){level.gameObject.SetActive(false);Stage.Find("Level chip").gameObject.SetActive(false);}
  public void HideBalanceHeader(){foreach(string name in new[]{"Balance chip","Popup coin","Popup balance"})Stage.Find(name).gameObject.SetActive(false);}
  void EnsureScreenWallet(string name){
   if(screenWallet!=null)return;
   HideBalanceHeader();
   screenWallet=R(name,transform,0,0,102,34);
   screenWalletCoins=CrispUI.CoinHeader(screenWallet,1,Vector2.zero);
   WalletCoin=(RectTransform)screenWallet.Find("Coin");
   screenWalletCoins.text=PinPopEconomy.Compact(game.Coins);
   Fit();
  }
  internal void SetWalletDisplay(int amount){
   walletDisplayOverride=amount;
   screenWalletCoins.text=PinPopEconomy.Compact(amount);
  }
  public const float PurchasePanelHeight=420;
  public static CarnivalPopup Purchase(Transform parent,IPopupPresentation owner,string title,UnityAction close)=>Custom(parent,owner,title,PurchasePanelHeight,close);
  void ConfigureCustom(string title,float height,bool cream){
   CustomCream=cream;float top=Mathf.Clamp(440-height/2,180,241);card.anchoredPosition=new Vector2(34,-top);card.sizeDelta=new Vector2(322,height);var image=card.GetComponent<Image>();image.sprite=SlicedArt(cream?"panel-settings":"panel");image.type=UnityEngine.UI.Image.Type.Sliced;
   int glowIndex=0;foreach(var glow in card.GetComponentsInChildren<CrispShape>())if(glow.name=="Light glow"){var point=glow.rectTransform.anchoredPosition;point.y=-(23+(glowIndex++%11)*(height-54)/10);glow.rectTransform.anchoredPosition=point;}
   emblem.anchoredPosition=new Vector2(50,-top+98);for(int i=0;i<bulbs.Count;i++){var point=bulbs[i].rectTransform.anchoredPosition;point.y=-(26+(i%11)*(height-54)/10);bulbs[i].rectTransform.anchoredPosition=point;}
   foreach(var icon in CloseButton.GetComponentsInChildren<CrispIcon>())icon.color=Art.Hex(cream?"745E4A":"F9EAC9");var circle=CloseButton.targetGraphic.transform.Find("Close circle").GetComponent<Image>();circle.color=Art.Hex(cream?"E3CBA3":"432653");
   Title=Text("Popup title",card,21,43,280,44,title,23,cream?"79583E":"FFF4DB");Body=Text("Popup explanation",card,24,92,274,56,"",13,cream?"795E48":"E4D3ED");
  }
  static Sprite SlicedArt(string name){string key=name+" sliced";if(!art.TryGetValue(key,out var sprite)){var original=ArtSprite(name);sprite=Sprite.Create(original.texture,original.rect,Vector2.one*.5f,300,0,SpriteMeshType.FullRect,Vector4.one*72);art[key]=sprite;}return sprite;}
  public Button BottomAction(string name,string label,UnityAction action,bool coral=false){return Primary=Button(name,entrance.transform,59,CardTop+card.rect.height+18,272,61,label,action,coral);}
  public Button PurchaseAction(string name,int price,UnityAction action){return Primary=PurchaseButton(name,entrance.transform,59,CardTop+card.rect.height+18,272,61,price,action);}
  public Button PurchaseFooter(string name,float height,int price,UnityAction action){
   const float bottomInset=48;
   float buttonTop=card.rect.height-bottomInset-Mathf.Max(61,height+7);
   return PurchaseButton(name,card,(card.rect.width-248)/2,buttonTop,248,height,price,action);
  }
  public Button PurchaseButton(string name,Transform parent,float x,float y,float w,float h,int price,UnityAction action){
   if(price>0)EnsureScreenWallet("Purchase wallet");
   var button=Button(name,parent,x,y,w,h,"SATIN AL",action,purchase:true);var surface=(Image)button.targetGraphic;var text=button.GetComponentInChildren<Text>();
   var coin=CrispUI.Icon(name+" coin",surface.transform,0,0,20,20,CrispIcon.Kind.Coin,Color.white);
   var view=button.gameObject.AddComponent<CarnivalPurchaseButton>();view.Bind(surface,text,coin,SlicedArt("panel-settings"),w<200,h);view.SetOffer(price);return button;
  }
  public Text Copy(string name,Transform p,float x,float y,float w,float h,string value,float size=14,bool bold=true)=>Text(name,p,x,y,w,h,value,size,CustomCream?"725238":"E4D3ED",bold);
  public Image Picture(string name,Transform p,float x,float y,float w,float h,Sprite sprite){var image=R(name,p,x,y,w,h).gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;return image;}
  public CrispShape Plate(string name,Transform p,float x,float y,float w,float h,string hex="FFF8E5",float radius=12)=>Panel(name,p,x,y,w,h,hex,radius);
  public Button Choice(string name,Transform parent,float x,float y,float w,float h,string label,UnityAction action,bool accent=false){
   var hit=R(name,parent,x,y,w,Mathf.Max(61,h));var touch=hit.gameObject.AddComponent<Image>();touch.color=Color.clear;touch.raycastTarget=true;
   var rim=Panel(name+" rim",hit,0,2,w,h,"BCA06C",12);var edge=Panel(name+" artwork",hit,0,0,w,h,accent?"8CA859":"D9BA77",12);Panel(name+" inset",edge.transform,1.5f,1.5f,w-3,h-3,accent?"EAF1CE":"FFF8E5",10);
   var button=hit.gameObject.AddComponent<Button>();button.targetGraphic=edge;var colors=button.colors;colors.highlightedColor=Color.white;colors.pressedColor=new Color(.85f,.8f,.7f);colors.disabledColor=new Color(.7f,.66f,.59f,.8f);button.colors=colors;if(action!=null)button.onClick.AddListener(action);
   Text(name+" label",edge.transform,5,0,w-10,h,label,15,"705036");hit.gameObject.AddComponent<HtmlButtonFeedback>().Artwork=edge.rectTransform;hit.gameObject.AddComponent<PopupControlState>().Bind(button,edge.rectTransform);return button;
  }
  public void Settle(){began=Time.unscaledTime-1;if(entrance!=null)entrance.alpha=1;}
  public void SetProgress(float value){progressTarget=Mathf.Clamp01(value);began=Time.unscaledTime;}
  public void SetFeatureCopy(string title,string body){Title.text=title;Body.text=body;}
  public void RefreshSettings(){if(Sound==null)return;soundOn=!audioSettings.Muted;UpdateSwitch(soundTrack,soundKnob,soundState,soundOn);UpdateSwitch(musicTrack,musicKnob,musicState,audioSettings.MusicEnabled);UpdateSwitch(vibrationTrack,vibrationKnob,vibrationState,audioSettings.VibrationEnabled);}
  void UpdateSwitch(Image track,RectTransform knob,Text state,bool on){track.color=Art.Hex(on?"89CA49":"AA9E80");knob.anchoredPosition=new Vector2(on?36:3,-3);state.rectTransform.anchoredPosition=new Vector2(on?3:29,0);state.text=on?"AÇIK":"KAPALI";}
  void Fit(){
   if(game==null)return;
   Rect app=game.PopupViewport,safe=CrispUI.SafeArea;
   if(app.width<=0||app.height<=0)return;
   float left=Mathf.Max(app.xMin,safe.xMin),right=Mathf.Min(app.xMax,safe.xMax);
   float bottom=Mathf.Max(app.yMin,safe.yMin),top=Mathf.Min(app.yMax,safe.yMax);
   float w=Mathf.Max(1,right-left),h=Mathf.Max(1,top-bottom);
   // Screen rectangles start at the bottom; our top-left anchored UI uses negative Y.
   viewport.anchoredPosition=new Vector2(left,-(CrispUI.Height-top));viewport.sizeDelta=new Vector2(w,h);
   float scale=Mathf.Min(w/390,h/780);Stage.localScale=Vector3.one*scale;
   Stage.anchoredPosition=new Vector2((w-390*scale)/2,-(h-780*scale)/2);
   if(screenWallet!=null){
    var origin=CrispUI.CoinHeaderOrigin(app,safe);
    screenWallet.localScale=Vector3.one*(app.width/390f);
    screenWallet.anchoredPosition=new Vector2(app.xMin+origin.x,-(CrispUI.Height-app.yMax+origin.y));
   }
  }
  void RefreshHeader(){
   if(shownLevel!=game.Level){shownLevel=game.Level;level.text=GameLocalization.Format("BÖLÜM {0}",game.Level+1);}
   if(shownCoins==game.Coins)return;
   shownCoins=game.Coins;
   string amount=PinPopEconomy.Compact(shownCoins);
   coins.text=amount;
   if(screenWalletCoins!=null&&!walletDisplayOverride.HasValue)screenWalletCoins.text=amount;
  }
  void OnEnable(){began=Time.unscaledTime;if(entrance!=null)entrance.alpha=UseExternalFade||game!=null&&game.ReducedMotion?1:0;}
  void LateUpdate(){if(game==null||Stage==null)return;Fit();RefreshHeader();if(Sound!=null)RefreshSettings();float age=Time.unscaledTime-began;bool still=game.ReducedMotion;float p=still||UseExternalFade?1:Mathf.Clamp01(age/layout.EntranceDuration);float ease=1-Mathf.Pow(1-p,3);
   entrance.alpha=layout.EaseOpacity?ease:p;
   entrance.transform.localScale=Vector3.one*Mathf.Lerp(layout.EntranceScale,1,ease);entrance.GetComponent<RectTransform>().anchoredPosition=new Vector2(0,layout.EntranceOffset*(1-ease));
   for(int i=0;i<bulbs.Count;i++){var c=bulbs[i].color;c.a=still?1:.72f+.28f*Mathf.Sin(age*2+i*.24f);bulbs[i].color=c;}
   if(hero!=null){float t=still?1:Mathf.Clamp01(age/.9f);hero.localScale=Vector3.one*Mathf.Lerp(.7f,1,1-Mathf.Pow(1-t,3));hero.localEulerAngles=new Vector3(0,0,layout.HeroTilt*(1-t));}
   for(int i=0;i<3;i++){if(Stars[i]!=null){float t=still?1:Mathf.Clamp01((age-.5f-i*.14f)/.5f);Stars[i].transform.localScale=Vector3.one*(1+2.18f*Mathf.Pow(t-1,3)+1.18f*Mathf.Pow(t-1,2));}if(Pins[i]!=null){Pins[i].anchoredPosition=pinOrigins[i]+Vector2.up*(still?0:Mathf.Sin(age*1.75f+i*.7f)*3);if(i<colorPins.Count)colorPins[i].anchoredPosition=Pins[i].anchoredPosition;}}
   if(Percentage!=null){float value=progressTarget*(still?1:1-Mathf.Pow(1-Mathf.Clamp01(age/.95f),3));Percentage.text=Mathf.RoundToInt(value*100)+"%";fill.sizeDelta=new Vector2(232*value,8);if(progressMask!=null)progressMask.sizeDelta=new Vector2(192,150*value);}
  }
 }
}
