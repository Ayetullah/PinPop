using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PinPop {
 [RequireComponent(typeof(RectTransform),typeof(CanvasRenderer))]
 public sealed class BowlingTransition:MaskableGraphic {
  public const float Speed=.75f,Duration=1.12f,ExitDuration=.24f;
  public const float CoverDuration=Duration*.13f;
  CanvasGroup fade;
  CanvasGroup loading;
  RectTransform art,progressFill;
  SplashStrike strike;
  FestivalCartTransition cart;
  float started;
  bool reduced,exiting,useCart;
  public float Progress=>Mathf.Clamp01((Time.unscaledTime-started)/(useCart?FestivalCartTransition.Duration:Duration));

  public void Build(Font font){
   fade=gameObject.AddComponent<CanvasGroup>();
   raycastTarget=true;
   art=CrispUI.Rect("Transition composition",transform,0,0,SplashStrike.Width,SplashStrike.Height);
   art.anchorMin=art.anchorMax=art.pivot=Vector2.one*.5f;
   art.anchoredPosition=Vector2.zero;
   strike=new SplashStrike(art,ballBecomesLetter:true);
   strike.FillBackdrop(transform,0);
   loading=CrispUI.Rect("Transition loading artwork",art,0,0,SplashStrike.Width,SplashStrike.Height).gameObject.AddComponent<CanvasGroup>();
   var prompt=CrispUI.Text("Transition prompt",loading.transform,75,666,240,20,"READY TO ROLL",12,Art.Hex("F8DDA7"),false);
   prompt.font=font;
   var track=CrispUI.Panel("Transition progress track",loading.transform,97.5f,694,195,7,Art.Hex("4B304E"),4);
   progressFill=CrispUI.Panel("Transition progress fill",track.transform,0,0,1,7,Art.Hex("FFD386"),4).rectTransform;
   cart=FestivalCartTransition.Create(transform);
   Fit();
  }

  void Fit(){
   var bounds=rectTransform.rect;
   float scale=Mathf.Min(bounds.width/SplashStrike.Width,bounds.height/SplashStrike.Height);
   art.localScale=new Vector3(scale,scale,1);
  }

  public void Show(bool reduceMotion,float shownAt,bool cartEntry){
   started=shownAt;reduced=reduceMotion;useCart=cartEntry;exiting=false;
   art.gameObject.SetActive(!useCart);
   cart.gameObject.SetActive(useCart);
   loading.alpha=strike.Artwork.alpha=1;
   gameObject.SetActive(true);transform.SetAsLastSibling();Apply();
  }

  public IEnumerator Finish(){
   exiting=true;
   float clearArtwork=useCart?0:.10f;
   fade.alpha=1;
   for(float age=0;age<ExitDuration;age+=Mathf.Min(Time.unscaledDeltaTime,.05f)){
    if(clearArtwork>0){
     float graphics=1-Mathf.SmoothStep(0,1,age/clearArtwork);
     loading.alpha=strike.Artwork.alpha=graphics;
    }
    fade.alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(clearArtwork,ExitDuration,age));
    yield return null;
   }
   loading.alpha=strike.Artwork.alpha=fade.alpha=0;
  }

  void Update(){Apply();}
  void Apply(){
   if(fade==null)return;
   float p=Progress;
   if(!exiting)fade.alpha=reduced?1:Mathf.SmoothStep(0,1,(Time.unscaledTime-started)/CoverDuration);
   if(useCart){
    cart.Sample(reduced?1:p,rectTransform.rect);
    return;
   }
   Fit();
   progressFill.sizeDelta=new Vector2(195*p,7);
   strike.Sample((reduced?1:p)*SplashStrike.Duration,!reduced);
  }

  protected override void OnPopulateMesh(VertexHelper v){
   v.Clear();
   var r=rectTransform.rect;
   var low=FestivalArt.DuskPlum;
   var high=FestivalArt.NightPurple;
   v.AddVert(new Vector2(r.xMin,r.yMin),low,Vector2.zero);
   v.AddVert(new Vector2(r.xMin,r.yMax),high,Vector2.zero);
   v.AddVert(new Vector2(r.xMax,r.yMax),high,Vector2.zero);
   v.AddVert(new Vector2(r.xMax,r.yMin),low,Vector2.zero);
   v.AddTriangle(0,1,2);
   v.AddTriangle(0,2,3);
  }
 }
}
