#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace PinPop {
 public sealed partial class CarnivalUIReview {
  IEnumerator FinishNavigation(){float began=Time.unscaledTime;while(game.Hud.NavigationBusy&&Time.unscaledTime-began<3)yield return null;Check(!game.Hud.NavigationBusy,"Page transition always releases its input blocker");yield return new WaitForSecondsRealtime(.12f);}
  IEnumerator HomeMotionRecoveryChecks(){
   CrispUI.ReviewReducedMotion=false;
   foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(390,844),new Vector2Int(1170,2532)}){
    Size(size);if(size.x==390)CrispUI.ReviewSafeArea=new Rect(0,34,390,763);yield return new WaitForSecondsRealtime(.25f);Board(3);game.SetMenu(true);game.Hud.ShowHome();yield return new WaitForSecondsRealtime(.45f);
    var motion=FindFirstObjectByType<FestivalHomeMotion>();var play=GameObject.Find("PLAY").GetComponent<RectTransform>();
    Check(motion!=null&&play.TryGetComponent<CanvasGroup>(out var initial),"Play group is bound during menu construction / "+size);
    Check(GameObject.Find("Home tagline")==null,"Removed tagline is absent / "+size);
    for(int cycle=0;cycle<4;cycle++){
     var old=play.GetComponent<CanvasGroup>();DestroyImmediate(old);
     Check(old==null&&!object.ReferenceEquals(old,null),"Exercise a destroyed Unity wrapper, not a CLR null");
     yield return null;yield return null;
     Check(play.TryGetComponent<CanvasGroup>(out var replacement)&&replacement&&replacement!=old,"Missing Play group is safely recreated / "+cycle);
     Check(play.GetComponents<CanvasGroup>().Length==1,"Recovery creates exactly one group / "+cycle);
     yield return new WaitForSecondsRealtime(.1f);Check(play.GetComponent<CanvasGroup>().alpha>.99f,"Recovered group remains visible");
    }
    motion.gameObject.SetActive(false);yield return null;motion.gameObject.SetActive(true);yield return new WaitForSecondsRealtime(.45f);
    Check(play.GetComponent<CanvasGroup>().alpha>.99f&&Vector3.Distance(play.localScale,Vector3.one)<.001f,"Reopening home completes the Play entrance");
    Capture("home-fixed-"+size.x);
    Click("HOME_SHOP");yield return FinishNavigation();Check(game.Hud.ShopVisible&&game.Paused,"Play recovery preserves navigation to shop");Click("CLOSE_SHOP");yield return FinishNavigation();Check(game.Hud.HomeVisible&&!game.Paused,"Shop closes back to the repaired home");
   }
   CrispUI.ReviewReducedMotion=true;
  }
  IEnumerator FestivalNavigationChecks(){
   CrispUI.ReviewReducedMotion=false;
   new PinPopEconomy(new EconomySave{coins=300,swaps=3,highestLevel=3}).Save();game.ReloadEconomy();
   foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(390,844),new Vector2Int(1170,2532)}){
    Size(size);if(size.x==390)CrispUI.ReviewSafeArea=new Rect(0,34,390,763);yield return new WaitForSecondsRealtime(.3f);Board(3);game.SetMenu(true);game.Hud.ShowHome();yield return new WaitForSecondsRealtime(.5f);
    int coins=game.Coins,swaps=game.SwapCredits;var inventory=(int[])game.Adventure.Data.stock.Clone();
    var scene=GameObject.Find("Festival home scene").GetComponent<Image>();Check(scene.sprite.texture.name=="opening-end","Home uses the actual splash artwork");Check(scene.material.shader.name=="UI/PinPopFestivalHome"&&scene.material.GetFloat("_Motion")==1,"Main-menu pennants use live GPU animation");Check(scene.material.HasProperty("_TitleMotion")&&scene.material.GetFloat("_TitleMotion")>.5f,"Main-menu title animation starts after splash");Check(GameObject.Find("Logo")==null,"Home removes the old flat wordmark");Check(GameObject.Find("Home current level").GetComponent<Text>().text==GameLocalization.Format("BÖLÜM {0}",4),"Home retains live current level");
    foreach(string name in new[]{"PLAY","HOME_SHOP","HOME_TAB","HOME_SETTINGS"}){
     var button=GameObject.Find(name).GetComponent<Button>();var bounds=Bounds(button.GetComponent<RectTransform>());Check(FullyInside(bounds,CrispUI.SafeArea),"Home action stays in safe area: "+name+" / "+size);Check(bounds.width>=44*size.x/390f&&bounds.height>=44*size.x/390f,"Home action keeps comfortable touch size: "+name);
    }
    Capture("home-"+size.x);
    Click("HOME_SETTINGS");Check(game.Hud.NavigationBusy&&game.Paused,"Settings transition starts and pauses simulation immediately");
    int duplicate=0;Check(!game.Hud.Navigate(()=>duplicate++)&&duplicate==0,"Repeated navigation cannot stack actions");
    yield return new WaitForSecondsRealtime(.12f);var pointer=new PointerEventData(events){position=new Vector2(size.x*.5f,size.y*.5f)};var hits=new System.Collections.Generic.List<RaycastResult>();events.RaycastAll(pointer,hits);Check(hits.Count>0&&hits[0].gameObject.name=="Festival navigation blocker","Wipe intercepts taps, including unpainted areas");Capture("navigation-early-"+size.x);
    var transition=game.GetComponent<FestivalNavigation>();while(game.Hud.NavigationBusy&&transition.Progress<.49f)yield return null;Capture("navigation-cover-"+size.x);yield return FinishNavigation();
    Check(game.Hud.SettingsVisible&&game.Paused,"Settings opens at the covered midpoint");Capture("settings-"+size.x);Click("CLOSE_SETTINGS");yield return FinishNavigation();Check(game.Hud.HomeVisible&&!game.Paused&&!game.Hud.SettingsVisible,"Settings cross returns to home");
    Click("HOME_SHOP");yield return FinishNavigation();Check(game.Hud.ShopVisible&&game.Paused,"Shop navigation preserves modal pause");Click("CLOSE_SHOP");yield return FinishNavigation();Check(!game.Hud.ShopVisible&&!game.Paused,"Shop cross resumes home");
    Click("PLAY");yield return FinishNavigation();var adventure=game.GetComponent<AdventureHUD>();Check(adventure.ModalVisible&&game.Paused,"Play opens map through shared transition");Capture("map-"+size.x);Click("ADVENTURE_CLOSE");yield return FinishNavigation();Check(!adventure.ModalVisible&&!game.Paused,"Map cross returns through shared transition");
    Click("HOME_TAB");yield return FinishNavigation();var map=FindFirstObjectByType<CarnivalMapView>();map.FocusOnLevel(3);yield return null;Click("MAP_LEVEL_3");Check(game.Transitioning,"Map selection starts real level loading");
    yield return new WaitForSecondsRealtime(BowlingTransition.Duration*.54f);var curtain=GameObject.Find("Loading curtain").GetComponent<BowlingTransition>();Check(curtain!=null&&curtain.GetComponent<CanvasRenderer>()!=null&&curtain.raycastTarget,"Level curtain remains a valid input blocker");Check(GameObject.Find("Transition level")==null,"Loading transition has no redundant level label");var rollingBall=GameObject.Find("Transition bowling ball").GetComponent<RectTransform>();float ballX=rollingBall.anchoredPosition.x;Capture("level-transition-"+size.x);
    yield return new WaitForSecondsRealtime(BowlingTransition.Duration*.22f);Check(rollingBall.anchoredPosition.x-ballX>20,"Transition ball rolls continuously into the late part of the reveal");var title=GameObject.Find("Transition gold NPOP").GetComponent<RectTransform>();float titleY=title.anchoredPosition.y;yield return new WaitForSecondsRealtime(.12f);Check(Mathf.Abs(title.anchoredPosition.y-titleY)>.05f,"Transition title gently moves after the pin lands");
    float began=Time.unscaledTime;while(game.Transitioning&&Time.unscaledTime-began<6)yield return null;
    Check(!game.Transitioning&&!game.InMenu&&game.Level==3&&!game.Paused,"Loading animation completes into the selected level");Check(string.IsNullOrEmpty(GameObject.Find("Banner").GetComponent<Text>().text),"Board entrance has no oversized level banner");Check(GameObject.Find("level").GetComponent<Text>().text==GameLocalization.Format("BÖLÜM {0}",4),"Persistent gameplay level header is preserved");Capture("game-"+size.x);
    Check(game.Coins==coins&&game.SwapCredits==swaps,"Navigation does not spend coins or swap stock");for(int i=0;i<4;i++)Check(game.Adventure.Data.stock[i]==inventory[i],"Navigation preserves helper inventory "+i);
    Click("SETTINGS");yield return FinishNavigation();Check(game.Hud.SettingsVisible&&game.Paused,"Gameplay settings opens normally");
    Check(GameObject.Find("HELP_SETTINGS")==null&&GameObject.Find("GO_HOME")!=null,"Gameplay settings replaces How to Play with Main Menu");
    Check(GameObject.Find("GO_HOME").GetComponentInChildren<Text>().text=="MAIN MENU"&&GameObject.Find("RESTART")!=null,"Main Menu label and Restart action are both present");Capture("settings-main-menu-"+size.x);
    Click("GO_HOME");yield return FinishNavigation();Check(game.InMenu&&game.Hud.HomeVisible&&!game.Hud.SettingsVisible&&!game.Paused,"Main Menu button returns home and clears the pause");
    Check(game.Coins==coins&&game.SwapCredits==swaps&&game.Level==3,"Main Menu action preserves currency, swap stock and selected level");
   }
   CrispUI.ReviewReducedMotion=true;
  }
 }
}
#endif
