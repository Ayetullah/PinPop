using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 public sealed partial class AdventureHUD:MonoBehaviour {
  CarnivalPopup carnivalLesson;PinPopGame game;Image modalShade;RectTransform frame;GameObject modal,toolbar,homeButton;Text stock,pocket;readonly System.Collections.Generic.Dictionary<Text,int> fontSizes=new System.Collections.Generic.Dictionary<Text,int>();readonly Text[] counts=new Text[4];float fontScale=-1;int lastPocket=-2;readonly int[] lastStock={-1,-1,-1,-1};bool showing,testing;Font font;
  CanvasGroup mapGroup;
  GameObject previousMap;
  Coroutine mapMotion;
  static bool IsReviewSession(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-adventure-test")>=0)return false;
   return DevicePolishReview.Active||AuditFixesReview.Active||PopupCloseReview.Active||Array.Exists(Environment.GetCommandLineArgs(),a=>a.EndsWith("-test")||a=="-crisp-ui-review"||a=="-device-polish-review"||a=="-settings-language-review"||a=="-language-pref-verify");
#else
   return false;
#endif
  }
  public bool ModalVisible=>showing;
  public void Build(PinPopGame owner){game=owner;testing=IsReviewSession();font=CrispUI.Bold;var canvas=new GameObject("Adventure interface",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));canvas.layer=5;canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceCamera;canvas.GetComponent<Canvas>().worldCamera=owner.Hud.UICamera;canvas.GetComponent<Canvas>().planeDistance=.8f;canvas.GetComponent<Canvas>().sortingOrder=40;var shade=CrispUI.Rect("Adventure fullscreen shade",canvas.transform,0,0,1,1);shade.anchorMin=Vector2.zero;shade.anchorMax=Vector2.one;shade.offsetMin=shade.offsetMax=Vector2.zero;modalShade=shade.gameObject.AddComponent<Image>();modalShade.color=FestivalArt.NightShade(.65f);modalShade.raycastTarget=true;modalShade.gameObject.SetActive(false);frame=Rect("Adventure frame",canvas.transform,0,0,600,1000);frame.anchorMin=frame.anchorMax=new Vector2(.5f,.5f);frame.pivot=new Vector2(.5f,.5f);
   toolbar=Rect("Booster toolbar",frame,28,785,390,90).gameObject;for(int i=0;i<4;i++){int id=i;var b=Button(toolbar.transform,"BOOSTER_"+id, i*96,0,90,67,AdventureRules.Symbols[i]+"\n"+GameLocalization.Text(new[]{"RENK","GÖKKUŞ.","CEP","HAMLE"}[i]),()=>ShowBooster(id),"466B7A");b.GetComponentInChildren<Text>().fontSize=14;counts[i]=Label(toolbar.transform,"Booster stock "+i,i*96,69,90,20,"",14,"FFF4D8");counts[i].alignment=TextAnchor.MiddleCenter;}
   stock=Label(toolbar.transform,"Booster inventory",0,69,345,18,"",11,"FFF4D8");pocket=Label(frame,"Pocket status",30,757,350,25,"",14,"FFF4D8");homeButton=Button(frame,"MAP_HOME",172,800,256,52,"BÖLÜM HARİTASI",ShowMap,"48758A").gameObject;
  }
  void Update(){if(frame==null||game.Adventure==null)return;var view=game.GetComponent<HtmlReferenceHUD>();var r=view.AppRect;frame.anchoredPosition=new Vector2(r.center.x-CrispUI.Width/2,r.center.y-CrispUI.Height/2);frame.localScale=Vector3.one*Mathf.Min(r.width/600,r.height/1000);
   bool clear=!game.Hud.SettingsVisible&&!game.Hud.ShopVisible&&!game.Hud.SwapShopVisible&&!game.Hud.HelpVisible&&!game.Transitioning;
   toolbar.SetActive(!view.CrispReady&&!game.InMenu&&!game.Finished&&clear&&!showing);homeButton.SetActive(false);pocket.gameObject.SetActive(!game.InMenu&&!game.Finished&&!showing&&clear&&game.Adventure.PocketColor>=0);
   stock.text="";for(int i=0;i<4;i++)if(lastStock[i]!=game.Adventure.Data.stock[i]){lastStock[i]=game.Adventure.Data.stock[i];counts[i].text="×"+lastStock[i];}float scale=Mathf.Min(frame.localScale.x,frame.localScale.y);if(Mathf.Abs(fontScale-scale)>.001f){fontScale=scale;ResizeFonts();}if(lastPocket!=game.Adventure.PocketColor){lastPocket=game.Adventure.PocketColor;pocket.text=lastPocket<0?"":GameLocalization.Format("CEP: {0} · iki eşini bekliyor",Art.Names[lastPocket]);}
  }
  const float LessonPanelWidth=420,LessonPanelHeight=452,LessonPreviewHeight=304;

  internal IEnumerator PlayEntryLessons()
  {
   if(!testing)yield return PlayLessons(game.Adventure.PendingLessons(),game.Adventure.RememberLessons);
  }

  internal IEnumerator PlayLessons(System.Collections.Generic.IEnumerable<AdventureLesson> lessons,
   Action<LessonBeat> completed=null)
  {
   var beats=AdventureLessonSequence.Plan(lessons);
   if(beats.Count==0)yield break;

   float timeScale=Time.timeScale;
   var cover=CrispUI.Rect("Mechanic introduction",modalShade.transform.parent,0,0,1,1);
   cover.anchorMin=Vector2.zero;
   cover.anchorMax=Vector2.one;
   cover.offsetMin=cover.offsetMax=Vector2.zero;
   var shade=cover.gameObject.AddComponent<Image>();
   shade.color=FestivalArt.NightShade(.24f);
   shade.raycastTarget=true;
   var fade=cover.gameObject.AddComponent<CanvasGroup>();
   var stage=CrispUI.Rect("Mechanic popup",cover,0,0,LessonPanelWidth,LessonPanelHeight);
   stage.anchorMin=stage.anchorMax=stage.pivot=Vector2.one*.5f;
   var panel=stage.gameObject.AddComponent<Image>();
   panel.sprite=CarnivalPopup.PanelSprite();
   panel.type=UnityEngine.UI.Image.Type.Sliced;
   panel.raycastTarget=false;

   var inset=CrispUI.Panel("Mechanic preview rim",stage,24,123,372,LessonPreviewHeight,Art.Hex("DFC38E"),18);
   CrispUI.Panel("Mechanic preview backdrop",inset.transform,2,2,368,LessonPreviewHeight-4,Art.Hex("F3E4BF"),16);
   const float previewWidth=LessonPreviewHeight*LessonDemo.Width/LessonDemo.Height;
   var rect=CrispUI.Rect("Mechanic demonstration",stage,(LessonPanelWidth-previewWidth)*.5f,123,previewWidth,LessonPreviewHeight);
   var demo=rect.gameObject.AddComponent<LessonDemo>();
   var copy=CrispUI.Rect("Mechanic copy",stage,0,0,LessonPanelWidth,124);
   var copyFade=copy.gameObject.AddComponent<CanvasGroup>();
   var title=CrispUI.Text("Mechanic title",copy,62,31,296,40,"",27,Art.Hex("79583E"));
   var explanation=CrispUI.Text("Mechanic explanation",copy,30,75,360,48,"",18,Art.Hex("795E48"),false);

   var closeHit=CrispUI.Panel("MECHANIC_CLOSE",stage,354,13,52,52,Color.clear,16);
   closeHit.raycastTarget=true;
   var closeCircle=CrispUI.Panel("Mechanic close circle",closeHit.transform,8,8,36,36,Art.Hex("E3CBA3"),18);
   CrispUI.Icon("Mechanic close cross",closeHit.transform,18,18,16,16,CrispIcon.Kind.Close,Art.Hex("745E4A"));
   var close=closeHit.gameObject.AddComponent<Button>();
   close.targetGraphic=closeCircle;
   bool closeRequested=false;
   close.onClick.AddListener(()=>{closeRequested=true;close.interactable=false;});

   try{
    game.CancelPull();
    Time.timeScale=0;
    bool animate=!game.ReducedMotion;
    fade.alpha=animate?0:1;
    FitLessonStage(stage);
    demo.Build();

    for(int index=0;index<beats.Count&&!closeRequested;index++){
     var beat=beats[index];
     int cue=0;
     (title.text,explanation.text)=LessonCopy(beat.Lessons[0].Kind);
     demo.Prepare(beat,game.SelectedBall);
     demo.Sample(0,game.ReducedMotion);

     if(index==0){
      if(animate)yield return BowlingTransition.Dissolve(fade,1,.22f);
     }else if(animate){
      yield return ChangeLessonActors(demo,copyFade,true);
     }

     const float readingTime=3.2f;
     float duration=Mathf.Max(demo.Duration,readingTime);
     for(float elapsed=0;elapsed<duration&&!closeRequested;elapsed+=Mathf.Min(Time.unscaledDeltaTime,.05f)){
      FitLessonStage(stage);
      demo.Sample(Mathf.Min(elapsed,demo.Duration),game.ReducedMotion);
      if(elapsed>=demo.CueTime(cue+1)){
       cue++;
       (title.text,explanation.text)=LessonCopy(beat.Lessons[cue].Kind);
      }
      if(animate){
       float intoCue=cue==0?1:Mathf.SmoothStep(0,1,(elapsed-demo.CueTime(cue))/.12f);
       float toNextCue=Mathf.SmoothStep(0,1,(demo.CueTime(cue+1)-elapsed)/.12f);
       copyFade.alpha=Mathf.Min(intoCue,toNextCue);
      }
      yield return null;
     }
     if(closeRequested)break;
     demo.Sample(demo.Duration,game.ReducedMotion);
     completed?.Invoke(beat);
     if(index+1<beats.Count&&animate)yield return ChangeLessonActors(demo,copyFade,false);
    }

    close.interactable=false;
    if(animate)yield return BowlingTransition.Dissolve(fade,0,.22f);
   }finally{
    cover.gameObject.SetActive(false);
    Destroy(cover.gameObject);
    Time.timeScale=timeScale;
   }
  }

  static IEnumerator ChangeLessonActors(LessonDemo demo,CanvasGroup copy,bool entering)
  {
   const float duration=.16f,hiddenHeight=-1.8f;
   for(float elapsed=0;elapsed<duration;elapsed+=Mathf.Min(Time.unscaledDeltaTime,.05f)){
    float progress=Mathf.SmoothStep(0,1,elapsed/duration);
    float opacity=entering?progress:1-progress;
    demo.ActorsHeight=Mathf.Lerp(hiddenHeight,0,opacity);
    copy.alpha=opacity;
    yield return null;
   }
   demo.ActorsHeight=entering?0:hiddenHeight;
   copy.alpha=entering?1:0;
  }

  static (string title,string explanation) LessonCopy(LessonKind kind)
  {
   var (title,explanation)=kind switch{
    LessonKind.Bumper=>("SEKME ENGELLERİ","Topu ön kenarda sağa–sola kaydır. Engellerin yanından açı bularak at."),
    LessonKind.Ice=>("BUZLU DUBA","Aynı renkte bir top çarptığında buz kırılır.\nDuba sonraki atışta hareket edebilir."),
    LessonKind.Band=>("BAĞLI ÜÇLÜ","Aynı renkte bir top bağı koparır.\nÜç duba sonraki atışta serbest kalır."),
    LessonKind.Gate=>("HAREKETLİ BARİYER","Geçit açılana kadar bekle, ardından atışını bırak."),
    _=>throw new ArgumentOutOfRangeException(nameof(kind))
   };
   return (GameLocalization.Text(title),GameLocalization.Text(explanation));
  }

  void FitLessonStage(RectTransform stage){
   Rect app=game.Hud.PopupViewport,safe=CrispUI.SafeArea;
   var low=Vector2.Max(app.min,safe.min);
   var high=Vector2.Min(app.max,safe.max);
   var available=high-low;
   stage.anchoredPosition=(low+high-new Vector2(CrispUI.Width,CrispUI.Height))*.5f;
   stage.localScale=Vector3.one*Mathf.Min(available.x/(LessonPanelWidth+48),available.y/(LessonPanelHeight+80));
  }

  public void RefreshLanguage(){lastPocket=-2;}
  void Dismiss()=>Close();
  public void Close(){
   if(mapMotion!=null){StopCoroutine(mapMotion);mapMotion=null;}
   ReleasePreviousMap();
   mapGroup=null;
   if(modalShade!=null){
    modalShade.gameObject.SetActive(false);
    modalShade.color=FestivalArt.NightShade(.65f);
   }
   if(modal!=null){foreach(var t in modal.GetComponentsInChildren<Text>(true))fontSizes.Remove(t);modal.SetActive(false);Destroy(modal);}
   modal=null;carnivalLesson=null;showing=false;
   if(!game.Finished&&!game.Transitioning)Time.timeScale=1;
   UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
  }

  public void ShowMap(){
   if(PinPopSplash.Visible||game.Transitioning||game.Hud.NavigationBusy||game.RewardedVideo!=null&&game.RewardedVideo.Busy||mapMotion!=null)return;
   DrawMap();
  }

  void DrawMap(float? offset=null,int? requestedFocus=null){
   int focus=requestedFocus??AdventureRules.ClampLevel(game.HighestLevel);
   if(!AdventureRules.CanVisitRegion(focus/AdventureRules.LevelsPerRegion,game.HighestLevel))return;

   bool animate=!game.ReducedMotion&&!offset.HasValue;
   if(mapGroup!=null&&animate){
    previousMap=modal;
    mapGroup.interactable=false;
    mapGroup.blocksRaycasts=false;
   }else if(showing)Close();
   game.CancelPull();
   UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
   Time.timeScale=0;
   showing=true;
   modalShade.color=Color.clear;
   modalShade.gameObject.SetActive(true);

   var rect=Rect("Adventure modal",frame,0,0,600,1000);
   rect.pivot=Vector2.one*.5f;
   rect.anchoredPosition=new Vector2(300,-500);
   modal=rect.gameObject;
   mapGroup=modal.AddComponent<CanvasGroup>();
   mapGroup.alpha=animate?0:1;
   var map=modal.AddComponent<CarnivalMapView>();
   map.Build(game,focus,PlayFromMap,checkpoint=>{
    float position=map.ScrollOffset;
    if(!game.Adventure.ClaimChest(checkpoint))return;
    DrawMap(position,focus);
    game.Hud.Toast(GameLocalization.Format("SANDIK AÇILDI · +{0} COIN",game.Adventure.LastChestCoins),2);
   },CloseMap,region=>{
    if(mapMotion==null)DrawMap(null,AdventureRules.FocusForRegion(region,game.HighestLevel));
   });
   if(offset.HasValue)map.SetScrollOffset(offset.Value);
   if(animate)mapMotion=StartCoroutine(FadeMap(mapGroup,1));
  }

  void PlayFromMap(int level){
   if(mapMotion!=null||game.Transitioning||game.RewardedVideo.Busy)return;
   if(game.ReducedMotion)Close();
   else mapMotion=StartCoroutine(FadeMap(mapGroup,0,BowlingTransition.CoverDuration));
   game.Hud.PlayMapLevel(level);
  }

  void CloseMap(){
   if(mapMotion!=null)return;
   if(game.ReducedMotion){Close();return;}
   mapMotion=StartCoroutine(FadeMap(mapGroup,0));
  }

  IEnumerator FadeMap(CanvasGroup group,float target,float duration=HtmlReferenceHUD.PopupFadeDuration){
   group.interactable=false;
   float from=group.alpha;
   float started=Time.unscaledTime;
   while(Time.unscaledTime-started<duration&&!game.ReducedMotion){
    group.alpha=Mathf.SmoothStep(from,target,(Time.unscaledTime-started)/duration);
    yield return null;
   }
   group.alpha=target;
   group.interactable=true;
   mapMotion=null;
   ReleasePreviousMap();
   if(target==0)Close();
  }

  void ReleasePreviousMap(){
   if(previousMap==null)return;
   previousMap.SetActive(false);
   Destroy(previousMap);
   previousMap=null;
  }
  public void ShowBooster(int id){ShowPolishedBooster(id);}
  IEnumerator Reveal(Transform target){if(game.ReducedMotion)yield break;for(float t=0;t<.18f;t+=Time.unscaledDeltaTime){if(target==null)yield break;float a=Mathf.Clamp01(t/.18f);target.localScale=Vector3.one*(.96f+.04f*(1-Mathf.Pow(1-a,3)));yield return null;}if(target!=null)target.localScale=Vector3.one;}
  RectTransform Rect(string name,Transform parent,float x,float y,float w,float h){var o=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer));o.layer=5;var r=o.GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
  Image Image(string name,Transform parent,float x,float y,float w,float h,Color color,bool raycast=false){var r=Rect(name,parent,x,y,w,h);var img=r.gameObject.AddComponent<CrispShape>();img.Radius=10;img.color=color;img.raycastTarget=raycast;return img;}
  Text Label(Transform parent,string name,float x,float y,float w,float h,string text,int size,string color){var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<CrispText>();t.font=font;t.fontSize=size;t.fontStyle=FontStyle.Bold;t.color=Art.Hex(color);t.text=text;t.alignment=TextAnchor.MiddleLeft;fontSizes[t]=size;t.fontSize=Mathf.Max(Mathf.Max(size,19),Mathf.CeilToInt(12/Mathf.Max(.1f,Mathf.Min(frame.localScale.x,frame.localScale.y))));t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return t;}
  Button Button(Transform parent,string name,float x,float y,float w,float h,string text,UnityEngine.Events.UnityAction action,string color){var bg=CrispUI.Panel(name,parent,x,y,w,h,Art.Hex(color),10);bg.raycastTarget=true;var button=bg.gameObject.AddComponent<Button>();button.targetGraphic=bg;button.onClick.AddListener(action);button.gameObject.AddComponent<HtmlButtonFeedback>().Artwork=bg.rectTransform;Label(bg.transform,name+" label",4,2,w-8,h-4,text,16,"FFF3DC").alignment=TextAnchor.MiddleCenter;return button;}
  void ResizeFonts(){foreach(var pair in fontSizes)if(pair.Key!=null)pair.Key.fontSize=Mathf.Max(Mathf.Max(pair.Value,19),Mathf.CeilToInt(12/Mathf.Max(.1f,fontScale)));}
  static Sprite panel;static Sprite PanelSprite(){if(panel!=null)return panel;var t=new Texture2D(32,32,TextureFormat.RGBA32,false);var pixels=new Color32[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float dx=Mathf.Max(6-x,Mathf.Max(0,x-25)),dy=Mathf.Max(6-y,Mathf.Max(0,y-25));pixels[y*32+x]=dx*dx+dy*dy<=36?Color.white:Color.clear;}t.SetPixels32(pixels);t.Apply();panel=Sprite.Create(t,new Rect(0,0,32,32),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*8);return panel;}
 }
}
