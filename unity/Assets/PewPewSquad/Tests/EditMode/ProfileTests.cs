// Headless tests of the player's profile: shop, equipping and missions.
// Run from unity/ in PowerShell: .\build.ps1 test
using System.Collections.Generic;
using PewPewSquad.Simulation;
using NUnit.Framework;

namespace PewPewSquad.Tests
{
    public sealed class ProfileTests
    {
        [Test]
        public void FreeItemsAreOwnedFromTheStart()
        {
            var p = new Profile();
            Assert.IsTrue(p.IsOwned(Catalog.Find(Catalog.DefaultChick)));
            Assert.IsTrue(p.IsOwned(Catalog.Find(Catalog.DefaultLaser)));
            Assert.IsFalse(p.IsOwned(Catalog.Find("laser-green")));
        }

        [Test]
        public void BuyingNeedsTheCoinsAndOnlyHappensOnce()
        {
            var p = new Profile { Coins = 50 };
            Assert.IsFalse(p.Buy("laser-green"), "60 coins cost, only 50 in the wallet");
            Assert.AreEqual(50, p.Coins);

            p.Coins = 100;
            Assert.IsTrue(p.Buy("laser-green"));
            Assert.AreEqual(40, p.Coins);
            Assert.IsFalse(p.Buy("laser-green"), "already owned: not charged again");
            Assert.AreEqual(40, p.Coins);
        }

        [Test]
        public void EquipOnlyWorksForOwnedItems()
        {
            var p = new Profile { Coins = 100 };
            Assert.IsFalse(p.Equip("laser-green"), "not bought yet");
            Assert.AreEqual(Catalog.DefaultLaser, p.Laser);

            p.Buy("laser-green");
            Assert.IsTrue(p.Equip("laser-green"));
            Assert.AreEqual("laser-green", p.Laser);
            Assert.AreEqual(Catalog.DefaultChick, p.Chick, "equipping a laser leaves the chick alone");
        }

        [Test]
        public void UnknownItemsAreRefused()
        {
            var p = new Profile { Coins = 1000 };
            Assert.IsFalse(p.Buy("nope"));
            Assert.IsFalse(p.Equip("nope"));
        }

        [Test]
        public void MissionPaysOnceWhenItsGoalIsReached()
        {
            var p = new Profile();
            Assert.AreEqual(0, p.AddStat(Stat.ZombieKills, 49));
            Assert.AreEqual(0, p.Coins);

            Assert.AreEqual(60, p.AddStat(Stat.ZombieKills, 1), "50th zombie pays the mission");
            Assert.AreEqual(60, p.Coins);

            Assert.AreEqual(0, p.AddStat(Stat.ZombieKills, 100), "already paid: not paid again");
            Assert.AreEqual(60, p.Coins);
        }

        [Test]
        public void MissionsCountTheirOwnStatOnly()
        {
            var p = new Profile();
            p.AddStat(Stat.CrowKills, 9);
            Assert.IsFalse(p.Claimed.Contains("crows-10"));
            p.AddStat(Stat.CrowKills, 1);
            Assert.IsTrue(p.Claimed.Contains("crows-10"));
            Assert.IsFalse(p.Claimed.Contains("zombies-50"));
        }

        [Test]
        public void WinningTheLevelPaysItsMission()
        {
            var p = new Profile();
            Assert.AreEqual(100, p.AddStat(Stat.Wins, 1));
            Assert.AreEqual(100, p.Coins);
        }

        [Test]
        public void ItemIdsAndMissionIdsAreUnique()
        {
            var ids = new HashSet<string>();
            foreach (var it in Catalog.Items) Assert.IsTrue(ids.Add(it.Id), "duplicate item " + it.Id);
            var mids = new HashSet<string>();
            foreach (var m in Catalog.Missions) Assert.IsTrue(mids.Add(m.Id), "duplicate mission " + m.Id);
        }
    }
}
