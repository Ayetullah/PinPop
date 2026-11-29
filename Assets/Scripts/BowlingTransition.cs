using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 [RequireComponent(typeof(RectTransform),typeof(CanvasRenderer))]
 public sealed class BowlingTransition:MaskableGraphic {
  public const float Speed=.75f,Duration=1.4f/Speed,ExitDuration=.28f/Speed;
  CanvasGroup fade;RectTransform art,ball,logoP,logoNpop;Image subtitle;readonly RectTransform[] pins=new RectTransform[3];float started,scale;bool reduced,exiting;
  public float Progress=>Mathf.Clamp01((Time.unscaledTime-started)/Duration);
  protected override void OnEnable(){if(GetComponent<CanvasRenderer>()==null)gameObject.AddComponent<CanvasRenderer>();base.OnEnable();}
  public void Build(Font font){
   fade=gameObject.AddComponent<CanvasGroup>();raycastTarget=true;art=CrispUI.Rect("Transition composition",transform,0,0,600,1000);art.anchorMin=art.anchorMax=art.pivot=Vector2.one*.5f;art.anchoredPosition=Vector2.zero;
   logoP=Picture("Transition gold P",FestivalArt.Sprite("logo-p"),135,130,70,81);logoNpop=Picture("Transition gold NPOP",FestivalArt.Sprite("logo-npop"),247,130,225,80);
   subtitle=Picture("Transition pink subtitle",FestivalArt.Subtitle(),130,224,350,46).GetComponent<Image>();
   CrispUI.Text("Transition prompt",art,50,387,500,32,"Renkler hazır. Sıra sende.",18,Art.Hex("C7E7EC"),false);
   Picture("Transition polished table",FestivalArt.Sprite("transition-table"),50,500,500,185);
   for(int i=0;i<3;i++){pins[i]=Picture("Transition character "+i,i==0?FestivalArt.Sprite("pin"):Resources.Load<Sprite>("PinIcons/pin-"+(i==1?2:1)),0,0,84,130);pins[i].pivot=new Vector2(.5f,0);}
   ball=Picture("Transition bowling ball",FestivalArt.Sprite("transition-ball"),0,0,110,110);ball.pivot=Vector2.one*.5f;
   CrispUI.Text("Transition tip",art,60,794,480,34,"Çek, nişan al, yuvarla.",19,Art.Hex("FFF0D8"),false);
   Fit();
  }
  RectTransform Picture(string name,Sprite sprite,float x,float y,float w,float h){var r=CrispUI.Rect(name,art,x,y,w,h);var image=r.gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;return r;}
  void Fit(){if(art==null)return;scale=Mathf.Min(rectTransform.rect.width/600,rectTransform.rect.height/1000);art.localScale=Vector3.one*scale;}
  public void Show(int level,bool reduceMotion,float shownAt){started=shownAt;reduced=reduceMotion;exiting=false;gameObject.SetActive(true);transform.SetAsLastSibling();Apply();}
  public IEnumerator Finish(){exiting=true;for(float age=0;age<ExitDuration;age+=Time.unscaledDeltaTime){fade.alpha=1-Mathf.SmoothStep(0,1,age/ExitDuration);yield return null;}fade.alpha=0;}
  void Update(){Apply();}
  void Apply(){if(fade==null)return;Fit();float p=Progress;if(!exiting)fade.alpha=reduced?1:Mathf.SmoothStep(0,1,p/.10f);
   float t=reduced?1:p,hit=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.34f)/.3f)),flight=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.42f)/.34f));
   pins[0].anchoredPosition=new Vector2(Mathf.Lerp(210,223,flight)-Mathf.Sin(flight*Mathf.PI)*110,-Mathf.Lerp(620,210,flight)+Mathf.Sin(flight*Mathf.PI)*90);pins[0].localScale=Vector3.one*Mathf.Lerp(1,.55f,flight);pins[0].localRotation=Quaternion.Euler(0,0,Mathf.Sin(flight*Mathf.PI)*-15);
   for(int i=1;i<3;i++){float side=i==1?-1:1;pins[i].anchoredPosition=new Vector2(300+(i-1)*80+side*hit*70,-620+hit*12);pins[i].localRotation=Quaternion.Euler(0,0,-side*hit*62);}
   float travel=Mathf.Clamp01((t-.03f)/.75f),roll=Mathf.Lerp(travel,Mathf.SmoothStep(0,1,travel),.18f);ball.anchoredPosition=new Vector2(Mathf.Lerp(105,300,roll),-Mathf.Lerp(666,643,roll)+55);ball.localRotation=Quaternion.Euler(0,0,-roll*225);
   float titleMotion=reduced?0:Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.72f)/.2f)),clock=Time.unscaledTime;
   logoP.anchoredPosition=new Vector2(135,-130+Mathf.Sin(clock*2.5f)*2*titleMotion);
   logoNpop.anchoredPosition=new Vector2(247,-130+Mathf.Sin(clock*2.5f+.8f)*2*titleMotion);
   logoP.localRotation=Quaternion.Euler(0,0,Mathf.Sin(clock*2.1f)*.8f*titleMotion);
   logoNpop.localRotation=Quaternion.Euler(0,0,Mathf.Sin(clock*2.1f+.7f)*.7f*titleMotion);
   subtitle.rectTransform.anchoredPosition=new Vector2(130,-224+Mathf.Sin(clock*2.3f+1.4f)*1.7f*titleMotion);
   var color=Color.white;color.a=Mathf.SmoothStep(0,1,(t-.64f)/.16f);subtitle.color=color;
  }
  Vector2 Map(Vector2 p)=>rectTransform.rect.center+new Vector2(p.x-300,500-p.y)*scale;
  void Poly(VertexHelper v,Color c,params Vector2[] points){int first=v.currentVertCount;Vector2 center=Vector2.zero;foreach(var p in points)center+=p;center/=points.Length;v.AddVert(Map(center),c,Vector2.zero);foreach(var p in points)v.AddVert(Map(p),c,Vector2.zero);for(int i=0;i<points.Length;i++)v.AddTriangle(first,first+1+i,first+1+(i+1)%points.Length);}
  void Oval(VertexHelper v,float x,float y,float rx,float ry,Color c){var points=new Vector2[64];for(int i=0;i<points.Length;i++){float a=i*Mathf.PI*2/points.Length;points[i]=new Vector2(x+Mathf.Cos(a)*rx,y+Mathf.Sin(a)*ry);}Poly(v,c,points);}
  void Line(VertexHelper v,Vector2 a,Vector2 b,float width,Color c){var side=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;Poly(v,c,a+side,b+side,b-side,a-side);}
  protected override void OnPopulateMesh(VertexHelper v){v.Clear();var r=rectTransform.rect;v.AddVert(new Vector2(r.xMin,r.yMin),Art.Hex("0B2D51"),Vector2.zero);v.AddVert(new Vector2(r.xMin,r.yMax),Art.Hex("17527D"),Vector2.zero);v.AddVert(new Vector2(r.xMax,r.yMax),Art.Hex("17527D"),Vector2.zero);v.AddVert(new Vector2(r.xMax,r.yMin),Art.Hex("0B2D51"),Vector2.zero);v.AddTriangle(0,1,2);v.AddTriangle(0,2,3);
   Oval(v,545,170,135,160,new Color(.68f,.32f,.78f,.32f));Oval(v,75,845,135,155,new Color(.78f,.20f,.59f,.24f));Oval(v,300,579,258,215,new Color(0,.72f,.74f,.13f));
   Vector2 previous=new Vector2(-20,62);for(int i=0;i<=12;i++){float x=i*50,y=60+28*Mathf.Sin(i/12f*Mathf.PI);var next=new Vector2(x,y);Line(v,previous,next,2,Art.Hex("D5D2B7"));previous=next;if(i>0&&i<12)Poly(v,Art.Hex(i%3==0?"F25C9C":i%3==1?"1DE1E7":"FFD25C"),new Vector2(x-14,y+3),new Vector2(x+14,y+3),new Vector2(x,y+33));}
   Oval(v,300,691,230,23,new Color(0,0,0,.15f));
   for(int i=0;i<3;i++)Oval(v,276+i*24,867,4,4,Art.Hex(i==0?"EE548D":i==1?"F7CD76":"5DE0DB"));
  }
 }
}
