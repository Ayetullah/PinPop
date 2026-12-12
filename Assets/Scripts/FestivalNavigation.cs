using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 public static class FestivalArt {
  internal static readonly Color NightPurple=Art.Hex(PinPopSplash.LaunchBackgroundHex);
  internal static readonly Color DuskPlum=Art.Hex("42294D");
  internal static Color NightShade(float opacity){
   var shade=NightPurple;
   shade.a=opacity;
   return shade;
  }
  static readonly System.Collections.Generic.Dictionary<string,Sprite> sprites=new System.Collections.Generic.Dictionary<string,Sprite>();
  public static Sprite Subtitle(){const string key="subtitle-crop";if(sprites.TryGetValue(key,out var sprite))return sprite;var texture=Resources.Load<Texture2D>("StartupReference/subtitle-en");return sprites[key]=UnityEngine.Sprite.Create(texture,new Rect(0,texture.height*.2845304f,texture.width,texture.height*.390884f),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);}
  public static Sprite Sprite(string name){if(sprites.TryGetValue(name,out var cached))return cached;var asset=Resources.Load<Sprite>("StartupReference/"+name);if(asset!=null)return sprites[name]=asset;var texture=Resources.Load<Texture2D>("StartupReference/"+name);if(texture==null)throw new InvalidOperationException("Missing festival artwork: "+name);return sprites[name]=UnityEngine.Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);}
 }
 public sealed class FestivalNavigation:MonoBehaviour {
  public const float Duration=.30f;
  public bool Busy {get;private set;}
  public float Progress {get;private set;}
  GameObject overlay;
  Image fade;
  IFestivalNavigationSession game;

  void Build(Camera camera){
   overlay=new GameObject("Festival navigation overlay",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
   overlay.layer=5;
   overlay.transform.SetParent(transform,false);
   var canvas=overlay.GetComponent<Canvas>();
   canvas.renderMode=RenderMode.ScreenSpaceCamera;
   canvas.worldCamera=camera;
   canvas.planeDistance=.5f;
   canvas.sortingOrder=200;
   var rect=CrispUI.Rect("Festival navigation blocker",overlay.transform,0,0,1,1);
   rect.anchorMin=Vector2.zero;
   rect.anchorMax=Vector2.one;
   rect.offsetMin=rect.offsetMax=Vector2.zero;
   fade=rect.gameObject.AddComponent<Image>();
   fade.raycastTarget=true;
  }

  internal bool Run(IFestivalNavigationSession owner,Camera camera,Action action){
   if(Busy||owner.Transitioning||PinPopSplash.Visible)return false;
   if(owner.ReducedMotion){action();return true;}
   game=owner;
   if(overlay==null)Build(camera);
   Busy=true;
   Progress=0;
   game.CancelPull();
   float priorTimeScale=Time.timeScale;
   Time.timeScale=0;
   overlay.SetActive(true);
   StartCoroutine(Animate(action,priorTimeScale));
   return true;
  }

  IEnumerator Animate(Action action,float priorTimeScale){
   bool changed=false;
   try{
    float age=0,coveredAt=Duration*.48f;
    while(age<Duration){
     Progress=Mathf.Clamp01(age/Duration);
     float coverage=Mathf.Min(Progress,1-Progress)/.44f;
     fade.color=FestivalArt.NightShade(Mathf.SmoothStep(0,1,coverage));
     if(!changed&&age>=coveredAt){
      changed=true;
      RestoreTimeScale(priorTimeScale);
      action();
     }
     yield return null;
     // Keep the opaque handoff visible even on a slow frame.
     float next=age+Mathf.Min(Time.unscaledDeltaTime,Duration*.14f);
     age=changed?next:Mathf.Min(next,coveredAt);
    }
   }finally{
    if(!changed)RestoreTimeScale(priorTimeScale);
    Progress=1;
    if(overlay!=null)overlay.SetActive(false);
    Busy=false;
    UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
   }
  }

  void RestoreTimeScale(float priorTimeScale){if(!game.Finished&&!game.TrayOverflow)Time.timeScale=priorTimeScale;}
 }
}
