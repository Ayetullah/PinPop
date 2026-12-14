using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 public sealed partial class AdventureHUD {
  CarnivalPopup OpenPolished(string title,float height=500){
   bool refresh=showing;if(showing)Close();game.CancelPull();Time.timeScale=0;showing=true;modalShade.gameObject.SetActive(true);
   carnivalLesson=CarnivalPopup.Custom(modalShade.transform.parent,game,title,height,Dismiss);modal=carnivalLesson.gameObject;carnivalLesson.CloseButton.name="ADVENTURE_CLOSE";if(refresh)carnivalLesson.Settle();return carnivalLesson;
  }
  void ShowPolishedLesson(string text){
   int split=text.IndexOf('\n');string title=split<0?text:text.Substring(0,split),body=split<0?"":text.Substring(split+1);var popup=OpenPolished(title,405);popup.ShowWallet();lesson=true;popup.Body.text=body;popup.Body.rectTransform.sizeDelta=new Vector2(274,86);popup.Title.fontSize=21;
   string canonical=null;foreach(string source in new[]{"SEKME ENGELLERİ","BUZLU DUBA","HAREKETLİ BARİYER"})if(title==source||title==GameLocalization.Text(source))canonical=source;
   if(canonical!=null){var at=CrispUI.Rect("Mechanic demonstration",popup.Content,22,212,460,190);at.localScale=Vector3.one*.6f;at.gameObject.AddComponent<LessonDemo>().Build(canonical,game);}
   else {popup.Plate("Character reveal rim",popup.Content,98,208,126,158,"D9BA77",24);popup.Plate("Character reveal surface",popup.Content,101,211,120,152,"FFF8E5",21);popup.Picture("Unlocked character",popup.Content,106,214,110,145,Resources.Load<Sprite>("PinIcons/pin-"+Mathf.Max(0,PinPopLayouts.ColorCount(game.Level)-1)));}
  }
  void ApplyHelper(int id,int color=-1,int token=-1){
   bool used;Time.timeScale=1;
   try{used=game.Adventure.Use(id,color,token);}finally{Time.timeScale=0;}
   if(used){if(id==0)game.PlayEntryChime();Close();}
  }
  void ShowPolishedBooster(int id){
   if(id<0||id>3||game.Busy||game.Finished||game.Transitioning||game.IsPulling)return;
   string[] names={"COLOR PICKER","RAINBOW ROLL","TRAY POCKET","EXTRA MOVES"};
   string[] descriptions={
    "Choose the next ball’s color. Your move count stays the same.",
    "Your next shot can move pins of any color.",
    "Move one waiting pin out of the tray. Two matching pins complete its trio.",
    "Add three moves to the current level."
   };
   bool choosing=id==0||id==2;
   var choices=new List<(int color,int token)>();
   if(id==0){
    for(int color=0;color<PinPopLayouts.ColorCount(game.Level);color++){
     if(game.Pins.Exists(pin=>pin!=null&&!pin.Cleared&&pin.ColorId==color))choices.Add((color,-1));
    }
   }else if(id==2&&game.Adventure.PocketColor<0){
    foreach(var item in game.MatchTray.Items)if(item.Arrived&&!item.Matched)choices.Add((item.Color,item.Id));
   }

   const int columns=4,choiceTop=183,choiceStep=62;
   const float actionHeight=46,actionWidth=248,footerHeight=109;
   int rows=Mathf.CeilToInt(choices.Count/(float)columns);
   float actionY=choosing?choiceTop+Mathf.Max(44,rows*choiceStep)+8:208;
   var popup=OpenPolished(names[id],actionY+footerHeight);
   popup.ShowPurchaseWallet();
   popup.Title.rectTransform.anchoredPosition=new Vector2(21,-32);
   popup.Body.rectTransform.anchoredPosition=new Vector2(24,-82);
   popup.Body.rectTransform.sizeDelta=new Vector2(274,46);
   popup.Body.text=descriptions[id];
   popup.Plate("Helper inventory plate",popup.Content,88,133,146,39,"EEE0C4",17);
   popup.Plate("Helper icon plate",popup.Content,92,136,33,33,"513B60",17);
   CrispUI.HelperIcon("Helper symbol",popup.Content,96,140,25,id);
   var inventory=popup.Copy("Helper inventory",popup.Content,127,135,100,35,"",12);

   int price=AdventureRules.Prices[id];
   var buy=popup.PurchaseFooter("BOOSTER_BUY",actionHeight,price,null);
   int selected=-1;
   float actionX=(popup.Content.rect.width-actionWidth)/2;
   var use=popup.Button("BOOSTER_USE",popup.Content,actionX,actionY,actionWidth,actionHeight,"USE",()=>{
    if(!choosing){ApplyHelper(id);return;}
    if(selected>=0)ApplyHelper(id,choices[selected].color,choices[selected].token);
   });
   use.targetGraphic.rectTransform.sizeDelta=buy.targetGraphic.rectTransform.sizeDelta;
   var useLabel=use.GetComponentInChildren<Text>();
   useLabel.fontSize=18;
   var options=new Button[choices.Count];
   var marks=new GameObject[choices.Count];
   for(int index=0;index<choices.Count;index++){
    var (color,token)=choices[index];
    int item=index;
    int column=index%columns;
    int rowSize=Mathf.Min(columns,choices.Count-index/columns*columns);
    float x=(popup.Content.rect.width-(rowSize*72-5))/2+column*72;
    string name=id==0?"COLOR_CHOICE_"+color:"POCKET_CHOICE_"+token;
    var choice=popup.Choice(name,popup.Content,x,choiceTop+index/columns*choiceStep,67,56,"",()=>{
     selected=item;
     RefreshOffer();
    });
    options[index]=choice;
    var face=choice.targetGraphic.rectTransform;
    var icon=id==0?BallLooks.Icon(game.SelectedBall,color):Resources.Load<Sprite>("PinIcons/pin-"+color);
    popup.Picture("Helper choice art "+index,face,16,2,35,35,icon);
    var label=choice.GetComponentInChildren<Text>();
    label.text=GameLocalization.Text(Art.Names[color]);
    label.fontSize=10;
    label.rectTransform.anchoredPosition=new Vector2(1,-36);
    label.rectTransform.sizeDelta=new Vector2(65,16);
    var check=popup.Plate("Choice check plate",face,49,4,14,14,"513B60",7);
    CrispUI.Icon("Selected choice",check.transform,2,2,10,10,CrispIcon.Kind.Check,Art.Hex("FFF4DB"));
    marks[index]=check.gameObject;
   }

   if(choosing&&choices.Count==0){
    string availability=id==0?"No pin colors are available.":game.Adventure.PocketColor>=0?"Your pocket is full.":"Collect a pin in the tray first.";
    popup.Copy("Helper availability",popup.Content,28,choiceTop,266,40,availability,12);
   }
   buy.onClick.AddListener(()=>{
    if(!game.Adventure.Buy(id))return;
    RefreshOffer();
    UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
   });
   RefreshOffer();

   void RefreshOffer(){
    int stock=game.Adventure.Data.stock[id];
    bool owned=stock>0;
    inventory.text="INVENTORY "+PinPopEconomy.Compact(stock);
    buy.gameObject.SetActive(!owned);
    buy.interactable=game.Coins>=price;
    use.gameObject.SetActive(owned);
    use.interactable=choosing?selected>=0:id!=1||!game.Adventure.RainbowArmed;
    useLabel.text=choosing&&selected<0&&choices.Count>0?(id==0?"SELECT A COLOR":"SELECT A PIN"):"USE";
    for(int i=0;i<options.Length;i++){
     options[i].interactable=owned;
     options[i].targetGraphic.color=Art.Hex(i==selected?"986581":"D9BA77");
     marks[i].SetActive(i==selected);
    }
   }
  }
 }
}
