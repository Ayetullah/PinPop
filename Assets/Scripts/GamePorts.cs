using System;
using System.Collections.Generic;
using UnityEngine;

namespace PinPop
{
    public interface IPinEvents
    {
        bool TrayOverflow { get; }
        void OnPinCleared(PinTarget pin);
        void OnBandBroken();
    }

    public interface IBowlingContactEvents
    {
        bool ShotRainbow { get; }
        bool ReducedMotion { get; }
        int SelectedBall { get; }
        void PrepareShotColor(int color);
        void IgnoreStandingPins(Collider ball);
        void Impact(Vector3 point, int color, float power);
        void BlockedImpact(PinTarget pin, Vector3 point);
    }

    public interface IMatchTrayState
    {
        bool InMenu { get; }
        bool Paused { get; }
        bool Transitioning { get; }
        bool Finished { get; }
        bool TrayOverflow { get; }
    }

    public interface IMotionPreference
    {
        bool ReducedMotion { get; }
    }

    public interface IPopupPresentation : IMotionPreference
    {
        Rect PopupViewport { get; }
        int Level { get; }
        int Coins { get; }
    }

    public interface IAudioSettings
    {
        bool Muted { get; }
        bool MusicEnabled { get; }
        bool VibrationEnabled { get; }
        void ToggleSound();
        void ToggleMusic();
        void ToggleVibration();
    }

    public interface IRewardedAd
    {
        bool Ready { get; }
        bool PrivacyRequired { get; }
        void SetMuted(bool muted);
        void Load();
        bool Show(Action<bool> completed);
        void PrivacyOptions();
    }

    public interface IRewardContinuation
    {
        bool Muted { get; }
        bool CanWatchForMoves { get; }
        int AttemptId { get; }
        Camera UICamera { get; }
        bool ClaimVideoMoves(int attempt);
        void RefreshRecovery();
        void ShowRecoveryMessage(string message);
    }

    public interface IAdventureBoard : IMatchTrayState
    {
        int Level { get; }
        bool Busy { get; }
        bool IsPulling { get; }
        IReadOnlyList<PinTarget> StandingPins { get; }
        PinPopMatchTray MatchTray { get; }
        void ChangeReadyColor(int color);
        void ShowRainbowReady();
        void AddBoosterMoves();
    }

    public interface IAdventureWallet
    {
        int HighestLevel { get; }
        bool SpendCoins(int amount);
        void GrantCoins(int amount);
    }

    public interface ITrayPresentation : IMatchTrayState, IMotionPreference
    {
        Camera Camera { get; }
        PinPopMatchTray MatchTray { get; }
    }

    internal interface IHudBoard : ITrayPresentation, IPopupPresentation
    {
        IReadOnlyList<int> Queue { get; }
        int Moves { get; }
        int QueuePreviewMoves { get; }
        bool Busy { get; }
        bool IsPulling { get; }
        float PullPower { get; }
        void CancelPull();
        void RefreshLanguage();
        void SetModalBlur(float value);
    }

    internal interface IHudPurchases
    {
        int SelectedBall { get; }
        int SwapCredits { get; }
        bool OwnsBall(int id);
        bool BuyBall(int id);
        bool EquipBall(int id);
        bool BuySwap();
        bool Swap();
    }

    internal interface IHudAdventure
    {
        int HighestLevel { get; }
        int LastChest { get; }
        int LastChestCoins { get; }
        bool LinkedTrioIntroduced { get; }
        bool HelpersReady { get; }
        int BoosterStock(int id);
        void ShowMap();
        void ShowBooster(int id);
    }

    internal interface IHudResult
    {
        int BonusMoves { get; }
        int LastReward { get; }
        int CoinsBeforeVictory { get; }
        int AttemptId { get; }
        bool Won { get; }
    }

    internal interface IHudRewardedVideo
    {
        bool CanWatchForMoves { get; }
        bool VideoRescueUsed { get; }
        bool RewardedVideoBusy { get; }
        bool RewardedPrivacyRequired { get; }
        void ShowRewardedPrivacy();
        void WatchRewardedVideo();
    }

    // Only the composition root and HUD initialization need all of these ports.
    internal interface IHudSession : IHudBoard, IHudPurchases, IHudAdventure, IHudResult, IHudRewardedVideo, IAudioSettings { }

    internal interface ISessionTransitionState
    {
        bool Transitioning { get; }
        bool Finished { get; }
    }

    internal interface IFestivalNavigationSession : IMotionPreference, ISessionTransitionState
    {
        bool TrayOverflow { get; }
        void CancelPull();
    }

    internal interface IHudNavigationSession : ILevelTravelSession, IFestivalNavigationSession
    {
        bool Won { get; }
        bool RewardedVideoBusy { get; }
        void LoadLevel(int level);
    }

    internal interface IAudioPlaybackState
    {
        bool Muted { get; }
        bool MusicEnabled { get; }
        bool Initialized { get; }
        bool Paused { get; }
        bool RewardedVideoBusy { get; }
    }
}
