using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 public sealed class FestivalHomeMotion:MonoBehaviour {
  public RectTransform Artwork,Play;
  public PinPopGame Game;
  float started=-1;
  float titleStarted=-1;
  bool waitingForSplash;
  CanvasGroup group;
  RectTransform boundPlay;
  Material fabric;

  public void Configure(PinPopGame game,RectTransform artwork,RectTransform play){
   Game=game;Artwork=artwork;Play=play;started=-1;EnsurePlayGroup();
  }
  void OnEnable(){started=-1;}
  bool EnsurePlayGroup(){
   if(!Play){group=null;boundPlay=null;return false;}
   if(boundPlay!=Play||!group){
    boundPlay=Play;
    // Unity's destroyed-object wrappers must be checked with Unity null semantics, not ??.
    if(!Play.TryGetComponent(out group))group=Play.gameObject.AddComponent<CanvasGroup>();
   }
   return group!=null;
  }
  void Update(){
   if(!Game||!EnsurePlayGroup())return;
   if(!fabric&&Artwork&&Artwork.TryGetComponent<Image>(out var image)){
    var shader=Resources.Load<Shader>("StartupReference/FestivalHome");
    if(shader){fabric=new Material(shader);image.material=fabric;}
   }
   if(fabric){fabric.SetFloat("_Clock",Time.unscaledTime);fabric.SetFloat("_Motion",Game.ReducedMotion?0:1);}
   if(PinPopSplash.Visible){waitingForSplash=true;titleStarted=-1;if(fabric)fabric.SetFloat("_TitleMotion",0);group.alpha=1;Play.localScale=Vector3.one;return;}
   if(titleStarted<0)titleStarted=Time.unscaledTime;
   if(fabric)fabric.SetFloat("_TitleMotion",Game.ReducedMotion?0:Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-titleStarted)/.6f)));
   if(waitingForSplash){waitingForSplash=false;started=Time.unscaledTime-.38f;}
   if(started<0)started=Time.unscaledTime;
   float age=Time.unscaledTime-started,p=Game.ReducedMotion?1:Mathf.Clamp01(age/.38f),ease=1-Mathf.Pow(1-p,3);
   group.alpha=ease;Play.localScale=Vector3.one*Mathf.Lerp(.94f,1,ease);
  }
  void OnDestroy(){if(fabric)Destroy(fabric);}
  void OnDisable(){if(Play)Play.localScale=Vector3.one;if(group)group.alpha=1;}
 }
}
