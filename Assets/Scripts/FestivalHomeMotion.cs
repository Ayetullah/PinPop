using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 public sealed class FestivalHomeMotion:MonoBehaviour {
  public RectTransform Play;
  IMotionPreference motion;
  float started=-1;
  bool waitingForSplash;
  CanvasGroup group;
  RectTransform boundPlay;
  public void Configure(IMotionPreference preference,RectTransform play){
   motion=preference;Play=play;started=-1;EnsurePlayGroup();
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
   if(PinPopSplash.Visible){waitingForSplash=true;group.alpha=1;Play.localScale=Vector3.one;return;}
   if(waitingForSplash){waitingForSplash=false;started=Time.unscaledTime-.38f;}
   if(started<0)started=Time.unscaledTime;
   float age=Time.unscaledTime-started,p=motion.ReducedMotion?1:Mathf.Clamp01(age/.38f),ease=1-Mathf.Pow(1-p,3);
   group.alpha=ease;Play.localScale=Vector3.one*Mathf.Lerp(.94f,1,ease);
  }
  void OnDisable(){if(Play)Play.localScale=Vector3.one;if(group)group.alpha=1;}
 }
}
