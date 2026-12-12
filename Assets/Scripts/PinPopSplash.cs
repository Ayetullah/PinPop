using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PinPop {
 public sealed class PinPopSplash:MonoBehaviour {
  public const string LaunchBackgroundHex="211C3D";
  public const float AnimationDuration=SplashStrike.Duration,MinimumDuration=.10f,LoadingFadeDuration=.18f,FadeDuration=.68f;
  const float BowlingSceneFadeDuration=.24f,WordmarkTravelDuration=.53f;
  public static PinPopSplash Instance {get;private set;}
  public static bool Visible=>Instance!=null&&Instance.gameObject.activeInHierarchy;
  public static float LastDisplaySeconds {get;private set;}
  public static float LastReadyDisplaySeconds {get;private set;}
  public float ReadyDisplaySeconds=>readyPaint<0?0:Time.realtimeSinceStartup-readyPaint;
  public float ArtworkOpacity=>strike?.Title.alpha??1;
  public float CoverOpacity=>fade==null?1:fade.alpha;
  public Camera SplashCamera {get;private set;}
  public bool Ready {get;private set;}
  public bool Failed {get;private set;}
  public string CurrentStage {get;private set;}="Opening";
  public float DisplaySeconds=>firstPaint<0?0:Time.realtimeSinceStartup-firstPaint;
  public float AnimationSeconds=>animationSeconds;
  public bool AnimationFinished=>AnimationSeconds>=AnimationDuration;
  public float ShownProgress {get;private set;}

  float firstPaint=-1,readyPaint=-1;
  float animationSeconds,ambientSeconds,lastSample=-1,loadProgress,revealElapsed;
  bool revealing;
  int fittedWidth,fittedHeight;
  bool editorPreview;
  RectTransform art,loadFill;
  CanvasGroup fade,loadingFade;
  CanvasGroup homeTitle;
  RectTransform homeFirstLetter;
  Camera homeCamera;
  Image cover;
  SplashStrike strike;
  Text status;
  Button retry;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install(){
   LastDisplaySeconds=LastReadyDisplaySeconds=0;
   foreach(var preview in FindObjectsByType<PinPopSplashPreview>(FindObjectsInactive.Include,FindObjectsSortMode.None))preview.gameObject.SetActive(false);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
   var args=Environment.GetCommandLineArgs();
   if(Array.Exists(args,a=>a.EndsWith("-test")&&a!="-splash-test"&&a!="-reference-splash-test"))return;
#endif
   if(Instance==null)new GameObject("PinPop startup splash").AddComponent<PinPopSplash>();
  }

  void Awake(){if(Application.isPlaying)Build(false,0);}
  public void BuildEditorPreview(float seconds=AnimationDuration){Build(true,seconds);}
  void Build(bool preview,float seconds){
   if(SplashCamera!=null)return;
   editorPreview=preview;
   if(!preview){Instance=this;DontDestroyOnLoad(gameObject);}
   SplashCamera=gameObject.AddComponent<Camera>();
   SplashCamera.depth=100;
   SplashCamera.clearFlags=CameraClearFlags.SolidColor;
   SplashCamera.backgroundColor=Art.Hex(LaunchBackgroundHex);
   SplashCamera.cullingMask=1<<27;
   SplashCamera.orthographic=true;
   SplashCamera.orthographicSize=5;
   SplashCamera.nearClipPlane=.1f;
   SplashCamera.farClipPlane=10;
   SplashCamera.transform.position=new Vector3(0,0,-5);

   var go=new GameObject("Startup canvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(CanvasGroup));
   go.layer=27;
   go.transform.SetParent(transform,false);
   var canvas=go.GetComponent<Canvas>();
   canvas.renderMode=RenderMode.ScreenSpaceCamera;
   canvas.worldCamera=SplashCamera;
   canvas.planeDistance=1;
   canvas.sortingOrder=1000;
   fade=go.GetComponent<CanvasGroup>();

   var blocker=CrispUI.Rect("Startup blocker",go.transform,0,0,1,1).gameObject.AddComponent<Image>();
   blocker.color=Art.Hex(LaunchBackgroundHex);
   cover=blocker;
   var bounds=blocker.rectTransform;
   bounds.anchorMin=Vector2.zero;bounds.anchorMax=Vector2.one;bounds.offsetMin=bounds.offsetMax=Vector2.zero;

   art=CrispUI.Rect("Startup artwork",go.transform,0,0,SplashStrike.Width,SplashStrike.Height);
   art.anchorMin=art.anchorMax=art.pivot=Vector2.one*.5f;art.anchoredPosition=Vector2.zero;
   art.gameObject.layer=27;
   strike=new SplashStrike(art,ballBecomesLetter:false);
   strike.FillBackdrop(go.transform,art.GetSiblingIndex());
   var loader=CrispUI.Rect("Splash loading UI",art,0,0,SplashStrike.Width,SplashStrike.Height);
   loadingFade=loader.gameObject.AddComponent<CanvasGroup>();
   status=CrispUI.Text("Splash status",loader,75,666,240,20,"",12,Art.Hex("F8DDA7"),false);
   var track=CrispUI.Panel("Splash loading track",loader,97.5f,694,195,7,Art.Hex("4B304E"),4);
   loadFill=CrispUI.Panel("Splash loading fill",track.transform,0,0,0,7,Art.Hex("FFD386"),4).rectTransform;

   var retryArt=CrispUI.Panel("Splash retry",art,104,722,182,42,Art.Hex("517D65"),12);
   retry=retryArt.gameObject.AddComponent<Button>();
   retryArt.raycastTarget=true;
   retry.targetGraphic=retryArt;
   CrispUI.Text("Splash retry label",retryArt.transform,0,0,182,42,"TRY AGAIN",15,Art.Hex("FFF2D7"));
   retry.onClick.AddListener(Retry);
   retry.gameObject.SetActive(false);
   foreach(var child in go.GetComponentsInChildren<Transform>(true))child.gameObject.layer=27;

   if(!preview)Application.logMessageReceived+=OnLog;
   Fit();
   Sample(seconds);
   strike.SampleAmbient(seconds);
   Canvas.ForceUpdateCanvases();
  }

  void Sample(float seconds){
   float pose=Mathf.Min(seconds,AnimationDuration);
   if(pose!=lastSample){
    strike.SampleAction(pose);
    lastSample=pose;
   }
   float progress=editorPreview||Failed?Mathf.Clamp01(seconds/AnimationDuration):
    Ready?1:.7f*Mathf.Clamp01(seconds/AnimationDuration)+.3f*loadProgress;
   if(progress==ShownProgress&&seconds>0)return;
   ShownProgress=progress;
   loadFill.sizeDelta=new Vector2(195*ShownProgress,7);
   loadFill.gameObject.SetActive(ShownProgress>.001f);
  }

  public void SetProgress(float value,string message){
   if(Failed||Ready)return;
   loadProgress=Mathf.Max(loadProgress,Mathf.Clamp01(value));
   CurrentStage=message;
  }
  public void MarkReady(RectTransform title,Camera camera){
   if(Failed)return;
   if(title!=null&&camera!=null){
    homeFirstLetter=title.Find("Logo P") as RectTransform;
    homeCamera=camera;
   }
   Ready=true;
  }

  void BeginHomeReveal(){
   revealing=true;
   SplashCamera.clearFlags=CameraClearFlags.Depth;
   cover.color=Color.clear;
   if(homeFirstLetter==null)return;
   var title=homeFirstLetter.parent;
   homeTitle=title.GetComponent<CanvasGroup>();
   if(homeTitle==null)homeTitle=title.gameObject.AddComponent<CanvasGroup>();
   homeTitle.alpha=0;
   strike.HoldWordmarkForMenu();
  }

  void MoveWordmark(float progress){
   if(homeFirstLetter==null)return;
   // Map the menu's first letter to the splash canvas so the whole shared title lands at its actual rendered size.
   var rect=homeFirstLetter.rect;
   Vector2 LocalPoint(Vector2 point){
    Vector2 screen=RectTransformUtility.WorldToScreenPoint(homeCamera,homeFirstLetter.TransformPoint(point));
    RectTransformUtility.ScreenPointToLocalPointInRectangle(art,screen,SplashCamera,out var local);
    return local;
   }
   Vector2 lower=LocalPoint(rect.min),upper=LocalPoint(rect.max);
   float scale=(upper.x-lower.x)/strike.FirstLetter.rect.width;
   Vector2 origin=new Vector2(art.rect.xMin,art.rect.yMax);
   var title=(RectTransform)strike.Title.transform;
   float animatedScale=Mathf.Lerp(1,scale,progress);
   title.localScale=new Vector3(animatedScale,animatedScale,1);
   title.anchoredPosition=Vector2.Lerp(Vector2.zero,(lower+upper)/2-origin-SplashStrike.OpeningP*scale,progress);
  }
  void OnPostRender(){
   if(editorPreview||!(Application.isEditor||UnityEngine.Rendering.SplashScreen.isFinished))return;
   if(firstPaint<0)firstPaint=Time.realtimeSinceStartup;
   if(Ready&&readyPaint<0)readyPaint=Time.realtimeSinceStartup;
  }
  void Update(){
   if(art==null||editorPreview)return;
   if(fittedWidth!=CrispUI.Width||fittedHeight!=CrispUI.Height)Fit();
   if(EventSystem.current!=null&&EventSystem.current.currentSelectedGameObject!=null&&!Failed)EventSystem.current.SetSelectedGameObject(null);
   // A slow frame cannot skip the impact beat or the pin's landing.
   if(firstPaint>=0&&!Failed){
    float step=Mathf.Min(Time.unscaledDeltaTime,.05f);
    ambientSeconds+=step;
    animationSeconds=Mathf.Min(AnimationDuration,ambientSeconds);
   }
   Sample(Failed?AnimationDuration:AnimationSeconds);
   if(!Failed)strike.SampleAmbient(ambientSeconds);
   if(!Ready||Failed||readyPaint<0||ReadyDisplaySeconds<MinimumDuration||!AnimationFinished)return;
   if(!revealing)BeginHomeReveal();
   else revealElapsed+=Mathf.Min(Time.unscaledDeltaTime,.05f);
   float elapsed=revealElapsed;
   loadingFade.alpha=1-Mathf.SmoothStep(0,1,elapsed/LoadingFadeDuration);
   strike.SceneArtwork.alpha=1-Mathf.SmoothStep(0,1,elapsed/BowlingSceneFadeDuration);
   MoveWordmark(Mathf.SmoothStep(0,1,elapsed/WordmarkTravelDuration));
   float progress=Mathf.InverseLerp(BowlingSceneFadeDuration,FadeDuration,elapsed);
   fade.alpha=1-Mathf.SmoothStep(0,1,progress);
   if(progress<1)return;
   LastDisplaySeconds=DisplaySeconds;
   LastReadyDisplaySeconds=ReadyDisplaySeconds;
   if(homeTitle!=null)homeTitle.alpha=1;
   gameObject.SetActive(false);
   Destroy(gameObject);
  }
  void Fit(){FitTo(CrispUI.Width,CrispUI.Height);}
  public void FitTo(int width,int height){
   if(art==null)return;
   fittedWidth=width;fittedHeight=height;
   float scale=Mathf.Min(width/SplashStrike.Width,height/SplashStrike.Height);
   art.localScale=new Vector3(scale,scale,1);
  }
  void OnLog(string message,string stack,LogType type){
   if(type!=LogType.Exception||Ready||Failed)return;
   Failed=true;
   if(EventSystem.current==null)new GameObject("Startup error input",typeof(EventSystem),typeof(StandaloneInputModule));
   status.text="Unable to load. Try again.";
   retry.gameObject.SetActive(true);
  }
  void Retry(){
   Failed=Ready=false;
   firstPaint=readyPaint=-1;
   animationSeconds=ambientSeconds=loadProgress=revealElapsed=0;
   revealing=false;
   lastSample=-1;
   fade.alpha=loadingFade.alpha=1;
   SplashCamera.clearFlags=CameraClearFlags.SolidColor;
   cover.color=Art.Hex(LaunchBackgroundHex);
   Sample(0);
   retry.gameObject.SetActive(false);
   status.text="";
   SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
  }
  void OnDestroy(){
   if(homeTitle!=null)homeTitle.alpha=1;
   Application.logMessageReceived-=OnLog;
   if(Instance==this)Instance=null;
  }
 }
}
