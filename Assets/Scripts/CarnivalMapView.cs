using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 public sealed class CarnivalMapView:MonoBehaviour {
  PinPopGame game;RectTransform root,scrollContent,routeViewport,routeItems,mapClip,headerChrome;Font font;int region,firstLevel,levelCount;CarnivalRegion theme;RectTransform currentArt;Image glow;readonly Dictionary<Text,int> sizes=new Dictionary<Text,int>();float scale=-1;readonly List<RectTransform> readyChests=new List<RectTransform>();
  public ScrollRect MapScroll {get;private set;}
  public float ScrollOffset=>scrollContent==null?0:scrollContent.anchoredPosition.y;
  public int FocusedLevel {get;private set;}
  public void SetScrollOffset(float offset){MapScroll.StopMovement();scrollContent.anchoredPosition=new Vector2(0,Mathf.Clamp(offset,0,Mathf.Max(0,scrollContent.rect.height-routeViewport.rect.height)));}
  public void FocusOnLevel(int level){FocusedLevel=Mathf.Clamp(level,firstLevel,firstLevel+levelCount-1);SetScrollOffset(CarnivalMapCatalog.ScrollStop(FocusedLevel-firstLevel).y-CarnivalMapCatalog.MapCenter);}
  public void Build(PinPopGame model,int focusLevel,Action<int> select,Action<int> claim,Action onClose,Action<int> visitRegion){game=model;region=focusLevel/AdventureRules.LevelsPerRegion;firstLevel=region*AdventureRules.LevelsPerRegion;levelCount=AdventureRules.RegionSize(region);theme=CarnivalMapCatalog.Region(region);font=CrispUI.Bold;root=R("Carnival map canvas",transform,0,0,600,1000);root.anchorMin=root.anchorMax=new Vector2(.5f,.5f);root.pivot=Vector2.one*.5f;root.anchoredPosition=Vector2.zero;
   var clip=Panel("Adventure card",root,0,0,600,1000,Color.white);mapClip=clip.rectTransform;clip.gameObject.AddComponent<RectMask2D>();clip.raycastTarget=true;
   var backdrop=Picture("Map background "+theme.id,clip.transform,0,0,600,1000,Resources.Load<Sprite>("MapArt/region-"+theme.id));
   backdrop.rectTransform.pivot=Vector2.one*.5f;
   var backgroundFit=backdrop.gameObject.AddComponent<AspectRatioFitter>();
   backgroundFit.aspectRatio=backdrop.sprite.rect.width/backdrop.sprite.rect.height;
   backgroundFit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
   var routeWindow=Panel("Map route viewport",root,0,0,600,1000,Color.clear);
   routeWindow.raycastTarget=true;routeViewport=routeWindow.rectTransform;
   routeWindow.gameObject.AddComponent<RectMask2D>().softness=new Vector2Int(0,7);
   scrollContent=R("Map scroll content",routeViewport,0,0,600,CarnivalMapCatalog.ScrollHeight(levelCount));
   routeItems=R("Map route items",scrollContent,0,0,600,scrollContent.rect.height);
   MapScroll=routeWindow.gameObject.AddComponent<ScrollRect>();MapScroll.viewport=routeViewport;MapScroll.content=scrollContent;MapScroll.horizontal=false;MapScroll.vertical=true;MapScroll.movementType=ScrollRect.MovementType.Clamped;MapScroll.inertia=true;MapScroll.decelerationRate=.08f;MapScroll.scrollSensitivity=45;
   var route=Graphic("Map route",routeItems,false);route.rectTransform.sizeDelta=new Vector2(600,routeItems.rect.height);
   var plate=Art.Hex(theme.plate);plate.a=.94f;
   for(int i=0;i<levelCount;i++){int level=firstLevel+i;var at=CarnivalMapCatalog.ScrollStop(i);bool unlocked=level<=game.HighestLevel,done=level<game.HighestLevel,active=level==game.HighestLevel;var node=R("MAP_LEVEL_"+level,routeItems,at.x-42,at.y-42,84,84);node.pivot=Vector2.one*.5f;node.anchoredPosition=new Vector2(at.x,-at.y);var hit=node.gameObject.AddComponent<Image>();hit.color=Color.clear;var button=node.gameObject.AddComponent<Button>();button.onClick.AddListener(()=>select(level));button.interactable=unlocked;
    var body=R("Node artwork "+level,node,0,0,84,84);body.anchorMin=body.anchorMax=new Vector2(.5f,.5f);body.pivot=Vector2.one*.5f;body.anchoredPosition=Vector2.zero;Circle("Stop shadow",body,-1,6,86,86,new Color(.13f,.25f,.25f,.27f));if(active){glow=Circle("Current stop glow",body,-11,-11,106,106,new Color(1,.93f,.65f,.35f));currentArt=body;}Circle("Stop border",body,-1,-1,86,86,Art.Hex(active?"FFF0AE":done?"E4EAB4":"D4D8CE"));var face=Circle("Stop face",body,4,4,76,76,Art.Hex(done?"83B89F":active?theme.accent:"B1C1BB"));button.targetGraphic=face;var colors=button.colors;colors.disabledColor=new Color(1,1,1,.85f);button.colors=colors;
    var icon=Picture("Map unique icon "+level,body,16,16,52,52,Resources.Load<Sprite>("MapArt/Icons/"+CarnivalMapCatalog.StopIcon(level)));icon.color=new Color(1,1,1,unlocked?1:.65f);Circle("Stop number badge",body,54,54,30,30,Art.Hex(active?"FFF1C6":"37596A"));Label("Stop number "+level,body,54,54,30,30,(level+1).ToString(),18,active?"365367":"FFF4DA",TextAnchor.MiddleCenter);
    if(!unlocked)Picture("Stop lock "+level,body,0,58,24,24,Resources.Load<Sprite>("MapArt/Icons/lock"));
    float lx=at.x<300?at.x+57:64,lw=at.x<300?536-lx:at.x-122;
    var levelLabel=PolishedPlate("MAP_LABEL_"+level,routeItems,lx,at.y-28,lw,66);
    levelLabel.raycastTarget=unlocked;
    var labelButton=levelLabel.gameObject.AddComponent<Button>();
    labelButton.targetGraphic=levelLabel;labelButton.interactable=unlocked;
    labelButton.onClick.AddListener(()=>select(level));
    var attraction=Label("Stop attraction "+level,routeItems,lx+13,at.y-25,lw-26,32,CarnivalMapCatalog.StopName(level),21,"304F53",at.x<300?TextAnchor.MiddleLeft:TextAnchor.MiddleRight);TextHighlight(attraction);
    var detail=Label("Stop rule "+level,routeItems,lx+13,at.y+8,lw-26,27,CarnivalMapCatalog.Detail(level),15,"826B4E",at.x<300?TextAnchor.MiddleLeft:TextAnchor.MiddleRight);detail.font=CrispUI.Regular;detail.fontStyle=FontStyle.Normal;
    if(done){int stars=game.MapStars(level);for(int j=0;j<stars;j++)Picture("Earned star "+level+" "+j,body,24+j*13,63,10,10,Resources.Load<Sprite>("MapArt/Icons/star"));}
    if(active){var now=Panel("Current stop banner",routeItems,at.x-80,at.y-68,160,30,Art.Hex("5B3E60"));Label("Current stop text",now.transform,0,0,160,30,"BURADASIN",10,"FFF1BC",TextAnchor.MiddleCenter);}
    if((level+1)%AdventureRules.MapPageSize==0){int checkpoint=level/AdventureRules.MapPageSize;bool claimed=(game.Adventure.Data.chests&(1<<checkpoint))!=0,ready=game.HighestLevel>=level+1;string title=AdventureRules.RegionChest(checkpoint)?"BÖLGE SANDIĞI":"ARA SANDIK";int progress=Mathf.Clamp(game.HighestLevel-checkpoint*AdventureRules.MapPageSize,0,AdventureRules.MapPageSize);var chest=Button("MAP_CHEST_"+checkpoint,routeItems,72,at.y+80,456,60,claimed?"SANDIK ALINDI":ready?"SANDIĞI AÇ":GameLocalization.Format("{0} · {1} / {2}",title,AdventureRules.RegionChest(checkpoint)?Mathf.Clamp(game.HighestLevel-(level/AdventureRules.LevelsPerRegion)*AdventureRules.LevelsPerRegion,0,AdventureRules.LevelsPerRegion):progress,AdventureRules.RegionChest(checkpoint)?AdventureRules.LevelsPerRegion:AdventureRules.MapPageSize),()=>claim(checkpoint),ready&&!claimed?theme.accent:theme.plate,theme.ink);chest.interactable=ready&&!claimed;var art=Picture("Map reward chest "+checkpoint,chest.targetGraphic.transform,10,6,56,48,Resources.Load<Sprite>("MapArt/Icons/chest")).rectTransform;if(ready&&!claimed)readyChests.Add(art);var label=chest.GetComponentInChildren<Text>().rectTransform;label.anchorMin=Vector2.zero;label.anchorMax=Vector2.one;label.offsetMin=new Vector2(72,0);label.offsetMax=new Vector2(-8,0);}
   }
   headerChrome=R("Map safe header",root,0,-90,600,330);
   Graphic("Map theme effects",headerChrome,true);
   var titleRim=Panel("Region title gold rim",headerChrome,80,108,440,81,Art.Hex("F1C36A"));((CrispShape)titleRim).Radius=18;
   var titleFace=Panel("Region title plate",headerChrome,83,111,434,75,Art.Hex("FFF1D7"));((CrispShape)titleFace).Radius=15;titleFace.raycastTarget=true;
   var regionTitle=Label("Region title",headerChrome,78,116,440,37,theme.title,27,"493344",TextAnchor.MiddleCenter);
   var subtitle=Label("Region subtitle",headerChrome,78,151,440,27,game.HighestLevel>=AdventureRules.Chapters?"TÜM BÖLÜMLER TAMAMLANDI":game.HighestLevel>=firstLevel+levelCount?"BÖLGE TAMAMLANDI":theme.subtitle,15,"744C54",TextAnchor.MiddleCenter);subtitle.font=CrispUI.Regular;subtitle.fontStyle=FontStyle.Normal;
   for(int i=0;i<AdventureRules.RegionCount;i++){int target=i;var tab=Button("MAP_REGION_"+i,headerChrome,78+i*225,195,219,44,i==0?"LUNAPARK":AdventureRules.Regions[i],()=>visitRegion(target),i==region?theme.accent:theme.plate,theme.ink);tab.interactable=i!=region&&AdventureRules.CanVisitRegion(i,game.HighestLevel);tab.GetComponentInChildren<Text>().fontSize=13;sizes[tab.GetComponentInChildren<Text>()]=13;if(!AdventureRules.CanVisitRegion(i,game.HighestLevel)){var text=tab.GetComponentInChildren<Text>().rectTransform;text.anchoredPosition=new Vector2(8,0);text.sizeDelta=new Vector2(181,44);Picture("Region lock "+i,tab.targetGraphic.transform,190,13,18,18,Resources.Load<Sprite>("MapArt/Icons/lock"));}}
   var close=Button("ADVENTURE_CLOSE",headerChrome,516,101,56,52,"",()=>onClose(),"E3CBA3","745E4A");close.GetComponent<RectTransform>().sizeDelta=Vector2.one*84;((CrispShape)close.targetGraphic).Radius=26;close.targetGraphic.transform.Find("Map button inset").GetComponent<CrispShape>().Radius=24;var closeText=close.GetComponentInChildren<Text>();sizes.Remove(closeText);Destroy(closeText.gameObject);CrispUI.Icon("Map close cross",close.targetGraphic.transform,14,12,28,28,CrispIcon.Kind.Close,Art.Hex("745E4A"));
   LayoutFullscreen();Canvas.ForceUpdateCanvases();FocusOnLevel(focusLevel);
  }
  void LayoutFullscreen(){
   var app=game.GetComponent<HtmlReferenceHUD>().AppRect;
   var safe=CrispUI.SafeArea;
   float fit=Mathf.Min(safe.width/600f,safe.height/900f);
   float inherited=Mathf.Min(app.width/600,app.height/1000);
   float centerOffset=safe.center.x-app.center.x;
   root.localScale=Vector3.one*(fit/inherited);
   root.anchoredPosition=new Vector2(centerOffset/inherited,0);
   float height=CrispUI.Height/fit,top=(CrispUI.Height-safe.yMax)/fit;
   root.sizeDelta=new Vector2(600,height);
   mapClip.sizeDelta=new Vector2(CrispUI.Width/fit,height);
   mapClip.anchoredPosition=new Vector2(300-safe.center.x/fit,0);
   headerChrome.anchoredPosition=new Vector2(0,90-top-12);
   float headerInset=top+179;
   routeViewport.anchoredPosition=new Vector2(0,-headerInset);
   float routeBottom=height-safe.yMin/fit;
   routeViewport.sizeDelta=new Vector2(600,Mathf.Max(1,routeBottom-headerInset));
   float contentHeight=Mathf.Max(routeBottom,CarnivalMapCatalog.ScrollStop(levelCount-1).y+Mathf.Max(410,routeBottom-410));
   scrollContent.sizeDelta=new Vector2(600,contentHeight-headerInset);
   routeItems.anchoredPosition=new Vector2(0,headerInset);
   routeItems.sizeDelta=new Vector2(600,contentHeight);
   if(Mathf.Abs(scale-fit)>.001f){scale=fit;foreach(var row in sizes)if(row.Key!=null)row.Key.fontSize=Mathf.Max(row.Value,Mathf.CeilToInt((row.Key.name.StartsWith("Stop attraction")?12:11)/fit));}
  }
  void Update(){if(root==null)return;LayoutFullscreen();if(currentArt!=null){float pulse=game.ReducedMotion?0:Mathf.Sin(Time.unscaledTime*2)*.022f;currentArt.localScale=Vector3.one*(1+pulse);if(glow!=null){var c=glow.color;c.a=.28f+(game.ReducedMotion?0:(pulse+.022f)*3);glow.color=c;}}foreach(var art in readyChests)if(art!=null)art.localRotation=Quaternion.Euler(0,0,game.ReducedMotion?0:Mathf.Sin(Time.unscaledTime*2)*3);}
  CarnivalMapGraphic Graphic(string name,Transform p,bool effects){var r=R(name,p,0,0,600,1000);var g=r.gameObject.AddComponent<CarnivalMapGraphic>();g.Region=region;g.FirstLevel=firstLevel;g.LevelCount=levelCount;g.Highest=game.HighestLevel;g.Effects=effects;g.Reduced=game.ReducedMotion;g.raycastTarget=false;return g;}
  void TextHighlight(Text text){var shadow=text.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(1,.99f,.88f,.8f);shadow.effectDistance=new Vector2(0,-1);}
  Image PolishedPlate(string name,Transform parent,float x,float y,float w,float h){
   var shadow=Panel(name+" shadow",parent,x,y+4,w,h,new Color(.27f,.19f,.08f,.22f));((CrispShape)shadow).Radius=16;
   var rim=Panel(name,parent,x,y,w,h,Art.Hex("C99B50"));((CrispShape)rim).Radius=16;
   var light=Panel(name+" gold highlight",rim.transform,0,-1,w,h-2,Art.Hex("FFE4A0"));((CrispShape)light).Radius=16;
   var inset=Panel(name+" inset",rim.transform,2,2,w-4,h-5,Art.Hex("FFF4D8"));((CrispShape)inset).Radius=14;
   var sheen=Panel(name+" sheen",inset.transform,2,1,w-8,Mathf.Min(22,h*.32f),new Color(1,1,.96f,.5f));((CrispShape)sheen).Radius=12;
   return rim;
  }
  static Sprite rounded;static Sprite Rounded(){if(rounded!=null)return rounded;var t=new Texture2D(128,128,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear};var pixels=new Color32[128*128];for(int y=0;y<128;y++)for(int x=0;x<128;x++){float dx=Mathf.Max(24-x,Mathf.Max(0,x-103)),dy=Mathf.Max(24-y,Mathf.Max(0,y-103));pixels[y*128+x]=new Color(1,1,1,Mathf.Clamp01(24.5f-Mathf.Sqrt(dx*dx+dy*dy)));}t.SetPixels32(pixels);t.Apply();rounded=Sprite.Create(t,new Rect(0,0,128,128),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*32);return rounded;}
  RectTransform R(string name,Transform p,float x,float y,float w,float h){var o=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer));o.layer=5;var r=o.GetComponent<RectTransform>();r.SetParent(p,false);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
  Image Panel(string name,Transform p,float x,float y,float w,float h,Color c){var i=R(name,p,x,y,w,h).gameObject.AddComponent<CrispShape>();i.Radius=12;i.color=c;i.raycastTarget=false;return i;}
  Image Circle(string name,Transform p,float x,float y,float w,float h,Color c){var i=Panel(name,p,x,y,w,h,c);i.sprite=HelpDemoArt.Disc;i.type=Image.Type.Simple;return i;}
  Image Picture(string name,Transform p,float x,float y,float w,float h,Sprite sprite){var i=Panel(name,p,x,y,w,h,Color.white);i.sprite=sprite;i.type=Image.Type.Simple;i.preserveAspect=true;return i;}
  Text Label(string name,Transform p,float x,float y,float w,float h,string value,int size,string c,TextAnchor align){var t=R(name,p,x,y,w,h).gameObject.AddComponent<CrispText>();t.font=font;t.text=value;t.fontSize=Mathf.Max(19,size);t.fontStyle=FontStyle.Bold;t.color=Art.Hex(c);t.alignment=align;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;sizes[t]=size;return t;}
  Button Button(string name,Transform p,float x,float y,float w,float h,string value,UnityEngine.Events.UnityAction click,string color,string ink){var r=R(name,p,x,y,w,h);r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(x+w/2,-y-h/2);float fit=Mathf.Min(game.GetComponent<HtmlReferenceHUD>().AppRect.width/600,(CrispUI.Height-24)/826f);r.sizeDelta=new Vector2(Mathf.Max(w,44/fit),Mathf.Max(h,44/fit));var hit=r.gameObject.AddComponent<Image>();hit.color=Color.clear;var art=Panel("Map button artwork",r,0,0,w,h,Art.Hex("D9BA77"));Panel("Map button inset",art.transform,2,2,w-4,h-4,Art.Hex(color));art.rectTransform.anchorMin=art.rectTransform.anchorMax=Vector2.one*.5f;art.rectTransform.pivot=Vector2.one*.5f;art.rectTransform.anchoredPosition=Vector2.zero;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=art;var colors=b.colors;colors.disabledColor=new Color(1,1,1,.92f);b.colors=colors;b.onClick.AddListener(click);r.gameObject.AddComponent<HtmlButtonFeedback>().Artwork=art.rectTransform;var text=Label(name+" label",art.transform,4,0,w-8,h,value,17,ink,TextAnchor.MiddleCenter);return b;}
 }
}
