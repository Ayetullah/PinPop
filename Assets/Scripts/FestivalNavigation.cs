using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 public static class FestivalArt {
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
  public bool Run(PinPopGame owner,Action action){if(Busy||owner.Transitioning||PinPopSplash.Visible)return false;if(owner.ReducedMotion){action();return true;}game=owner;if(overlay==null)Build();Busy=true;Progress=0;game.CancelPull();Time.timeScale=0;overlay.SetActive(true);StartCoroutine(Animate(action));return true;}
  IEnumerator Animate(Action action){
   bool changed=false;try{
    for(float age=0;age<Duration;age+=Time.unscaledDeltaTime){Progress=Mathf.Clamp01(age/Duration);Apply();if(!changed&&Progress>=.48f){changed=true;action();}yield return null;}
    if(!changed)action();
   }finally{Progress=1;if(overlay!=null)overlay.SetActive(false);Busy=false;EventSystemClear();}
  }
  void Apply(){wipe.Progress=Progress;wipe.SetVerticesDirty();float width=wipe.rectTransform.rect.width,height=wipe.rectTransform.rect.height,unit=Mathf.Min(width/390,height/600);ball.sizeDelta=Vector2.one*74*unit;ball.anchoredPosition=new Vector2(Mathf.Lerp(-80*unit,width+80*unit,Progress),-height*.5f+Mathf.Sin(Progress*Mathf.PI)*18*unit);ball.localRotation=Quaternion.Euler(0,0,-540*Progress);}
  static void EventSystemClear(){UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);}
 }
 public sealed class FestivalWipe:MaskableGraphic {
  public float Progress;
  void Disc(VertexHelper v,float x,float y,float radius,Color c){if(radius<=0)return;int first=v.currentVertCount;v.AddVert(new Vector2(x,-y),c,Vector2.zero);for(int i=0;i<=80;i++){float a=i*Mathf.PI*2/80;v.AddVert(new Vector2(x+Mathf.Cos(a)*radius,-y+Mathf.Sin(a)*radius),c,Vector2.zero);if(i>0)v.AddTriangle(first,first+i,first+i+1);}}
  protected override void OnPopulateMesh(VertexHelper v){v.Clear();float width=rectTransform.rect.width,height=rectTransform.rect.height,p=Progress,diagonal=Mathf.Sqrt(width*width+height*height),radius=p<.48f?diagonal*Mathf.SmoothStep(0,1,p/.44f):diagonal*(1-Mathf.SmoothStep(0,1,(p-.56f)/.44f));float center=Mathf.Lerp(0,width,Mathf.SmoothStep(0,1,(p-.44f)/.12f)),unit=width/390;
   Disc(v,center,height*.5f,radius+3*unit,Art.Hex("F5C368"));Disc(v,center,height*.5f,radius+1.5f*unit,Art.Hex("ED548B"));Disc(v,center,height*.5f,radius,Art.Hex("103D63"));
  }
 }
}
