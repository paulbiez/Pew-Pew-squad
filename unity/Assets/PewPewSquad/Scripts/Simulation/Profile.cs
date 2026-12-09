// What the player keeps between runs: coins, what they bought, what they wear
// and the progress of the missions. Plain C# with no Unity dependency, so the
// rules (buying, equipping, paying missions once) run in tests. The front end
// saves it with JsonUtility (Game/ProfileStore).
using System;
using System.Collections.Generic;

namespace PewPewSquad.Simulation
{
    public enum ItemKind { Chick, Laser }

    // Something to buy in the shop. Color is the tint (chick) or the glow (laser), as 0xRRGGBB.
    public sealed class Item
    {
        public string Id;
        public string Name;
        public ItemKind Kind;
        public int Price;
        public int Color;
    }

    public enum Stat { ZombieKills, CrowKills, Wins }

    public sealed class Mission
    {
        public string Id;
        public string Title;
        public Stat Stat;
        public int Goal;
        public int Reward;
    }

    public static class Catalog
    {
        public const string DefaultChick = "chick-yellow";
        public const string DefaultLaser = "laser-blue";

        // Free items cost 0 and are owned from the start
        public static readonly Item[] Items =
        {
            new Item { Id = "chick-yellow", Name = "Amarelo", Kind = ItemKind.Chick, Price = 0, Color = 0xffffff },
            new Item { Id = "chick-orange", Name = "Laranja", Kind = ItemKind.Chick, Price = 40, Color = 0xff9a3a },
            new Item { Id = "chick-lime", Name = "Limão", Kind = ItemKind.Chick, Price = 40, Color = 0xc8ff5a },
            new Item { Id = "chick-ice", Name = "Gelo", Kind = ItemKind.Chick, Price = 60, Color = 0xcfe8ff },
            new Item { Id = "laser-blue", Name = "Azul", Kind = ItemKind.Laser, Price = 0, Color = 0x3fa9ff },
            new Item { Id = "laser-green", Name = "Verde", Kind = ItemKind.Laser, Price = 60, Color = 0x4cff6a },
            new Item { Id = "laser-purple", Name = "Roxo", Kind = ItemKind.Laser, Price = 60, Color = 0xb07cff },
        };

        public static readonly Mission[] Missions =
        {
            new Mission { Id = "zombies-50", Title = "Derrote 50 zumbis", Stat = Stat.ZombieKills, Goal = 50, Reward = 60 },
            new Mission { Id = "crows-10", Title = "Atire em 10 corvos", Stat = Stat.CrowKills, Goal = 10, Reward = 50 },
            new Mission { Id = "win-1", Title = "Conclua a fase", Stat = Stat.Wins, Goal = 1, Reward = 100 },
        };

        public static Item Find(string id)
        {
            foreach (var it in Items) if (it.Id == id) return it;
            return null;
        }
    }

    [Serializable]
    public sealed class Profile
    {
        public int Coins;
        public List<string> Owned = new List<string>();
        public List<string> Claimed = new List<string>(); // missions already paid
        public string Chick = Catalog.DefaultChick;
        public string Laser = Catalog.DefaultLaser;
        public int ZombieKills, CrowKills, Wins;

        public bool IsOwned(Item item) => item.Price == 0 || Owned.Contains(item.Id);

        // Buys an item if it is not owned yet and the coins are enough
        public bool Buy(string id)
        {
            var item = Catalog.Find(id);
            if (item == null || IsOwned(item) || Coins < item.Price) return false;
            Coins -= item.Price;
            Owned.Add(id);
            return true;
        }

        // Wears an owned item: one chick and one laser at a time
        public bool Equip(string id)
        {
            var item = Catalog.Find(id);
            if (item == null || !IsOwned(item)) return false;
            if (item.Kind == ItemKind.Chick) Chick = id;
            else Laser = id;
            return true;
        }

        public int Get(Stat stat)
        {
            switch (stat)
            {
                case Stat.ZombieKills: return ZombieKills;
                case Stat.CrowKills: return CrowKills;
                default: return Wins;
            }
        }

        // Adds to a counter, then pays every mission that has just reached its goal (once)
        public int AddStat(Stat stat, int amount)
        {
            switch (stat)
            {
                case Stat.ZombieKills: ZombieKills += amount; break;
                case Stat.CrowKills: CrowKills += amount; break;
                default: Wins += amount; break;
            }
            int paid = 0;
            foreach (var m in Catalog.Missions)
            {
                if (Claimed.Contains(m.Id) || Get(m.Stat) < m.Goal) continue;
                Claimed.Add(m.Id);
                Coins += m.Reward;
                paid += m.Reward;
            }
            return paid;
        }

        public void AddCoins(int amount) => Coins += Math.Max(0, amount);
    }
}
