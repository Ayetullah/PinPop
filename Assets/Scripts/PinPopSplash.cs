using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
namespace PinPop {
 // The authored HTML motion is rendered at 60 fps; loading and input remain native.
 public sealed class PinPopSplash:MonoBehaviour {
  public const float AnimationDuration=3.55f,MinimumDuration=.35f,LoadingFadeDuration=.16f,FadeDuration=.60f;
  public static PinPopSplash Instance {get;private set;}
  public static bool Visible=>Instance!=null&&Instance.gameObject.activeInHierarchy;
  public static float LastDisplaySeconds {get;private set;}
  public static float LastReadyDisplaySeconds {get;private set;}
  public float ReadyDisplaySeconds=>readyPaint<0?0:Time.realtimeSinceStartup-readyPaint;
  public float ArtworkOpacity=>artFade==null?1:artFade.alpha;
  public float CoverOpacity=>fade==null?1:fade.alpha;
  public Camera SplashCamera {get;private set;}
  public bool Ready {get;private set;}
  public bool Failed {get;private set;}
  public string CurrentStage {get;private set;}="Opening";
  public float DisplaySeconds=>firstPaint<0?0:Time.realtimeSinceStartup-firstPaint;
  public float AnimationSeconds=>video!=null&&!videoFailed?(float)video.time:DisplaySeconds;
  public bool AnimationFinished=>movieEnded||videoFailed&&DisplaySeconds>=AnimationDuration;
  public float ShownProgress=>shownProgress;
  float firstPaint=-1,readyPaint=-1,fadeStarted=-1,progress,shownProgress;int fittedWidth,fittedHeight;bool editorPreview,started,movieEnded,videoFailed;
  RectTransform art,loadFill,loadGlint;CanvasGroup fade,artFade,loadingFade;Text status;Button retry;Image poster;RawImage movie;VideoPlayer video;RenderTexture movieTexture;
  readonly List<Sprite> gradients=new List<Sprite>();
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install(){
   LastDisplaySeconds=LastReadyDisplaySeconds=0;foreach(var preview in FindObjectsByType<PinPopSplashPreview>(FindObjectsInactive.Include,FindObjectsSortMode.None))preview.gameObject.SetActive(false);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
   var args=Environment.GetCommandLineArgs();if(Array.Exists(args,a=>a.EndsWith("-test")&&a!="-splash-test"&&a!="-reference-splash-test"))return;
#endif
   if(Instance==null)new GameObject("PinPop startup splash").AddComponent<PinPopSplash>();
  }
  void Awake(){if(Application.isPlaying)Build(false);}
  public void BuildEditorPreview(){Build(true);}
  void Build(bool preview){
   if(SplashCamera!=null)return;editorPreview=preview;if(!preview){Instance=this;DontDestroyOnLoad(gameObject);}
   SplashCamera=gameObject.AddComponent<Camera>();SplashCamera.depth=100;SplashCamera.clearFlags=CameraClearFlags.Depth;SplashCamera.cullingMask=1<<27;SplashCamera.orthographic=true;SplashCamera.orthographicSize=5;SplashCamera.nearClipPlane=.1f;SplashCamera.farClipPlane=10;SplashCamera.transform.position=new Vector3(0,0,-5);
   var go=new GameObject("Startup canvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(CanvasGroup));go.layer=27;go.transform.SetParent(transform,false);var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=SplashCamera;canvas.planeDistance=1;canvas.sortingOrder=1000;fade=go.GetComponent<CanvasGroup>();
   var block=Image("Startup blocker",go.transform,0,0,1,1,Art.Hex("07182A"));var br=block.rectTransform;br.anchorMin=Vector2.zero;br.anchorMax=Vector2.one;br.offsetMin=br.offsetMax=Vector2.zero;block.raycastTarget=true;
   art=Rect("Startup artwork",go.transform,0,0,830,1895);art.anchorMin=art.anchorMax=art.pivot=Vector2.one*.5f;art.anchoredPosition=Vector2.zero;artFade=art.gameObject.AddComponent<CanvasGroup>();
   poster=Image("Splash reference poster",art,0,0,830,1895,Color.white);poster.sprite=Resources.Load<Sprite>("StartupReference/"+(preview?"opening-end":"opening-start"));
   if(!preview){
    movie=Rect("Splash reference animation",art,0,0,830,1895).gameObject.AddComponent<RawImage>();movie.raycastTarget=false;movie.enabled=false;
    movieTexture=new RenderTexture(830,1896,0,RenderTextureFormat.ARGB32);movieTexture.Create();movie.texture=movieTexture;
    video=gameObject.AddComponent<VideoPlayer>();video.playOnAwake=false;video.isLooping=false;video.skipOnDrop=true;video.waitForFirstFrame=true;video.audioOutputMode=VideoAudioOutputMode.None;video.renderMode=VideoRenderMode.RenderTexture;video.targetTexture=movieTexture;video.clip=Resources.Load<VideoClip>("StartupReference/opening");
    video.sendFrameReadyEvents=true;video.frameReady+=(player,frame)=>{if(!movieEnded)movie.enabled=true;};video.loopPointReached+=player=>{movieEnded=true;poster.sprite=Resources.Load<Sprite>("StartupReference/opening-end");movie.enabled=false;};
    video.errorReceived+=(player,error)=>{Debug.LogWarning("Opening video fallback: "+error);videoFailed=true;movie.enabled=false;poster.sprite=Resources.Load<Sprite>("StartupReference/opening-end");};
    if(video.clip==null){videoFailed=true;poster.sprite=Resources.Load<Sprite>("StartupReference/opening-end");}else video.Prepare();
   }
   var loadingLayer=Rect("Splash loading UI",art,0,0,830,1895);loadingFade=loadingLayer.gameObject.AddComponent<CanvasGroup>();
   status=Label("Splash status",170,1474,490,40,preview?"READY":"LOADING",22);status.rectTransform.SetParent(loadingLayer,false);
   Capsule("Splash loading shadow",198.5f,1526.2f,433,30.4f,new[]{new Color(.094f,.047f,.11f,.48f)},new[]{0f}).rectTransform.SetParent(loadingLayer,false);
   Capsule("Splash loading rim",198.5f,1524,433,30.8f,Colors("FDF0BB","F8CE82","D69B57","AF7043","805036"),new[]{0f,.17f,.47f,.76f,1f}).rectTransform.SetParent(loadingLayer,false);
   Capsule("Splash loading inset",201.4f,1526.4f,427.2f,26.6f,Colors("A5663F","DEB176","C28E54","EDAE63"),new[]{0f,.22f,.76f,1f}).rectTransform.SetParent(loadingLayer,false);
   Capsule("Splash loading track",204,1528.5f,422,22.9f,Colors("211221","31182A","45223A","52304A"),new[]{0f,.3f,.72f,1f}).rectTransform.SetParent(loadingLayer,false);
   loadFill=Capsule("Splash loading fill",205.2f,1529.8f,preview?419.6f:0,20.4f,Colors("FFD1E1","FF96BF","EF5188","CB3167","94214E"),new[]{0f,.17f,.37f,.63f,1f}).rectTransform;
   loadFill.SetParent(loadingLayer,false);var glint=Image("Splash loading glint",loadingLayer,205.2f,1533,7,2.8f,new Color(1,.96f,.87f,.75f));glint.sprite=HelpDemoArt.Disc;loadGlint=glint.rectTransform;
   var retryArt=Image("Splash retry",art,240,1620,350,90,Art.Hex("517D65"));retry=retryArt.gameObject.AddComponent<Button>();retryArt.raycastTarget=true;retry.targetGraphic=retryArt;var retryText=Label("Splash retry label",0,0,350,90,"TRY AGAIN",30);retryText.transform.SetParent(retryArt.transform,false);retryText.rectTransform.anchoredPosition=Vector2.zero;retry.onClick.AddListener(Retry);retry.gameObject.SetActive(false);
   if(!preview)Application.logMessageReceived+=OnLog;Fit();
  }
  static Color[] Colors(params string[] values){var result=new Color[values.Length];for(int i=0;i<values.Length;i++)result[i]=Art.Hex(values[i]);return result;}
  Image Capsule(string name,float x,float y,float w,float h,Color[] colors,float[] stops){
   const int width=64,height=32;var texture=new Texture2D(width,height,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,name=name};var data=new Color32[width*height];
   for(int row=0;row<height;row++)for(int col=0;col<width;col++){
    float t=1-row/(float)(height-1);int at=0;while(at<stops.Length-2&&t>stops[at+1])at++;Color color=colors.Length==1?colors[0]:Color.Lerp(colors[at],colors[at+1],Mathf.InverseLerp(stops[at],stops[at+1],t));float dx=Mathf.Max(Mathf.Abs(col-31.5f)-16,0),dy=row-15.5f;color.a*=Mathf.Clamp01(16-Mathf.Sqrt(dx*dx+dy*dy));data[row*width+col]=color;
   }
   texture.SetPixels32(data);texture.Apply(false,true);var sprite=Sprite.Create(texture,new Rect(0,0,width,height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*15);gradients.Add(sprite);var image=Image(name,art,x,y,w,h,Color.white);image.sprite=sprite;image.type=UnityEngine.UI.Image.Type.Sliced;return image;
  }
  public void SetProgress(float value,string message){if(Failed||Ready)return;progress=Mathf.Max(progress,Mathf.Clamp01(value));CurrentStage=message;}
  public void MarkReady(){if(Failed)return;Ready=true;progress=1;}
  void OnPostRender(){if(editorPreview||!(Application.isEditor||UnityEngine.Rendering.SplashScreen.isFinished))return;if(firstPaint<0)firstPaint=Time.realtimeSinceStartup;if(Ready&&readyPaint<0)readyPaint=Time.realtimeSinceStartup;}
  void Update(){
   if(art==null||editorPreview)return;if(fittedWidth!=CrispUI.Width||fittedHeight!=CrispUI.Height)Fit();if(EventSystem.current!=null&&EventSystem.current.currentSelectedGameObject!=null&&!Failed)EventSystem.current.SetSelectedGameObject(null);
   if(firstPaint>=0&&!started&&!videoFailed){if(video.isPrepared){video.Play();started=true;}else if(DisplaySeconds>4){videoFailed=true;poster.sprite=Resources.Load<Sprite>("StartupReference/opening-end");}}
   float motion=AnimationFinished?1:Mathf.Clamp01(AnimationSeconds/AnimationDuration);shownProgress=Mathf.MoveTowards(shownProgress,Mathf.Min(progress,motion),Time.unscaledDeltaTime*.75f);loadFill.sizeDelta=new Vector2(419.6f*shownProgress,20.4f);loadFill.gameObject.SetActive(shownProgress>.001f);loadGlint.gameObject.SetActive(shownProgress>.04f);loadGlint.anchoredPosition=new Vector2(205.2f+419.6f*shownProgress-10,-1533);
   if(!Failed)status.text=Ready&&shownProgress>=.999f?"READY":"LOADING";
   if(Ready&&!Failed&&readyPaint>=0&&ReadyDisplaySeconds>=MinimumDuration&&AnimationFinished&&shownProgress>=.999f){
    if(fadeStarted<0)fadeStarted=Time.realtimeSinceStartup;float elapsed=Time.realtimeSinceStartup-fadeStarted;float loading=Mathf.Clamp01(elapsed/LoadingFadeDuration);loadingFade.alpha=1-loading*loading*(3-2*loading);float p=Mathf.Clamp01((elapsed-LoadingFadeDuration)/(FadeDuration-LoadingFadeDuration));fade.alpha=1-p*p*(3-2*p);
    if(p>=1){LastDisplaySeconds=DisplaySeconds;LastReadyDisplaySeconds=ReadyDisplaySeconds;gameObject.SetActive(false);Destroy(gameObject);}
   }
  }
  void Fit(){FitTo(CrispUI.Width,CrispUI.Height);}
  public void FitTo(int width,int height){if(art==null)return;fittedWidth=width;fittedHeight=height;art.localScale=Vector3.one*Mathf.Min(width/830f,height/1895f);}
  void OnLog(string message,string stack,LogType type){if(type!=LogType.Exception||Ready||Failed)return;Failed=true;if(EventSystem.current==null)new GameObject("Startup error input",typeof(EventSystem),typeof(StandaloneInputModule));status.text="Unable to load. Try again.";retry.gameObject.SetActive(true);}
  void Retry(){Failed=Ready=started=movieEnded=false;progress=shownProgress=0;firstPaint=readyPaint=fadeStarted=-1;fade.alpha=artFade.alpha=loadingFade.alpha=1;retry.gameObject.SetActive(false);status.text="LOADING";if(video!=null&&!videoFailed){movie.enabled=false;video.Stop();video.Prepare();}SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);}
  RectTransform Rect(string name,Transform parent,float x,float y,float w,float h){var o=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer));o.layer=27;var r=o.GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
  Image Image(string name,Transform parent,float x,float y,float w,float h,Color color){var image=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;return image;}
  Text Label(string name,float x,float y,float w,float h,string value,int size){var t=Rect(name,art,x,y,w,h).gameObject.AddComponent<CrispText>();t.font=CrispUI.Bold;t.fontSize=size;t.text=value;t.color=Art.Hex("FFEBBC");t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;}
  void OnDestroy(){if(video!=null)video.Stop();if(movieTexture!=null){movieTexture.Release();Destroy(movieTexture);}foreach(var sprite in gradients){if(Application.isPlaying){Destroy(sprite.texture);Destroy(sprite);}else{DestroyImmediate(sprite.texture);DestroyImmediate(sprite);}}Application.logMessageReceived-=OnLog;if(Instance==this)Instance=null;}
 }
}
