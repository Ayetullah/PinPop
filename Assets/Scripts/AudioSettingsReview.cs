#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace PinPop {
 public sealed partial class CarnivalUIReview {
  IEnumerator AudioSettingsChecks(){
   var audio=game.GetComponent<HtmlGameAudio>();
   foreach(string clip in new[]{"music","click","impact","success","failure"}){
    var asset=Resources.Load<AudioClip>("Audio/Pixabay/"+clip);Check(asset!=null&&asset.length>.05f,"Pixabay clip imports: "+clip);
    if(asset!=null){asset.LoadAudioData();yield return null;Check(asset.loadState==AudioDataLoadState.Loaded,"Decoded audio loads: "+clip);var samples=new float[asset.samples*asset.channels];bool decoded=asset.GetData(samples,0);float peak=0;foreach(float sample in samples)peak=Mathf.Max(peak,Mathf.Abs(sample));Check(decoded&&peak>.0001f,"Imported audio has non-silent PCM: "+clip);}
   }
   foreach(string language in new[]{"tr","en"})foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(390,844),new Vector2Int(1170,2532)}){
    PlayerPrefs.SetString(GameLocalization.PreferenceKey,language);Check(GameLocalization.LanguageCode=="en"&&GameLocalization.Resolve(SystemLanguage.Turkish)=="en"&&GameLocalization.Resolve(SystemLanguage.French)=="en","Legacy preference and device locale cannot override English");GameLocalization.SetPreference(language);Size(size);if(size.x==390)CrispUI.ReviewSafeArea=new Rect(0,34,390,763);yield return new WaitForSecondsRealtime(.3f);Board(3);yield return null;
    foreach(bool home in new[]{true,false}){
     game.SetMenu(home);if(home)game.Hud.ShowHome();else game.Hud.ShowGame();
     PlayerPrefs.SetInt("Muted",0);PlayerPrefs.SetInt("PinPop.Music",1);PlayerPrefs.SetInt("PinPop.Vibration",1);game.ReloadSettings();audio.SendMessage("OnApplicationFocus",true);audio.SendMessage("OnApplicationPause",false);
     game.Hud.ShowSettings();yield return new WaitForSecondsRealtime(.25f);Inspect("Settings");
     var popup=FindPopup("Settings");foreach(string header in new[]{"Level chip","Popup level","Balance chip","Popup coin","Popup balance"})Check(!popup.Stage.Find(header).gameObject.activeInHierarchy,"Settings hides header element: "+header);Check(popup.Sound!=null&&popup.Music!=null&&popup.Vibration!=null,"Three independent controls exist / "+home);
     int moves=game.Moves,attempt=game.AttemptId;Click("SOUND");Check(game.Muted&&game.MusicEnabled&&game.VibrationEnabled,"Effects toggle is independent");
     int suppressed=audio.SuppressedEffects;audio.Play(HtmlGameAudio.Cue.Impact);Check(audio.SuppressedEffects==suppressed+1,"Muted effects cannot play");
     yield return null;audio.SendMessage("OnApplicationFocus",true);Check(audio.MusicSource.isPlaying,"Effects mute leaves music playing");
     Click("MUSIC");yield return null;Check(!game.MusicEnabled&&!audio.MusicSource.isPlaying&&game.Muted,"Music toggles off independently");
     Click("VIBRATION");Check(!game.VibrationEnabled,"Vibration turns off");game.ReloadSettings();Check(game.Muted&&!game.MusicEnabled&&!game.VibrationEnabled,"All three preferences survive reload");
     Capture("settings-off-"+language+"-"+size.x+"-"+home);
     Click("SOUND");Click("MUSIC");Click("VIBRATION");yield return new WaitForSecondsRealtime(.3f);
     Check(!game.Muted&&game.MusicEnabled&&game.VibrationEnabled&&audio.MusicSource.isPlaying&&audio.MusicSource.volume>0,"All controls turn on and music resumes");
     audio.SendMessage("OnApplicationFocus",true);int played=audio.PlayedEffects;audio.Play(HtmlGameAudio.Cue.Impact);Check(audio.PlayedEffects==played+1,"Imported effect is played when enabled");
     Capture("settings-on-"+language+"-"+size.x+"-"+home);
     Check(GameObject.Find("LANGUAGE_DROPDOWN")==null&&GameObject.Find("Language caption")==null,"Settings has no language selector");Click("CLOSE_SETTINGS");
     Check(!game.Paused&&game.Moves==moves&&game.AttemptId==attempt,"Settings close preserves gameplay");
    }
   }
   Size(new Vector2Int(390,844));CrispUI.ReviewSafeArea=new Rect(0,34,390,763);yield return new WaitForSecondsRealtime(.25f);Board(3);
   var economy=new EconomySave{coins=40,highestLevel=3};for(int i=0;i<3;i++)economy.earnings.Add(new LevelEarnings{level=i,bestMoves=3});new PinPopEconomy(economy).Save();game.ReloadEconomy();
   game.GetComponent<AdventureHUD>().ShowMap();yield return new WaitForSecondsRealtime(.3f);Canvas.ForceUpdateCanvases();
   var map=FindFirstObjectByType<CarnivalMapView>();
   foreach(var image in map.GetComponentsInChildren<Image>()){
    if(image.name.StartsWith("Map unique icon")){
     var circle=image.transform.parent.Find("Stop face").GetComponent<RectTransform>();Check(Vector2.Distance(Bounds(image.rectTransform).center,Bounds(circle).center)<1,"Attraction is centered in circle: "+image.name);
    }
    if(image.name.StartsWith("Earned star")){
     var circle=image.transform.parent.Find("Stop face").GetComponent<RectTransform>();var rc=Bounds(circle);var star=Bounds(image.rectTransform);
     foreach(var corner in new[]{star.min,star.max,new Vector2(star.xMin,star.yMax),new Vector2(star.xMax,star.yMin)})Check(Vector2.Distance(corner,rc.center)<=rc.width*.5f,"Every star corner is inside circle: "+image.name);
    }
   }
   map.FocusOnLevel(0);yield return null;Capture("centered-map-icons-and-stars");Click("ADVENTURE_CLOSE");
   audio.SendMessage("OnApplicationFocus",false);yield return null;Check(!audio.MusicSource.isPlaying,"Focus loss pauses background music");
   int blocked=audio.SuppressedEffects;audio.Play(HtmlGameAudio.Cue.Impact);Check(audio.SuppressedEffects==blocked+1,"Unfocused application suppresses effects");audio.SendMessage("OnApplicationFocus",true);yield return null;Check(audio.MusicSource.isPlaying,"Focus return resumes enabled music");
   audio.SendMessage("OnApplicationPause",true);yield return null;Check(!audio.MusicSource.isPlaying,"Backgrounding pauses music");audio.SendMessage("OnApplicationPause",false);yield return null;Check(audio.MusicSource.isPlaying,"Foregrounding resumes music");
   foreach(var cue in new[]{HtmlGameAudio.Cue.Launch,HtmlGameAudio.Cue.Impact,HtmlGameAudio.Cue.Merge,HtmlGameAudio.Cue.Success,HtmlGameAudio.Cue.Failure}){int played=audio.PlayedEffects;audio.Play(cue);yield return new WaitForSecondsRealtime(.15f);Check(audio.PlayedEffects==played+1,"Gameplay cue uses an imported clip: "+cue);}
  }
 }
}
#endif
