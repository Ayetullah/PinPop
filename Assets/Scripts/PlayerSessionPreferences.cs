using UnityEngine;

namespace PinPop
{
    internal interface ISessionPreferences
    {
        bool Muted { get; }
        bool MusicEnabled { get; }
        bool VibrationEnabled { get; }
        int LegacyLevel { get; }
        bool TutorialSeen { get; }
        void Reload();
        void ToggleMusic();
        void ToggleSound();
        void ToggleVibration();
        void RememberLevel(int level);
        void RememberTutorial();
    }

    internal sealed class PlayerSessionPreferences : ISessionPreferences
    {
        const string SoundKey = "Muted";
        const string MusicKey = "PinPop.Music";
        const string VibrationKey = "PinPop.Vibration";
        const string LegacyLevelKey = "Level";

        public bool Muted { get; private set; }
        public bool MusicEnabled { get; private set; } = true;
        public bool VibrationEnabled { get; private set; } = true;
        public int LegacyLevel => PlayerPrefs.GetInt(LegacyLevelKey, 0);
        public bool TutorialSeen => PlayerPrefs.GetInt(PinPopHUD.TutorialSeenKey, 0) == 1;

        public void Reload()
        {
            if (PlayerPrefs.HasKey("ReducedMotion"))
            {
                PlayerPrefs.DeleteKey("ReducedMotion");
                PlayerPrefs.Save();
            }
            Muted = PlayerPrefs.GetInt(SoundKey, 1) == 1;
            MusicEnabled = PlayerPrefs.GetInt(MusicKey, 1) == 1;
            VibrationEnabled = PlayerPrefs.GetInt(VibrationKey, 1) == 1;
        }

        public void ToggleMusic() => SaveValue(MusicKey, (MusicEnabled = !MusicEnabled) ? 1 : 0);
        public void ToggleSound() => SaveValue(SoundKey, (Muted = !Muted) ? 1 : 0);
        public void ToggleVibration() => SaveValue(VibrationKey, (VibrationEnabled = !VibrationEnabled) ? 1 : 0);
        public void RememberLevel(int level) => SaveValue(LegacyLevelKey, Mathf.Max(LegacyLevel, level));
        public void RememberTutorial() => SaveValue(PinPopHUD.TutorialSeenKey, 1);

        static void SaveValue(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }
    }
}
