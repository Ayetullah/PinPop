using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 public sealed class FestivalHomeMotion:MonoBehaviour {
  public RectTransform Artwork,Play;
  IMotionPreference motion;
  float started=-1;
  float titleStarted=-1;
  bool waitingForSplash;
  CanvasGroup group;
  RectTransform boundPlay;
  RectTransform[] heroPins;
  Vector2[] pinPositions;
  Material fabric;

  public void Configure(IMotionPreference preference,RectTransform artwork,RectTransform play,RectTransform[] pins=null){
   motion=preference;Artwork=artwork;Play=play;heroPins=pins;started=-1;EnsurePlayGroup();
   if(pins!=null){pinPositions=new Vector2[pins.Length];for(int i=0;i<pins.Length;i++)pinPositions[i]=pins[i].anchoredPosition;}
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
   if(motion==null||!EnsurePlayGroup())return;
   if(heroPins!=null){float t=Time.unscaledTime;float unit=((RectTransform)transform).rect.width/390f;for(int i=0;i<heroPins.Length;i++){
    if(!heroPins[i])continue;float wave=motion.ReducedMotion?0:Mathf.Sin(t*1.7f+i*.9f);
    heroPins[i].localRotation=Quaternion.Euler(0,0,wave*2.5f);
    heroPins[i].anchoredPosition=pinPositions[i]+Vector2.right*(wave*1.2f*unit);
   }}
   if(!fabric&&Artwork&&Artwork.TryGetComponent<Image>(out var image)){
    var shader=Resources.Load<Shader>("StartupReference/FestivalHome");
    if(shader){fabric=new Material(shader);image.material=fabric;}
   }
   if(fabric){fabric.SetFloat("_Clock",Time.unscaledTime);fabric.SetFloat("_Motion",motion.ReducedMotion?0:1);}
   if(PinPopSplash.Visible){waitingForSplash=true;titleStarted=-1;if(fabric)fabric.SetFloat("_TitleMotion",0);group.alpha=1;Play.localScale=Vector3.one;return;}
   if(titleStarted<0)titleStarted=Time.unscaledTime;
   if(fabric)fabric.SetFloat("_TitleMotion",motion.ReducedMotion?0:Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-titleStarted)/.6f)));
   if(waitingForSplash){waitingForSplash=false;started=Time.unscaledTime-.38f;}
   if(started<0)started=Time.unscaledTime;
   float age=Time.unscaledTime-started,p=motion.ReducedMotion?1:Mathf.Clamp01(age/.38f),ease=1-Mathf.Pow(1-p,3);
   group.alpha=ease;Play.localScale=Vector3.one*Mathf.Lerp(.94f,1,ease);
  }
  void OnDestroy(){if(fabric)Destroy(fabric);}
  void OnDisable(){if(Play)Play.localScale=Vector3.one;if(group)group.alpha=1;if(heroPins!=null)for(int i=0;i<heroPins.Length;i++)if(heroPins[i]){heroPins[i].localRotation=Quaternion.identity;heroPins[i].anchoredPosition=pinPositions[i];}}
 }
}
