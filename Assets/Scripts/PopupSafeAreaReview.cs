#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 public sealed partial class CarnivalUIReview {
  bool FullyInside(Rect bounds,Rect area)=>bounds.xMin>=area.xMin-1&&bounds.xMax<=area.xMax+1&&bounds.yMin>=area.yMin-1&&bounds.yMax<=area.yMax+1;
  void InspectSafeFrame(CarnivalPopup popup,string context){
   var emblem=popup.Stage.Find("Popup entrance/Bowling emblem");var backdrop=popup.transform.Find("Bowling backdrop");
   Check(emblem!=null&&emblem.GetComponent<Image>().sprite.name=="bowling-emblem"&&!emblem.GetComponent<Image>().raycastTarget,context+": shared bowling emblem is present and cannot block touches");
   var background=backdrop.GetComponent<Image>();
   var bgRect=background.rectTransform.rect;
   Check(!background.gameObject.activeSelf||background.sprite.name=="backdrop-bowling"&&Mathf.Abs(bgRect.width/bgRect.height-background.sprite.rect.width/background.sprite.rect.height)<.001f&&FullyInside(Bounds((RectTransform)popup.transform),Bounds(background.rectTransform)),context+": shared bowling background fills without distortion");
   Check(popup.Content.GetComponent<Image>().sprite.texture.name=="panel-settings",context+": shared cream-gold panel");
   Check(popup.Title==null||popup.Title.color.grayscale<.6f,context+": heading uses dark ink on cream");
   Check(popup.Stage.Find("Ferris wheel silhouette")==null&&popup.Stage.Find("Popup entrance/Festival canopy")==null,context+": no previous wheel or tent artwork");
   var closeArt=popup.CloseButton==null?null:popup.CloseButton.targetGraphic.transform.Find("Close circle") as RectTransform;
   if(popup.CloseButton!=null)Check(emblem!=null&&closeArt!=null&&!Bounds(emblem.GetComponent<RectTransform>()).Overlaps(Bounds(closeArt)),context+": emblem cannot cover close artwork");
   Rect safe=CrispUI.SafeArea,app=game.GetComponent<HtmlReferenceHUD>().AppRect;
   Rect available=Rect.MinMaxRect(Mathf.Max(safe.xMin,app.xMin),Mathf.Max(safe.yMin,app.yMin),Mathf.Min(safe.xMax,app.xMax),Mathf.Min(safe.yMax,app.yMax));
   Check(FullyInside(Bounds(popup.Stage),available),context+": entire stage fits the actual safe area and game viewport");
   foreach(string obsolete in new[]{"Level chip","Popup level","Balance chip","Popup coin","Popup balance"})
    Check(popup.Stage.Find(obsolete)==null,context+": no legacy "+obsolete);
   Check(popup.Content.Find("Completed level")==null&&popup.Content.Find("Unlock milestone")==null,context+": no numbered level badge");
   if(popup.WalletCoin!=null){
    float unit=app.width/390f;
    var anchor=CrispUI.CoinHeaderOrigin(app,safe);
    var expected=new Vector2(app.xMin+anchor.x+30*unit,app.yMax-anchor.y-17*unit);
    Check(Vector2.Distance(Bounds(popup.WalletCoin).center,expected)<1,context+": coin icon is anchored at the top left");
   }
   foreach(var rect in popup.GetComponentsInChildren<RectTransform>()){
    if(!rect.gameObject.activeInHierarchy)continue;
    if(rect.name=="Coin plate"){
     var coinPlate=rect.GetComponent<CrispShape>();
     Check(coinPlate!=null&&coinPlate.color==CrispUI.CoinPlateTint&&Mathf.Approximately(coinPlate.Radius/rect.rect.width,10f/88f),context+": visible wallet matches the home background");
    }
    else if(rect.name!="Coin"&&rect.name!="coins"&&rect.name!="Bowling emblem"&&rect.name!="Festival brand")continue;
    Check(FullyInside(Bounds(rect),available),context+": complete visible bounds of "+rect.name);
    var graphic=rect.GetComponent<Graphic>();Check(graphic!=null&&!graphic.canvasRenderer.cull,context+": header/artwork is not clipped: "+rect.name);
   }
   Check(FullyInside(Bounds(popup.Content),available)&&(popup.CloseButton==null||FullyInside(Bounds(popup.CloseButton.GetComponent<RectTransform>()),available)),context+": panel and any close target fit");
  }
  IEnumerator CaptureSafePopup(string kind,string name,bool showsCoins){
   yield return null;var popup=FindPopup(kind);Check(popup!=null,"Safe-area fixture exists: "+name);if(popup==null)yield break;popup.Settle();yield return null;
   Check((popup.WalletCoin!=null)==showsCoins,"Screen wallet visibility: "+name);
   Inspect(kind);Capture(name);
  }
  IEnumerator PopupSafeAreaChecks(){
   var sizes=new[]{new Vector2Int(320,568),new Vector2Int(390,844),new Vector2Int(1170,2532),new Vector2Int(393,852),new Vector2Int(390,844),new Vector2Int(768,1024),new Vector2Int(1024,768)};
   var safeAreas=new[]{new Rect(0,0,320,568),new Rect(0,34,390,763),new Rect(0,102,1170,2289),new Rect(0,34,393,759),new Rect(16,34,358,763),new Rect(0,20,768,980),new Rect(40,20,960,730)};
   var adventure=game.GetComponent<AdventureHUD>();var view=game.GetComponent<HtmlReferenceHUD>();
   foreach(string language in new[]{"tr","en"})for(int sample=0;sample<sizes.Length;sample++){
    GameLocalization.SetPreference(language);Size(sizes[sample]);CrispUI.ReviewSafeArea=safeAreas[sample];yield return new WaitForSecondsRealtime(.2f);
    PurchaseWallet(1000);PlayerPrefs.SetString(PinPopAdventure.SaveKey,JsonUtility.ToJson(new AdventureSave{lessons=511}));game.Adventure.Reload();Board(11);yield return null;
    string suffix=language+"-"+sizes[sample].x+"-safe-"+sample;
    game.Hud.ShowShop();yield return CaptureSafePopup("Custom","shop-"+suffix,true);Click("CLOSE_SHOP");
    game.Hud.ShowSettings();yield return CaptureSafePopup("Settings","settings-game-"+suffix,false);
    Check(GameObject.Find("LANGUAGE_DROPDOWN")==null,"Settings has no language control");Click("CLOSE_SETTINGS");
    game.SetMenu(true);game.Hud.ShowHome();game.Hud.ShowSettings();yield return CaptureSafePopup("Settings","settings-home-"+suffix,false);Click("CLOSE_SETTINGS");game.SetMenu(false);game.Hud.ShowGame();
    game.Hud.ShowSwapShop();yield return CaptureSafePopup("Custom","swap-"+suffix,true);Click("SWAP_BUY_CANCEL");
    for(int id=0;id<4;id++){adventure.ShowBooster(id);yield return CaptureSafePopup("Custom","helper-"+id+"-"+suffix,true);Click("ADVENTURE_CLOSE");}
    game.Hud.ShowResult(false);yield return CaptureSafePopup("Failure","failure-"+suffix,false);game.Hud.HideResult();game.Hud.ShowResult(true);yield return CaptureSafePopup("Success","success-"+suffix,true);game.Hud.HideResult();
    view.Overlay("restart");yield return CaptureSafePopup("Restart","restart-"+suffix,true);game.Hud.CloseOverlays();
    view.Overlay("featureProgress");yield return CaptureSafePopup("Progress","progress-"+suffix,true);game.Hud.HideResult();Time.timeScale=1;
    var lesson=typeof(AdventureHUD).GetMethod("PresentLesson",BindingFlags.Instance|BindingFlags.NonPublic);
    lesson.Invoke(adventure,new object[]{GameLocalization.Text("BAĞLI ÜÇLÜ")+"\n"});yield return CaptureSafePopup("Unlock","unlock-"+suffix,true);Click("ADVENTURE_CLOSE");
    lesson.Invoke(adventure,new object[]{"SEKME ENGELLERİ\n"+GameLocalization.Text("Topu ön kenarda sağa–sola kaydır. Engellerin yanından açı bularak at.")});
    yield return CaptureSafePopup("Custom","bumper-obstacles-"+suffix,true);Click("ADVENTURE_CLOSE");
    if(sample==1){
     foreach(string title in new[]{"BUZLU DUBA","HAREKETLİ BARİYER",GameLocalization.Format("{0} AÇILDI",Art.Names[3])}){
      lesson.Invoke(adventure,new object[]{title+"\n"});
      yield return CaptureSafePopup("Custom","mechanic-"+GameLocalization.Text(title)+"-"+suffix,true);
      Click("ADVENTURE_CLOSE");
     }
    }
   }
   // Exercise the entrance at a real notched resolution, not only its final pose.
   Size(new Vector2Int(1170,2532));yield return new WaitForSecondsRealtime(.2f);Board(11);CrispUI.ReviewReducedMotion=false;game.Hud.ShowShop();yield return new WaitForSecondsRealtime(.08f);Canvas.ForceUpdateCanvases();InspectSafeFrame(FindPopup("Custom"),"Animated shop entrance");yield return new WaitForSecondsRealtime(.7f);game.Hud.CloseOverlays();CrispUI.ReviewReducedMotion=true;
   yield return PurchaseChecks();
  }
 }
}
#endif
