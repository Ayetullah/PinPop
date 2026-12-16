#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace PinPop {
 public sealed partial class PinPopSelfTest {
  [Serializable]
  sealed class CampaignSave {
   public int NextLevel;
   public string Economy,Adventure;
  }

  struct CampaignShot {
   public float X,Score;
   public Vector3 Target;
  }

  string auditProfile;
  float campaignPower=1;
  int campaignLaneSamples=10;
  float campaignLanePenalty=.025f;

  IEnumerator CampaignPlaythrough(){
   auditProfile=Environment.GetEnvironmentVariable("PINPOP_CAMPAIGN_PROFILE");
   bool audit=!string.IsNullOrEmpty(auditProfile);
   int endLevel=AdventureRules.Chapters;
   if(int.TryParse(Environment.GetEnvironmentVariable("PINPOP_CAMPAIGN_CHAPTERS"),out int limit))
    endLevel=Mathf.Clamp(limit,1,AdventureRules.Chapters);
   bool economy=auditProfile=="economy";
   bool useHelpers=auditProfile!="no-boosters";
   bool fast=auditProfile=="fast";
   if(auditProfile=="newcomer"){campaignPower=.88f;campaignLaneSamples=5;}
   if(auditProfile=="casual"){campaignPower=.96f;campaignLaneSamples=7;campaignLanePenalty=.07f;}
   if(auditProfile=="precision"){campaignLaneSamples=14;campaignLanePenalty=.01f;}
   if(fast){campaignLaneSamples=6;campaignLanePenalty=.16f;}
   bool? motionBefore=CrispUI.ReviewReducedMotion;
   if(audit)CrispUI.ReviewReducedMotion=auditProfile=="reduced-motion";
   try{
    if(audit&&int.TryParse(Environment.GetEnvironmentVariable("PINPOP_CAMPAIGN_WIDTH"),out int width)
     &&int.TryParse(Environment.GetEnvironmentVariable("PINPOP_CAMPAIGN_HEIGHT"),out int height)){
     Screen.SetResolution(width,height,FullScreenMode.Windowed);
     float deadline=Time.realtimeSinceStartup+4;
     while((Screen.width!=width||Screen.height!=height)&&Time.realtimeSinceStartup<deadline)yield return null;
     if(!CheckCampaign(Screen.width==width&&Screen.height==height,"Requested profile viewport "+width+"x"+height))yield break;
     yield return new WaitForEndOfFrame();
    }
    yield return RunCampaign(endLevel,audit,economy,useHelpers,fast);
   }
   finally{CrispUI.ReviewReducedMotion=motionBefore;Time.timeScale=1;}
  }

  IEnumerator RunCampaign(int endLevel,bool audit,bool economy,bool useHelpers,bool fast){
   string checkpointPath=Path.Combine(folder,"campaign-checkpoint.json");
   string chapterCheckpoints=Path.Combine(folder,"chapter-checkpoints");
   Directory.CreateDirectory(chapterCheckpoints);
   const string resumeFlag="-campaign-resume-from=";
   string resume=Array.Find(Environment.GetCommandLineArgs(),arg=>arg.StartsWith(resumeFlag,StringComparison.Ordinal));
   CampaignSave checkpoint=resume==null?null:JsonUtility.FromJson<CampaignSave>(File.ReadAllText(resume.Substring(resumeFlag.Length)));
   PlayerPrefs.DeleteKey(PinPopAdventure.SaveKey);
   PlayerPrefs.DeleteKey(PinPopHUD.TutorialSeenKey);
   if(checkpoint!=null){
    PlayerPrefs.SetString(PinPopEconomy.SaveKey,checkpoint.Economy);
    PlayerPrefs.SetString(PinPopAdventure.SaveKey,checkpoint.Adventure);
    PlayerPrefs.SetInt(PinPopHUD.TutorialSeenKey,1);
    game.ReloadEconomy();
   }
   int firstLevel=checkpoint?.NextLevel??0;
   bool rainbowRetries=Array.Exists(Environment.GetCommandLineArgs(),arg=>arg=="-campaign-rainbow-retry");
   bool startWithRainbow=rainbowRetries&&!Array.Exists(Environment.GetCommandLineArgs(),arg=>arg=="-campaign-normal-first");
   if(!CheckCampaign(game.HighestLevel==firstLevel&&firstLevel<AdventureRules.Chapters,"Campaign opens at the saved chapter "+(firstLevel+1)))yield break;
   game.Adventure.Reload();
   game.LoadLevel(firstLevel);
   game.SetMenu(true);
   game.Hud.ShowHome();
   while(PinPopSplash.Visible)yield return null;
   if(!CheckCampaign(game.InMenu&&game.Hud.HomeVisible,"Cold launch reaches the main menu"))yield break;
   if(audit)CaptureCampaign("home");
   PressCampaignButton("PLAY");
   var adventure=game.GetComponent<AdventureHUD>();
   for(int level=firstLevel;level<endLevel;level++){
    float entered=Time.realtimeSinceStartup;
    int mechanicMask=game.Adventure.Data.lessons;
    yield return WaitForCampaignBoard(level,audit&&(level<9||level%10==9)?level+1:0);
    if(!CheckCampaign(game.Level==level&&!game.InMenu&&!game.Transitioning&&!game.Finished,"Reached chapter "+(level+1)+" through the player flow"))yield break;
    bool firstMechanic=level==2||level==4||level==6||level==8;
    if(firstMechanic&&checkpoint==null&&!CheckCampaign(game.Adventure.Data.lessons!=mechanicMask&&!game.Paused
      &&game.Moves==PinPopEconomy.MoveBudget(level),"Mechanic demonstration completes before the first shot of chapter "+(level+1)))yield break;
    int shots=0,missedShots=0,attempts=0;
    float entrySeconds=Time.realtimeSinceStartup-entered;
    float playStarted=Time.realtimeSinceStartup;
    if(audit)CaptureCampaign("board-"+(level+1));
    for(int attempt=0;attempt<3&&!game.Won;attempt++){
     if(attempt>0){
      PressCampaignButton("CONTINUE");
      yield return WaitForCampaignBoard(level);
      if(!CheckCampaign(!game.Transitioning&&!game.Finished,"Retry opens chapter "+(level+1)))yield break;
     }
     attempts++;
     bool congested=PinPopLayouts.ColorCount(level)>=7||attempt>0;
     bool useRainbow=rainbowRetries&&(attempt>0||startWithRainbow&&level==firstLevel);
     int swaps=0,previousMisses=0;
     var misses=new int[PinPopPalette.Count];
     while(!game.Finished&&game.Moves>0||!audit&&game.CanWatchForMoves&&Application.isFocused&&game.Total-game.Cleared<=6){
      if(game.CanWatchForMoves){
       yield return new WaitForSecondsRealtime(.65f);
       game.RewardedVideo.Watch();
       yield return FinishRewardVideo();
       if(game.Finished)break;
       continue;
      }
      if(game.Busy){
       float readyDeadline=Time.realtimeSinceStartup+10;
       while(game.Busy&&!game.Finished&&Time.realtimeSinceStartup<readyDeadline)yield return null;
       if(!CheckCampaign(!game.Busy||game.Finished,"Pending ready-ball update completes at chapter "+(level+1)))yield break;
       continue;
      }
      if(adventure.ModalVisible||game.Hud.HelpVisible){
       if(audit&&game.Hud.HelpVisible){
        yield return new WaitForSecondsRealtime(.4f);
        CaptureCampaign("how-to");
        if(auditProfile=="newcomer")yield return new WaitForSecondsRealtime(.4f);
       }
       PressCampaignButton(adventure.ModalVisible?"ADVENTURE_CLOSE":"HELP_CLOSE");
       yield return null;
       while(game.Hud.NavigationBusy)yield return null;
       float helpCloseDeadline=Time.realtimeSinceStartup+1;
       while(game.Hud.HelpVisible&&Time.realtimeSinceStartup<helpCloseDeadline)yield return null;
       continue;
      }
      if(useHelpers&&game.Moves<=2)UseCampaignHelper(3);
      int color=game.Queue[0];
      if(useRainbow&&!game.Adventure.RainbowArmed){
       if(!UseCampaignHelper(1)){
        // Keep the requested retry mode usable in this isolated test profile after spending its coins.
        game.Adventure.Data.stock[1]=1;
        if(!CheckCampaign(game.Adventure.Use(1),"Test-profile rainbow arms at chapter "+(level+1)))yield break;
        Debug.Log("CAMPAIGN RAINBOW test stock "+(level+1));
       }
      }
      bool rainbow=game.Adventure.RainbowArmed;
      var shot=FindCampaignShot(color,rainbow,congested?misses[color]:previousMisses);
      if(useHelpers&&congested&&!rainbow&&(game.MatchTray.LiveCount>=5||misses[color]>=2))
       ImproveCampaignTrayShot(ref color,ref shot,misses);
      if(shot.Score<0&&AdventureRules.Moving(level)){
       int cleared=game.Cleared;
       for(int i=0;i<5&&shot.Score<0;i++){
        yield return new WaitForSecondsRealtime(.18f);
        if(game.Busy||game.Finished||game.Cleared!=cleared)break;
        shot=FindCampaignShot(color,rainbow,misses[color]);
       }
       if(game.Busy||game.Finished||game.Cleared!=cleared)continue;
      }
      if(!rainbow&&shot.Score<0&&swaps<4&&game.Swap()){
       swaps++;
       continue;
      }
      if(!economy&&!rainbow&&congested&&shot.Score<0&&swaps==0&&game.SwapCredits==0&&game.Coins>=PinPopEconomy.SwapCost&&game.Queue.Count>1&&
       FindCampaignShot(game.Queue[1],false,misses[game.Queue[1]]).Score>2){
       game.Hud.ShowSwapShop();
       if(!CheckCampaign(game.Hud.SwapShopVisible,"Swap shop opens for an obstructed shot"))yield break;
       PressCampaignButton("SWAP_BUY_CONFIRM");
       PressCampaignButton("SWAP_BUY_CANCEL");
       while(game.Hud.NavigationBusy)yield return null;
       if(!CheckCampaign(game.Swap(),"Purchased swap rotates the queue without a shot"))yield break;
       swaps++;
       continue;
      }
      if(useHelpers&&congested&&shot.Score<0&&!rainbow)ImproveCampaignTrayShot(ref color,ref shot,misses);
      if(useHelpers&&shot.Score<0&&!rainbow&&(!congested||game.MatchTray.LiveCount<=4)){
       var rainbowShot=FindCampaignShot(color,true,misses[color]);
       if(rainbowShot.Score>=0&&UseCampaignHelper(1)){
        shot=rainbowShot;
       }
      }
      if(useHelpers&&game.MatchTray.LiveCount>=7&&game.Adventure.PocketColor<0){
       var item=game.MatchTray.Items.Find(p=>p.Arrived&&!p.Matched&&p.Color!=color);
       if(item!=null)UseCampaignHelper(2,-1,item.Id);
      }
      if(shot.Score<0&&misses[color]==0)
       foreach(var pin in game.Pins)
        if(pin!=null&&!pin.Cleared)Debug.Log("CAMPAIGN BLOCKED "+(level+1)+" color="+pin.ColorId+" at="+pin.Body.worldCenterOfMass.ToString("F3"));
      if(!game.SetLaunchX(shot.X)&&Mathf.Abs(game.LaunchPosition.x-shot.X)>.01f){
       Check(false,"Ready ball could not be positioned at chapter "+(level+1));
       yield break;
      }
      int previousMoves=game.Moves,previousPins=game.Cleared;
      PullCampaignShot(shot.Target,audit&&shots==0&&level<3?"aim-"+(level+1):null);
      if(!CheckCampaign(game.Busy&&game.Moves==previousMoves-1,"Pull spends one move at chapter "+(level+1)))yield break;
      shots++;
      float deadline=Time.realtimeSinceStartup+15;
      float shotStarted=Time.time;
      Time.timeScale=fast?6:4;
      while(game.Busy&&!game.Finished&&Time.realtimeSinceStartup<deadline)yield return null;
      if(game.Busy&&!game.Finished){
       Debug.Log("CAMPAIGN SHOT STALL level="+(level+1)+" seconds="+(Time.time-shotStarted).ToString("F2")+
        " timeScale="+Time.timeScale+" pending="+game.MatchTray.Pending+" trayItems="+game.MatchTray.Items.Count+
        " overflow="+game.TrayOverflow+" focus="+Application.isFocused);
       foreach(var item in game.MatchTray.Items)
        Debug.Log("CAMPAIGN TRAY ITEM "+item.Id+" group="+item.Group+" shown="+item.Presented+
         " arrived="+item.Arrived+" age="+item.Age+" slotAge="+item.SlotAge+" merge="+item.MergeAge+" blasted="+item.BlastAnnounced);
       Capture("campaign-shot-stall-"+(level+1)+".png");
      }
      if(!game.Paused)Time.timeScale=1;
      Debug.Log("CAMPAIGN SHOT "+(level+1)+" #"+shots+" color="+(rainbow?"rainbow":color.ToString())+" aim="+shot.Score.ToString("F2")+" cleared="+(game.Cleared-previousPins)+" total="+game.Cleared+"/"+game.Total+" moves="+game.Moves+" tray="+game.MatchTray.LiveCount);
      if(!CheckCampaign(game.Finished||!game.Busy,"Shot resolves at chapter "+(level+1)))yield break;
      if(game.Cleared==previousPins)missedShots++;
      misses[color]=game.Cleared==previousPins?misses[color]+1:0;
      previousMisses=game.Cleared==previousPins?previousMisses+1:0;
      swaps=0;
     }
     float settleDeadline=Time.realtimeSinceStartup+8;
     while(!game.Finished&&Time.realtimeSinceStartup<settleDeadline)yield return null;
     if(game.Finished&&!game.Won){
      Debug.Log("CAMPAIGN RETRY "+(level+1)+" cleared="+game.Cleared+"/"+game.Total+
       " reason="+(game.TrayOverflow?"tray full":"out of moves"));
      yield return new WaitForSecondsRealtime(.4f);
     }
    }
    if(audit){
     File.AppendAllText(Path.Combine(folder,"chapter-metrics.tsv"),FormattableString.Invariant(
      $"{level+1}\t{(game.Won?"won":"blocked")}\t{attempts}\t{shots}\t{missedShots}\t{entrySeconds:F2}\t{Time.realtimeSinceStartup-playStarted:F2}\t{game.Moves}\t{game.Coins}\n"));
     CaptureCampaign("result-"+(level+1));
    }
    if(!CheckCampaign(game.Won&&game.Cleared==game.Total&&game.Hud.ResultVisible,"Chapter "+(level+1)+" won with "+shots+" physical shots"))yield break;
    if(!CheckCampaign(game.HighestLevel>=level+1,"Chapter "+(level+1)+" unlocks and saves the next stop"))yield break;
    File.AppendAllText(Path.Combine(folder,"campaign-progress.txt"),"Won "+(level+1)+" in "+shots+" shots\n");
    string savedCheckpoint=JsonUtility.ToJson(new CampaignSave{
     NextLevel=level+1,
     Economy=PlayerPrefs.GetString(PinPopEconomy.SaveKey),
     Adventure=PlayerPrefs.GetString(PinPopAdventure.SaveKey)
    });
    File.WriteAllText(checkpointPath,savedCheckpoint);
    File.WriteAllText(Path.Combine(chapterCheckpoints,"after-"+(level+1)+".json"),savedCheckpoint);
    yield return new WaitForSecondsRealtime(.35f);
    if((level+1)%10==0)Capture("campaign-result-"+(level+1)+".png");
    if(level+1<endLevel||endLevel==AdventureRules.Chapters)PressCampaignButton("CONTINUE");
   }
   if(endLevel<AdventureRules.Chapters)yield break;
   float finalDeadline=Time.realtimeSinceStartup+8;
   while((!adventure.ModalVisible||game.Hud.NavigationBusy)&&Time.realtimeSinceStartup<finalDeadline)yield return null;
   var finalMap=FindFirstObjectByType<CarnivalMapView>();
   if(CheckCampaign(game.InMenu&&adventure.ModalVisible&&!game.Hud.NavigationBusy&&finalMap!=null&&
    game.HighestLevel==AdventureRules.Chapters,"Final result opens the completed campaign map")){
    yield return new WaitForSecondsRealtime(.35f);
    Capture("campaign-completed-map.png");
   }
  }

  bool UseCampaignHelper(int id,int color=-1,int item=-1){
   return (game.Adventure.Data.stock[id]>0||auditProfile!="economy"&&game.Adventure.Buy(id))&&game.Adventure.Use(id,color,item);
  }

  void ImproveCampaignTrayShot(ref int color,ref CampaignShot shot,int[] misses){
   var waiting=new int[PinPopPalette.Count];
   foreach(var item in game.MatchTray.Items)
    if(!item.Matched)waiting[item.Color]++;
   int bestColor=color;
   var best=shot;
   bool trayAtRisk=game.MatchTray.LiveCount>=7;
   float trayWeight=trayAtRisk?12:5,missWeight=trayAtRisk?1:3;
   float bestScore=shot.Score<0?float.NegativeInfinity:shot.Score+waiting[color]*trayWeight-misses[color]*missWeight;
   for(int other=0;other<waiting.Length;other++){
    if(other==color||shot.Score>=0&&waiting[other]<waiting[color]&&(trayAtRisk||misses[color]<2))continue;
    var alternative=FindCampaignShot(other,false,misses[other]);
    float score=alternative.Score+waiting[other]*trayWeight-misses[other]*missWeight;
    if(alternative.Score<0||score<=bestScore)continue;
    bestColor=other;
    best=alternative;
    bestScore=score;
   }
   if(bestColor==color||!UseCampaignHelper(0,bestColor))return;
   color=bestColor;
   shot=best;
  }

  void CaptureCampaign(string name)=>Capture("audit-"+name+".png",Screen.width,Screen.height);

  IEnumerator WaitForCampaignBoard(int expectedLevel,int captureChapter=0){
   float deadline=Time.realtimeSinceStartup+30;
   bool capturedLesson=false,capturedCart=false;
   while((game.Transitioning||game.InMenu||game.Level!=expectedLevel||game.Finished)&&Time.realtimeSinceStartup<deadline){
    if(captureChapter>0&&!capturedCart){
     var curtain=FindFirstObjectByType<BowlingTransition>();
     if(curtain!=null&&curtain.Progress>=.55f){CaptureCampaign("transition-"+captureChapter);capturedCart=true;}
    }
    if(captureChapter>0&&!capturedLesson){
     var panel=GameObject.Find("Mechanic introduction");
     if(panel!=null&&panel.GetComponent<CanvasGroup>().alpha>=.99f){CaptureCampaign("lesson-"+captureChapter);capturedLesson=true;}
    }
    yield return null;
   }
   yield return null;
  }
  bool CheckCampaign(bool pass,string message){Check(pass,message);return pass;}
  void PressCampaignButton(string name){
   var button=GameObject.Find(name)?.GetComponent<Button>();
   if(button==null||!button.IsInteractable()){Check(false,"Campaign control is unavailable: "+name);return;}
   button.onClick.Invoke();
  }
  void PullCampaignShot(Vector3 target,string capture=null){
   Vector3 direction=target-game.LaunchPosition;
   direction.y=0;
   direction.Normalize();
   Vector2 anchor=game.Camera.WorldToScreenPoint(game.LaunchPosition);
   game.BeginPullForVerification(anchor);
   game.UpdatePull(anchor-new Vector2(direction.x*140*campaignPower*game.Camera.pixelWidth/600f,direction.z*140*campaignPower*game.Camera.pixelHeight/1000f));
   if(capture!=null)CaptureCampaign(capture);
   game.PointerUp();
  }
  CampaignShot FindCampaignShot(int color,bool rainbow,int misses){
   var origin=game.LaunchPosition;
   var best=new CampaignShot{X=origin.x,Target=origin+Vector3.forward*8,Score=-1};
   var waiting=new int[PinPopPalette.Count];
   if(rainbow)foreach(var item in game.MatchTray.Items)if(!item.Matched)waiting[item.Color]++;
   bool trayAtRisk=game.MatchTray.LiveCount>=6;
   foreach(var pin in game.Pins){
    if(pin==null||pin.Cleared||(!rainbow&&pin.ColorId!=color))continue;
    var center=pin.Body.worldCenterOfMass;
    for(int i=-campaignLaneSamples;i<=campaignLaneSamples;i++){
     origin.x=i*PinPopGame.LaunchLimit/campaignLaneSamples;
     for(int offset=-2;offset<=2;offset++){
      var target=center+Vector3.right*offset*.23f;
      var direction=target-origin;
      if(Mathf.Abs(direction.x)>1.3f*Mathf.Abs(direction.z))continue;
      var prediction=game.PredictRoll(target,campaignPower,origin);
      if(prediction.FirstPin==null||(!rainbow&&prediction.FirstPin.ColorId!=color))continue;
      int hitColor=prediction.FirstPin.ColorId;
      float score=1+(rainbow?waiting[hitColor]*(trayAtRisk?4f:1f):0);
      direction.y=0;
      direction.Normalize();
      foreach(var partner in game.Pins){
       if(partner==null||partner.Cleared||(!rainbow&&partner.ColorId!=color))continue;
       Vector3 delta=partner.Body.worldCenterOfMass-origin;
       delta.y=0;
       float distance=Vector3.Dot(delta,direction);
       if(distance<=0)continue;
       float alignment=Mathf.Clamp01(1-(delta-direction*distance).magnitude/.86f);
       score+=rainbow&&partner.ColorId!=hitColor?alignment*(trayAtRisk?-1.6f:-.5f):alignment;
      }
      if(PinPopLayouts.ColorCount(game.Level)>=7)
       score+=CampaignExitScore(prediction,origin.y,rainbow)*(misses>0?3f:1.6f);
      score-=campaignLanePenalty*Mathf.Abs(origin.x-game.LaunchPosition.x)+.004f*Vector3.Distance(origin,prediction.Point);
      if(misses>0)score+=.45f*Mathf.Sin(i*3.61f+offset*1.3f+misses*2.16f);
      score=Mathf.Max(.05f,score);
      if(score>best.Score)best=new CampaignShot{X=origin.x,Target=target,Score=score};
     }
    }
   }
   return best;
  }

  float CampaignExitScore(RollPrediction prediction,float ballHeight,bool rainbow){
   var pin=prediction.FirstPin;
   var point=prediction.Point;
   point.y=ballHeight;
   var push=pin.Hitbox.ClosestPoint(point)-point;
   push.y=0;
   if(push.sqrMagnitude<.0001f)return 0;
   push.Normalize();
   var center=pin.Body.worldCenterOfMass;
   float side=Mathf.Abs(push.x)>.001f?
    (Mathf.Sign(push.x)*PinPopGame.TableHalfWidth-center.x)/push.x:100;
   float end=Mathf.Abs(push.z)>.001f?
    ((push.z>0?PinPopGame.TableBack:PinPopGame.TableFront)-center.z)/push.z:100;
   float edge=Mathf.Max(.05f,Mathf.Min(side,end));
   foreach(var other in game.Pins){
    if(other==null||other==pin||other.Cleared||rainbow||other.ColorId==pin.ColorId)continue;
    var delta=other.Body.worldCenterOfMass-center;
    delta.y=0;
    float along=Vector3.Dot(delta,push);
    if(along>0&&along<edge+.32f&&(delta-push*along).sqrMagnitude<.61f*.61f)return -.4f;
   }
   return 1.6f/(edge+.8f);
  }
 }
}
#endif
