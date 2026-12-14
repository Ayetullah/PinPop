using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PinPop
{
    public sealed class PinPopGame : MonoBehaviour, IPinEvents, IBowlingContactEvents, IMatchTrayState, IPopupPresentation, IAudioSettings, IRewardContinuation, IAdventureBoard, IAdventureWallet, IBowlingControls, IHudNavigationSession, IHudSession, IAudioPlaybackState
    {
        public PinPopAdventure Adventure {get;private set;}
        public bool Initialized {get;private set;}
        public int HighestLevel=>wallet.HighestLevel;
        readonly BowlingPinRack pinRack = new BowlingPinRack();
        public List<PinTarget> Pins => pinRack.Pins;
        readonly BoardBallQueue boardQueue = new BoardBallQueue();
        public List<int> Queue => boardQueue.Colors;
        BowlingBall activeShot;
        bool ShotAwaitingFracture => activeShot is not null;
        int IHudBoard.QueuePreviewMoves => Moves + (ShotAwaitingFracture ? 1 : 0);
        public int Level { get; private set; }
        public int Moves { get; private set; }
        public int Cleared { get; private set; }
        public int Total { get; private set; }
        public PinPopMatchTray MatchTray {get;private set;}
        public bool TrayOverflow {get;private set;}
        public bool Busy { get; private set; }
        public bool Finished { get; private set; }
        public bool Won { get; private set; }
        public bool VideoRescueUsed {get;private set;}
        public int AttemptId {get;private set;}
        public int BonusMoves=>VideoRescueUsed?0:Moves;
        public bool CanWatchForMoves=>!TrayOverflow&&Finished&&!Won&&Moves==0&&Cleared<Total&&!VideoRescueUsed&&!InMenu&&!Transitioning;
        public PinPopRewardedVideo RewardedVideo {get;private set;}
        public bool Muted=>preferences.Muted;
        public bool MusicEnabled=>preferences.MusicEnabled;
        public bool VibrationEnabled=>preferences.VibrationEnabled;
        public bool InMenu { get; private set; } = true;
        public bool Transitioning { get; set; }
        public bool Paused => Time.timeScale == 0;
        public bool ReducedMotion {get {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(CrispUI.ReviewReducedMotion.HasValue)return CrispUI.ReviewReducedMotion.Value;
#endif
            return false;
        }}
        public const int LevelReward = 30, SwapPrice = 10, StarterSwaps = 3;
        public int Coins=>wallet.Coins;
        public int SwapCredits=>wallet.Swaps;
        public int LastReward { get; private set; }
        public int CoinsBeforeVictory { get; private set; }
        public int LastBaseReward {get;private set;} public int LastMoveReward {get;private set;}
        readonly PlayerWallet wallet = new PlayerWallet(new PlayerEconomyStore());
        readonly ISessionPreferences preferences = new PlayerSessionPreferences();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal EconomySave ReviewEconomy => wallet.ReviewData;
#endif
        bool IBowlingContactEvents.ShotRainbow => Adventure?.ShotRainbow ?? false;
        Rect IPopupPresentation.PopupViewport => Hud == null ? default : Hud.PopupViewport;

        IReadOnlyList<int> IHudBoard.Queue => Queue;
        int IHudAdventure.LastChest => Adventure?.LastChest ?? 0;
        int IHudAdventure.LastChestCoins => Adventure?.LastChestCoins ?? 0;
        bool IHudAdventure.LinkedTrioIntroduced => Adventure!=null&&(Adventure.Data.lessons&(1<<7))!=0;
        bool IHudAdventure.HelpersReady => Adventure!=null;
        bool IHudRewardedVideo.RewardedPrivacyRequired => RewardedVideo?.PrivacyRequired ?? false;
        bool IHudRewardedVideo.RewardedVideoBusy => RewardedVideoBusy;
        bool IHudNavigationSession.RewardedVideoBusy => RewardedVideoBusy;
        bool IAudioPlaybackState.RewardedVideoBusy => RewardedVideoBusy;
        bool RewardedVideoBusy => RewardedVideo?.Busy ?? false;
        int IHudAdventure.BoosterStock(int id) => Adventure?.Data.stock[id] ?? 0;
        void IHudAdventure.ShowMap() => GetComponent<AdventureHUD>().ShowMap();
        void IHudAdventure.ShowBooster(int id) => GetComponent<AdventureHUD>().ShowBooster(id);
        void IHudRewardedVideo.ShowRewardedPrivacy() => RewardedVideo?.ShowPrivacyOptions();
        void IHudRewardedVideo.WatchRewardedVideo() => RewardedVideo?.Watch();
        void IHudBoard.SetModalBlur(float value) => arena.Framing.ModalBlur=value;

        void IBowlingContactEvents.IgnoreStandingPins(Collider ball)
        {
            foreach (var pin in Pins)
                if (pin != null && !pin.Cleared)
                    foreach (var hitbox in pin.Hitboxes)
                        Physics.IgnoreCollision(ball, hitbox);
        }

        IReadOnlyList<PinTarget> IAdventureBoard.StandingPins => Pins;
        Camera IRewardContinuation.UICamera => Hud.UICamera;
        void IRewardContinuation.RefreshRecovery() => Hud.Refresh();
        void IRewardContinuation.ShowRecoveryMessage(string message) => Hud.RecoveryMessage(message);

        void IPinEvents.OnBandBroken() => Adventure.BreakBand();
        public int MapStars(int level)=>wallet.MapStars(level);
        public int SelectedBall=>wallet.SelectedBall;
        public bool OwnsBall(int id)=>wallet.OwnsBall(id);
        public Camera Camera => arena?.Camera;
        public PinPopHUD Hud { get; private set; }
        public const int BallLayer=BowlingLane.BallLayer,GrassLayer=BowlingLane.GrassLayer;
        public const float GrassHeight=BowlingLane.GrassHeight;
        public const float LaunchZ=BowlingLane.LaunchZ;
        public const float TableFront=BowlingLane.Front,TableBack=BowlingLane.Back,TableHalfWidth=BowlingLane.HalfWidth;
        public const float TableLength=TableBack-TableFront,TableCenter=(TableBack+TableFront)*.5f;
        public const float VisualTableBack=TableCenter+4.8354167f*TableLength/9.6f;
        public const float FixedBarrierZ=-4.65f,MovingBarrierZ=-5.45f,LateFixedBarrierZ=-6.85f;
        public static bool OnTable(Vector3 at)=>BowlingLane.Contains(at);
        public const float PinDeckFront=BowlingLane.PinDeckFront,PinDeckBack=BowlingLane.PinDeckBack;
        public static readonly Vector3 Launch = new Vector3(0, .40f, LaunchZ);
        public const float LaunchLimit=3.65f;
        const float MinimumShotPower = .10f;
        float launchX;
        public Vector3 LaunchPosition=>new Vector3(launchX,Launch.y,Launch.z);
        public bool IsPositioning=>pull.Active&&pull.Positioning;
        public bool SetLaunchX(float x){
            if(!CanPositionBall||!Finite(x))return false;
            float next=Mathf.Clamp(x,-LaunchLimit,LaunchLimit),delta=next-launchX;launchX=next;Aim+=Vector3.right*delta;
            if(readyBall!=null)readyBall.position=LaunchPosition;return true;
        }
        public Vector3 Aim { get; private set; } = new Vector3(0, .43f, 2);
        Transform readyBall;
        BowlingArena arena;
        int shotCleared;
        BowlingTrajectory trajectory;
        BowlingAimGuide aimGuide;
        public AimPowerRing PowerRing => aimGuide?.PowerRing;

        public RollPrediction PreviewRoll { get; private set; }
        public bool AimVisible => aimGuide?.Visible ?? false;
        [Header("Runtime camera framing")]
        [Range(1,179)] public float GameplayFieldOfView=43;
        [Range(1,179)] public float HomeFieldOfView=40;
        float impactCooldown,matchWinDelay;
        HtmlGameAudio sound;
        readonly BowlingPull pull = new BowlingPull();
        public float PullPower => pull.Power;
        public float LastShotPower { get; private set; }
        public bool IsPulling => pull.Active;
        public bool KeyboardAiming=>keyboardAim&&!Busy&&!Finished&&!InMenu;
        public float DisplayPower=>pull.Active?PullPower:KeyboardAiming?keyboardPower:0;
        float keyboardPower = .7f;
        bool keyboardAim;
        System.Collections.IEnumerator Start()
        {
            Application.targetFrameRate = 60; Application.runInBackground = true; Physics.defaultSolverIterations = 16; Physics.gravity=new Vector3(0,-20f,0);Time.fixedDeltaTime=1f/120;Time.maximumDeltaTime=1f/15;
#if UNITY_STANDALONE && !UNITY_EDITOR
            Screen.SetResolution(600, 1000, FullScreenMode.Windowed);
#endif
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if(PinPopSplash.Visible){yield return null;yield return new WaitForEndOfFrame();}
            PinPopSplash.Instance?.SetProgress(.08f,"Lunapark hazırlanıyor…");
            // Keep asset decoding and scene construction off the opening animation's frames.
            while(PinPopSplash.Visible&&!PinPopSplash.Instance.AnimationFinished)yield return null;
            yield return WarmStartupAssets();
            PinPopSplash.Instance?.SetProgress(.56f,"Lunapark kuruluyor…");StartupTiming.Begin("world construction");BuildWorld();StartupTiming.End();
            PinPopSplash.Instance?.SetProgress(.62f,"Masa hazırlanıyor…");yield return null;
            PinPopSplash.Instance?.SetProgress(.64f,"Arayüz hazırlanıyor…");MatchTray=gameObject.AddComponent<PinPopMatchTray>();MatchTray.Build(this);MatchTray.Matched+=(item,combo)=>StartCoroutine(PlayTrayMatch(combo));MatchTray.Landed+=slot=>sound.Tone(523.25f*Mathf.Pow(2,new int[]{0,2,4,7,9,12,14,16,19,21,24,26,28}[Mathf.Clamp(slot,0,12)]/12f),.12f); Hud = gameObject.AddComponent<PinPopHUD>(); yield return Hud.BuildAsync(this,this,preferences,()=>GetComponent<AdventureHUD>().ShowEntryLesson());
            PinPopSplash.Instance?.SetProgress(.78f,"Festival hazırlanıyor…");yield return null;
            StartupTiming.Begin("economy and adventure");ReloadSettings();
            ReloadEconomy();
            RewardedVideo=gameObject.AddComponent<PinPopRewardedVideo>();RewardedVideo.Build(this,this,CreateRewardedAd);
            Adventure=gameObject.AddComponent<PinPopAdventure>();Adventure.Build(this,this,new PlayerAdventureStore(),Hud.Toast);gameObject.AddComponent<AdventureHUD>().Build(this);StartupTiming.End();
            PinPopSplash.Instance?.SetProgress(.86f,"Masa hazırlanıyor…");yield return LoadLevelAsync(Mathf.Max(0,Mathf.Max(preferences.LegacyLevel,HighestLevel)));
            StartupTiming.Begin("home reveal");SetMenu(true); Hud.ShowHome();Camera.enabled=true;Initialized=true;StartupTiming.End();
            // Wait for the first naturally rendered menu frame under the splash.
            yield return null;
            yield return new WaitForEndOfFrame();
            PinPopSplash.Instance?.MarkReady(GetComponent<HtmlReferenceHUD>().HomeTitle,Hud.UICamera);
            Debug.Log("PINPOP: Startup complete; home ready, level="+Level);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var args = System.Environment.GetCommandLineArgs();
            if(System.Array.IndexOf(args,"-settings-language-review")>=0||System.Array.IndexOf(args,"-language-pref-verify")>=0){gameObject.AddComponent<LanguageSettingsReview>();yield break;}
            if(System.Array.IndexOf(args,"-crisp-ui-review")>=0){gameObject.AddComponent<CrispUIReview>();yield break;}
            bool test = System.Array.IndexOf(args,"-forty-level-test") >= 0 || System.Array.IndexOf(args, "-queue-color-test") >= 0 || System.Array.IndexOf(args, "-power-match-polish-test") >= 0 || System.Array.IndexOf(args, "-launch-position-test") >= 0 || System.Array.IndexOf(args, "-grass-lifetime-test") >= 0 || System.Array.IndexOf(args, "-map-polish-test") >= 0 || System.Array.IndexOf(args, "-animated-help-test") >= 0 || System.Array.IndexOf(args, "-adventure-test") >= 0 || System.Array.IndexOf(args, "-eight-color-test") >= 0 || System.Array.IndexOf(args, "-fov-layout-test") >= 0 || System.Array.IndexOf(args, "-grass-layout-test") >= 0 || System.Array.IndexOf(args, "-physics-review-test") >= 0 || System.Array.IndexOf(args, "-pin-behavior-test") >= 0 || System.Array.IndexOf(args, "-tray-polish-test") >= 0 || System.Array.IndexOf(args, "-smash-match-test") >= 0 || System.Array.IndexOf(args, "-recovery-test") >= 0 || System.Array.IndexOf(args, "-economy-test") >= 0 || System.Array.IndexOf(args, "-economy-progression-test") >= 0 || System.Array.IndexOf(args, "-all-layouts-test") >= 0 || System.Array.IndexOf(args, "-journey-test") >= 0 || System.Array.IndexOf(args, "-rolling-levels-test") >= 0 || System.Array.IndexOf(args, "-video-test") >= 0 || System.Array.IndexOf(args, "-sync-test") >= 0 || System.Array.IndexOf(args, "-transition-test") >= 0 || System.Array.IndexOf(args, "-parity-test") >= 0 || System.Array.IndexOf(args, "-collision-test") >= 0 || System.Array.IndexOf(args, "-self-test") >= 0 || System.Array.IndexOf(args, "-visual-test") >= 0;
            if (test) { SetMenu(false); Hud.ShowGame(); }
            if(System.Array.IndexOf(args,"-splash-review")>=0)gameObject.AddComponent<PinPopStartupRecorder>();
            if (test || System.Array.IndexOf(args,"-campaign-playthrough")>=0 || System.Array.IndexOf(args,"-splash-test")>=0 || System.Array.IndexOf(args, "-polish-test") >= 0 || System.Array.IndexOf(args, "-pull-test") >= 0) gameObject.AddComponent<PinPopSelfTest>();
#endif
        }
        IRewardedAd CreateRewardedAd()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            return gameObject.AddComponent<AdMobRewardedProvider>();
#else
            return null;
#endif
        }

        IEnumerator WarmStartupAssets()
        {
            var priority=Application.backgroundLoadingPriority;Application.backgroundLoadingPriority=ThreadPriority.Low;
            try {
                var requests=new List<ResourceRequest>{Resources.LoadAsync<GameObject>("Prepared/World"),Resources.LoadAsync<Mesh>("Prepared/pin-mesh")};
                foreach(string asset in new[]{"wood","shadow","ring","disc"})
                    requests.Add(Resources.LoadAsync<Sprite>("Prepared/Help/"+asset));
                for(int color=0;color<PinPopPalette.Count;color++){requests.Add(Resources.LoadAsync<Sprite>("PinIcons/pin-"+color));requests.Add(Resources.LoadAsync<Texture2D>("PinSkins/pin-"+color));}
                for(int style=0;style<4;style++)for(int color=0;color<PinPopPalette.Count;color++){requests.Add(Resources.LoadAsync<Sprite>("Prepared/Balls/icon-"+style+"-"+color));if(style>0)requests.Add(Resources.LoadAsync<Texture2D>("Prepared/Balls/coat-"+style+"-"+color));}
                while(true){int done=0;float progress=0;foreach(var request in requests){if(request.isDone)done++;progress+=request.progress;}PinPopSplash.Instance?.SetProgress(.12f+.40f*progress/requests.Count,"Renkler hazırlanıyor…");if(done==requests.Count)break;yield return null;}
            } finally {Application.backgroundLoadingPriority=priority;}
        }
        void BuildWorld()
        {
            arena=new BowlingArena(transform,()=>ReducedMotion,!PinPopSplash.Visible);
            trajectory=new BowlingTrajectory(collider=>Adventure!=null&&Adventure.IsObstacle(collider));
            aimGuide=new BowlingAimGuide(transform,Camera);
            sound=gameObject.AddComponent<HtmlGameAudio>();sound.Build(this);
        }
        void ILevelTravelSession.SetTransitioning(bool transitioning) => Transitioning = transitioning;

        void ILevelTravelSession.SuspendForTravel()
        {
            CancelPull();
            StopAllCoroutines();
            Time.timeScale=0;
        }

        public void LoadLevel(int level){var build=PrepareLevel(level,false);while(build.MoveNext()){} }
        public IEnumerator LoadLevelAsync(int level)=>PrepareLevel(level,true);
        IEnumerator PrepareLevel(int level,bool spreadWork)
        {
            aimGuide.Hide(ReducedMotion);
            if(Hud!=null)Hud.ResetQueueEffects();
            AttemptId++;matchWinDelay=0;TrayOverflow=false;MatchTray.Clear();VideoRescueUsed=false;if(RewardedVideo!=null)RewardedVideo.Cancel();
            Time.timeScale=1;if(Initialized)StopAllCoroutines();
            foreach (var ball in FindObjectsByType<BowlingBall>(FindObjectsSortMode.None)) Destroy(ball.gameObject);
            foreach (var fx in FindObjectsByType<BallDespawnFX>(FindObjectsSortMode.None)) Destroy(fx.gameObject);
            foreach(var ring in FindObjectsByType<HtmlImpactRing>(FindObjectsSortMode.None))Destroy(ring.gameObject);foreach(var ps in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))Destroy(ps.gameObject);
            ClearReadyBall();
            launchX=0;pull.Reset();Level = AdventureRules.ClampLevel(level); Cleared = LastReward = LastBaseReward = LastMoveReward = 0; LastShotPower = 0; keyboardAim = false; Finished = Won = Busy = false;
            activeShot = null;
            boardQueue.Reset();
            var rackBuild=pinRack.Build(transform,Level,this,spreadWork);
            while(rackBuild.MoveNext())yield return rackBuild.Current;
            if(Adventure!=null)Adventure.ResetLevel();
            Total = Pins.Count; Moves = PinPopEconomy.MoveBudget(Level);
            FillQueueFromRemainingPins();
            Aim = new Vector3(-2.45f, .55f, .2f); SpawnReadyBall(); Hud.Refresh(); Hud.HideResult();
            pinRack.SetVisible(!InMenu); if (readyBall != null) readyBall.gameObject.SetActive(!InMenu);
            arena.SetLevel(Level);
            Hud.Toast("", 0);
        }
        void ClearReadyBall()
        {
            if(readyBall==null)return;
            Destroy(readyBall.gameObject);
            readyBall=null;
        }
        void SpawnReadyBall()
        {
            ClearReadyBall();
            if (Moves <= 0 || Finished || TrayOverflow || Cleared>=Total || Queue.Count==0) return;
            readyBall = new GameObject("Next bowling ball").transform; readyBall.position = LaunchPosition;
            Art.BallVisual(readyBall, Queue[0], BowlingBall.Radius,SelectedBall).transform.localRotation=Quaternion.Euler(5.72958f,-8.59437f,0);if(Adventure!=null&&Adventure.RainbowArmed)ShowRainbowReady();readyBall.gameObject.SetActive(!InMenu);
        }
        public bool Swap()
        {
            if (pull.Active || InMenu || Transitioning || Paused || Busy || Finished || Cleared>=Total || Moves <= 0 || Queue.Count < 2 || SwapCredits <= 0) return false;
            if(!wallet.UseSwap())return false;
            int previous=Queue[0];
            boardQueue.Rotate();
            SpawnReadyBall();
            var next=readyBall;
            Vector2 center=Camera.WorldToScreenPoint(LaunchPosition);
            Vector2 edge=Camera.WorldToScreenPoint(LaunchPosition+Camera.transform.right*BowlingBall.Radius);
            if(next!=null&&Hud.AnimateSwap(center,Vector2.Distance(center,edge)*2,BallLooks.Icon(SelectedBall,previous),()=>{
                if(next!=null&&readyBall==next)next.gameObject.SetActive(!InMenu);
            }))next.gameObject.SetActive(false);
            sound.Tone(510,.12f); return true;
        }
        public bool BuySwap()
        {
            if(pull.Active||Transitioning||Busy||Finished||!Hud.SwapShopVisible||!wallet.BuySwap())return false;
            Hud.Refresh();sound.Tone(660,.15f);Hud.Refresh();Hud.Toast("+1 SWAP ALINDI · −10 COIN",2.3f);return true;
        }
        public bool BuyBall(int id){if(pull.Active||Transitioning||Busy||Finished||!Hud.ShopVisible||!wallet.BuyBall(id))return false;Hud.Refresh();SpawnReadyBall();sound.Tone(660,.15f);Hud.Toast(GameLocalization.Format("{0} alındı ve seçildi",PinPopEconomy.BallNames[id]),2.3f);return true;}
        public bool EquipBall(int id){if(pull.Active||Transitioning||Busy||Finished||!Hud.ShopVisible||!wallet.EquipBall(id))return false;Hud.Refresh();SpawnReadyBall();sound.Tone(510,.1f);return true;}
        public void ReloadEconomy()=>wallet.Reload();

        public bool SpendCoins(int amount)
        {
            if(!wallet.SpendCoins(amount))return false;
            Hud?.Refresh();
            return true;
        }

        public void GrantCoins(int amount)
        {
            wallet.GrantCoins(amount);
            Hud?.Refresh();
        }
        public void ChangeReadyColor(int color){Queue[0]=color;SpawnReadyBall();Hud.Refresh();Hud.AnimateQueue();}
        public void ShowRainbowReady(){if(readyBall!=null)readyBall.gameObject.AddComponent<RainbowBallFX>();}
        public void AddBoosterMoves(){Moves+=3;FillQueueFromRemainingPins();Hud.Refresh();Hud.RescueEffect();}
        void FillQueueFromRemainingPins()
        {
            if(Cleared>=Total)return;
            boardQueue.Fill(Level,Moves,color=>Pins.Exists(pin=>pin!=null&&!pin.Cleared&&pin.ColorId==color));
        }
        void RemoveFinishedColorFromQueue(int color)
        {
            if(ShotAwaitingFracture||!Queue.Contains(color)||Pins.Exists(p=>p!=null&&!p.Cleared&&p.ColorId==color))return;
            bool retireReady=readyBall!=null&&Queue[0]==color;
            Hud.ShatterQueueColor(color);
            Queue.RemoveAll(queued=>queued==color);
            FillQueueFromRemainingPins();
            if(!retireReady)return;
            if(Busy){SpawnReadyBall();return;}
            CancelPull();Busy=true;
            var oldBall=readyBall;readyBall=null;oldBall.gameObject.name="Retired ready ball";
            oldBall.gameObject.AddComponent<BallDespawnFX>().Build(oldBall.Find("Polished bowling ball"),Art.Colors[color],false);
            StartCoroutine(ReplaceRetiredReadyBall(AttemptId));
        }
        IEnumerator ReplaceRetiredReadyBall(int attempt)
        {
            yield return new WaitForSecondsRealtime(.36f);
            if(attempt!=AttemptId||Finished||TrayOverflow||Cleared>=Total)yield break;
            Busy=false;SpawnReadyBall();Hud.Refresh();
        }
        public static Vector3 ShotVelocity(Vector3 target,float power,Vector3 origin) =>
            BowlingTrajectory.Velocity(target,power,origin);

        public RollPrediction PredictRoll(Vector3 target,float power,Vector3 origin) =>
            trajectory.Predict(target,power,origin);

        public bool Shoot(Vector3 target, float power = 1) => ShootFrom(target, power, LaunchPosition);
        public bool ShootFrom(Vector3 target, float power, Vector3 origin)
        {
            if (InMenu || Transitioning || Paused || Busy || Finished || Cleared>=Total || Moves <= 0 || Queue.Count==0 || !Finite(target.x)||!Finite(target.z)||!Finite(origin.x)||!Finite(origin.y)||!Finite(origin.z)||!Finite(power) || power <= MinimumShotPower) return false;
            target.x = Mathf.Clamp(target.x, -100, 100); target.z = Mathf.Clamp(target.z, -100, 100); power = Mathf.Clamp01(power);
            origin=LaunchPosition;
            if(new Vector2(target.x-origin.x,target.z-origin.z).sqrMagnitude<.01f)return false;
            Vector3 velocity = ShotVelocity(target, power, origin);
            shotCleared = 0; Busy = true; pull.Reset(); keyboardAim = false; LastShotPower = power; Moves--; int color = Queue[0];
            Hud.FinishSwapFlight();
            ClearReadyBall();
            var g = new GameObject("Launched " + Art.Names[color]); g.transform.position = origin; if(Adventure!=null)Adventure.BeginShot();
            var ball=g.AddComponent<BowlingBall>();
            activeShot = ball;
            ball.Fractured += AdvanceShotQueue;
            ball.Setup(this,color,velocity,power);
            sound.Play(HtmlGameAudio.Cue.Launch,.8f+power*.3f);HapticFeedback(); Hud.SetPower(0); Hud.Refresh(); StartCoroutine(ResolveShot(ball)); return true;
        }
        IEnumerator ResolveShot(BowlingBall ball)
        {
            float elapsed = 0;
            while(elapsed<8||MatchTray.Pending){
                if(TrayOverflow)yield break;
                if(Cleared>=Total&&MatchTray.Empty){while(!Finished)yield return null;yield break;}
                bool moving=Pins.Exists(p=>p!=null&&!p.Cleared&&!p.Body.isKinematic&&!p.Body.IsSleeping()&&(p.Body.linearVelocity.sqrMagnitude>.05f));
                bool retired = ball==null || ball.IsDespawning;
                bool settledOnTable = !retired&&elapsed>=2.8f&&ball.OnTable&&!ball.CanStillHitPins;
                if(!moving&&!MatchTray.Pending&&(retired||settledOnTable))break;
                yield return null;elapsed+=Time.deltaTime;
            }
            // A ball on grass gets its full lifetime even if the pins have already settled.
            while(ball!=null&&ball.HasReachedGrass&&!ball.IsDespawning)yield return null;
            if(Finished||TrayOverflow)yield break;
            if(ball!=null)ball.Despawn();
            AdvanceShotQueue(ball);
            if(Cleared>=Total){while(!Finished)yield return null;}
            else if(Moves==0)End(false);
            else {Busy=false;Hud.Refresh();}
        }
        void AdvanceShotQueue(BowlingBall ball)
        {
            if(!ShotAwaitingFracture||!ReferenceEquals(activeShot,ball))return;
            activeShot.Fractured -= AdvanceShotQueue;
            activeShot = null;
            Queue.RemoveAt(0);
            for(int color=0;color<PinPopPalette.Count;color++)RemoveFinishedColorFromQueue(color);
            SpawnReadyBall();
            Hud.AdvanceQueue();
        }
        public void OnPinCleared(PinTarget pin){
            aimGuide.ClearHighlight(pin);
            Cleared++;shotCleared++;var point=pin.Body.worldCenterOfMass;var viewport=Camera.WorldToViewportPoint(point);MatchTray.Collect(pin.ColorId,new Vector2(viewport.x,viewport.y));
            RemoveFinishedColorFromQueue(pin.ColorId);
            if(Cleared>=Total)ClearReadyBall();
            foreach(var other in Pins)if(other!=null&&!other.Cleared&&!other.IsLocked)other.Body.WakeUp();
            Art.Burst(point,Art.Colors[pin.ColorId],6);Hud.CountEffect();Hud.Refresh();if(!TrayOverflow&&MatchTray.LiveCount>=PinPopMatchTray.Capacity){TrayOverflow=true;Busy=true;ClearReadyBall();CancelPull();Time.timeScale=0;StartCoroutine(FinishOverflow(AttemptId));}
        }
        IEnumerator FinishOverflow(int attempt){
            while(attempt==AttemptId&&!Finished&&MatchTray.Pending)yield return null;
            yield return new WaitForSecondsRealtime(.25f);
            if(attempt==AttemptId&&TrayOverflow&&!Finished)End(false);
        }
        IEnumerator PlayTrayMatch(int combo){sound.Play(HtmlGameAudio.Cue.Merge,1+Mathf.Min(combo-1,6)*.06f);HapticFeedback(true);yield break;}
        void RetireTableBalls(){foreach(var ball in FindObjectsByType<BowlingBall>(FindObjectsSortMode.None))if(ball.OnTable)ball.Despawn();}
        void End(bool won)
        {
            if (Finished || (won&&(Total<=0||Cleared<Total||!MatchTray.Empty))) return;
            if(activeShot!=null)activeShot.Despawn();
            AdvanceShotQueue(activeShot);
            RetireTableBalls();
            ClearReadyBall();
            Finished = true; Won = won; Busy = false; pull.Reset();Time.timeScale=0;
            if (won)
            {
                CoinsBeforeVictory=Coins;
                LastReward = wallet.Complete(Level,BonusMoves,out int basePaid,out int bonusPaid);LastBaseReward=basePaid;LastMoveReward=bonusPaid;Hud.Refresh();
                if(Adventure!=null)Adventure.Complete();
                preferences.RememberLevel(Level+1);
                for(int i=0;i<PinPopLayouts.ColorCount(Level);i++)Art.Burst(new Vector3(-2.5f+5f*i/(PinPopLayouts.ColorCount(Level)-1),2,1),Art.Colors[i],65,true);
            }
            sound.Chime(won);Hud.Refresh(); Hud.ShowResult(won);
        }
        public bool ClaimVideoMoves(int attempt)
        {
            if(attempt!=AttemptId||!CanWatchForMoves)return false;
            VideoRescueUsed=true;Finished=Won=Busy=false;Moves=3;pull.Reset();keyboardAim=false;
            foreach(var ball in FindObjectsByType<BowlingBall>(FindObjectsSortMode.None))if(!ball.PreserveOnNextShot)ball.Despawn();
            FillQueueFromRemainingPins();
            Hud.HideResult();if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(null);Time.timeScale=1;SpawnReadyBall();Hud.Refresh();Hud.AnimateQueue();Hud.RescueEffect();sound.Chime();Hud.Toast("+3 HAMLE · KALDIĞIN YERDEN DEVAM!",2.5f);return true;
        }
        public void PrepareShotColor(int color)
        {
            foreach (var pin in Pins) if (pin != null) pin.SetShotColor(Adventure!=null&&Adventure.ShotRainbow?-1:color);
        }
        public void BlockedImpact(PinTarget pin, Vector3 point)
        {
            pin.BlockFlash();
            var neutral = Art.Hex("FFF0CC");
            Art.ImpactRing(point, neutral, false);
            if (!ReducedMotion) Art.Burst(point, neutral, 4, lifetime: .22f);
            PlayImpactFeedback(false);
        }
        public void Impact(Vector3 at, int color, float power = 1)
        {
            var tint = Art.Colors[color];
            Art.ImpactRing(at, tint, true);
            if (!ReducedMotion)
            {
                arena.Framing.Shake(.04f + power * .045f);
                Art.Burst(at + Vector3.up * .16f, Color.Lerp(tint, Color.white, .2f),
                    7 + Mathf.RoundToInt(power * 8), lifetime: .34f);
            }
            PlayImpactFeedback(true, power);
        }
        void PlayImpactFeedback(bool matching, float power = 0)
        {
            if (Time.time <= impactCooldown) return;
            sound.Play(HtmlGameAudio.Cue.Impact, matching ? .95f : 1.22f, matching ? .68f + power * .19f : .39f);
            HapticFeedback(matching && power >= .65f);
            impactCooldown = Time.time + .06f;
        }
        public void SetMenu(bool home)
        {
            CancelPull(); InMenu = home; Time.timeScale = 1;
            arena.Framing.SetHome(home);
            pinRack.SetVisible(!home);
            if (readyBall != null) readyBall.gameObject.SetActive(!home);
            arena.SetHome(home);
        }
        public void AnimateEntrance() { if (!ReducedMotion) StartCoroutine(Entrance()); }
        IEnumerator Entrance()
        {
            float duration=(.42f+Mathf.Max(0,Pins.Count-1)*.014f)/BowlingTransition.Speed;
            for(float time=0;time<duration;time+=Time.unscaledDeltaTime){if(ReducedMotion)break;for(int i=0;i<Pins.Count;i++){var pin=Pins[i];if(pin==null)continue;float t=Mathf.Clamp01((time*BowlingTransition.Speed-i*.014f)/.42f),scale=1+2.18f*Mathf.Pow(t-1,3)+1.18f*Mathf.Pow(t-1,2);pin.Visual.localScale=Vector3.one*Mathf.Max(.001f,scale);}yield return null;}
            foreach(var pin in Pins)if(pin!=null)pin.Visual.localScale=Vector3.one;
        }
        public void ReloadSettings()
        {
            preferences.Reload();
            sound?.SyncPreferences();
            Hud?.Refresh();
        }

        public void RefreshLanguage()
        {
            arena?.SetLevel(Level);
            GetComponent<AdventureHUD>()?.RefreshLanguage();
        }

        public void ToggleMusic()
        {
            preferences.ToggleMusic();
            sound.SyncPreferences();
            Hud.Refresh();
        }

        public void ToggleVibration()
        {
            preferences.ToggleVibration();
            if(VibrationEnabled)HapticFeedback();
            Hud.Refresh();
        }

        public void HapticFeedback(bool strong=false){if(VibrationEnabled)PinPopHaptics.Pulse(strong);}

        public void ToggleSound()
        {
            preferences.ToggleSound();
            sound.SyncPreferences();
            RewardedVideo?.SyncSound();
            Hud.Refresh();
            sound.Tone(600);
        }
        public void PlayEntryChime(){sound.Play(HtmlGameAudio.Cue.Entry);}
        static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        void OnApplicationFocus(bool focused){if(!focused&&Hud!=null)CancelPull();}
        void OnApplicationPause(bool paused){if(paused&&Hud!=null)CancelPull();}
        void Update()
        {
            if (!Initialized || Camera == null) return;
            if(!InMenu&&!Finished&&!Transitioning&&Total>0&&Cleared>=Total&&MatchTray.Empty){if(!Paused)matchWinDelay+=Time.deltaTime;if(matchWinDelay>=.7f)End(true);}else matchWinDelay=0;
            arena.Framing.Update(InMenu,Paused||ReducedMotion,Hud.GameplayProjectionOffset,ref HomeFieldOfView,ref GameplayFieldOfView);
            RefreshAimPreview();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(DevicePolishReview.Active||AuditFixesReview.Active||PopupCloseReview.Active)return;
#endif
            if(GetComponent<AdventureHUD>()?.ModalVisible==true)return;
            if(Input.GetKeyDown(KeyCode.Escape)&&(Hud.ShopVisible||Hud.SwapShopVisible||Hud.SettingsVisible||Hud.HelpVisible||Hud.ResultVisible||GetComponent<AdventureHUD>().ModalVisible||RewardedVideo.Busy))return;
            if (InMenu || Transitioning || Paused || Hud.NavigationBusy || Hud.ResultVisible) return;
            BowlingInput.Poll(this);
        }

        int IBowlingControls.PointerId => pull.PointerId;
        bool IBowlingControls.CanPositionBall => CanPositionBall;
        bool CanPositionBall => readyBall != null && !InMenu && !Transitioning && !Paused && !Finished && Moves > 0 && Cleared < Total;
        bool CanAim => CanPositionBall && !Busy;
        void IBowlingControls.Restart() => Hud.PlayLevel(Level);
        void IBowlingControls.Swap() => Swap();
        void IBowlingControls.ShootWithKeyboard() => Shoot(Aim,keyboardPower);
        void IBowlingControls.BeginPull(Vector2 point,int id) => PointerDown(point,id);
        void IBowlingControls.MovePull(Vector2 point) => UpdatePull(point);
        void IBowlingControls.EndPull() => PointerUp();

        void IBowlingControls.Escape()
        {
            if(Hud.CloseHelperMenu())return;
            if(pull.Active||keyboardAim)CancelPull();
            else Hud.ShowSettings();
        }

        void IBowlingControls.AdjustAim(int direction,bool rotate)
        {
            if(!rotate){SetLaunchX(launchX+direction*.35f);return;}
            if (!CanAim) return;
            float angle=Mathf.Atan2(Aim.x-LaunchPosition.x,Aim.z-LaunchPosition.z)+direction*3*Mathf.Deg2Rad;
            Aim=LaunchPosition+new Vector3(Mathf.Sin(angle)*10,0,Mathf.Cos(angle)*10);
            keyboardAim=true;
        }

        void IBowlingControls.AdjustPower(int direction)
        {
            if (!CanAim) return;
            keyboardPower=Mathf.Clamp(keyboardPower+direction*.1f,.1f,1);
            keyboardAim=true;
            Hud.SetPower(keyboardPower);
        }
        void RefreshAimPreview()
        {
            if(!CanAim||(!(pull.Active&&!pull.Positioning&&PullPower>0)&&!keyboardAim)){
                aimGuide.Hide(ReducedMotion);
                return;
            }
            Vector3 origin=pull.Active?pull.Origin:LaunchPosition;
            float power=pull.Active?PullPower:keyboardPower;
            PreviewRoll=PredictRoll(Aim,power,origin);
            int color = Queue[0];
            int shotColor = Adventure.RainbowArmed ? -1 : color;
            var firstPin = PreviewRoll.FirstPin;
            bool canMove = firstPin != null && firstPin.CanMoveOnShot(shotColor);
            aimGuide.Show(origin,power,color,PreviewRoll.Point,firstPin,canMove,ReducedMotion);
        }
        void PointerDown(Vector2 pos,int id){
            if(pull.Active||!CanPositionBall)return;
            if(EventSystem.current!=null){
                var evt=new PointerEventData(EventSystem.current){position=pos,pointerId=id};
                var hits=new List<RaycastResult>();
                EventSystem.current.RaycastAll(evt,hits);
                Hud.DismissHelpersOutside(hits.Count>0?hits[0].gameObject:null);
                if(hits.Exists(h=>h.gameObject.GetComponentInParent<UnityEngine.UI.Button>()!=null))return;
            }
            Vector2 ball=Camera.WorldToScreenPoint(LaunchPosition);if(Vector2.Distance(pos,ball)>Mathf.Max(32,48*Camera.pixelWidth/600f))return;
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(null);
            keyboardAim=false;
            pull.Begin(pos,id,LaunchPosition,positionOnly:Busy);
            Hud.SetPower(0);
            Hud.Refresh();
        }
        public void UpdatePull(Vector2 screen){
            if(!pull.Active)return;
            pull.Update(screen,Camera.pixelWidth,Camera.pixelHeight);
            if(pull.Positioning){
                float left=Camera.WorldToScreenPoint(new Vector3(-LaunchLimit,Launch.y,Launch.z)).x;
                float right=Camera.WorldToScreenPoint(new Vector3(LaunchLimit,Launch.y,Launch.z)).x;
                SetLaunchX(pull.StartX+pull.HorizontalTravel/(right-left)*(LaunchLimit*2));
            }else{
                if(PullPower>0)Aim=LaunchPosition+pull.AimOffset;
                if(readyBall!=null)readyBall.position=LaunchPosition;
            }
            pull.Origin=LaunchPosition;
            Hud.SetPower(PullPower);
            RefreshAimPreview();
        }
        public void BeginPullForVerification(Vector2 pos) { PointerDown(pos, -1); }
        public void CancelPull()
        {
            pull.Reset();
            keyboardAim=false;
            if (readyBall != null) readyBall.position = LaunchPosition; if (Hud != null) { Hud.SetPower(0); Hud.Refresh(); } if (aimGuide != null) RefreshAimPreview();
        }
        public void PointerUp()
        {
            if (!pull.Active) return;
            float power=PullPower;
            Vector3 origin=pull.Origin;
            CancelPull();
            if(power>MinimumShotPower)ShootFrom(Aim,power,origin);
        }
    }
}
