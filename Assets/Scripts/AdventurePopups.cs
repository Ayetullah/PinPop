using System;
using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 public sealed partial class AdventureHUD {
  CarnivalPopup OpenPolished(string title,float height=500){
   bool refresh=showing;if(showing)Close();game.CancelPull();Time.timeScale=0;showing=true;modalShade.gameObject.SetActive(true);
   carnivalLesson=CarnivalPopup.Custom(modalShade.transform.parent,game,title,height,Dismiss);modal=carnivalLesson.gameObject;carnivalLesson.CloseButton.name="ADVENTURE_CLOSE";if(refresh)carnivalLesson.Settle();return carnivalLesson;
  }
  void ShowPolishedLesson(string text){
   int split=text.IndexOf('\n');string title=split<0?text:text.Substring(0,split),body=split<0?"":text.Substring(split+1);var popup=OpenPolished(title,405);lesson=true;popup.Body.text=body;popup.Body.rectTransform.sizeDelta=new Vector2(274,86);popup.Title.fontSize=21;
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
   var colors=new System.Collections.Generic.List<int>();
   var waiting=new System.Collections.Generic.List<PinPopMatchTray.Item>();
   if(id==0){
    for(int c=0;c<PinPopPalette.Count;c++)if(game.Pins.Exists(pin=>pin!=null&&!pin.Cleared&&pin.ColorId==c))colors.Add(c);
   }else if(id==2&&game.Adventure.PocketColor<0){
    foreach(var item in game.MatchTray.Items)if(item.Arrived&&!item.Matched)waiting.Add(item);
   }
   int stock=game.Adventure.Data.stock[id];
   bool hasStock=stock>0;
   int count=id==0?colors.Count:waiting.Count;
   bool choosing=id==0||id==2;
   int rows=Mathf.Max(1,Mathf.CeilToInt(count/4f));
   float actionY=!hasStock?179:choosing?178+rows*63:258;
   const float buyHeight=46,footerHeight=109;
   var popup=OpenPolished(names[id],actionY+footerHeight);
   popup.HideLevelHeader();
   popup.Title.rectTransform.anchoredPosition=new Vector2(21,-32);
   popup.Body.rectTransform.anchoredPosition=new Vector2(24,-83);
   popup.Body.rectTransform.sizeDelta=new Vector2(274,54);
   popup.Body.text=descriptions[id];
   popup.Copy("Helper inventory",popup.Content,25,138,272,30,"INVENTORY "+stock,12);

   if(!hasStock){
    int price=AdventureRules.Prices[id];
    var buy=popup.PurchaseFooter("BOOSTER_BUY",buyHeight,price,()=>{
     if(game.Adventure.Buy(id)){ShowPolishedBooster(id);game.Hud.Toast(GameLocalization.Format("Envantere +1 {0}",AdventureRules.Boosters[id]),2);}
    });
    buy.interactable=game.Coins>=price;
    return;
   }

   int selected=-1,token=-1;
   Button use=null;
   Text useLabel=null;
   var labels=new System.Collections.Generic.List<Text>();
   var buttons=new System.Collections.Generic.List<Button>();
   if(choosing){
    for(int n=0;n<count;n++){
     int color=id==0?colors[n]:waiting[n].Color;
     int item=id==2?waiting[n].Id:-1;
     int index=n;
     var choice=popup.Choice(id==0?"COLOR_CHOICE_"+color:"POCKET_CHOICE_"+item,popup.Content,19+n%4*72,173+n/4*63,67,59,"",()=>{
      selected=color;token=item;use.interactable=true;useLabel.text="USE";
      for(int i=0;i<buttons.Count;i++)buttons[i].targetGraphic.color=Art.Hex(i==index?"986581":"D9BA77");
      for(int i=0;i<labels.Count;i++)labels[i].color=Art.Hex(i==index?"553351":"705036");
     });
     var icon=id==0?BallLooks.Icon(game.SelectedBall,color):Resources.Load<Sprite>("PinIcons/pin-"+color);
     popup.Picture("Helper choice art "+n,choice.targetGraphic.transform,16,3,35,32,icon);
     var label=choice.GetComponentInChildren<Text>();
     label.text=(color+1)+" · "+GameLocalization.Text(Art.Names[color]);label.fontSize=9;
     label.rectTransform.anchoredPosition=new Vector2(1,-37);label.rectTransform.sizeDelta=new Vector2(65,18);
     labels.Add(label);buttons.Add(choice);
    }
    if(count==0){
     string availability=id==0?"No pin colors are available.":game.Adventure.PocketColor>=0?"Your pocket is full.":"Collect a pin in the tray first.";
     popup.Copy("Helper availability",popup.Content,28,182,266,40,availability,12);
    }
   }else{
    popup.Plate("Helper symbol surface",popup.Content,126,179,70,70,"FFF8E5",35);
    CrispUI.Icon("Helper symbol",popup.Content,140,193,42,42,(CrispIcon.Kind)id,Art.Hex("785477"));
   }

   string prompt=choosing&&count>0?(id==0?"SELECT A COLOR":"SELECT A PIN"):"USE";
   use=popup.Button("BOOSTER_USE",popup.Content,37,actionY,248,46,prompt,()=>{
    if(!choosing||selected>=0)ApplyHelper(id,selected,token);
   });
   useLabel=use.GetComponentInChildren<Text>();
   use.interactable=!choosing&&(id!=1||!game.Adventure.RainbowArmed);
  }
 }
}
