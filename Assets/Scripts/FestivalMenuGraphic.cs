using UnityEngine;
using UnityEngine.UI;

namespace PinPop {
 public sealed class FestivalMenuGraphic : MaskableGraphic {
  const float W=390f;
  IMotionPreference motion;
  float h, scale;
  internal void Configure(IMotionPreference preference){motion=preference;raycastTarget=false;}
  void Update(){if(motion!=null&&!motion.ReducedMotion)SetVerticesDirty();}
  Vector2 P(float x,float y)=>new Vector2(x*scale,-y*scale);
  void Poly(VertexHelper v,Color c,params Vector2[] points){
   int first=v.currentVertCount;
   for(int i=0;i<points.Length;i++)v.AddVert(P(points[i].x,points[i].y),c,Vector2.zero);
   for(int i=1;i<points.Length-1;i++)v.AddTriangle(first,first+i,first+i+1);
  }
  void Gradient(VertexHelper v,float top,float bottom,Color from,Color to){
   int first=v.currentVertCount;
   v.AddVert(P(0,top),from,Vector2.zero);v.AddVert(P(W,top),from,Vector2.zero);
   v.AddVert(P(W,bottom),to,Vector2.zero);v.AddVert(P(0,bottom),to,Vector2.zero);
   v.AddTriangle(first,first+1,first+2);v.AddTriangle(first,first+2,first+3);
  }
  protected override void OnPopulateMesh(VertexHelper v){
   v.Clear();
   var rect=rectTransform.rect;
   if(rect.width<=0||rect.height<=0)return;
   scale=rect.width/W;
   h=rect.height/scale;
   Gradient(v,0,h*.29f,Art.Hex("242039"),Art.Hex("362343"));
   Gradient(v,h*.29f,h*.53f,Art.Hex("362343"),Art.Hex("693A58"));
   Gradient(v,h*.53f,h*.69f,Art.Hex("693A58"),Art.Hex("845268"));
   Gradient(v,h*.69f,h*.86f,Art.Hex("845268"),Art.Hex("263647"));
   Gradient(v,h*.86f,h,Art.Hex("263647"),Art.Hex("1A293D"));
   float compactTitle=Mathf.Clamp01((844-h)/276f);
   float flagY=h*(.272f+.04f*compactTitle);
   const float segmentWidth=44, ropeHalfWidth=.7f;
   Color rope=Art.Hex("FFE4AF");
   for(int i=0;i<10;i++){
    float x=-4+i*segmentWidth;
    float leftY=flagY+18*Mathf.Sin((i+.5f)*Mathf.PI/10);
    float rightY=flagY+18*Mathf.Sin((i+1.5f)*Mathf.PI/10);
    var left=new Vector2(x+9,Mathf.Lerp(leftY,rightY,9/segmentWidth));
    var right=new Vector2(x+35,Mathf.Lerp(leftY,rightY,35/segmentWidth));
    float phase=(motion!=null&&!motion.ReducedMotion?Time.unscaledTime*2.1f:0)+i*.65f;
    float flutter=Mathf.Sin(phase)*3.8f;
    Poly(v,i%3==0?Art.Hex("F48AA8"):i%3==1?Art.Hex("FFD46E"):Art.Hex("7FD2CD"),
     left,right,new Vector2(x+20+flutter,(left.y+right.y)*.5f+22+Mathf.Cos(phase*.8f)*1.3f));
    Poly(v,rope,new Vector2(x,leftY-ropeHalfWidth),new Vector2(x+segmentWidth,rightY-ropeHalfWidth),
     new Vector2(x+segmentWidth,rightY+ropeHalfWidth),new Vector2(x,leftY+ropeHalfWidth));
   }
  }
 }
}
