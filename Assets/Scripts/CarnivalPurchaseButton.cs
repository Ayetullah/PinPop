using UnityEngine;
using UnityEngine.UI;

namespace PinPop {
 // Swap, helpers and compact catalog cards share the purchase artwork and price layout.
 public sealed class CarnivalPurchaseButton:MonoBehaviour {
  Image surface;
  Text label;
  CrispIcon coin,check;
  CrispShape compactRim,compactInset;
  Shadow shadow;
  Button button;
  bool compact,selection,selected;
  int price;
  string caption;
  float height;
  public int Price=>price;
  public bool IsPurchase=>!selection;

  public void Bind(Image artwork,Text text,CrispIcon symbol,bool small,float visualHeight){
   surface=artwork;label=text;coin=symbol;compact=small;height=visualHeight;
   shadow=label.GetComponent<Shadow>();button=GetComponent<Button>();
   if(compact){
    var face=surface.rectTransform;
    float width=face.rect.width,faceHeight=face.rect.height;
    compactRim=CrispUI.Panel("Compact button rim",face,0,0,width,faceHeight,Color.white,10);
    compactRim.transform.SetAsFirstSibling();
    compactInset=CrispUI.Panel("Compact button inset",compactRim.transform,1,1,width-2,faceHeight-2,Color.white,9);
    check=CrispUI.Icon("Selected check",face,0,0,12,12,CrispIcon.Kind.Check,Art.Hex("3E5C34"));
   }
   Refresh();
  }

  public void SetOffer(int value,string status=null){
   if(!selection&&price==value&&caption==status&&surface!=null)return;
   selection=selected=false;price=value;caption=status;Refresh();
  }

  public void SetSelection(bool equipped){
   if(selection&&selected==equipped)return;
   selection=true;selected=equipped;caption=equipped?"SEÇİLİ":"SEÇ";Refresh();
  }

  void OnEnable(){GameLocalization.Changed+=Refresh;Refresh();}
  void OnDisable(){GameLocalization.Changed-=Refresh;}
  void LateUpdate(){if(surface!=null)RefreshAppearance();}

  void Refresh(){
   if(surface==null)return;
   bool priced=!selection&&string.IsNullOrEmpty(caption);
   coin.gameObject.SetActive(priced);
   if(check!=null)check.gameObject.SetActive(selected);
   label.text=priced?GameLocalization.Text("SATIN AL")+" · "+PinPopEconomy.Compact(price):GameLocalization.Text(caption??"SATIN AL");
   label.horizontalOverflow=HorizontalWrapMode.Overflow;
   label.verticalOverflow=VerticalWrapMode.Truncate;
   float symbol=compact?14:20,gap=compact?5:6,width=surface.rectTransform.rect.width,padding=compact?6:16;
   float reserved=priced?symbol+gap:selected?12+gap:0;
   float available=width-padding*2-reserved;
   int min=compact?10:15;
   label.fontSize=compact?12:19;
   while(label.fontSize>min&&label.preferredWidth>available)label.fontSize--;
   float textWidth=Mathf.Min(available,label.preferredWidth+2),left=(width-textWidth-reserved)/2;
   label.rectTransform.sizeDelta=new Vector2(textWidth,height);
   SetPositions(left,textWidth,priced,symbol,gap);
   RefreshAppearance();
  }

  void SetPositions(float left,float textWidth,bool priced,float symbol,float gap){
   label.rectTransform.anchoredPosition=new Vector2(left+(selected?12+gap:0),0);
   if(priced){
    coin.rectTransform.anchoredPosition=new Vector2(left+textWidth+gap,-(height-symbol)/2);
    coin.rectTransform.sizeDelta=Vector2.one*symbol;
   }
   if(selected&&check!=null)check.rectTransform.anchoredPosition=new Vector2(left,-(height-12)*.5f);
  }

  void RefreshAppearance(){
   bool enabled=button.IsInteractable();
   if(compact){
    bool green=enabled&&!selection;
    surface.enabled=green;
    compactRim.gameObject.SetActive(!green);
    if(!green){
     compactRim.color=Art.Hex(selected?"B3C29C":selection?"BFA9CD":"D9CBAD");
     compactInset.color=Art.Hex(selected?"E3EDD6":selection?"F1E5F6":"F2EAD8");
    }
    label.color=Art.Hex(green?"FFFBEA":selected?"37552F":selection?"65436D":"695C48");
    CenterCompactContent(!green);
   }else{
    var group=surface.GetComponent<CanvasGroup>();
    if(!enabled&&group!=null)group.alpha=1;
    var colors=button.colors;
    if(colors.disabledColor!=Art.Hex("B9BFA4")){colors.disabledColor=Art.Hex("B9BFA4");button.colors=colors;}
    label.color=Art.Hex(enabled?"FFFBEA":"283624");
   }
   if(shadow!=null)shadow.effectColor=enabled&&!selection?new Color(.2f,.16f,.15f,.55f):Color.clear;
  }

  void CenterCompactContent(bool flat){
   float extra=flat?(surface.rectTransform.rect.height-height)*.5f:0;
   var text=label.rectTransform;
   text.anchoredPosition=new Vector2(text.anchoredPosition.x,-extra);
   if(coin.gameObject.activeSelf){
    var icon=coin.rectTransform;
    icon.anchoredPosition=new Vector2(icon.anchoredPosition.x,-(height-icon.rect.height)*.5f-extra);
   }
   if(selected){
    var icon=check.rectTransform;
    icon.anchoredPosition=new Vector2(icon.anchoredPosition.x,-(height-icon.rect.height)*.5f-extra);
   }
  }
 }
}
