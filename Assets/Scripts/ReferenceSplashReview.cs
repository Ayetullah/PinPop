#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;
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
   var player=splash.GetComponent<VideoPlayer>();Check(player!=null&&player.clip!=null,"HTML-authored animation clip is available");
   Check(player.clip.width==830&&player.clip.height==1896&&player.clip.frameRate>=59,"Animation keeps source resolution at 60 fps");Check(player.audioOutputMode==VideoAudioOutputMode.None,"Startup animation does not override music preferences");Check(player.skipOnDrop,"Startup movie stays in sync if a decode frame runs late");
   Check(GameObject.Find("Splash reference poster").GetComponent<Image>().sprite!=null,"First frame has a poster before the decoder is ready");
   var captures=new HashSet<int>();float[] times={.05f,.65f,1.2f,1.7f,2.3f,3.25f};bool blocked=false,continuousArtwork=true,advanced=false;long firstFrame=-1;int coins=-1,swaps=-1,level=-1;
   while(PinPopSplash.Visible&&Time.realtimeSinceStartup-start<25){
    splash=PinPopSplash.Instance;continuousArtwork&=splash.ArtworkOpacity>=.999f;
    if(player.isPlaying){if(firstFrame<0)firstFrame=player.frame;else if(player.frame>firstFrame+5)advanced=true;}
    for(int i=0;i<times.Length;i++)if(splash.AnimationSeconds>=times[i]&&!captures.Contains(i)){Capture("motion-"+i,splash.SplashCamera);captures.Add(i);}
    var game=FindFirstObjectByType<PinPopGame>();if(game!=null&&game.Initialized&&!blocked){
     blocked=true;coins=game.Coins;swaps=game.SwapCredits;level=game.Level;Check(splash.AnimationFinished,"Startup finishes the movie before constructing the playable scene");
     var pointer=new PointerEventData(EventSystem.current){position=new Vector2(195,130)};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);Check(hits.Count>0&&hits[0].gameObject.name=="Startup blocker","Startup blocks menu touches until opening finishes");
     game.GetComponent<AdventureHUD>().ShowMap();Check(!game.GetComponent<AdventureHUD>().ModalVisible,"Startup cannot open the map underneath");
    }
    yield return null;
   }
   Check(advanced,"Native video player advances real decoded frames");Check(captures.Count==6,"Approach, collision, flight, seating and final pose all render");Check(continuousArtwork,"Opening artwork remains visible throughout the crossfade");Check(!PinPopSplash.Visible,"Opening automatically completes instead of waiting for a replay button");
   Check(PinPopSplash.LastDisplaySeconds>=PinPopSplash.AnimationDuration,"Whole reference animation is shown");
   var current=FindFirstObjectByType<PinPopGame>();Check(current!=null&&current.Initialized&&current.InMenu&&current.Hud.HomeVisible,"Prepared main menu is visible after opening");Check(current.Coins==coins&&current.SwapCredits==swaps&&current.Level==level,"Opening preserves wallet, swaps and level");
   var livePlay=GameObject.Find("PLAY");bool playStayedVisible=livePlay!=null;float revealStart=Time.realtimeSinceStartup;
   while(Time.realtimeSinceStartup-revealStart<.45f){playStayedVisible&=livePlay!=null&&livePlay.GetComponent<CanvasGroup>().alpha>=.999f&&Vector3.Distance(livePlay.transform.localScale,Vector3.one)<.001f;yield return null;}
   Check(playStayedVisible,"Play remains fully visible through the splash-to-menu reveal");
   Check(GameObject.Find("pinpop-replay")==null,"HTML demo replay control is excluded from the game");
   var previewObject=new GameObject("Reference fit preview");previewObject.SetActive(false);var preview=previewObject.AddComponent<PinPopSplash>();preview.BuildEditorPreview();previewObject.SetActive(true);
   foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(390,844),new Vector2Int(1170,2532)}){
    target.Release();Destroy(target);target=new RenderTexture(size.x,size.y,24);target.Create();preview.SplashCamera.targetTexture=target;preview.FitTo(size.x,size.y);Canvas.ForceUpdateCanvases();
    Capture("layout-"+size.x,preview.SplashCamera);Canvas.ForceUpdateCanvases();var rect=preview.transform.Find("Startup canvas/Startup artwork").GetComponent<RectTransform>();var corners=new Vector3[4];rect.GetWorldCorners(corners);Vector2 a=RectTransformUtility.WorldToScreenPoint(preview.SplashCamera,corners[0]),b=RectTransformUtility.WorldToScreenPoint(preview.SplashCamera,corners[2]);
    Check(a.x>=-1&&a.y>=-1&&b.x<=size.x+1&&b.y<=size.y+1,"Reference composition fits without cropping: "+size);
   }
   Destroy(preview.gameObject);CrispUI.ReviewSize=null;CrispUI.ReviewSafeArea=null;report.complete=true;Save();Application.Quit(report.failed==0?0:1);
  }
 }
}
#endif
