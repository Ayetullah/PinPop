#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace PinPop {
 // Explicit development-only review. Captures only the game; never changes saved progress.
 public sealed class CrispUIReview:MonoBehaviour {
  PinPopGame game;RenderTexture virtualScreen;string folder;int failures;string report="";bool savedLanguage,hadLanguage;string previousLanguage;
  void OnApplicationQuit(){Application.logMessageReceived-=RecordReviewException;if(!savedLanguage)return;if(hadLanguage)PlayerPrefs.SetString(GameLocalization.PreferenceKey,previousLanguage);else PlayerPrefs.DeleteKey(GameLocalization.PreferenceKey);PlayerPrefs.Save();}
  void RecordReviewException(string condition,string stack,LogType type){
   if(type!=LogType.Exception)return;
   File.WriteAllText(Path.Combine(folder,"verification.txt"),report+"FAIL: Review interrupted: "+condition+"\n");
   Application.Quit(1);
  }
  void Check(bool valid,string message){if(!valid)failures++;report+=(valid?"PASS: ":"FAIL: ")+message+"\n";Debug.Log((valid?"PASS: ":"FAIL: ")+message);}
  IEnumerator Start(){hadLanguage=PlayerPrefs.HasKey(GameLocalization.PreferenceKey);previousLanguage=PlayerPrefs.GetString(GameLocalization.PreferenceKey);savedLanguage=true;string requested=Environment.GetEnvironmentVariable("PINPOP_REVIEW_LANGUAGE");if(requested=="en"||requested=="tr")GameLocalization.SetPreference(requested);game=GetComponent<PinPopGame>();folder=Environment.GetEnvironmentVariable("PINPOP_QA_DIR");if(string.IsNullOrEmpty(folder))folder=Path.Combine(Application.persistentDataPath,"PolishReview");Directory.CreateDirectory(folder);Application.logMessageReceived+=RecordReviewException;while(PinPopSplash.Visible)yield return null;yield return new WaitForSecondsRealtime(.3f);
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-helper-menu-review")>=0){
    yield return HelperMenuChecks();
    File.WriteAllText(Path.Combine(folder,"verification.txt"),report);
    Application.Quit(failures==0?0:1);
    yield break;
   }
   foreach(var amount in new[]{0,999,1000,1500,9999,10000,999999,1000000,999999999}){string expected=amount==0?"0":amount==999?"999":amount==1000?"1k":amount==1500?"1.5k":amount==9999?"9.9k":amount==10000?"10k":amount==999999?"999.9k":amount==1000000?"1m":"999.9m";Check(PinPopEconomy.Compact(amount)==expected,"Compact currency "+amount+" → "+expected);}
   bool english=true;foreach(SystemLanguage value in Enum.GetValues(typeof(SystemLanguage)))english&=GameLocalization.Resolve(value)=="en";Check(english,"The English-only UI is independent of device language");
   Check(GameLocalization.Text("OYNA")== (GameLocalization.Turkish?"OYNA":"PLAY"),"Primary action is localized");Check(GameLocalization.Format("BÖLÜM {0}",1001)==(GameLocalization.Turkish?"BÖLÜM 1001":"LEVEL 1001"),"Dynamic level labels are localized beyond level 1000");Check(PinPopEconomy.Format(1234567)==(GameLocalization.Turkish?"1.234.567":"1,234,567"),"Currency grouping follows the selected language");
   Check(GameLocalization.Format("{0} coin",1)=="1 coin"&&GameLocalization.Format("{0} coin",2)==(GameLocalization.Turkish?"2 coin":"2 coins"),"Coin amounts use correct English singular and plural forms");
   bool complete=true;for(int region=0;region<4;region++){var theme=CarnivalMapCatalog.Region(region);var copy=new System.Collections.Generic.List<string>(theme.names);copy.AddRange(theme.extendedNames);copy.Add(theme.title);copy.Add(theme.subtitle);foreach(string value in copy)complete&=GameLocalization.English.ContainsKey(value);}Check(complete,"All region names, subtitles and map stop names have English entries");
   Check(game.GetComponent<HtmlReferenceHUD>().CrispReady,"Native UI initialized");Capture("home");var homeRoot=GameObject.Find("Crisp home");var homeButtons=homeRoot.GetComponentsInChildren<Button>();Check(homeButtons.Length==4,"Home has play, shop, map and one settings button");Check(GameObject.Find("homeSwaps")==null&&GameObject.Find("Home swaps plate")==null&&GameObject.Find("Home swap")==null,"Home has no swap balance display");var homeSettings=GameObject.Find("HOME_SETTINGS");Check(homeSettings.GetComponentInChildren<CrispIcon>().Symbol==CrispIcon.Kind.Gear&&string.IsNullOrEmpty(homeSettings.GetComponentInChildren<Text>().text),"Home settings is an icon without text");Check(homeSettings.transform.position.y>GameObject.Find("HOME_SHOP").transform.position.y,"Home settings is above the bottom navigation");ClickAtCenter("HOME_SETTINGS");Check(game.Hud.SettingsVisible,"Top settings icon opens settings");yield return new WaitForSecondsRealtime(.3f);Capture("settings");Check(GameObject.Find("RESUME")==null,"Home settings have no redundant Done button");ClickAtCenter("CLOSE_SETTINGS");Check(!game.Hud.SettingsVisible&&!game.Paused,"Home settings cross closes and resumes");game.Hud.PlayLevel(3);yield return new WaitForSecondsRealtime(.7f);Check(FindFirstObjectByType<FestivalCartTransition>()!=null&&GameObject.Find("Transition prompt")==null,"Level entry uses the festival cart without a level title");Capture("transition");while(game.Transitioning)yield return null;yield return new WaitForSecondsRealtime(.3f);
   Check(GameObject.Find("Control dock")!=null,"Shared control dock exists");Check(GameObject.Find("TOGGLE_HELPERS")!=null&&GameObject.Find("Helper rail")==null,"Helper menu begins closed");
   foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(390,693),new Vector2Int(390,844),new Vector2Int(430,932),new Vector2Int(768,1024),new Vector2Int(1014,1792),new Vector2Int(1170,2532)}){
    int width=size.x;
#if UNITY_STANDALONE
    if(width>=1014){EnableVirtualScreen(size);}else{Screen.SetResolution(width,size.y,FullScreenMode.Windowed);}yield return new WaitForSecondsRealtime(.6f);
#endif
    if(width==1014){game.LoadLevel(0);game.Hud.Toast("",0);yield return new WaitForSecondsRealtime(.1f);Canvas.ForceUpdateCanvases();
     float ballY=CrispUI.Height-game.Camera.WorldToScreenPoint(game.LaunchPosition).y,backY=CrispUI.Height-game.Camera.WorldToScreenPoint(new Vector3(0,0,PinPopGame.VisualTableBack)).y;
     float pinY=0;foreach(var pin in game.Pins)pinY=Mathf.Max(pinY,CrispUI.Height-game.Camera.WorldToScreenPoint(pin.transform.position+Vector3.back*.3f).y);
     var rect=ScreenRect(GameObject.Find("Collection tray").GetComponent<RectTransform>());float boardTop=CrispUI.Height-rect.yMax;
     float frontY=CrispUI.Height-game.Camera.WorldToScreenPoint(new Vector3(0,0,PinPopGame.TableFront)).y;
     Check(backY<pinY&&pinY<ballY&&ballY<frontY,"Pins and launch ball are ordered on the visible playing surface");
     Check(boardTop+rect.height<backY&&Mathf.Abs(rect.center.x-game.Hud.PopupViewport.center.x)<2
      &&Mathf.Abs(rect.width-653.1438f*.9f)<2&&Mathf.Abs(rect.height-135.4669f*.9f*.9f)<2,
      "Collection board stays centered above the table and retains its compact dimensions");
     Capture("marked-layout-reference");var coinView=game.GetComponent<HtmlReferenceHUD>();var coinLabel=GameObject.Find("coins").GetComponent<Text>();var displayBalance=typeof(HtmlReferenceHUD).GetMethod("DisplayCoin",BindingFlags.Instance|BindingFlags.NonPublic);displayBalance.Invoke(coinView,new object[]{"game/coins",coinLabel,1500});Check(coinLabel.text=="1.5k","Actual balance label displays 1.5k without extra wording");Capture("coin-compact-1-5k");displayBalance.Invoke(coinView,new object[]{"game/coins",coinLabel,game.Coins});game.MatchTray.Collect(0,new Vector2(.5f,.5f));game.MatchTray.Collect(1,new Vector2(.5f,.5f));yield return new WaitForSecondsRealtime(.65f);foreach(var image in FindObjectsByType<Image>(FindObjectsSortMode.None))if(image.name.StartsWith("Collected color ")){var tile=ScreenRect(image.rectTransform);Check(rect.Contains(tile.min)&&rect.Contains(tile.max),"Collected pin stays inside the resized board");}Capture("marked-layout-filled-board");var pinSample=GameObject.Find("Collected color "+game.MatchTray.Items[0].Id).GetComponent<Image>();Check(pinSample.rectTransform.rect.height>85,"Collected pin uses a readable tall portrait instead of a small square");
     yield return null;game.MatchTray.Clear();for(int i=0;i<3;i++)game.MatchTray.Collect(0,new Vector2(.5f,.5f));yield return new WaitForSecondsRealtime(.58f);Capture("tray-triple-separate-slots");var distinctSlots=new System.Collections.Generic.HashSet<int>();foreach(var item in game.MatchTray.Items){distinctSlots.Add(item.SlotTarget);var figure=ScreenRect(GameObject.Find("Collected color "+item.Id).GetComponent<RectTransform>());Check(item.Arrived&&item.MergeAge<0&&Mathf.Abs(item.RenderScale-1)<.01f&&rect.Contains(figure.min)&&rect.Contains(figure.max),"Triple pin first lands at full size inside its own slot");}Check(distinctSlots.Count==3,"Three matching pins occupy three separate slots before merging");yield return new WaitForSecondsRealtime(PinPopMatchTray.SettleDuration+.05f);Capture("tray-triple-converging");float tripleLeft=float.MaxValue,tripleRight=float.MinValue;foreach(var item in game.MatchTray.Items){float x=ScreenRect(GameObject.Find("Collected color "+item.Id).GetComponent<RectTransform>()).center.x;tripleLeft=Mathf.Min(tripleLeft,x);tripleRight=Mathf.Max(tripleRight,x);}Check(tripleRight-tripleLeft>20,"Triple figures remain visually distinct before merging");foreach(var item in game.MatchTray.Items){var figure=ScreenRect(GameObject.Find("Collected color "+item.Id).GetComponent<RectTransform>());Check(figure.yMax<rect.yMin-4,"Triple figure merges outside and in front of its slot");}Check(game.MatchTray.Items.Count==3&&game.MatchTray.Items.TrueForAll(x=>x.RenderScale>=.57f),"Reserved triple keeps three larger pins visible");yield return new WaitForSecondsRealtime(.22f);Capture("tray-triple-burst");var burstRing=GameObject.Find("Match ring");Check(burstRing!=null&&ScreenRect(burstRing.GetComponent<RectTransform>()).center.y<rect.yMin,"Triple burst is also in front of the board");yield return new WaitForSecondsRealtime(.5f);Check(game.MatchTray.Empty&&game.MatchTray.MatchCount==1,"Enlarged triple still clears exactly once");
     game.LoadLevel(3);yield return null;game.MatchTray.Collect(0,new Vector2(.5f,.5f));game.MatchTray.Collect(0,new Vector2(.5f,.5f));yield return new WaitForSecondsRealtime(.55f);game.MatchTray.Collect(0,new Vector2(.5f,.5f));yield return new WaitForSecondsRealtime(.5f);Check(game.MatchTray.Items.TrueForAll(x=>x.Arrived&&x.MergeAge<0),"Late third pin also lands before the group starts merging");yield return new WaitForSecondsRealtime(.25f);Check(game.MatchTray.Items.TrueForAll(x=>x.MergeAge>=0),"Group leaves together after the late pin settles");yield return new WaitForSecondsRealtime(.9f);Check(game.MatchTray.Empty&&game.MatchTray.MatchCount==1,"Staggered arrivals clear one triple exactly once");game.LoadLevel(3);yield return null;
    }
    Capture("game-"+width+"x"+size.y);
    Check(GameObject.Find("Progress track")==null&&GameObject.Find("Progress fill")==null&&GameObject.Find("count")==null,"Game has no progress bar or cleared/total pin counter");
    var hud=game.GetComponent<HtmlReferenceHUD>();
    hud.CloseHelperMenu();
    ClickAtCenter("TOGGLE_HELPERS");
    var coinBounds=ScreenRect(GameObject.Find("Coin plate").GetComponent<RectTransform>());var moveBounds=ScreenRect(GameObject.Find("Moves card").GetComponent<RectTransform>());var levelBounds=ScreenRect(GameObject.Find("level").GetComponent<RectTransform>());var firstHelper=ScreenRect(GameObject.Find("BOOSTER_0").GetComponent<RectTransform>());
    Check(coinBounds.xMax<moveBounds.xMin&&coinBounds.yMax>moveBounds.yMax,"Coin is at the upper left and moves are lower in the header");Check(Mathf.Abs(moveBounds.center.x-levelBounds.center.x)<1,"Moves are centered below the level title");Check(firstHelper.yMax<coinBounds.yMin&&Mathf.Abs(ScreenRect(GameObject.Find("Coin").GetComponent<RectTransform>()).center.x-firstHelper.center.x)<1,"Helpers form a column directly below the coin icon");
    var settingsBounds=ScreenRect((RectTransform)GameObject.Find("SETTINGS").GetComponent<Button>().targetGraphic.transform);Check(Mathf.Abs(coinBounds.center.y-settingsBounds.center.y)<1,"Coin and settings share the same horizontal line");var balanceText=GameObject.Find("coins").GetComponent<Text>();Check(balanceText.text==PinPopEconomy.Compact(game.Coins),"Coin icon balance uses only the compact number");
    var rail=GameObject.Find("Helper rail").GetComponent<RectTransform>();Check(rail.rect.height>rail.rect.width*3,"Helpers occupy a vertical side rail");
    var dock=GameObject.Find("Control dock").GetComponent<RectTransform>();var corners=new Vector3[4];dock.GetWorldCorners(corners);float dockTop=RectTransformUtility.WorldToScreenPoint(game.Hud.UICamera,corners[1]).y;float front=game.Camera.WorldToScreenPoint(new Vector3(0,-.05f,PinPopGame.TableFront)).y;
    Check(dock.rect.height<=80*CrispUI.Width/390f,"Bottom dock only contains queue and swap at "+width+"x"+size.y);
    Check(Mathf.Abs(game.Camera.fieldOfView-43)<.01f,"Gameplay camera uses actual FOV 43 at "+width+"x"+size.y);Check(front-dockTop<=110*game.GetComponent<HtmlReferenceHUD>().AppRect.width/390f,"Table-to-dock gap is reduced at "+width+"x"+size.y+": "+(front-dockTop));Check(front-dockTop>=12*CrispUI.Width/390f,"Table front has breathing room: "+(front-dockTop));
    Check(rail.GetComponent<Graphic>()==null,"Helpers have separate surfaces without a large rail background");for(int id=0;id<4;id++){var target=GameObject.Find("BOOSTER_"+id);Check(target.GetComponent<Image>().color.a==0,"Helper keeps an invisible generous touch target");var background=target.GetComponent<Button>().targetGraphic;Check(background.color.a>.9f&&target.GetComponent<Button>().targetGraphic==background,"Helper surface remains distinct from its touch target");}
    var leftFront=game.Camera.WorldToScreenPoint(new Vector3(-4.275f,0,PinPopGame.TableFront));var rightFront=game.Camera.WorldToScreenPoint(new Vector3(4.275f,0,PinPopGame.TableFront));Check(Mathf.Abs((leftFront.x+rightFront.x)*.5f-game.GetComponent<HtmlReferenceHUD>().AppRect.center.x)<1,"Table is centered in the viewport");
    var first=GameObject.Find("BOOSTER_0").GetComponent<RectTransform>();var last=GameObject.Find("BOOSTER_3").GetComponent<RectTransform>();var a=first.position;var b=last.position;Check(Mathf.Abs(a.x-b.x)<.001f&&a.y>b.y,"Helpers are ordered top to bottom");
    foreach(var button in FindObjectsByType<Button>(FindObjectsSortMode.None)){if(!button.name.StartsWith("BOOSTER_"))continue;var bounds=new Vector3[4];button.GetComponent<RectTransform>().GetWorldCorners(bounds);var cam=game.Hud.UICamera;float w=Mathf.Abs(RectTransformUtility.WorldToScreenPoint(cam,bounds[2]).x-RectTransformUtility.WorldToScreenPoint(cam,bounds[0]).x);Check(w>=44*game.GetComponent<HtmlReferenceHUD>().AppRect.width/320f-1,"Helper touch width at "+CrispUI.Width+": "+w);var rc=new Rect(RectTransformUtility.WorldToScreenPoint(cam,bounds[0]),new Vector2(w,RectTransformUtility.WorldToScreenPoint(cam,bounds[2]).y-RectTransformUtility.WorldToScreenPoint(cam,bounds[0]).y));Check(CrispUI.SafeArea.Contains(rc.min)&&CrispUI.SafeArea.Contains(rc.max),"Helper stays inside safe area");Check(GameObject.Find("Helper symbol "+button.name.Substring(8)).GetComponent<RectTransform>().rect.width<30*game.GetComponent<HtmlReferenceHUD>().AppRect.width/390f,"Helper icon is smaller than the previous design");}foreach(var text in FindObjectsByType<Text>(FindObjectsSortMode.None)){if(text.name=="count"||text.name=="level")Check(text.preferredHeight<=text.rectTransform.rect.height+1,"HUD text fits: "+text.name);}
   }
#if UNITY_STANDALONE
   EnableVirtualScreen(new Vector2Int(1170,2532));yield return new WaitForSecondsRealtime(.6f);
#endif
   game.Hud.ShowSettings();yield return new WaitForSecondsRealtime(.3f);Capture("settings-game");Check(GameObject.Find("RESUME")==null&&GameObject.Find("RESTART")!=null&&GameObject.Find("GO_HOME")!=null,"Game settings retain actions and remove only Done");ClickAtCenter("CLOSE_SETTINGS");Check(!game.Hud.SettingsVisible&&!game.Paused,"Game settings cross resumes gameplay");
   int priorStock=game.SwapCredits;game.ReviewEconomy.swaps=3;game.Hud.Refresh();var swap=GameObject.Find("SWAP").GetComponent<Button>();Check(GameObject.Find("Swap arrows")!=null&&GameObject.Find("Swap count badge")==null,"Available swaps show arrows without a stock count");Check(((RectTransform)swap.targetGraphic.transform).rect.width<=90*game.GetComponent<HtmlReferenceHUD>().AppRect.width/390f,"Swap button has a compact visible width");Check(GameObject.Find("SWAP_PLUS")==null,"No permanent separate plus button");game.ReviewEconomy.swaps=0;game.Hud.Refresh();Check(GameObject.Find("Swap plus")!=null&&swap.interactable,"Empty swap becomes a plus action");Capture("swap-empty");int coinsBefore=game.Coins,movesBefore=game.Moves;swap.onClick.Invoke();Check(game.Hud.SwapShopVisible&&game.Coins==coinsBefore&&game.Moves==movesBefore,"Empty swap opens purchase without spending a move or currency");game.Hud.CloseOverlays();game.ReviewEconomy.swaps=priorStock;game.Hud.Refresh();
   ClickAtCenter("TOGGLE_HELPERS");
   var inventory=(int[])game.Adventure.Data.stock.Clone();for(int i=0;i<4;i++)game.Adventure.Data.stock[i]=999;game.Hud.Refresh();foreach(var stockLabel in FindObjectsByType<Text>(FindObjectsSortMode.None))if(stockLabel.name.StartsWith("Booster stock"))Check(stockLabel.preferredWidth<=stockLabel.rectTransform.rect.width+1&&stockLabel.preferredHeight<=stockLabel.rectTransform.rect.height+1,"Maximum helper stock remains readable");for(int i=0;i<4;i++)game.Adventure.Data.stock[i]=inventory[i];game.Hud.Refresh();
   foreach(float power in new[]{.25f,.6f,1f}){Vector2 at=game.Camera.WorldToScreenPoint(game.LaunchPosition);game.BeginPullForVerification(at);game.UpdatePull(at+Vector2.down*(140*power)*game.Camera.pixelHeight/1000f);game.Hud.Refresh();Check(Mathf.Abs(game.PowerRing.Power-power)<.03f,"Power ring tracks pull "+power);var instructions=GameObject.Find("Instructions").GetComponent<Text>();Check(string.IsNullOrEmpty(instructions.text),"Pull has no percentage or instruction text at "+power);Check(GameObject.Find("Maximum power badge")==null,"No MAX badge at "+power);Check(AimVisualAudit.Verify(game,out string aimDetails),aimDetails);Capture("aim-"+Mathf.RoundToInt(power*100));game.CancelPull();yield return null;}
   float originalFov=game.GameplayFieldOfView;
   foreach(float fov in new[]{43f,55f,70f}){game.GameplayFieldOfView=fov;yield return null;Vector2 at=game.Camera.WorldToScreenPoint(game.LaunchPosition);game.BeginPullForVerification(at);game.UpdatePull(at+Vector2.down*140*game.Camera.pixelHeight/1000f);Check(AimVisualAudit.Verify(game,out string details),"FOV "+fov+": "+details);Capture("aim-fov-"+fov);game.CancelPull();}game.GameplayFieldOfView=originalFov;yield return null;
   var property=typeof(PinPopGame).GetProperty("Moves");int moves=game.Moves;foreach(int m in new[]{0,1,9}){property.SetValue(game,m);game.Hud.Refresh();game.Hud.ShowResult(true);yield return new WaitForSecondsRealtime(.9f);int earned=0;for(int star=0;star<3;star++){var image=GameObject.Find("Earned star "+star)?.GetComponent<Image>();if(image!=null&&image.color==Color.white)earned++;}Check(earned==(m>=2?3:m==1?2:1),"Result star count for "+m+" remaining moves");Capture("win-"+earned);game.Hud.HideResult();}property.SetValue(game,moves);game.Hud.Refresh();
   game.Hud.ShowResult(false);yield return new WaitForSecondsRealtime(.3f);Capture("failure");game.Hud.RecoveryMessage("Video şu an hazır değil. Biraz sonra tekrar dene.");yield return null;Capture("failure-video-unavailable");game.Hud.HideResult();
   game.Hud.ShowShop();yield return new WaitForSecondsRealtime(.3f);Capture("shop");game.Hud.CloseOverlays();Check(BallLooks.Icon(1,0,512).texture.width==512,"Large ball preview has a 512 pixel source");
   var adventure=game.GetComponent<AdventureHUD>();foreach(int id in new[]{0,1,2,3}){adventure.ShowBooster(id);yield return new WaitForSecondsRealtime(.3f);Capture("helper-"+id);var explanation=GameObject.Find("Popup explanation")?.GetComponent<CrispText>();Check(explanation!=null&&explanation.RasterDensity>=1.75f,"Helper "+id+" uses a native-density glyph atlas");Check(explanation!=null&&explanation.preferredHeight<=explanation.rectTransform.rect.height+1,"Helper explanation fits");adventure.Close();}
   adventure.ShowMap();yield return new WaitForSecondsRealtime(.3f);Capture("map");foreach(var label in FindObjectsByType<Text>(FindObjectsSortMode.None))if(label.name.StartsWith("Stop attraction")||label.name.StartsWith("Stop rule"))Check(label.preferredHeight<=label.rectTransform.rect.height+1,"Map label fits: "+label.text);adventure.Close();
   var economy=game.ReviewEconomy;int highest=economy.highestLevel;economy.highestLevel=20;adventure.ShowMap();yield return new WaitForSecondsRealtime(.3f);Capture("map-region-2");foreach(var label in FindObjectsByType<Text>(FindObjectsSortMode.None))if(label.name.StartsWith("Stop attraction")||label.name.StartsWith("Stop rule"))Check(label.preferredHeight<=label.rectTransform.rect.height+1,"Second region label fits: "+label.text);adventure.Close();economy.highestLevel=highest;
   foreach(var kind in new[]{LessonKind.Bumper,LessonKind.Ice,LessonKind.Band,LessonKind.Gate}){
    var playback=StartCoroutine(adventure.PlayLessons(new[]{new AdventureLesson(kind,1,0)}));
    yield return new WaitForSecondsRealtime(1.1f);
    var cover=GameObject.Find("Mechanic introduction");
    Check(GameObject.Find("Mechanic demonstration")!=null&&cover.GetComponentInChildren<Button>()?.name=="MECHANIC_CLOSE"&&game.Paused,"Mechanic intro provides a close button: "+kind);
    Capture("lesson-"+kind);
    yield return playback;
   }
   game.LoadLevel(0);game.Hud.ShowHelp();yield return new WaitForSecondsRealtime(.4f);var help=FindFirstObjectByType<AnimatedHowTo>();for(int step=0;step<3;step++){help.Select(step);yield return new WaitForSecondsRealtime(1.2f);Capture("how-to-"+step);}game.Hud.CloseOverlays();
   game.Camera.targetTexture=null;game.Hud.UICamera.targetTexture=null;
   virtualScreen.Release();Destroy(virtualScreen);virtualScreen=null;
   CrispUI.ReviewSize=null;CrispUI.ReviewSafeArea=null;
   Screen.SetResolution(390,844,FullScreenMode.Windowed);
   yield return new WaitForSecondsRealtime(.4f);
   int pressMotion=PlayerPrefs.GetInt("ReducedMotion",0);CrispUI.ReviewReducedMotion=false;
   ClickAtCenter("TOGGLE_HELPERS");
   var press=GameObject.Find("BOOSTER_1")?.GetComponent<HtmlButtonFeedback>();
   Check(press!=null,"Rainbow helper is available after closing the tutorial");
   if(press!=null){
    var evt=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
    press.OnPointerDown(evt);yield return new WaitForSecondsRealtime(.12f);
    Check(press.Artwork.localScale.x<1,"Button responds to a press");
    press.OnPointerExit(evt);yield return new WaitForSecondsRealtime(.2f);
    Check(Vector3.Distance(press.Artwork.localScale,Vector3.one)<.001f,"Interrupted press restores artwork");
   }
   CrispUI.ReviewReducedMotion=(pressMotion)==1;
   var typography=CrispUI.Rect("Density sample",game.Hud.UICamera.transform,0,0,100,100);var sampleCanvas=typography.gameObject.AddComponent<Canvas>();sampleCanvas.renderMode=RenderMode.WorldSpace;typography.localScale=Vector3.one;var sample=CrispUI.Text("Scaled font sample",typography,0,0,100,50,"PinPop",20,Color.white);sample.rectTransform.localScale=Vector3.one*2;Check(((CrispText)sample).RasterDensity==2,"Scaled text requests a native-density glyph atlas");Destroy(typography.gameObject);
   string missing="";foreach(var label in FindObjectsByType<Text>(FindObjectsSortMode.None))foreach(char c in label.text)if(!char.IsWhiteSpace(c)&&!label.font.HasCharacter(c)&&!missing.Contains(c.ToString()))missing+=c;Check(missing.Length==0,"Visible text has no missing glyphs: "+missing);CrispUI.ReviewSafeArea=null;
   var unmapped=new System.Collections.Generic.List<string>();foreach(string value in GameLocalization.UntranslatedSources)if(!GameLocalization.IsCatalogOutput(value))unmapped.Add(value);File.WriteAllText(Path.Combine(folder,"untranslated-copy.json"),JsonUtility.ToJson(new CopyReport{language=GameLocalization.LanguageCode,unmapped=unmapped.ToArray()},true));Check(unmapped.Count==0,"All exercised UI copy belongs to the localization catalog: "+string.Join(" | ",unmapped));
   File.WriteAllText(Path.Combine(folder,"verification.txt"),report);Debug.Log("PINPOP CRISP REVIEW COMPLETE: failures="+failures);Application.Quit(failures==0?0:1);
  }
  IEnumerator HelperMenuChecks(){
   game.SetMenu(false);
   game.Hud.ShowGame();
   game.LoadLevel(3);
   var adventure=game.GetComponent<AdventureHUD>();
   int moves=game.Moves,coins=game.Coins;
   var stock=(int[])game.Adventure.Data.stock.Clone();
   foreach(var size in new[]{new Vector2Int(320,568),new Vector2Int(390,844),new Vector2Int(430,932)}){
    Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
    yield return new WaitForSecondsRealtime(.6f);
    Check(GameObject.Find("TOGGLE_HELPERS")!=null&&GameObject.Find("Helper rail")==null,"Only the toggle starts visible at "+size.x);
    var toggle=GameObject.Find("TOGGLE_HELPERS").GetComponent<Button>();
    var bounds=ScreenRect(toggle.GetComponent<RectTransform>());
    var wallet=ScreenRect(GameObject.Find("Coin").GetComponent<RectTransform>());
    var face=ScreenRect(toggle.targetGraphic.rectTransform);
    float coinDiameter=wallet.width*CrispIcon.CoinFaceDiameterFraction;
    Check(Mathf.Abs(face.width-coinDiameter)<1&&Mathf.Abs(face.height-coinDiameter)<1&&bounds.width>=44&&bounds.height>=44,
     "Toggle face matches the coin and retains its touch area at "+size.x);
    Check(bounds.yMax<wallet.yMin&&Mathf.Abs(bounds.center.x-wallet.center.x)<1,"Toggle aligns beneath the wallet at "+size.x);
    ClickAtCenter("TOGGLE_HELPERS");
    yield return new WaitForSecondsRealtime(.22f);
    var last=bounds;
    for(int i=0;i<4;i++){
     var helper=GameObject.Find("BOOSTER_"+i);
     var next=ScreenRect(helper.GetComponent<RectTransform>());
     var count=GameObject.Find("Booster stock "+i).GetComponent<Text>();
     Check(next.yMax<last.yMin&&Mathf.Abs(bounds.center.x-next.center.x)<1&&next.width>=44&&
      CrispUI.SafeArea.Contains(next.min)&&CrispUI.SafeArea.Contains(next.max),"Helper "+i+" fits the vertical rail at "+size.x);
     Check(count.text==(stock[i]==0?"+":"×"+stock[i]),"Stock or purchase badge is visible on helper "+i);
     last=next;
    }
    Capture("helper-menu-"+size.x);
    ClickAtCenter("TOGGLE_HELPERS");
    Check(GameObject.Find("Helper rail")==null,"Second tap closes the rail at "+size.x);
   }
   ClickAtCenter("TOGGLE_HELPERS");
   Check(GameObject.Find("Helper symbol 1").GetComponent<CrispIcon>().Symbol==CrispIcon.Kind.Rainbow,"Rainbow uses its drawn icon");
   ClickAtCenter("BOOSTER_1");
   Check(adventure.ModalVisible&&GameObject.Find("Helper rail")==null,"Helper opens its popup and closes the rail");
   adventure.Close();
   ClickAtCenter("TOGGLE_HELPERS");
   game.BeginPullForVerification(new Vector2(CrispUI.Width-2,2));
   Check(GameObject.Find("Helper rail")==null&&!game.IsPulling,"An outside tap dismisses the rail without a shot");
   Check(moves==game.Moves&&coins==game.Coins&&Array.TrueForAll(new[]{0,1,2,3},id=>stock[id]==game.Adventure.Data.stock[id]),
    "Opening and closing the menu preserves moves, coins and stock");
  }
  [Serializable]class CopyReport {public string language;public string[] unmapped;}
  void ClickAtCenter(string name){Canvas.ForceUpdateCanvases();var button=GameObject.Find(name);var rect=button.GetComponent<RectTransform>();var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(game.Hud.UICamera,rect.TransformPoint(rect.rect.center)),button=UnityEngine.EventSystems.PointerEventData.InputButton.Left};var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);var target=hits.Count==0?null:UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(hits[0].gameObject);Check(target==button,"Pointer reaches: "+name);if(target==button)UnityEngine.EventSystems.ExecuteEvents.Execute(target,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);}
  Rect ScreenRect(RectTransform rect){var corners=new Vector3[4];rect.GetWorldCorners(corners);Vector2 low=RectTransformUtility.WorldToScreenPoint(game.Hud.UICamera,corners[0]),high=RectTransformUtility.WorldToScreenPoint(game.Hud.UICamera,corners[2]);return Rect.MinMaxRect(low.x,low.y,high.x,high.y);}
  void EnableVirtualScreen(Vector2Int size){if(virtualScreen!=null){if(virtualScreen.width==size.x&&virtualScreen.height==size.y)return;game.Camera.targetTexture=null;game.Hud.UICamera.targetTexture=null;virtualScreen.Release();Destroy(virtualScreen);}CrispUI.ReviewSize=size;CrispUI.ReviewSafeArea=size.x==1014?new Rect(0,0,size.x,size.y):new Rect(0,102,size.x,size.y-243);virtualScreen=new RenderTexture(size.x,size.y,24);virtualScreen.Create();game.Camera.targetTexture=virtualScreen;game.Hud.UICamera.targetTexture=virtualScreen;}
  void Capture(string name){Canvas.ForceUpdateCanvases();if(!GameLocalization.Turkish){bool clean=true;foreach(var label in FindObjectsByType<Text>(FindObjectsSortMode.None))foreach(char c in GameLocalization.IsNativeLanguageName(label.text)?"":label.text)clean&="çğıöşüÇĞİÖŞÜ".IndexOf(c)<0;Check(clean,"English screen has no untranslated Turkish copy: "+name);}int w=CrispUI.Width,h=CrispUI.Height;var rt=new RenderTexture(w,h,24);var prior=RenderTexture.active;game.Camera.targetTexture=rt;game.Camera.Render();game.Hud.UICamera.targetTexture=rt;game.Hud.UICamera.Render();RenderTexture.active=rt;var image=new Texture2D(w,h,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();File.WriteAllBytes(Path.Combine(folder,name+".png"),image.EncodeToPNG());if(name.StartsWith("helper-")){foreach(var t in FindObjectsByType<Text>(FindObjectsSortMode.None))if(t.text=="YETERSİZ")Debug.Log("Unexpected active stock label: "+t.name+" parent="+t.transform.parent.name);}game.Camera.targetTexture=virtualScreen;game.Hud.UICamera.targetTexture=virtualScreen;RenderTexture.active=prior;rt.Release();Destroy(rt);Destroy(image);}
 }
 internal static class AimVisualAudit {
  public static bool Verify(PinPopGame game,out string details){
   var ring=game.PowerRing.transform;var camera=game.Camera;Vector2 center=camera.WorldToScreenPoint(ring.position);float min=float.MaxValue,max=float.MinValue;
   var track=ring.Find("Power ring track");foreach(var vertex in track.GetComponent<MeshFilter>().sharedMesh.vertices){float x=camera.WorldToScreenPoint(track.TransformPoint(vertex)).x;min=Mathf.Min(min,x);max=Mathf.Max(max,x);}
   float expected=2*Vector2.Distance(center,camera.WorldToScreenPoint(ring.position+camera.transform.right*BowlingBall.Radius*1.25f));int inside=0;
   foreach(var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){if(!renderer.name.StartsWith("Table aim dot "))continue;Vector2 point=camera.WorldToScreenPoint(renderer.transform.position);float radius=Vector2.Distance(point,camera.WorldToScreenPoint(renderer.transform.position+camera.transform.right*renderer.bounds.extents.x));if(Vector2.Distance(point,center)<(max-min)*.5f+radius)inside++;}
   details="Aim ring diameter="+(max-min).ToString("F2")+"px, around ball="+expected.ToString("F2")+"px, overlapping dots="+inside;
   return Mathf.Abs(max-min-expected)<1&&inside==0&&ring.gameObject.activeInHierarchy;
  }
 }
}
#endif
