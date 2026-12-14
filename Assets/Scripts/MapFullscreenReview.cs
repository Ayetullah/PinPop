#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 public sealed partial class CarnivalUIReview {
  void CheckSafeElement(string name,Vector2Int size){
   var element=GameObject.Find(name);
   Check(element!=null&&FullyInside(Bounds((RectTransform)element.transform),CrispUI.SafeArea),name+" fits the safe area: "+size);
  }
  IEnumerator MapFullscreenChecks(){
   var adventure=game.GetComponent<AdventureHUD>();
   foreach(string language in new[]{"tr","en"})foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(390,844),new Vector2Int(1170,2532),new Vector2Int(430,1000),new Vector2Int(768,1024),new Vector2Int(1024,768)}){
    GameLocalization.SetPreference(language);Size(size);if(size.x==390)CrispUI.ReviewSafeArea=new Rect(0,34,390,763);
    if(size.x==1024)CrispUI.ReviewSafeArea=new Rect(40,20,960,730);
    yield return new WaitForSecondsRealtime(.3f);
    if(language=="en"){
     game.SetMenu(true);game.Hud.ShowHome();yield return null;Canvas.ForceUpdateCanvases();
     var stand=(RectTransform)GameObject.Find("Home bowling stand").transform;
     var booth=stand.GetComponent<FestivalHomeBooth>();
     Check(booth.Shot!=null&&Mathf.Abs(booth.Shot.aspect-stand.rect.width/stand.rect.height)<.001f,
      "Home booth camera uses the viewport aspect without stretching: "+size);
     foreach(string name in new[]{"HOME_SETTINGS","PLAY","HOME_SHOP","HOME_TAB"})CheckSafeElement(name,size);
     Capture("home-layout-"+size.x);
    }
    Board(3);yield return null;Canvas.ForceUpdateCanvases();
    if(language=="en"){
     foreach(string name in new[]{"SETTINGS","Coin","TOGGLE_HELPERS","Control dock","Queue position 2","SWAP"})CheckSafeElement(name,size);
     Capture("game-layout-"+size.x);
    }
    int moves=game.Moves,coins=game.Coins,attempt=game.AttemptId;
    adventure.ShowMap();yield return new WaitForSecondsRealtime(.4f);Canvas.ForceUpdateCanvases();
    var map=FindFirstObjectByType<CarnivalMapView>();var viewport=Bounds(map.MapScroll.viewport);
    var fullMap=Bounds(GameObject.Find("Adventure card").GetComponent<RectTransform>());
    Check(Vector2.Distance(fullMap.min,Vector2.zero)<1&&Vector2.Distance(fullMap.max,new Vector2(size.x,size.y))<1,"Map covers every screen edge: "+language+" / "+size);
    var backdrop=GameObject.Find("Adventure card").transform.GetChild(0).GetComponent<Image>();
    var backdropBounds=Bounds(backdrop.rectTransform);
    Check(FullyInside(fullMap,backdropBounds)&&Mathf.Abs(backdropBounds.width/backdropBounds.height-backdrop.sprite.rect.width/backdrop.sprite.rect.height)<.001f,"Map background covers without distortion: "+size);
    var tabs=Bounds(GameObject.Find("MAP_REGION_0").GetComponent<Button>().targetGraphic.rectTransform);
    Check(viewport.yMax<tabs.yMin&&map.MapScroll.viewport.GetComponent<RectMask2D>()!=null,"The scrolling route is clipped below the region header");
    var allowed=GameObject.Find("MAP_LABEL_"+AdventureRules.ClampLevel(game.HighestLevel)).GetComponent<Button>();
    Check(allowed.interactable&&allowed.targetGraphic.raycastTarget,"Current level can be opened from its name card");
    if(game.HighestLevel<19)Check(!GameObject.Find("MAP_LABEL_19").GetComponent<Button>().interactable,"A locked name card cannot open a level");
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
    Check(shop.Stage.Find("Popup level")==null&&shop.Stage.Find("Level chip")==null,"Shop hides level text and plate");
    Check(shop.transform.Find("Purchase wallet").gameObject.activeInHierarchy,"Shop shows its wallet in the screen header");Capture("shop-no-level-"+language+"-"+size.x);Click("CLOSE_SHOP");yield return null;
    game.Hud.ShowSettings();yield return null;Check(FindPopup("Settings").Stage.Find("Popup level")==null,"Settings hides level header");game.Hud.CloseOverlays();
   }
  }
 }
}
#endif
