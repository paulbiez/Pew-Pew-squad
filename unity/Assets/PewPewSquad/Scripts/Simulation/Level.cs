// Level data: the gates on the lane and the waves of enemies.
// The MVP has a single test phase (Levels.Test).
namespace PewPewSquad.Simulation
{
    public sealed class GateDef
    {
        public int Multiplier;
        public float CenterX, Y, Width, Amplitude, Speed, Phase;
    }

    // What enters from the top, Time seconds after the wave starts:
    // a formation of Count zombie chicks in Columns (8 fit side by side), a big one
    // in the middle of it when BossHp > 0 (100 is medium, 500 a giant), Crows
    // flying in a loose line, and Aliens side by side across the lane.
    public sealed class SpawnGroup
    {
        public float Time;
        public int Count;
        public int Columns;
        public int BossHp;
        public int Crows;
        public int Aliens;
    }

    public sealed class WaveDef
    {
        public SpawnGroup[] Groups;
    }

    public sealed class LevelDef
    {
        public string Name;
        public GateDef[] Gates;
        public WaveDef[] Waves;
    }

    public static class Levels
    {
        public static LevelDef Test() => new LevelDef
        {
            Name = "Fase de teste",
            Gates = new[]
            {
                new GateDef { Multiplier = 3, CenterX = Config.LaneCenter, Y = 610, Width = 110, Amplitude = 125, Speed = 1.1f, Phase = 0 },
                new GateDef { Multiplier = 2, CenterX = Config.LaneCenter, Y = 430, Width = 130, Amplitude = 110, Speed = 0.8f, Phase = 2.2f },
            },
            Waves = new[]
            {
                // 1: a gentle start, the first crows and a medium one
                new WaveDef { Groups = new[]
                {
                    new SpawnGroup { Time = 0, Count = 12, Columns = 4 },
                    new SpawnGroup { Time = 4, Count = 18, Columns = 6 },
                    new SpawnGroup { Time = 6, Crows = 3 },
                    new SpawnGroup { Time = 10, Count = 18, Columns = 6, BossHp = 100 },
                } },
                // 2: wider formations, two medium ones, more crows
                new WaveDef { Groups = new[]
                {
                    new SpawnGroup { Time = 0, Count = 24, Columns = 8 },
                    new SpawnGroup { Time = 3, Crows = 5 },
                    new SpawnGroup { Time = 6, Count = 20, Columns = 8, BossHp = 100 },
                    new SpawnGroup { Time = 11, Crows = 5 },
                    new SpawnGroup { Time = 14, Count = 24, Columns = 8, BossHp = 100 },
                } },
                // 3: the giant (500), with a medium escort and crows overhead,
                // then three aliens to finish
                new WaveDef { Groups = new[]
                {
                    new SpawnGroup { Time = 0, Count = 32, Columns = 8 },
                    new SpawnGroup { Time = 3, Crows = 6 },
                    new SpawnGroup { Time = 7, Count = 16, Columns = 8, BossHp = 500 },
                    new SpawnGroup { Time = 13, Crows = 6 },
                    new SpawnGroup { Time = 18, Count = 32, Columns = 8, BossHp = 100 },
                    new SpawnGroup { Time = 24, Aliens = 3 },
                } },
            }
        };
    }
}
