using UnityEngine;
using UnityEngine.UI;

namespace PinPop {
 public sealed class SplashStrike {
  public const float Width=390,Height=844,Duration=1.90f;
  public const float PinLanding=1.30f,BallLanding=1.50f;
  const float Impact=.60f,PinLift=.754f,BallLift=.80f;
  const float StageWidth=Width*.82f,StageHeight=Height*.27f;
  const float PinWidth=StageWidth*.11f,PinHeight=StageHeight*.38f,PinPivot=.09f;
  static readonly Vector2 LeftPin=StagePoint(.38f,.24f+.38f*(1-PinPivot));
  static readonly Vector2 PinStart=StagePoint(.50f,.27f+.38f*.5f);
  static readonly Vector2 RightPin=StagePoint(.62f,.24f+.38f*(1-PinPivot));
  public static readonly Vector2 BallRest=StagePoint(.77f,.55f);
  public static readonly Vector2 PinSlot=new Vector2(100.425f,-197.41f),BallSlot=new Vector2(275.925f,-197.41f);
  static readonly Vector2 PinEndSize=new Vector2(47.80f,63.73f);
  internal static readonly Vector2 OpeningP=new Vector2(62,-197.41f),OpeningI=new Vector2(109,-197.41f),OpeningNpop=new Vector2(240,-197.41f);
  internal static readonly Vector2 OpeningPSize=new Vector2(68.25f,74.10f),OpeningISize=new Vector2(55,73.33f),OpeningNpopSize=new Vector2(226,80);
  const float BallEndSize=Width*.15f;
  readonly RectTransform teal,purple,logoPin,ball;
  readonly SplashBuntingGraphic bunting;
  readonly bool ballBecomesLetter;
  public readonly CanvasGroup Artwork;
  public readonly CanvasGroup SceneArtwork,Title;
  public readonly RectTransform Backdrop,FirstLetter;
  readonly CrispIcon[] stars=new CrispIcon[3];
  readonly CrispIcon flash;

  public void FillBackdrop(Transform parent,int siblingIndex){
   Backdrop.SetParent(parent,false);
   Backdrop.SetSiblingIndex(siblingIndex);
   Backdrop.anchorMin=Vector2.zero;
   Backdrop.anchorMax=Vector2.one;
   Backdrop.offsetMin=Backdrop.offsetMax=Vector2.zero;
  }

  public SplashStrike(RectTransform frame,bool ballBecomesLetter){
   this.ballBecomesLetter=ballBecomesLetter;
   int layer=frame.gameObject.layer;
   var backdrop=CrispUI.Rect("Splash gradient and bunting",frame,0,0,Width,Height).gameObject.AddComponent<SplashBackdropGraphic>();
   Backdrop=backdrop.rectTransform;
   backdrop.raycastTarget=false;
   backdrop.gameObject.layer=layer;
   frame=CrispUI.Rect("Moving bowling artwork",frame,0,0,Width,Height);
   Artwork=frame.gameObject.AddComponent<CanvasGroup>();
   var scene=CrispUI.Rect("Splash bowling scene",frame,0,0,Width,Height);
   SceneArtwork=scene.gameObject.AddComponent<CanvasGroup>();
   bunting=CrispUI.Rect("Splash bunting flags",scene,0,0,Width,Height).gameObject.AddComponent<SplashBuntingGraphic>();
   bunting.raycastTarget=false;
   var title=CrispUI.Rect("Splash wordmark",frame,0,0,Width,Height);
   Title=title.gameObject.AddComponent<CanvasGroup>();
   var first=ballBecomesLetter?new Vector2(50.70f,-197.41f):OpeningP;
   FirstLetter=Picture(title,"Splash first gold P","logo-p",first.x,first.y,OpeningPSize.x,OpeningPSize.y);
   if(ballBecomesLetter){
    var n=CrispUI.Rect("Splash gold N",title,0,0,62.4f,74.1f);
    n.pivot=Vector2.one*.5f;n.anchoredPosition=new Vector2(147.225f,-197.41f);
    var nArt=n.gameObject.AddComponent<RawImage>();
    nArt.texture=FestivalArt.Sprite("logo-npop").texture;
    nArt.uvRect=new Rect(0,0,1/3.54f,1);
    nArt.raycastTarget=false;
    Picture(title,"Splash middle gold P","logo-p",212.55f,-197.41f,68.25f,74.10f);
    Picture(title,"Splash final gold P","logo-p",339.30f,-197.41f,68.25f,74.10f);
   }else Picture(title,"Splash gold NPOP","logo-npop",OpeningNpop.x,OpeningNpop.y,OpeningNpopSize.x,OpeningNpopSize.y);
   CrispUI.Text("Splash subtitle",title,55,239,280,23,"BOWLING FESTIVAL",16,Art.Hex("FFF2D7"));
   for(int i=0;i<3;i++)
    stars[i]=CrispUI.Icon("Splash sparkle "+i,title,155+i*32,263,15,15,CrispIcon.Kind.Sparkle,Art.Hex("FFD78B"));

   Vector2 table=StagePoint(.5f,.5f);
   Picture(scene,"Splash bowling table","transition-table",table.x,table.y,StageWidth*.93f,StageHeight*.85f);
   teal=Pin(scene,"Splash cyan pin","menu-pin-cyan",LeftPin);
   purple=Pin(scene,"Splash purple pin","menu-pin-purple",RightPin);
   logoPin=Picture(frame,"Splash logo pin","menu-pin-pink",PinStart.x,PinStart.y,PinWidth,PinHeight);
   AddPinShadow(logoPin);
   ball=Picture(scene,"Splash bowling ball","transition-ball",0,0,StageWidth*.16f,StageWidth*.16f);
   flash=CrispUI.Icon("Splash impact",scene,0,0,39,39,CrispIcon.Kind.Sparkle,Art.Hex("FFF0A8"));
   flash.rectTransform.pivot=Vector2.one*.5f;
   flash.rectTransform.anchoredPosition=new Vector2(192,-517);
   foreach(var child in frame.GetComponentsInChildren<Transform>(true))child.gameObject.layer=layer;
  }

  public void HoldWordmarkForMenu(){
   logoPin.SetParent(Title.transform,false);
   Title.ignoreParentGroups=true;
  }

  static Vector2 StagePoint(float x,float y)=>new Vector2(Width*.09f+StageWidth*x,-Height*.46f-StageHeight*y);

  static RectTransform Pin(RectTransform parent,string name,string asset,Vector2 position){
   var pivot=CrispUI.Rect(name,parent,0,0,PinWidth,PinHeight);
   pivot.pivot=new Vector2(.5f,PinPivot);
   pivot.anchoredPosition=position;
   // The image is centered in its box. The lower pivot applies only to the tumble.
   var art=Picture(pivot,"Centered pin art",asset,PinWidth*.5f,-PinHeight*.5f,PinWidth,PinHeight);
   AddPinShadow(art);
   return pivot;
  }

  static void AddPinShadow(RectTransform art){
   var shadow=art.gameObject.AddComponent<Shadow>();
   shadow.effectDistance=new Vector2(2,-4);
   shadow.effectColor=new Color32(84,43,53,52);
  }

  internal static RectTransform Picture(RectTransform parent,string name,string asset,float x,float y,float width,float height){
   var rect=CrispUI.Rect(name,parent,0,0,width,height);
   rect.pivot=Vector2.one*.5f;
   rect.anchoredPosition=new Vector2(x,y);
   var image=rect.gameObject.AddComponent<Image>();
   image.sprite=FestivalArt.Sprite(asset);
   image.preserveAspect=true;
   image.raycastTarget=false;
   return rect;
  }

  public void Sample(float time,bool animateFlags=true){
   SampleAction(time);
   bunting.Sample(animateFlags?time:0);
  }

  internal void SampleAmbient(float time){
   if(SceneArtwork.alpha>0)bunting.Sample(time);
   float waiting=Mathf.Max(0,time-Duration);
   if(waiting<=0)return;
   float intensity=Mathf.SmoothStep(0,.22f,waiting/.35f);
   for(int i=0;i<stars.Length;i++){
    float pulse=intensity*(.5f+.5f*Mathf.Sin(waiting*4.4f+i*.85f));
    SampleSparkle(stars[i],pulse);
   }
  }

  internal void SampleAction(float time){
   Vector2 contact=StagePoint(.49f,.61f),lift=StagePoint(.57f,.57f);
   float approach=Mathf.Pow(Mathf.InverseLerp(0,Impact,time),1.35f);
   float deflect=EaseOut(time,Impact,BallLift);
   float arc=1-Mathf.Pow(1-Mathf.InverseLerp(BallLift,BallLanding,time),1.4f);
   float ballWidth=StageWidth*.16f;
   if(time<Impact)SetPose(ball,Vector2.Lerp(StagePoint(.14f,.77f),contact,approach),
    Vector2.one*ballWidth*Mathf.Lerp(1.05f,.80f,approach),Mathf.Lerp(40,-270,approach));
   else if(time<BallLift)SetPose(ball,Vector2.Lerp(contact,lift,deflect),
    Vector2.one*ballWidth*Mathf.Lerp(.80f,.82f,deflect),Mathf.Lerp(-270,-365,deflect));
   else if(ballBecomesLetter)SetPose(ball,Bezier(lift,lift+new Vector2(Width*.34f,Height*.11f),
    BallSlot+new Vector2(Width*.18f,-Height*.13f),BallSlot,arc),
    Vector2.one*Mathf.Lerp(ballWidth*.82f,BallEndSize,arc),Mathf.Lerp(-365,-720,arc));
   else{
    float roll=EaseOut(time,BallLift,BallLanding);
    SetPose(ball,Vector2.Lerp(lift,BallRest,roll),Vector2.one*ballWidth*Mathf.Lerp(.82f,.76f,roll),Mathf.Lerp(-365,-560,roll));
   }

   Tip(teal,LeftPin,-1,time-Impact-.025f);
   Tip(purple,RightPin,1,time-Impact-.085f);

   var pinSize=new Vector2(PinWidth,PinHeight);
   var recoil=PinStart+new Vector2(-Width*.045f,PinHeight*.12f);
   if(time<PinLift){
    float hit=EaseOut(time,Impact,PinLift);
    SetPose(logoPin,Vector2.Lerp(PinStart,recoil,hit),pinSize,34*hit);
   }else{
    float rise=EaseOut(time,PinLift,PinLanding);
    Vector2 slot=ballBecomesLetter?PinSlot:OpeningI;
    var point=Bezier(recoil,recoil+new Vector2(-82,110),slot+new Vector2(-50,-68),slot,rise);
    SetPose(logoPin,point,Vector2.Lerp(pinSize,ballBecomesLetter?PinEndSize:OpeningISize,rise),Mathf.Lerp(34,0,rise));
   }

   float shine=Mathf.InverseLerp(BallLanding,BallLanding+.32f,time);
   float pulse=Mathf.Sin(Mathf.PI*shine);
   foreach(var star in stars)SampleSparkle(star,pulse);

   float burst=Mathf.Clamp01((time-Impact)/.30f);
   var tint=Art.Hex("FFF0A8");
   tint.a=Mathf.Sin(Mathf.PI*burst);
   flash.color=tint;
   flash.rectTransform.localScale=Vector3.one*Mathf.Lerp(.35f,1.75f,burst);
  }

  static void SampleSparkle(CrispIcon star,float pulse){
   star.color=Color.Lerp(Art.Hex("FFD78B"),Art.Hex("FFF5CA"),pulse);
   star.rectTransform.localScale=Vector3.one*(1+.16f*pulse);
  }

  static void Tip(RectTransform pin,Vector2 foot,int direction,float age){
   float fall=Mathf.Clamp01(age/.49f);
   fall=fall*(2-fall);
   float slide=Mathf.InverseLerp(.36f,.72f,fall);
   float finish=Mathf.InverseLerp(.72f,1,fall);
   pin.anchoredPosition=foot+new Vector2(direction*PinWidth*(.70f*slide+.22f*finish),-PinHeight*(.15f*slide+.08f*finish));
   float angle=44*Mathf.Clamp01(fall/.36f)+39*slide+4*finish;
   pin.localRotation=Quaternion.Euler(0,0,-direction*angle);
  }
  static void SetPose(RectTransform item,Vector2 position,Vector2 size,float angle){
   item.anchoredPosition=position;item.sizeDelta=size;item.localRotation=Quaternion.Euler(0,0,angle);
  }
  static float EaseOut(float time,float from,float to){
   float rest=1-Mathf.InverseLerp(from,to,time);
   return 1-rest*rest;
  }
  static Vector2 Bezier(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float t){
   float s=1-t;
   return a*(s*s*s)+b*(3*s*s*t)+c*(3*s*t*t)+d*(t*t*t);
  }
 }

 public sealed class SplashBackdropGraphic:MaskableGraphic {
  protected override void OnPopulateMesh(VertexHelper mesh){
   mesh.Clear();
   var rect=rectTransform.rect;
   var top=FestivalArt.NightPurple;var middle=FestivalArt.DuskPlum;var bottom=Art.Hex("613958");
   var glow=Art.Hex("603455");var stage=Art.Hex("ECB77E");
   const int columns=18,rows=36;
   for(int y=0;y<=rows;y++)for(int x=0;x<=columns;x++){
    float u=x/(float)columns,v=y/(float)rows;
    Color tint=v<.56f?Color.Lerp(top,middle,v/.56f):Color.Lerp(middle,bottom,(v-.56f)/.44f);
    float distance=new Vector2((u-.5f)/.59f,(v-.48f)/.57f).magnitude;
    tint=Color.Lerp(tint,glow,.76f*Mathf.Clamp01(1-distance));
    float floor=new Vector2((u-.5f)/.43f,(v-.595f)/.16f).magnitude;
    tint=Color.Lerp(tint,stage,.26f*Mathf.Clamp01(1-floor));
    mesh.AddVert(new Vector2(Mathf.Lerp(rect.xMin,rect.xMax,u),Mathf.Lerp(rect.yMax,rect.yMin,v)),tint,Vector2.zero);
    if(x>=columns||y>=rows)continue;
    int i=y*(columns+1)+x;
    mesh.AddTriangle(i,i+columns+1,i+1);
    mesh.AddTriangle(i+1,i+columns+1,i+columns+2);
   }
  }
 }

 public sealed class SplashBuntingGraphic:MaskableGraphic {
  static readonly Color32 Rope=Art.Hex("E6BB86");
  static readonly Color32[] Flags={Art.Hex("DD7A9C"),Art.Hex("EFC381"),Art.Hex("78C3BC")};
  const int FlagCount=11;
  float time;

  public void Sample(float seconds){
   if(Mathf.Approximately(time,seconds))return;
   time=seconds;
   SetVerticesDirty();
  }

  protected override void OnPopulateMesh(VertexHelper mesh){
   mesh.Clear();
   var rect=rectTransform.rect;
   float step=rect.width/FlagCount;
   float leftY=rect.yMax-318;
   float rightY=leftY+14;
   mesh.AddVert(new Vector2(rect.xMin,leftY),Rope,Vector2.zero);
   mesh.AddVert(new Vector2(rect.xMin,leftY-2),Rope,Vector2.zero);
   mesh.AddVert(new Vector2(rect.xMax,rightY-2),Rope,Vector2.zero);
   mesh.AddVert(new Vector2(rect.xMax,rightY),Rope,Vector2.zero);
   mesh.AddTriangle(0,1,2);mesh.AddTriangle(0,2,3);
   float strength=Mathf.SmoothStep(0,1,time/.20f);
   for(int i=0;i<FlagCount;i++){
    float x=rect.xMin+step*(i+.5f);
    float y=Mathf.Lerp(leftY,rightY,(i+.5f)/FlagCount)-2;
    float phase=time*5.6f-i*.52f;
    var left=new Vector2(x-11.7f,y-.4f);
    var right=new Vector2(x+11.7f,y+.4f);
    var restTip=new Vector2(x-1,y-19);
    var tip=restTip+strength*new Vector2(7.2f*Mathf.Sin(phase),5.0f*Mathf.Cos(phase));
    var bend=strength*new Vector2(2.0f*Mathf.Sin(phase+.65f),1.65f*Mathf.Cos(phase+.65f));
    var leftFold=Vector2.Lerp(left,restTip,.55f)+bend;
    var rightFold=Vector2.Lerp(right,restTip,.55f)+bend;
    Color32 tint=Flags[i%Flags.Length];
    int flag=mesh.currentVertCount;
    mesh.AddVert(left,tint,Vector2.zero);
    mesh.AddVert(right,tint,Vector2.zero);
    mesh.AddVert(leftFold,tint,Vector2.zero);
    mesh.AddVert(rightFold,tint,Vector2.zero);
    mesh.AddVert(tip,tint,Vector2.zero);
    mesh.AddTriangle(flag,flag+2,flag+1);
    mesh.AddTriangle(flag+1,flag+2,flag+3);
    mesh.AddTriangle(flag+2,flag+4,flag+3);
   }
  }
 }
}
