using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PinPop {
 public sealed class HtmlMatchTrayUI:MonoBehaviour {
  public const float WidthFraction=1.18f,WorldCenterX=.22f,SizeScale=.9f;
  const float BoardHeight=100.8f,IconHeight=82.8f,IconAspect=92f/244f;
  readonly List<Sprite> croppedPinIcons=new List<Sprite>();
  ITrayPresentation game;HtmlReferenceHUD hud;Font font;Sprite rounded,ring;Image panel,shadow;int version=-1;float visualClock,matchPulse,trayTop;float trayLeft=30,trayWidth=540,trayScale=1;
  readonly Sprite[] pinIcons=new Sprite[PinPopPalette.Count];
  readonly List<Sprite> surfaces=new List<Sprite>();readonly Image[] wells=new Image[10],dots=new Image[10];readonly float[] landPulse=new float[10];
  readonly Dictionary<int,RectTransform> tiles=new Dictionary<int,RectTransform>();
  Effect comboEffect;readonly List<Effect> effects=new List<Effect>();readonly int[] colorCounts=new int[PinPopPalette.Count];readonly HashSet<int> ids=new HashSet<int>();readonly List<int> remove=new List<int>();
  sealed class Effect {public RectTransform Rect;public Graphic Graphic;public float Age,Life;public Vector2 Origin,Velocity;public bool Ring;}
  public void Build(ITrayPresentation model,HtmlReferenceHUD view,Font typeface,Sprite shape){game=model;hud=view;font=typeface;rounded=shape;for(int color=0;color<PinPopPalette.Count;color++){var source=Resources.Load<Sprite>("PinIcons/pin-"+color);var r=new UnityEngine.Rect(0,0,source.texture.width,source.texture.height);var icon=Sprite.Create(source.texture,new UnityEngine.Rect(r.x+r.width*50/192f,r.y+r.height*2/256f,r.width*92/192f,r.height*244/256f),Vector2.one*.5f,source.pixelsPerUnit,0,SpriteMeshType.FullRect);icon.name="Close-cropped tray pin "+color;croppedPinIcons.Add(icon);pinIcons[color]=icon;}
   trayTop=hud.CollectionTop;var frame=Surface("604659","382B43","D2A67B",false);var well=Surface("251F36","402C48","926778",false);
   shadow=Image("Collection base shadow",30,trayTop+5,540,69,new Color(.08f,.18f,.23f,.35f));
   panel=Image("Collection tray",30,trayTop,540,69,Color.white);panel.sprite=frame;
   for(int i=0;i<10;i++){wells[i]=Image("Collection slot "+i,40+i*52.5f,trayTop+10,47.5f,47.5f,Color.white);wells[i].sprite=well;dots[i]=Image("Empty slot glint "+i,61.25f+i*52.5f,trayTop+32,5,3,Art.Hex("577583"));}
   ring=RingSprite();game.MatchTray.Matched+=OnMatched;game.MatchTray.Landed+=OnLanded;
  }

  float SlotX(float slot)=>trayLeft+(33.75f+slot*52.5f)*trayScale;
  float YDistance(float value)=>value*hud.AppRect.width/600*1000/hud.AppRect.height;
  float Vertical(float value)=>YDistance(value*trayScale);
  float CenterY=>trayTop+Vertical(BoardHeight*.5f);
  float MergeCenterY=>trayTop+Vertical(BoardHeight+IconHeight*.70f+14);
  void LayoutToTable(){
   trayTop=hud.CollectionTop;var a=hud.AppRect;var left=game.Camera.WorldToScreenPoint(new Vector3(WorldCenterX-4.275f*WidthFraction,0,PinPopGame.VisualTableBack));var right=game.Camera.WorldToScreenPoint(new Vector3(WorldCenterX+4.275f*WidthFraction,0,PinPopGame.VisualTableBack));
   if(left.z<=0||right.z<=0)return;
   float center=(left.x+right.x)*.5f,half=(right.x-left.x)*.5f;float safeLeft=a.x+12*a.width/390f,safeRight=a.xMax-12*a.width/390f;half=Mathf.Min(half,Mathf.Min(center-safeLeft,safeRight-center));half*=SizeScale;float min=center-half,max=center+half;trayLeft=(min-a.x)*600/a.width;trayWidth=Mathf.Max(1,(max-min)*600/a.width);trayScale=trayWidth/540;
   Place(panel.rectTransform,trayLeft,trayTop,trayWidth,Vertical(BoardHeight));Place(shadow.rectTransform,trayLeft,trayTop+Vertical(5),trayWidth,Vertical(BoardHeight));panel.pixelsPerUnitMultiplier=shadow.pixelsPerUnitMultiplier=600/(a.width*trayScale);
   for(int i=0;i<10;i++){Place(wells[i].rectTransform,trayLeft+(10+i*52.5f)*trayScale,trayTop+Vertical(9),47.5f*trayScale,Vertical(IconHeight));wells[i].pixelsPerUnitMultiplier=600/(a.width*trayScale);Place(dots[i].rectTransform,trayLeft+(31.25f+i*52.5f)*trayScale,trayTop+Vertical(BoardHeight*.5f-1.5f),5*trayScale,Vertical(3));}
  }
  Vector2 Point(float x,float y){UnityEngine.Rect a=hud.AppRect;return new Vector2(a.x+x*a.width/600-CrispUI.Width/2f,a.yMax-y*a.height/1000-CrispUI.Height/2f);}
  void Place(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(w*hud.AppRect.width/600,h*(Mathf.Approximately(w,h)?hud.AppRect.width/600:hud.AppRect.height/1000));r.anchoredPosition=Point(x+w/2,y+h/2);}
  RectTransform Rect(string name){var o=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer));o.layer=5;o.transform.SetParent(transform,false);return o.GetComponent<RectTransform>();}
  Image Image(string name,float x,float y,float w,float h,Color color){var rect=Rect(name);Place(rect,x,y,w,h);var image=rect.gameObject.AddComponent<Image>();image.sprite=rounded;image.type=UnityEngine.UI.Image.Type.Sliced;image.pixelsPerUnitMultiplier=600/hud.AppRect.width;image.color=color;image.raycastTarget=false;return image;}
  Text Label(string name,float x,float y,float w,float h,string value,int size,Color color){var rect=Rect(name);Place(rect,x,y,w,h);var text=rect.gameObject.AddComponent<CrispText>();text.font=font;text.fontSize=Mathf.Max(11,Mathf.RoundToInt(size*hud.AppRect.width/600));text.fontStyle=FontStyle.Bold;text.text=value;text.color=color;text.raycastTarget=false;text.alignment=TextAnchor.MiddleLeft;return text;}
  void LateUpdate(){if(game==null||game.MatchTray==null)return;var model=game.MatchTray;LayoutToTable();
   if(version!=model.Version){foreach(var t in tiles.Values)Destroy(t.gameObject);tiles.Clear();foreach(var e in effects)Destroy(e.Rect.gameObject);effects.Clear();comboEffect=null;version=model.Version;matchPulse=0;System.Array.Clear(landPulse,0,landPulse.Length);}
   float dt=game.Transitioning?0:game.TrayOverflow&&!game.Finished?Time.unscaledDeltaTime:game.Paused?0:Time.deltaTime;visualClock+=dt;matchPulse=Mathf.Max(0,matchPulse-dt*2.5f);
   int displayed=model.DisplayCount;
   bool danger=displayed>=8;
   panel.color=Color.Lerp(danger?Art.Hex("D78689"):Color.white,Art.Hex("FFF0B6"),matchPulse*.45f);
   System.Array.Clear(colorCounts,0,colorCounts.Length);foreach(var item in model.Items)if(!item.Matched)colorCounts[item.Color]++;
   for(int i=0;i<10;i++){landPulse[i]=Mathf.Max(0,landPulse[i]-dt*3);Color tint=Color.white;PinPopMatchTray.Item occupant=null;foreach(var entry in model.Items)if(entry.Presented&&entry.SlotTarget==i&&(entry.MergeAge<0||entry.MergeAge<PinPopMatchTray.ConvergeDuration*.4f)){occupant=entry;break;}bool occupied=occupant!=null;if(occupied&&occupant.Arrived)tint=Color.Lerp(Color.white,Art.Colors[occupant.Color],.34f+landPulse[i]*.3f);wells[i].color=tint;dots[i].enabled=!occupied;}

   ids.Clear();foreach(var item in model.Items){ids.Add(item.Id);if(!tiles.TryGetValue(item.Id,out var rect)){var image=Image("Collected color "+item.Id,0,0,47.5f,47.5f,Color.white);image.sprite=pinIcons[item.Color];image.type=UnityEngine.UI.Image.Type.Simple;image.preserveAspect=true;rect=image.rectTransform;
     var outline=image.gameObject.AddComponent<UnityEngine.UI.Outline>();outline.effectColor=Color.clear;outline.effectDistance=new Vector2(1,-1);tiles[item.Id]=rect;}
    rect.gameObject.SetActive(item.Presented);if(!item.Presented)continue;
    float target=SlotX(item.VisualSlot),x=target,y=CenterY,size=IconHeight*trayScale*item.RenderScale,rotation=0,alpha=1;Vector2 squash=Vector2.one;
    if(!item.Arrived){
     float p=Mathf.Clamp01(item.Age/PinPopMatchTray.FlightDuration),e=p<.5f?4*p*p*p:1-Mathf.Pow(-2*p+2,3)/2;
     float sx=Mathf.Clamp01(item.Source.x)*600,sy=Mathf.Max((1-item.Source.y)*1000,trayTop+Vertical(BoardHeight+20));
     x=Mathf.Lerp(sx,target,e);y=Mathf.Lerp(sy,CenterY,e);
     size=Mathf.Lerp(56,IconHeight*trayScale*item.RenderScale,e);
     rotation=game.ReducedMotion?0:(1-e)*item.Spin;
     float angle=rotation*Mathf.Deg2Rad;
     float halfHeight=YDistance(size)*.5f*(Mathf.Abs(Mathf.Cos(angle))+IconAspect*Mathf.Abs(Mathf.Sin(angle)));
     y=Mathf.Max(y,trayTop+halfHeight);
    }
    else if(item.MergeAge>=0){float t=item.MergeAge/PinPopMatchTray.ConvergeDuration;
     // Leave the well first, then converge in the foreground below the board.
     float exit=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.4f)),e=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.4f)/.6f));y=Mathf.Lerp(CenterY,MergeCenterY,exit);float centerSlot=item.MergeSlot;x=Mathf.LerpUnclamped(SlotX(item.MergeFromSlot),SlotX(centerSlot),e);size=IconHeight*trayScale*Mathf.Lerp(item.RenderScale,1,e);if(item.MergeAge>PinPopMatchTray.ConvergeDuration){float k=Mathf.Clamp01((item.MergeAge-PinPopMatchTray.ConvergeDuration)/PinPopMatchTray.BlastDuration);float scale=k<.45f?Mathf.Lerp(1,1.35f,k/.45f):Mathf.Lerp(1.35f,0,(k-.45f)/.55f);size*=scale;alpha=1-k;}}
    if(item.Arrived&&item.LandAge<.3f&&item.MergeAge<PinPopMatchTray.ConvergeDuration&&!game.ReducedMotion){float p=item.LandAge/.3f;squash=p<.55f?Vector2.Lerp(new Vector2(1.35f,.7f),new Vector2(.9f,1.12f),p/.55f):Vector2.Lerp(new Vector2(.9f,1.12f),Vector2.one,(p-.55f)/.45f);}
    float iconWidth=size*IconAspect;if(item.Arrived)x=Mathf.Clamp(x,trayLeft+iconWidth*squash.x/2,trayLeft+trayWidth-iconWidth*squash.x/2);
    Place(rect,x-iconWidth/2,y-YDistance(size)/2,iconWidth,YDistance(size));rect.localRotation=Quaternion.Euler(0,0,rotation);rect.localScale=new Vector3(squash.x,squash.y,1);rect.GetComponent<Image>().color=new Color(1,1,1,alpha);
    bool pair=item.Arrived&&(item.Matched||colorCounts[item.Color]>=2);var glowColor=Color.Lerp(Art.Colors[item.Color],Color.white,.65f);glowColor.a=pair?alpha*(game.ReducedMotion?.75f:.62f+.18f*Mathf.Sin(visualClock*3)):0;rect.GetComponent<UnityEngine.UI.Outline>().effectColor=glowColor;
   }
   remove.Clear();foreach(var pair in tiles)if(!ids.Contains(pair.Key)){Destroy(pair.Value.gameObject);remove.Add(pair.Key);}foreach(int id in remove)tiles.Remove(id);
   for(int i=effects.Count-1;i>=0;i--){var e=effects[i];e.Age+=dt;float k=e.Age/e.Life;if(k>=1){if(e==comboEffect)comboEffect=null;Destroy(e.Rect.gameObject);effects.RemoveAt(i);continue;}var position=e.Origin+e.Velocity*e.Age;float size=e.Ring?10+100*k:8*(1-k);if(e.Graphic is Text){float w=Mathf.Min(132,trayWidth-8);float x=Mathf.Clamp(position.x-w/2,trayLeft,trayLeft+trayWidth-w);Place(e.Rect,x,position.y-Vertical(15),w,Vertical(30));}else Place(e.Rect,position.x-size/2,position.y-size/2,size,size);var c=e.Graphic.color;c.a=1-k;e.Graphic.color=c;}
  }
  void OnEnable(){if(game!=null){game.MatchTray.Matched-=OnMatched;game.MatchTray.Matched+=OnMatched;game.MatchTray.Landed-=OnLanded;game.MatchTray.Landed+=OnLanded;}}
  void OnDisable(){if(game!=null){game.MatchTray.Matched-=OnMatched;game.MatchTray.Landed-=OnLanded;}}
  void OnLanded(int slot){if(slot>=0&&slot<10)landPulse[slot]=1;}
  void OnDestroy(){if(ring!=null){Destroy(ring.texture);Destroy(ring);}foreach(var sprite in surfaces){Destroy(sprite.texture);Destroy(sprite);}foreach(var sprite in croppedPinIcons)Destroy(sprite);}
  void OnMatched(PinPopMatchTray.Item item,int combo){if(isActiveAndEnabled){matchPulse=1;Burst(item,combo);}}
  void Burst(PinPopMatchTray.Item item,int combo){Vector2 at=new Vector2(SlotX(item.MergeSlot),MergeCenterY);Color color=Art.Colors[item.Color];
   var circle=Image("Match ring",0,0,10,10,color);circle.sprite=ring;circle.type=UnityEngine.UI.Image.Type.Simple;effects.Add(new Effect{Rect=circle.rectTransform,Graphic=circle,Origin=at,Life=.5f,Ring=true});
   if(!game.ReducedMotion)for(int i=0;i<10+combo*2;i++){float angle=Random.value*Mathf.PI*2,distance=Random.Range(30,75);var spark=Image("Match spark",0,0,8,8,color);effects.Add(new Effect{Rect=spark.rectTransform,Graphic=spark,Origin=at,Velocity=new Vector2(Mathf.Cos(angle)*distance,Mathf.Sin(angle)*distance-14)/.5f,Life=.5f});}
   string copy=combo>1?"TRIO ×"+combo:"TRIO";
   if(comboEffect==null){var text=Label("Triple match",0,0,132,30,copy,19,Color.white);text.alignment=TextAnchor.MiddleCenter;text.verticalOverflow=VerticalWrapMode.Overflow;var outline=text.gameObject.AddComponent<UnityEngine.UI.Outline>();outline.effectColor=Art.Hex("38233B");outline.effectDistance=new Vector2(1,-1);comboEffect=new Effect{Rect=text.rectTransform,Graphic=text,Life=.72f,Velocity=new Vector2(0,-Vertical(12))};effects.Add(comboEffect);}
   ((Text)comboEffect.Graphic).text=copy;comboEffect.Graphic.color=Color.Lerp(color,Color.white,.78f);comboEffect.Age=0;comboEffect.Origin=new Vector2(at.x,trayTop-Vertical(38));

  }
  Sprite Surface(string topHex,string bottomHex,string edgeHex,bool outlineOnly){
   const int n=64;var texture=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Tray polish surface",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};var pixels=new Color32[n*n];Color top=Art.Hex(topHex),bottom=Art.Hex(bottomHex),edge=Art.Hex(edgeHex);
   for(int y=0;y<n;y++)for(int x=0;x<n;x++){float qx=Mathf.Abs(x-31.5f)-19.5f,qy=Mathf.Abs(y-31.5f)-19.5f;float distance=Mathf.Sqrt(Mathf.Max(qx,0)*Mathf.Max(qx,0)+Mathf.Max(qy,0)*Mathf.Max(qy,0))+Mathf.Min(Mathf.Max(qx,qy),0)-11.5f;float alpha=Mathf.Clamp01(.5f-distance);Color c=Color.Lerp(bottom,top,y/63f);float rim=Mathf.Clamp01(1.7f+distance);c=Color.Lerp(c,edge,rim*.75f);c.a=alpha*(outlineOnly?rim:1);pixels[y*n+x]=c;}
   texture.SetPixels32(pixels);texture.Apply();var sprite=Sprite.Create(texture,new UnityEngine.Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(13,13,13,13));surfaces.Add(sprite);return sprite;
  }
  static Sprite RingSprite(){const int n=64;var t=new Texture2D(n,n,TextureFormat.RGBA32,false);var p=new Color32[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){float d=Mathf.Sqrt((x-31.5f)*(x-31.5f)+(y-31.5f)*(y-31.5f));p[y*n+x]=new Color32(255,255,255,(byte)(255*Mathf.Clamp01(2-Mathf.Abs(d-27))));}t.SetPixels32(p);t.Apply();return Sprite.Create(t,new UnityEngine.Rect(0,0,n,n),Vector2.one*.5f,100);}
 }
}
