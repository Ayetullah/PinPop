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
   Check(logo.sprite==FestivalArt.Sprite("menu-pin-pink")&&goldWordmark.sprite==FestivalArt.Sprite("logo-npop")&&GameObject.Find("Spiral dusk backdrop")!=null,"Startup uses the full golden wordmark on a dusk backdrop");
   Check(backdrop.color==Art.Hex(PinPopSplash.LaunchBackgroundHex),"First Unity frame uses the iOS launch color");
   Check(GameObject.Find("Splash bowling table")==null&&GameObject.Find("Splash loading track")==null,
    "Spiral startup uses no second stage or loading strip");
   var pink=logo.rectTransform;
   var ball=GameObject.Find("Splash bowling ball").GetComponent<RectTransform>();
   var orbit=GameObject.Find("Splash spiral").GetComponent<CanvasGroup>();
   var stage=GameObject.Find("Splash spiral").GetComponent<SplashSpiralTrail>();
   var openingP=GameObject.Find("Splash first gold P").GetComponent<RectTransform>();
   var captures=new HashSet<int>();float[] times={.04f,.29f,.58f,.80f,PinPopSplash.AnimationDuration};
   var initialPin=pink.anchoredPosition;
   bool blocked=false,left=false,right=false,belowWordmark=true,artVisible=true,ballCleared=true;
   bool coverMidpoint=false,wordmarkAligned=false,curveRendered=false,readyReached=false,oneWordmark=true;
   int directionChanges=0;
   bool hasSample=false;
   float lastX=0, direction=0;
   int coins=-1,swaps=-1,level=-1;
   while(PinPopSplash.Visible&&Time.realtimeSinceStartup-start<25){
    splash=PinPopSplash.Instance;
    if(orbit.alpha>.03f){
     float ballX=ball.anchoredPosition.x;
     left|=ballX<120;right|=ballX>270;
     belowWordmark&=ball.anchoredPosition.y+ball.rect.height*.5f<-425;
     if(hasSample&&Mathf.Abs(ballX-lastX)>.1f){
      float nextDirection=Mathf.Sign(ballX-lastX);
      if(direction!=0&&nextDirection!=direction)directionChanges++;
      direction=nextDirection;
     }
     hasSample=true;lastX=ballX;
    }
    artVisible&=splash.ArtworkOpacity>=.999f&&goldWordmark.isActiveAndEnabled;
    oneWordmark&=pink.anchoredPosition==initialPin;
    if(splash.AnimationFinished)ballCleared&=orbit.alpha<.001f;
    readyReached|=splash.Ready&&splash.ShownProgress>=.999f;
    for(int i=0;i<times.Length;i++)if(splash.AnimationSeconds>=times[i]&&captures.Add(i)){
     Capture("motion-"+i,splash.SplashCamera);
     curveRendered|=orbit.alpha>.2f&&stage.canvasRenderer.GetMesh().vertexCount>0;
    }
    var game=FindFirstObjectByType<PinPopGame>();
    if(splash.CoverOpacity<.999f)ballCleared&=orbit.alpha<.001f;
    if(splash.CoverOpacity>.20f&&splash.CoverOpacity<.55f){
     coverMidpoint=true;
     var menuTitle=game.GetComponent<HtmlReferenceHUD>().HomeTitle.GetComponent<CanvasGroup>();
     oneWordmark&=menuTitle!=null&&menuTitle.alpha<.001f;
    }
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
   Check(left&&right&&belowWordmark&&directionChanges<=1&&curveRendered,
    "The ball traces one visible curve beneath the wordmark");
   Check(ballCleared&&readyReached,"The ball and curve disappear before the ready handoff");
   Check(oneWordmark&&artVisible,"The same full wordmark stays visible, with no second logo during the fade");
   Check(coverMidpoint&&wordmarkAligned,"The spiral wordmark reaches the menu position before handoff");
   Check(captures.Count==times.Length,"The start, curved roll and settled logo all render");
   Check(!PinPopSplash.Visible,"Opening completes automatically");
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
    var background=(RectTransform)canvas.Find("Spiral dusk backdrop");
    Check(background!=null&&Vector2.Distance(canvas.rect.size,background.rect.size)<1,"Splash backdrop covers the entire viewport: "+size);
    Check(a.x>=-1&&a.y>=-1&&b.x<=size.x+1&&b.y<=size.y+1,"Reference composition fits without cropping: "+size);
   }
   Destroy(preview.gameObject);
   var launchObject=new GameObject("Native startup frame capture");launchObject.SetActive(false);
   var launch=launchObject.AddComponent<PinPopSplash>();launch.BuildEditorPreview(0);launchObject.SetActive(true);
   target.Release();Destroy(target);
   target=new RenderTexture(1170,2532,24);target.Create();
   launch.SplashCamera.targetTexture=target;launch.FitTo(1170,2532);Canvas.ForceUpdateCanvases();
   Capture("ios-launch-frame",launch.SplashCamera);Destroy(launchObject);
   Check(File.Exists(Path.Combine(folder,"ios-launch-frame.png")),"Exports the exact first Unity frame for the native launch storyboard");
   CrispUI.ReviewSize=null;CrispUI.ReviewSafeArea=null;report.complete=true;Save();Application.Quit(report.failed==0?0:1);
  }
 }
}
#endif
