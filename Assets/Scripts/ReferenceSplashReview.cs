#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace PinPop {
 public sealed class ReferenceSplashReview:MonoBehaviour {
  [Serializable]class Report{public bool complete;public int passed,failed;public List<string> checks=new List<string>();}
  Report report=new Report();string folder;RenderTexture target;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-reference-splash-test")>=0)new GameObject("Reference splash verification").AddComponent<ReferenceSplashReview>();}
  void Check(bool value,string text){if(value)report.passed++;else report.failed++;report.checks.Add((value?"PASS: ":"FAIL: ")+text);Debug.Log(report.checks[report.checks.Count-1]);Save();}
  void Save(){File.WriteAllText(Path.Combine(folder,"verification.json"),JsonUtility.ToJson(report,true));}
  void Capture(string name,Camera camera){camera.Render();var old=RenderTexture.active;RenderTexture.active=target;var texture=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(folder,name+".png"),texture.EncodeToPNG());Destroy(texture);RenderTexture.active=old;}
  IEnumerator Start(){
   folder=Environment.GetEnvironmentVariable("PINPOP_QA_DIR")??"/tmp/pinpop-reference-splash-qa";Directory.CreateDirectory(folder);CrispUI.ReviewSize=new Vector2Int(390,844);CrispUI.ReviewSafeArea=new Rect(0,34,390,763);
   target=new RenderTexture(390,844,24);target.Create();float start=Time.realtimeSinceStartup;
   while(PinPopSplash.Instance==null&&Time.realtimeSinceStartup-start<10)yield return null;
   var splash=PinPopSplash.Instance;Check(splash!=null,"Reference startup is installed before gameplay");if(splash==null){Application.Quit(1);yield break;}
   splash.SplashCamera.targetTexture=target;
   var logo=GameObject.Find("Splash logo pin").GetComponent<Image>();
   var backdrop=GameObject.Find("Startup blocker").GetComponent<Image>();
   Check(splash.GetComponentInChildren<BowlingTransition>(true)==null,"Startup is independent from the bowling transition");
   var goldWordmark=GameObject.Find("Splash gold NPOP").GetComponent<Image>();
   Check(logo.sprite==FestivalArt.Sprite("menu-pin-pink")&&goldWordmark.sprite==FestivalArt.Sprite("logo-npop")&&GameObject.Find("Splash gradient and bunting")!=null,"Startup uses the full golden wordmark, the pink pin and bunting");
   Check(backdrop.color==Art.Hex(PinPopSplash.LaunchBackgroundHex),"First Unity frame uses the iOS launch color");
   var pink=logo.rectTransform;
   var cyan=GameObject.Find("Splash cyan pin").GetComponent<RectTransform>();
   var purple=GameObject.Find("Splash purple pin").GetComponent<RectTransform>();
   var table=GameObject.Find("Splash bowling table").GetComponent<Image>();
   Check(table.sprite==FestivalArt.Sprite("transition-table")&&
     Vector2.Distance(table.rectTransform.anchoredPosition,new Vector2(195,-502.18f))<.15f&&
     Vector2.Distance(table.rectTransform.sizeDelta,new Vector2(297.414f,193.698f))<.15f,
     "Bowling table matches the HTML image and its layout at 390 × 844");
   Check(MatchesPin(cyan,"menu-pin-cyan",new Vector2(156.624f,-486.23f))&&
     Vector2.Distance(pink.anchoredPosition,new Vector2(195,-493.06f))<.15f&&
     MatchesPin(purple,"menu-pin-purple",new Vector2(233.376f,-486.23f)),
     "All three HTML pin images are centered independently from their tumble pivots");
   var ball=GameObject.Find("Splash bowling ball").GetComponent<RectTransform>();
   float startBall=ball.anchoredPosition.x;
   var captures=new HashSet<int>();float[] times={.04f,.62f,1.07f,1.38f,1.62f};
   bool blocked=false,continuousArtwork=true,startHidden=false,revealed=false;
   bool pinsFell=false,pinFlew=false,ballRolledRight=false,pinLanded=false,ballStopped=false,starsLit=false,ballStayedLow=true,wordmarkStayedVisible=true;
   var star=GameObject.Find("Splash sparkle 1").GetComponent<RectTransform>();
   var openingP=GameObject.Find("Splash first gold P").GetComponent<RectTransform>();
   var sceneArt=GameObject.Find("Splash bowling scene").GetComponent<CanvasGroup>();
   var flags=GameObject.Find("Splash bunting flags").GetComponent<CanvasRenderer>();
   flags.GetComponent<SplashBuntingGraphic>().Sample(0);
   Canvas.ForceUpdateCanvases();
   var flagsAtRest=flags.GetMesh().vertices;
   bool flagsChecked=false,flagsMovedAfterLanding=false;
   Vector3[] flagsAfterLanding=null;
   bool coverMidpoint=false,wordmarkAligned=false,sceneClearedBeforeReveal=true;
   int coins=-1,swaps=-1,level=-1;
   while(PinPopSplash.Visible&&Time.realtimeSinceStartup-start<25){
    splash=PinPopSplash.Instance;continuousArtwork&=splash.ArtworkOpacity>=.999f;
    bool pinSeated=Vector2.Distance(pink.anchoredPosition,SplashStrike.OpeningI)<.01f;
    startHidden|=splash.AnimationSeconds<=.16f&&!pinSeated&&goldWordmark.isActiveAndEnabled;
    revealed|=splash.AnimationSeconds>=PinPopSplash.AnimationDuration&&splash.ShownProgress>=.999f;
    pinsFell|=Mathf.DeltaAngle(0,cyan.localEulerAngles.z)>62&&Mathf.DeltaAngle(0,purple.localEulerAngles.z)<-62;
    pinFlew|=pink.anchoredPosition.y>-410&&!pinSeated;
    ballRolledRight|=ball.anchoredPosition.x>startBall+150;
    pinLanded|=pinSeated;
    ballStopped|=Vector2.Distance(ball.anchoredPosition,SplashStrike.BallRest)<.01f;
    starsLit|=pinSeated&&star.localScale.x>1.05f;
    ballStayedLow&=ball.anchoredPosition.y<-445;
    wordmarkStayedVisible&=goldWordmark.isActiveAndEnabled&&goldWordmark.color.a>.99f;
    for(int i=0;i<times.Length;i++)if(splash.AnimationSeconds>=times[i]&&!captures.Contains(i)){Capture("motion-"+i,splash.SplashCamera);captures.Add(i);}
    if(!flagsChecked&&splash.AnimationSeconds>=.50f){
     Canvas.ForceUpdateCanvases();
     var moved=flags.GetMesh().vertices;
     bool anchorsFixed=flagsAtRest.Length==59&&moved.Length==59;
     for(int i=0;i<4&&anchorsFixed;i++)anchorsFixed=flagsAtRest[i]==moved[i];
     for(int i=4;i<moved.Length&&anchorsFixed;i+=5)
      anchorsFixed=flagsAtRest[i]==moved[i]&&flagsAtRest[i+1]==moved[i+1];
     Check(anchorsFixed&&Vector3.Distance(flagsAtRest[8],moved[8])>2&&
      Vector3.Distance(moved[8]-flagsAtRest[8],moved[13]-flagsAtRest[13])>1,
      "Bunting flutters at staggered angles while the rope and sewn edges stay fixed");
     flagsChecked=true;
    }
    if(splash.AnimationFinished&&!splash.Ready&&!flagsMovedAfterLanding){
     Canvas.ForceUpdateCanvases();
     var settledFlags=flags.GetMesh().vertices;
     if(flagsAfterLanding==null)flagsAfterLanding=settledFlags;
     else for(int i=8;i<settledFlags.Length;i+=5)
      flagsMovedAfterLanding|=Vector3.Distance(settledFlags[i],flagsAfterLanding[i])>.03f;
    }
    var game=FindFirstObjectByType<PinPopGame>();
    if(splash.CoverOpacity<.999f)sceneClearedBeforeReveal&=sceneArt.alpha<.001f;
    if(splash.CoverOpacity>.20f&&splash.CoverOpacity<.55f)coverMidpoint=true;
    if(game!=null&&game.Initialized&&splash.CoverOpacity>.001f&&splash.CoverOpacity<.06f){
     var menuP=game.GetComponent<HtmlReferenceHUD>().HomeTitle.Find("Logo P").GetComponent<RectTransform>();
     Vector2 a=RectTransformUtility.WorldToScreenPoint(splash.SplashCamera,openingP.TransformPoint(openingP.rect.center));
     Vector2 b=RectTransformUtility.WorldToScreenPoint(game.Hud.UICamera,menuP.TransformPoint(menuP.rect.center));
     wordmarkAligned|=Vector2.Distance(a,b)<1;
    }
    if(game!=null&&game.Initialized&&!blocked){
     blocked=true;coins=game.Coins;swaps=game.SwapCredits;level=game.Level;Check(splash.AnimationFinished,"Startup completes its logo reveal before the menu is ready");
     var pointer=new PointerEventData(EventSystem.current){position=new Vector2(195,130)};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);Check(hits.Count>0&&hits[0].gameObject.name=="Startup blocker","Startup blocks menu touches until opening finishes");
     game.GetComponent<AdventureHUD>().ShowMap();Check(!game.GetComponent<AdventureHUD>().ModalVisible,"Startup cannot open the map underneath");
    }
    yield return null;
   }
   Check(startHidden&&revealed,"First frame shows the gold O and empty I slot, and the progress bar reaches full");
   Check(pinsFell&&ballRolledRight&&ballStopped&&ballStayedLow,"The ball hits the pins and comes to rest on the table");
   Check(pinFlew&&pinLanded&&starsLit,"The pink pin lands at I and the stars light up");
   Check(flagsChecked,"Bunting animation was sampled during the opening");
   Check(flagsMovedAfterLanding,"Flags still flutter after the bowling action ends and the menu is loading");
   Check(wordmarkStayedVisible,"The same gold O remains visible throughout the opening");
   Check(coverMidpoint&&wordmarkAligned&&sceneClearedBeforeReveal,"The scene fades before the cover and the wordmark reaches its menu position before the handoff");
   Check(captures.Count==times.Length,"Opening, roll, impact, flight and landing all render");Check(continuousArtwork,"Opening artwork remains visible throughout the crossfade");Check(!PinPopSplash.Visible,"Opening automatically completes instead of waiting for a replay button");
   Check(PinPopSplash.LastDisplaySeconds>=PinPopSplash.AnimationDuration,"Whole reference animation is shown");
   var current=FindFirstObjectByType<PinPopGame>();Check(current!=null&&current.Initialized&&current.InMenu&&current.Hud.HomeVisible,"Prepared main menu is visible after opening");Check(current.Coins==coins&&current.SwapCredits==swaps&&current.Level==level,"Opening preserves wallet, swaps and level");
   var livePlay=GameObject.Find("PLAY");bool playStayedVisible=livePlay!=null;float revealStart=Time.realtimeSinceStartup;
   while(Time.realtimeSinceStartup-revealStart<.45f){playStayedVisible&=livePlay!=null&&livePlay.GetComponent<CanvasGroup>().alpha>=.999f&&Vector3.Distance(livePlay.transform.localScale,Vector3.one)<.001f;yield return null;}
   Check(playStayedVisible,"Play remains fully visible through the splash-to-menu reveal");
   Check(GameObject.Find("pinpop-replay")==null,"HTML demo replay control is excluded from the game");
   var previewObject=new GameObject("Reference fit preview");previewObject.SetActive(false);var preview=previewObject.AddComponent<PinPopSplash>();preview.BuildEditorPreview();previewObject.SetActive(true);
   foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(390,844),new Vector2Int(1170,2532),new Vector2Int(430,1000),new Vector2Int(768,1024),new Vector2Int(1024,768)}){
    target.Release();Destroy(target);target=new RenderTexture(size.x,size.y,24);target.Create();preview.SplashCamera.targetTexture=target;preview.FitTo(size.x,size.y);Canvas.ForceUpdateCanvases();
    Capture("layout-"+size.x,preview.SplashCamera);Canvas.ForceUpdateCanvases();var rect=preview.transform.Find("Startup canvas/Startup artwork").GetComponent<RectTransform>();var corners=new Vector3[4];rect.GetWorldCorners(corners);Vector2 a=RectTransformUtility.WorldToScreenPoint(preview.SplashCamera,corners[0]),b=RectTransformUtility.WorldToScreenPoint(preview.SplashCamera,corners[2]);
    Check(Mathf.Abs((b.x-a.x)/(b.y-a.y)-SplashStrike.Width/SplashStrike.Height)<.001f,"Reference artwork keeps its aspect: "+size);
    var canvas=(RectTransform)rect.parent;
    var background=(RectTransform)canvas.Find("Splash gradient and bunting");
    Check(background!=null&&Vector2.Distance(canvas.rect.size,background.rect.size)<1,"Splash backdrop covers the entire viewport: "+size);
    Check(a.x>=-1&&a.y>=-1&&b.x<=size.x+1&&b.y<=size.y+1,"Reference composition fits without cropping: "+size);
   }
   Destroy(preview.gameObject);
   var launchObject=new GameObject("Native startup frame capture");launchObject.SetActive(false);
   var launch=launchObject.AddComponent<PinPopSplash>();launch.BuildEditorPreview(0);launchObject.SetActive(true);
   launch.SplashCamera.targetTexture=target;launch.FitTo(1170,2532);Canvas.ForceUpdateCanvases();
   Capture("ios-launch-frame",launch.SplashCamera);Destroy(launchObject);
   Check(File.Exists(Path.Combine(folder,"ios-launch-frame.png")),"Exports the exact first Unity frame for the native launch storyboard");
   CrispUI.ReviewSize=null;CrispUI.ReviewSafeArea=null;report.complete=true;Save();Application.Quit(report.failed==0?0:1);
  }
  static bool MatchesPin(RectTransform pivot,string asset,Vector2 expected){
   var image=pivot.Find("Centered pin art").GetComponent<Image>();
   var center=pivot.anchoredPosition+new Vector2(0,pivot.rect.height*(.5f-pivot.pivot.y));
   return image.sprite==FestivalArt.Sprite(asset)&&image.preserveAspect&&
     image.rectTransform.pivot==Vector2.one*.5f&&Vector2.Distance(center,expected)<.15f;
  }
 }
}
#endif
