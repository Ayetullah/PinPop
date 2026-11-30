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
  public const float Duration=.62f;
  public bool Busy {get;private set;}
  public float Progress {get;private set;}
  GameObject overlay;FestivalWipe wipe;RectTransform ball;PinPopGame game;
  void Build(){
   overlay=new GameObject("Festival navigation overlay",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));overlay.layer=5;overlay.transform.SetParent(transform,false);var canvas=overlay.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=game.Hud.UICamera;canvas.planeDistance=.5f;canvas.sortingOrder=200;
   var rect=CrispUI.Rect("Festival navigation blocker",overlay.transform,0,0,1,1);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;rect.gameObject.AddComponent<RectMask2D>();wipe=rect.gameObject.AddComponent<FestivalWipe>();wipe.raycastTarget=true;
   ball=CrispUI.Rect("Festival navigation ball",rect,0,0,74,74);ball.pivot=Vector2.one*.5f;var image=ball.gameObject.AddComponent<Image>();image.sprite=FestivalArt.Sprite("transition-ball");image.preserveAspect=true;image.raycastTarget=false;
  }
  public bool Run(PinPopGame owner,Action action,bool quiet=false){if(Busy||owner.Transitioning||PinPopSplash.Visible)return false;if(owner.ReducedMotion){action();return true;}game=owner;if(overlay==null)Build();wipe.Quiet=quiet;ball.gameObject.SetActive(!quiet);Busy=true;Progress=0;game.CancelPull();float priorTimeScale=Time.timeScale;Time.timeScale=0;overlay.SetActive(true);StartCoroutine(Animate(action,priorTimeScale,quiet?.30f:Duration));return true;}
  IEnumerator Animate(Action action,float priorTimeScale,float duration){
   bool changed=false;try{
    float age=0,coveredAt=duration*.48f;
    while(age<duration){
     Progress=Mathf.Clamp01(age/duration);
     Apply();
     if(!changed&&age>=coveredAt){changed=true;ChangeScreen(action,priorTimeScale);}
     yield return null;
     // A slow frame must not jump past the opaque handoff and expose the scene change.
     float next=age+Mathf.Min(Time.unscaledDeltaTime,duration*.14f);
     age=changed?next:Mathf.Min(next,coveredAt);
    }
    if(!changed){changed=true;ChangeScreen(action,priorTimeScale);}
   }finally{if(!changed)RestoreTimeScale(priorTimeScale);Progress=1;if(overlay!=null)overlay.SetActive(false);Busy=false;EventSystemClear();}
  }
  void RestoreTimeScale(float priorTimeScale){if(!game.Finished&&!game.TrayOverflow)Time.timeScale=priorTimeScale;}
  void ChangeScreen(Action action,float priorTimeScale){RestoreTimeScale(priorTimeScale);action();}
  void Apply(){wipe.Progress=Progress;wipe.SetVerticesDirty();float width=wipe.rectTransform.rect.width,height=wipe.rectTransform.rect.height,unit=Mathf.Min(width/390,height/600);ball.sizeDelta=Vector2.one*74*unit;ball.anchoredPosition=new Vector2(Mathf.Lerp(-80*unit,width+80*unit,Progress),-height*.5f+Mathf.Sin(Progress*Mathf.PI)*18*unit);ball.localRotation=Quaternion.Euler(0,0,-540*Progress);}
  static void EventSystemClear(){UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);}
 }
 public sealed class FestivalWipe:MaskableGraphic {
  static readonly Color GoldRim=Art.Hex("F5C368");
  public float Progress;
  public bool Quiet;
  void Disc(VertexHelper v,float x,float y,float radius,Color center,Color edge){
   int first=v.currentVertCount;
   v.AddVert(new Vector2(x,-y),center,Vector2.zero);
   for(int i=0;i<=80;i++){
    float a=i*Mathf.PI*2/80;
    v.AddVert(new Vector2(x+Mathf.Cos(a)*radius,-y+Mathf.Sin(a)*radius),edge,Vector2.zero);
    if(i>0)v.AddTriangle(first,first+i,first+i+1);
   }
  }
  protected override void OnPopulateMesh(VertexHelper v){v.Clear();float width=rectTransform.rect.width,height=rectTransform.rect.height,p=Progress,diagonal=Mathf.Sqrt(width*width+height*height),radius=p<.48f?diagonal*Mathf.SmoothStep(0,1,p/.44f):diagonal*(1-Mathf.SmoothStep(0,1,(p-.56f)/.44f));float center=Mathf.Lerp(0,width,Mathf.SmoothStep(0,1,(p-.44f)/.12f)),unit=width/390;
   if(Quiet){var tint=FestivalArt.NightShade(Mathf.SmoothStep(0,1,Mathf.Min(p/.44f,(1-p)/.44f)));var r=rectTransform.rect;v.AddVert(new Vector2(r.xMin,r.yMin),tint,Vector2.zero);v.AddVert(new Vector2(r.xMin,r.yMax),tint,Vector2.zero);v.AddVert(new Vector2(r.xMax,r.yMax),tint,Vector2.zero);v.AddVert(new Vector2(r.xMax,r.yMin),tint,Vector2.zero);v.AddTriangle(0,1,2);v.AddTriangle(0,2,3);return;}
   if(radius<=0)return;
   Disc(v,center,height*.5f,radius+2*unit,GoldRim,GoldRim);
   Disc(v,center,height*.5f,radius,FestivalArt.DuskPlum,FestivalArt.NightPurple);
  }
 }
}
