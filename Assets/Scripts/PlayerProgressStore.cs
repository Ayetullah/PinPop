using System;
using UnityEngine;

namespace PinPop
{
    public interface ISaveStore<T>
    {
        T Load();
        void Save(T data);
    }

    internal sealed class PlayerEconomyStore : ISaveStore<EconomySave>
    {
        public EconomySave Load()
        {
            EconomySave data = null;
            if (PlayerPrefs.HasKey(PinPopEconomy.SaveKey))
            {
                try { data = JsonUtility.FromJson<EconomySave>(PlayerPrefs.GetString(PinPopEconomy.SaveKey)); }
                catch (ArgumentException) { }
            }

            int legacyLevel = Mathf.Max(0, PlayerPrefs.GetInt("Level", 0));
            if (data == null || data.version != 2)
            {
                data = new EconomySave
                {
                    coins = PlayerPrefs.GetInt("Coins", 0),
                    swaps = PlayerPrefs.GetInt("SwapCredits", 3),
                    legacyRewardedBefore = legacyLevel
                };
            }

            data.highestLevel = Mathf.Max(data.highestLevel, legacyLevel);
            return data;
        }

        public void Save(EconomySave data)
        {
            PlayerPrefs.SetString(PinPopEconomy.SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.SetInt("Coins", data.coins);
            PlayerPrefs.SetInt("SwapCredits", data.swaps);
            PlayerPrefs.Save();
        }
    }

    internal sealed class PlayerAdventureStore : ISaveStore<AdventureSave>
    {
        public AdventureSave Load()
        {
            try { return JsonUtility.FromJson<AdventureSave>(PlayerPrefs.GetString(PinPopAdventure.SaveKey, "")); }
            catch (ArgumentException) { return null; }
        }

        public void Save(AdventureSave data)
        {
            PlayerPrefs.SetString(PinPopAdventure.SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }
    }
}
