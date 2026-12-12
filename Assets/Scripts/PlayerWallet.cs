using UnityEngine;

namespace PinPop
{
    // The session composes this service with a store. Purchase and reward rules
    // can be run against the same service with an in-memory store.
    internal sealed class PlayerWallet
    {
        readonly ISaveStore<EconomySave> store;
        PinPopEconomy economy;

        public PlayerWallet(ISaveStore<EconomySave> store) => this.store = store;

        public int Coins => economy?.Data.coins ?? 0;
        public int Swaps => economy?.Data.swaps ?? 0;
        public int HighestLevel => economy?.Data.highestLevel ?? 0;
        public int SelectedBall => economy?.Data.selectedBall ?? 0;
        public bool OwnsBall(int id) => economy?.Owns(id) ?? false;

        public void Reload()
        {
            economy = new PinPopEconomy(store.Load());
            Save();
        }

        public bool UseSwap() => Commit(economy.UseSwap());
        public bool BuySwap() => Commit(economy.BuySwap());
        public bool BuyBall(int id) => Commit(economy.BuyBall(id));
        public bool EquipBall(int id) => Commit(economy.Equip(id));

        public bool SpendCoins(int amount)
        {
            if (amount < 0 || Coins < amount) return false;
            economy.Data.coins -= amount;
            Save();
            return true;
        }

        public void GrantCoins(int amount)
        {
            economy.Data.coins = (int)System.Math.Clamp((long)Coins + amount, 0, PinPopEconomy.MaxCoins);
            Save();
        }

        public int Complete(int level, int moves, out int basePaid, out int bonusPaid)
        {
            int earned = economy.Complete(level, moves, out basePaid, out bonusPaid);
            Save();
            return earned;
        }

        public int MapStars(int level)
        {
            if (economy == null || level >= HighestLevel) return 0;
            var entry = economy.Data.earnings.Find(result => result.level == level);
            return entry == null ? 1 : Mathf.Clamp(entry.bestMoves + 1, 1, 3);
        }

        bool Commit(bool changed)
        {
            if (changed) Save();
            return changed;
        }

        void Save() => store.Save(economy.Data);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal EconomySave ReviewData => economy.Data;
#endif
    }
}
