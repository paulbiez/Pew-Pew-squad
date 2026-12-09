// Headless tests of the game rules (GameSimulation has no Unity dependency).
// Run from unity/ in PowerShell: .\build.ps1 test
using System;
using System.Linq;
using PewPewSquad.Simulation;
using NUnit.Framework;

namespace PewPewSquad.Tests
{
    public sealed class SimulationTests
    {
        private const float Dt = 1f / 60f;

        // A level with the given gates and one wave whose only group arrives much later,
        // so nothing else happens while a test sets things up by hand
        private static LevelDef Quiet(params GateDef[] gates) => new LevelDef
        {
            Name = "test",
            Gates = gates,
            Waves = new[] { new WaveDef { Groups = new[] { new SpawnGroup { Time = 9999, Count = 1, Columns = 1 } } } }
        };

        private static GameSimulation Manual(LevelDef level)
        {
            var sim = new GameSimulation(level) { AutoFire = false };
            return sim;
        }

        [Test]
        public void GateMultipliesABoltOnceAndClonesDontRetrigger()
        {
            var gate = new GateDef { Multiplier = 3, CenterX = Config.LaneCenter, Y = 400, Width = 200, Amplitude = 0, Speed = 0 };
            var sim = Manual(Quiet(gate));
            sim.SpawnBolt(Config.LaneCenter, 440, 0);

            for (int i = 0; i < 60; i++) sim.Step(Dt); // 1 s: well past the gate

            Assert.AreEqual(3, sim.Bolts.Count, "x3 gate: the bolt plus 2 clones");
            Assert.IsTrue(sim.Bolts.All(c => (c.PassedGates & 1) != 0), "clones inherit the gate flag");
        }

        [Test]
        public void TwoGatesMultiplyInChain()
        {
            var g3 = new GateDef { Multiplier = 3, CenterX = Config.LaneCenter, Y = 600, Width = 300, Amplitude = 0 };
            var g2 = new GateDef { Multiplier = 2, CenterX = Config.LaneCenter, Y = 400, Width = 300, Amplitude = 0 };
            var sim = Manual(Quiet(g3, g2));
            sim.SpawnBolt(Config.LaneCenter, 640, 0);

            for (int i = 0; i < 90; i++) sim.Step(Dt);

            Assert.AreEqual(6, sim.Bolts.Count, "x3 then x2");
        }

        [Test]
        public void BoltMissingTheGateIsNotMultiplied()
        {
            var gate = new GateDef { Multiplier = 3, CenterX = Config.LaneLeft + 30, Y = 400, Width = 40, Amplitude = 0 };
            var sim = Manual(Quiet(gate));
            sim.SpawnBolt(Config.LaneRight - 20, 440, 0);

            for (int i = 0; i < 60; i++) sim.Step(Dt);

            Assert.AreEqual(1, sim.Bolts.Count);
        }

        [Test]
        public void GatesOscillate()
        {
            var gate = new GateDef { Multiplier = 2, CenterX = 270, Y = 400, Width = 80, Amplitude = 60, Speed = 1 };
            var sim = Manual(Quiet(gate));
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < 60 * 7; i++)
            {
                sim.Step(Dt);
                min = Math.Min(min, sim.Gates[0].X);
                max = Math.Max(max, sim.Gates[0].X);
            }
            Assert.AreEqual(210, min, 1);
            Assert.AreEqual(330, max, 1);
        }

        [Test]
        public void BoltAndEnemyDestroyEachOtherAndGiveACoin()
        {
            var sim = Manual(Quiet());
            sim.SpawnEnemy(Config.LaneCenter, 300);
            sim.SpawnBolt(Config.LaneCenter, 340, 0);

            for (int i = 0; i < 30; i++) sim.Step(Dt);

            Assert.AreEqual(0, sim.Bolts.Count);
            Assert.AreEqual(0, sim.Enemies.Count);
            Assert.AreEqual(Config.CoinsPerKill, sim.Coins);
            Assert.AreEqual(1, sim.Kills);
        }

        [Test]
        public void BossLosesOneHpPerBoltAndDiesAtZero()
        {
            var sim = Manual(Quiet());
            var boss = sim.SpawnBoss(Config.LaneCenter, 200, 3);
            sim.SpawnBolt(Config.LaneCenter, 300, 0);
            for (int i = 0; i < 30; i++) sim.Step(Dt);
            Assert.AreEqual(2, boss.Hp);
            Assert.AreEqual(1, sim.Bosses.Count);

            for (int k = 0; k < 2; k++)
            {
                sim.SpawnBolt(Config.LaneCenter, boss.Y + 80, 0);
                for (int i = 0; i < 30; i++) sim.Step(Dt);
            }

            Assert.AreEqual(0, sim.Bosses.Count, "removed at 0 HP");
            Assert.AreEqual(Config.BossCoins(3), sim.Coins);
        }

        [Test]
        public void EnemyReachingTheDefenseLineEndsTheGame()
        {
            var sim = Manual(Quiet());
            sim.SpawnEnemy(Config.LaneCenter, Config.DefenseLineY - 40);
            for (int i = 0; i < 120 && sim.State != GameState.Lost; i++) sim.Step(Dt);
            Assert.AreEqual(GameState.Lost, sim.State);

            sim.Restart();
            Assert.AreEqual(GameState.Playing, sim.State);
            Assert.AreEqual(0, sim.Enemies.Count);
            Assert.AreEqual(0, sim.Coins);
        }

        [Test]
        public void BoltsLeavingTheTopAreRemoved()
        {
            var sim = Manual(Quiet());
            sim.SpawnBolt(Config.LaneCenter, 30, 0);
            for (int i = 0; i < 30; i++) sim.Step(Dt);
            Assert.AreEqual(0, sim.Bolts.Count);
        }

        [Test]
        public void SwarmSpreadsOutInsteadOfStacking()
        {
            var sim = Manual(Quiet());
            for (int i = 0; i < 40; i++) sim.SpawnEnemy(Config.LaneCenter, 100);
            for (int i = 0; i < 60; i++) sim.Step(Dt);

            float spread = sim.Enemies.Max(e => e.X) - sim.Enemies.Min(e => e.X);
            Assert.Greater(spread, 40, "40 units dropped on one spot spread out");
            Assert.IsTrue(sim.Enemies.All(e => e.X >= Config.LaneLeft && e.X <= Config.LaneRight), "stay inside the rails");
        }

        [Test]
        public void LagSpikeIsClamped()
        {
            var sim = Manual(Quiet());
            var e = sim.SpawnEnemy(Config.LaneCenter, 100);
            sim.Step(5f); // a 5 s hitch
            Assert.AreEqual(100 + Config.EnemySpeed * Config.MaxStep, e.Y, 0.5f);
        }

        [Test]
        public void HeroStaysBetweenTheRails()
        {
            var sim = Manual(Quiet());
            sim.SetTarget(-500);
            for (int i = 0; i < 120; i++) sim.Step(Dt);
            Assert.GreaterOrEqual(sim.HeroX, Config.LaneLeft);
            sim.SetTarget(5000);
            for (int i = 0; i < 120; i++) sim.Step(Dt);
            Assert.LessOrEqual(sim.HeroX, Config.LaneRight);
        }

        [Test]
        public void BoltCountIsCapped()
        {
            var gate = new GateDef { Multiplier = 50, CenterX = Config.LaneCenter, Y = 700, Width = 300, Amplitude = 0 };
            var sim = new GameSimulation(Quiet(gate));
            for (int i = 0; i < 60 * 10; i++)
            {
                sim.Step(Dt);
                Assert.LessOrEqual(sim.Bolts.Count, Config.MaxBolts);
            }
        }

        [Test]
        public void HighBoltDownsACrow()
        {
            var sim = Manual(Quiet());
            sim.SpawnCrow(Config.LaneCenter, 300);
            sim.SpawnHighBolt(Config.LaneCenter, 400);
            for (int i = 0; i < 30; i++) sim.Step(Dt);
            Assert.AreEqual(0, sim.Crows.Count);
            Assert.AreEqual(0, sim.HighBolts.Count);
            Assert.AreEqual(Config.CoinsPerCrow, sim.Coins);
        }

        [Test]
        public void BlueBoltsFlyUnderCrowsAndRedOnesOverWalkers()
        {
            var sim = Manual(Quiet());
            var crow = sim.SpawnCrow(Config.LaneCenter - 60, 300);
            var walker = sim.SpawnEnemy(Config.LaneCenter + 60, 300);
            sim.SpawnBolt(crow.X, 340, 0);
            sim.SpawnHighBolt(walker.X, 340);
            for (int i = 0; i < 20; i++) sim.Step(Dt);
            Assert.AreEqual(1, sim.Crows.Count, "blue can't reach a crow");
            Assert.AreEqual(1, sim.Enemies.Count, "red flies over the walkers");
            Assert.AreEqual(0, sim.Coins);
        }

        [Test]
        public void HighBoltsAreNotMultipliedByGates()
        {
            var gate = new GateDef { Multiplier = 3, CenterX = Config.LaneCenter, Y = 400, Width = 300, Amplitude = 0 };
            var sim = Manual(Quiet(gate));
            sim.SpawnHighBolt(Config.LaneCenter, 440);
            for (int i = 0; i < 20; i++) sim.Step(Dt);
            Assert.AreEqual(1, sim.HighBolts.Count);
        }

        [Test]
        public void HoldingTheButtonFiresRedBoltsInsteadOfBlue()
        {
            var sim = new GameSimulation(Quiet()) { HighFire = true };
            for (int i = 0; i < 30; i++) sim.Step(Dt);
            Assert.Greater(sim.HighBolts.Count, 0);
            Assert.AreEqual(0, sim.Bolts.Count);

            sim.HighFire = false;
            for (int i = 0; i < 30; i++) sim.Step(Dt);
            Assert.Greater(sim.Bolts.Count, 0);
        }

        [Test]
        public void CrowReachingTheDefenseLineEndsTheGame()
        {
            var sim = Manual(Quiet());
            sim.SpawnCrow(Config.LaneCenter, Config.DefenseLineY - 40);
            for (int i = 0; i < 120 && sim.State != GameState.Lost; i++) sim.Step(Dt);
            Assert.AreEqual(GameState.Lost, sim.State);
        }

        [Test]
        public void BigOnesGrowWithTheirHp()
        {
            // The big ones are the walker's zombie scaled by Radius / EnemyRadius
            float medium = Config.BossRadius(100), giant = Config.BossRadius(500);
            Assert.Greater(medium, Config.EnemyRadius * 1.6f, "100 HP is clearly bigger than a walker");
            Assert.Greater(giant, medium * 1.8f, "500 HP is a giant next to the 100");
            Assert.Greater(giant * 2, (Config.LaneRight - Config.LaneLeft) * 0.4f, "the giant's body takes a good part of the lane");
            Assert.Less(Config.BossSpeed(500), Config.BossSpeed(100), "and walks slower");
        }

        [Test]
        public void AlienIs40PercentBiggerAndTakes100Hits()
        {
            var sim = Manual(Quiet());
            var alien = sim.SpawnAlien(Config.LaneCenter, 200);
            Assert.IsTrue(alien.Alien);
            Assert.AreEqual(Config.EnemyRadius * 1.4f, alien.Radius, 0.001f);
            Assert.AreEqual(100, alien.Hp);

            for (int k = 0; k < 99; k++)
            {
                alien.Y = 200; // hold it in place
                sim.SpawnBolt(Config.LaneCenter, alien.Y + 60, 0);
                for (int i = 0; i < 12; i++) sim.Step(Dt);
            }
            Assert.AreEqual(1, alien.Hp, "99 hits leave it standing");
            Assert.AreEqual(1, sim.Bosses.Count);

            alien.Y = 200;
            sim.SpawnBolt(Config.LaneCenter, alien.Y + 60, 0);
            for (int i = 0; i < 12; i++) sim.Step(Dt);
            Assert.AreEqual(0, sim.Bosses.Count, "the 100th hit destroys it");
        }

        [Test]
        public void ThreeAliensComeNearTheEnd()
        {
            var last = Levels.Test().Waves[Levels.Test().Waves.Length - 1].Groups;
            Assert.AreEqual(3, last[last.Length - 1].Aliens, "the last group of the last wave");
            int total = 0;
            foreach (var w in Levels.Test().Waves) foreach (var g in w.Groups) total += g.Aliens;
            Assert.AreEqual(3, total);
        }

        [Test]
        public void BigOneShovesWalkersAside()
        {
            var sim = Manual(Quiet());
            var boss = sim.SpawnBoss(Config.LaneCenter, 300, 500);
            var e = sim.SpawnEnemy(Config.LaneCenter + 5, 300);
            for (int i = 0; i < 60; i++) sim.Step(Dt);
            float d = (float)Math.Sqrt((e.X - boss.X) * (e.X - boss.X) + (e.Y - boss.Y) * (e.Y - boss.Y));
            Assert.Greater(d, boss.Radius * 0.8f);
        }

        // ---------- The test phase itself ----------

        // A player who shoots red at the lowest crow once it gets close, and otherwise
        // keeps the staff under the walker closest to the defense line
        private static void Bot(GameSimulation sim)
        {
            Unit crow = null;
            foreach (var c in sim.Crows)
                if (c.Y > 150 && (crow == null || c.Y > crow.Y)) crow = c;
            sim.HighFire = crow != null;
            float bestY = float.MinValue, x = Config.LaneCenter;
            if (crow != null) x = crow.X;
            else
                foreach (var e in sim.Enemies.Concat(sim.Bosses))
                    if (e.Y + e.Radius > bestY) { bestY = e.Y + e.Radius; x = e.X; }
            sim.SetTarget(x - Config.MuzzleOffsetX);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void TestPhaseCanBeWon(int seed)
        {
            var sim = new GameSimulation(Levels.Test(), seed);
            int maxWave = 1;
            for (int i = 0; i < 60 * 240 && sim.State != GameState.Won && sim.State != GameState.Lost; i++)
            {
                Bot(sim);
                sim.Step(Dt);
                maxWave = Math.Max(maxWave, sim.Wave);
            }
            Assert.AreEqual(GameState.Won, sim.State, $"bot reached wave {maxWave}, t={sim.Time:0}s");
            Assert.AreEqual(sim.WaveCount, sim.Wave);
            Assert.Greater(sim.Coins, Config.BossCoins(500), "kills and the big ones paid coins");
        }

        [Test]
        public void StandingStillInACornerLoses()
        {
            var sim = new GameSimulation(Levels.Test(), 1);
            sim.SetTarget(Config.LaneLeft);
            for (int i = 0; i < 60 * 240 && sim.State != GameState.Won && sim.State != GameState.Lost; i++)
                sim.Step(Dt);
            Assert.AreEqual(GameState.Lost, sim.State, "the phase must need the player");
        }

        [Test]
        public void SameSeedPlaysTheSameGame()
        {
            var a = new GameSimulation(Levels.Test(), 7);
            var b = new GameSimulation(Levels.Test(), 7);
            for (int i = 0; i < 60 * 20; i++)
            {
                Bot(a); Bot(b);
                a.Step(Dt); b.Step(Dt);
            }
            Assert.AreEqual(a.Coins, b.Coins);
            Assert.AreEqual(a.Bolts.Count, b.Bolts.Count);
            Assert.AreEqual(a.Enemies.Count, b.Enemies.Count);
        }
    }
}
