using UnityEngine;
namespace PinPop {
 public sealed class HtmlGameAudio:MonoBehaviour {
  public enum Cue {Click,Launch,Impact,Collect,Merge,Success,Failure,Entry}
  PinPopGame game;AudioSource music;readonly AudioSource[] voices=new AudioSource[8];readonly AudioClip[] effects=new AudioClip[4];int voice;bool focused=true,background;float lastClick=-10;
  public AudioSource MusicSource=>music;
  public int PlayedEffects {get;private set;}
  public int SuppressedEffects {get;private set;}
  public void Build(PinPopGame owner){
   game=owner;for(int i=0;i<voices.Length;i++){voices[i]=gameObject.AddComponent<AudioSource>();voices[i].playOnAwake=false;voices[i].spatialBlend=0;}
   for(int i=0;i<4;i++)effects[i]=Resources.Load<AudioClip>("Audio/Pixabay/"+new[]{"click","impact","success","failure"}[i]);
   music=gameObject.AddComponent<AudioSource>();music.playOnAwake=false;music.loop=true;music.spatialBlend=0;music.volume=0;music.clip=Resources.Load<AudioClip>("Audio/Pixabay/music");
  }
  public void SyncPreferences(){
   if(music==null)return;bool blocked=!focused||background||game.RewardedVideo!=null&&game.RewardedVideo.Busy;
   if(!game.MusicEnabled||blocked){music.Pause();music.volume=0;}else if(game.Initialized&&!music.isPlaying){music.UnPause();if(!music.isPlaying)music.Play();}
   foreach(var source in voices)if(source!=null){source.mute=game.Muted||blocked;if(game.Muted||blocked)source.Stop();}
  }
  void Update(){if(game==null||music==null)return;SyncPreferences();float target=game.Initialized&&game.MusicEnabled&&focused&&!background&&(game.RewardedVideo==null||!game.RewardedVideo.Busy)?(game.Paused?.08f:.18f):0;music.volume=Mathf.MoveTowards(music.volume,target,Time.unscaledDeltaTime*.4f);}
  public void Play(Cue cue,float pitch=1,float gain=1){
   if(game.Muted||!focused||background||game.RewardedVideo!=null&&game.RewardedVideo.Busy){SuppressedEffects++;return;}
   if(cue==Cue.Click&&Time.unscaledTime-lastClick<.045f)return;if(cue==Cue.Click)lastClick=Time.unscaledTime;
   int index=cue==Cue.Impact?1:cue==Cue.Success||cue==Cue.Merge?2:cue==Cue.Failure?3:0;var clip=effects[index];if(clip==null)return;
   var source=voices[voice++%voices.Length];source.Stop();source.clip=clip;source.pitch=Mathf.Clamp(pitch,.65f,1.65f);source.volume=Mathf.Clamp01(gain)*(cue==Cue.Merge?.3f:cue==Cue.Impact?.48f:.55f);source.mute=false;source.Play();PlayedEffects++;
  }
  public void Tone(float frequency,float duration=.1f,bool triangle=false){Play(Cue.Collect,Mathf.Clamp(frequency/600f,.75f,1.5f),.55f);}
  public void Chime(bool won=true){Play(won?Cue.Success:Cue.Failure);}
  void OnApplicationFocus(bool value){focused=value;SyncPreferences();}
  void OnApplicationPause(bool value){background=value;SyncPreferences();}
 }
}
