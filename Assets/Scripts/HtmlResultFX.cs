using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 [RequireComponent(typeof(RectTransform), typeof(CanvasRenderer))]
    public sealed class HtmlResultFX:MaskableGraphic {
        protected override void OnEnable()
        {
            // Explicitly repair pre-existing editor objects before Graphic registers for raycasts.
            if (GetComponent<CanvasRenderer>() == null) gameObject.AddComponent<CanvasRenderer>();
            base.OnEnable();
        }
  IMotionPreference motion;float started;Rect card;
  public void Build(IMotionPreference preference,Rect protectedCard){motion=preference;card=protectedCard;raycastTarget=false;Restart();}
  public void Restart(){started=Time.unscaledTime;SetVerticesDirty();}
  void Update(){SetVerticesDirty();}
  Vector2 Map(Vector2 p){var r=rectTransform.rect;return new Vector2(r.xMin+p.x*r.width/600,r.yMax-p.y*r.height/1000);}
  void Poly(VertexHelper vh,Color c,params Vector2[] p){int n=vh.currentVertCount;foreach(var v in p)vh.AddVert(Map(v),c,Vector2.zero);for(int i=1;i<p.Length-1;i++)vh.AddTriangle(n,n+i,n+i+1);}
  void Stroke(VertexHelper vh,Vector2 a,Vector2 b,Color color){if(card.Contains((a+b)*.5f))return;var v=(b-a).normalized;var p=new Vector2(-v.y,v.x);Poly(vh,color,a-p,a+p,b+p,b-p);}
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();if(motion==null||motion.ReducedMotion)return;float age=Time.unscaledTime-started;
   if(age>3)return;Vector2[] centers={new Vector2(90,245),new Vector2(490,225),new Vector2(100,520),new Vector2(510,510)};string[] colors={"FFF6A7","FFB3E9","A5EEFF","BAFFC2"};for(int k=0;k<4;k++){float p=(age+k*.3f)%1.25f,r=p*115;var color=Art.Hex(colors[k]);color.a=1-p/1.25f;for(int i=0;i<28;i++){float a=i*Mathf.PI*2/28;var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var center=centers[k]+Vector2.up*p*p*12;Stroke(vh,center+dir*r*.72f,center+dir*r,color);}}
  }
 }
}
