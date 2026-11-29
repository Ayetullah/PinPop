#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 public sealed partial class CarnivalUIReview {
  IEnumerator MapFullscreenChecks(){
   var adventure=game.GetComponent<AdventureHUD>();
   foreach(string language in new[]{"tr","en"})foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(390,844),new Vector2Int(1170,2532)}){
    GameLocalization.SetPreference(language);Size(size);if(size.x==390)CrispUI.ReviewSafeArea=new Rect(0,34,390,763);
    yield return new WaitForSecondsRealtime(.3f);Board(3);yield return null;
    int moves=game.Moves,coins=game.Coins,attempt=game.AttemptId;
    adventure.ShowMap();yield return new WaitForSecondsRealtime(.4f);Canvas.ForceUpdateCanvases();
    var map=FindFirstObjectByType<CarnivalMapView>();var viewport=Bounds(map.MapScroll.viewport);
    Check(Vector2.Distance(viewport.min,Vector2.zero)<1&&Vector2.Distance(viewport.max,new Vector2(size.x,size.y))<1,"Map covers every screen edge: "+language+" / "+size);
    Check(GameObject.Find("Map card border")==null&&GameObject.Find("Map card shadow")==null,"Map has no floating card border or shadow");
    var close=GameObject.Find("ADVENTURE_CLOSE");Check(FullyInside(Bounds(close.GetComponent<RectTransform>()),CrispUI.SafeArea),"Full close target respects safe area");
    foreach(string name in new[]{"Region title","Region subtitle"}){
     var text=GameObject.Find(name).GetComponent<Text>();Check(FullyInside(Bounds(text.rectTransform),CrispUI.SafeArea)&&text.preferredHeight<=text.rectTransform.rect.height+1,"Safe, readable map header: "+name);
    }
    Check(GameObject.Find("Map wallet")==null&&GameObject.Find("Map coin balance")==null&&GameObject.Find("Map coin icon")==null,"Map has no wallet display");
    Check(GameObject.Find("Map region progress")==null&&GameObject.Find("Region progress label")==null,"Map has no region fraction display");
    foreach(var text in map.GetComponentsInChildren<Text>())if(text.name.StartsWith("Stop attraction")||text.name.StartsWith("Stop rule"))Check(text.preferredHeight<=text.rectTransform.rect.height+1,"Polished stop copy fits: "+text.text);
    Capture("map-fullscreen-"+language+"-"+size.x);
    map.FocusOnLevel(19);yield return null;Check(map.ScrollOffset>0,"Map reaches the last level");
    var last=GameObject.Find("MAP_LEVEL_19").GetComponent<RectTransform>();Check(FullyInside(Bounds(last),viewport),"Last node is visible after scrolling");
    Capture("map-last-level-"+language+"-"+size.x);Click("ADVENTURE_CLOSE");yield return null;
    Check(!adventure.ModalVisible&&!game.Paused&&game.Moves==moves&&game.Coins==coins&&game.AttemptId==attempt,"Map cross resumes unchanged game");
    game.Hud.ShowShop();yield return new WaitForSecondsRealtime(.3f);var shop=FindPopup("Custom");
    Check(!shop.Stage.Find("Popup level").gameObject.activeSelf&&!shop.Stage.Find("Level chip").gameObject.activeSelf,"Shop hides level text and plate");
    Check(shop.Stage.Find("Popup balance").gameObject.activeInHierarchy,"Shop retains balance");Capture("shop-no-level-"+language+"-"+size.x);Click("CLOSE_SHOP");yield return null;
    game.Hud.ShowSettings();yield return null;Check(!FindPopup("Settings").Stage.Find("Popup level").gameObject.activeInHierarchy,"Settings hides level header");game.Hud.CloseOverlays();
   }
  }
 }
}
#endif
