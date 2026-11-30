using UnityEngine;
using UnityEngine.UI;

namespace PinPop {
 // The menu artwork is drawn at the device's native UI resolution so its edges stay sharp.
 public sealed class FestivalMenuGraphic : MaskableGraphic {
  public enum Layer { Landscape, Booth, Roof }
  public Layer Part;
  const float W=390f;
  float h, sx, sy;
  void Update(){if(Part==Layer.Landscape)SetVerticesDirty();}
  Vector2 P(float x,float y)=>new Vector2(x*sx,-y*sy);
  void Poly(VertexHelper v,Color c,params Vector2[] points){
   int first=v.currentVertCount;
   for(int i=0;i<points.Length;i++)v.AddVert(P(points[i].x,points[i].y),c,Vector2.zero);
   for(int i=1;i<points.Length-1;i++)v.AddTriangle(first,first+i,first+i+1);
  }
  void Quad(VertexHelper v,Color c,float x,float y,float w,float height)=>Poly(v,c,new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+height),new Vector2(x,y+height));
  void GradientQuad(VertexHelper v,float x,float y,float w,float height,Color top,Color bottom){
   int first=v.currentVertCount;v.AddVert(P(x,y),top,Vector2.zero);v.AddVert(P(x+w,y),top,Vector2.zero);
   v.AddVert(P(x+w,y+height),bottom,Vector2.zero);v.AddVert(P(x,y+height),bottom,Vector2.zero);
   v.AddTriangle(first,first+1,first+2);v.AddTriangle(first,first+2,first+3);
  }
  void GradientCanopy(VertexHelper v,Vector2 peak,float left,float right,float bottom,Color top,Color hem){
   int first=v.currentVertCount;v.AddVert(P(peak.x,peak.y),top,Vector2.zero);
   v.AddVert(P(left,bottom),hem,Vector2.zero);v.AddVert(P(right,bottom),hem,Vector2.zero);
   v.AddTriangle(first,first+1,first+2);
  }
  void Disc(VertexHelper v,Color c,float x,float y,float rx,float ry,int steps=36){
   int first=v.currentVertCount;v.AddVert(P(x,y),c,Vector2.zero);
   for(int i=0;i<=steps;i++){float a=i*Mathf.PI*2/steps;v.AddVert(P(x+Mathf.Cos(a)*rx,y+Mathf.Sin(a)*ry),c,Vector2.zero);if(i>0)v.AddTriangle(first,first+i,first+i+1);}
  }
  void Line(VertexHelper v,Color c,float x1,float y1,float x2,float y2,float width){
   var a=new Vector2(x1,y1);var b=new Vector2(x2,y2);var n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;
   Poly(v,c,a+n,b+n,b-n,a-n);
  }
  void Landscape(VertexHelper v){
   GradientQuad(v,0,0,W,h*.39f,Art.Hex("211C3D"),Art.Hex("42294D"));
   GradientQuad(v,0,h*.39f,W,h*.33f,Art.Hex("42294D"),Art.Hex("E8A17C"));
   GradientQuad(v,0,h*.72f,W,h*.28f,Art.Hex("E8A17C"),Art.Hex("829E7A"));
   Quad(v,Art.Hex("557661"),0,h*.78f,W,h*.22f);
   Poly(v,Art.Hex("688A75"),new Vector2(0,h*.72f),new Vector2(65,h*.69f),new Vector2(140,h*.73f),new Vector2(224,h*.70f),new Vector2(320,h*.73f),new Vector2(W,h*.69f),new Vector2(W,h*.84f),new Vector2(0,h*.84f));
   Poly(v,Art.Hex("50756D"),new Vector2(0,h*.78f),new Vector2(88,h*.75f),new Vector2(192,h*.80f),new Vector2(295,h*.76f),new Vector2(W,h*.79f),new Vector2(W,h),new Vector2(0,h));
   Disc(v,Art.Hex("FFE5A1"),48,h*.16f,2,2);Disc(v,Art.Hex("FFE5A1"),324,h*.26f,2,2);Disc(v,Art.Hex("FFE5A1"),299,h*.11f,2,2);
   float compactTitle=Mathf.Clamp01((844-h)/276f);
   float flagY=h*(.28f+.04f*compactTitle);
   for(int i=0;i<10;i++){float x=-4+i*44;float yy=flagY+18*Mathf.Sin((i+.5f)*Mathf.PI/10);
    Line(v,Art.Hex("FFE4AF"),x,yy,x+44,flagY+18*Mathf.Sin((i+1.5f)*Mathf.PI/10),1.4f);
    float phase=Time.unscaledTime*2.1f+i*.65f;
    float flutter=Mathf.Sin(phase)*3.8f;
    Poly(v,i%3==0?Art.Hex("F48AA8"):i%3==1?Art.Hex("FFD46E"):Art.Hex("7FD2CD"),
     new Vector2(x+9,yy+2),new Vector2(x+35,yy+3),new Vector2(x+20+flutter,yy+24+Mathf.Cos(phase*.8f)*1.3f));
   }
  }
  void Booth(VertexHelper v){
   float top=h*.35f, height=h*.43f;
   Quad(v,Art.Hex("9B5B60"),36,top+height*.28f,318,height*.52f);
   for(int i=0;i<15;i++)Quad(v,i%2==0?Art.Hex("8D4662"):Art.Hex("A05063"),44+i*20,top+height*.31f,20,height*.45f);
   GradientQuad(v,44,top+height*.31f,300,height*.32f,new Color(1,.85f,.60f,.14f),new Color(.18f,.07f,.16f,.08f));
   float shelf=top+height*.63f;
   foreach(float center in new[]{127f,195f,274f})Disc(v,new Color(.27f,.12f,.18f,.3f),center,shelf-4,21,5,20);
   Quad(v,Art.Hex("E1A55F"),36,top+height*.62f,318,9);
   Quad(v,Art.Hex("FFE2A2"),31,top+height*.63f,328,12);
   Quad(v,Art.Hex("A65F59"),31,top+height*.74f,328,height*.26f);
   for(int i=0;i<11;i++)Quad(v,Art.Hex("BA735F"),37+i*30,top+height*.76f,2,height*.22f);
   Quad(v,Art.Hex("F8D99D"),27,top+height*.73f,336,20);
   Quad(v,Art.Hex("C88D62"),29,top+height*.77f,332,6);
   Quad(v,Art.Hex("6F454F"),34,top+height*.99f,322,6);
  }
  void Roof(VertexHelper v){
   float top=h*.35f, bottom=top+h*.43f*.31f;
   var peak=new Vector2(195,top);
   Poly(v,Art.Hex("8E4D55"),new Vector2(195,top+4),new Vector2(14,bottom+10),new Vector2(376,bottom+10));
   GradientCanopy(v,peak,17,373,bottom,Art.Hex("FFF4D5"),Art.Hex("E4C28D"));
   GradientCanopy(v,peak,17,77,bottom,Art.Hex("EF7583"),Art.Hex("BA3A5B"));
   GradientCanopy(v,peak,115,150,bottom,Art.Hex("EF7583"),Art.Hex("C44360"));
   GradientCanopy(v,peak,170,220,bottom,Art.Hex("68A6C8"),Art.Hex("367496"));
   GradientCanopy(v,peak,240,275,bottom,Art.Hex("EF7583"),Art.Hex("C44360"));
   GradientCanopy(v,peak,313,373,bottom,Art.Hex("EF7583"),Art.Hex("BA3A5B"));
   Line(v,new Color(1,.96f,.75f,.65f),195,top+2,20,bottom-2,1.5f);
   Line(v,new Color(1,.96f,.75f,.65f),195,top+2,370,bottom-2,1.5f);
   GradientQuad(v,17,bottom-13,356,14,new Color(1,.85f,.65f,0),new Color(.44f,.17f,.18f,.32f));
   Quad(v,Art.Hex("9C5A56"),17,bottom+4,356,8);
   Quad(v,Art.Hex("F5C56F"),17,bottom-2,356,7);
   for(int i=0;i<9;i++){
    float x=20+i*44;
    Disc(v,Art.Hex("A65E60"),x,bottom+8,25,10,24);
    Disc(v,Art.Hex("F3C772"),x,bottom+3,24,8,24);
    Disc(v,new Color(1,.97f,.72f,.48f),x-4,bottom,12,3,16);
    Disc(v,Art.Hex("FFF0B1"),x,bottom-3,5,5,20);
   }
  }
  protected override void OnPopulateMesh(VertexHelper v){
   v.Clear();var r=rectTransform.rect;sx=r.width/W;sy=sx;h=r.height/sy;
   switch(Part){case Layer.Landscape:Landscape(v);break;case Layer.Booth:Booth(v);break;case Layer.Roof:Roof(v);break;}
  }
 }
}
