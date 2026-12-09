// Tuning constants. Everything is in logical pixels on a 540x960 portrait
// screen, y pointing down, time in seconds.
using System;

namespace PewPewSquad.Simulation
{
    public static class Config
    {
        // ---------- Screen and zones ----------
        public const float Width = 540f;
        public const float Height = 960f;
        public const float LaneLeft = 24f;    // left rail, at the edge of the screen
        public const float LaneRight = 420f;  // right rail (the coin tubes are to its right)
        public const float LaneCenter = (LaneLeft + LaneRight) / 2f;

        // ---------- Hero (the chick at the bottom, seen from behind) ----------
        public const float HeroY = 880f;        // where the hero stands
        public const float DefenseLineY = 830f; // an enemy touching this line ends the game
        public const float HeroEase = 12f;      // lerp speed towards the finger (per second)
        // The bolts leave from the tip of the chick's staff (right of its body)
        public const float MuzzleOffsetX = 22f;
        public const float MuzzleY = HeroY - 32f;
        // The hero may lean over the left rail a bit, so the staff still covers the whole lane
        public const float HeroMinX = LaneLeft + 8f;
        public const float HeroMaxX = LaneRight - MuzzleOffsetX - 8f;

        // ---------- Shooting ----------
        // Blue bolts fly low and straight: they go through the gates and hit what walks.
        public const float FireInterval = 0.12f;
        public const float BoltSpeed = 300f;    // upward speed of a blue bolt
        public const float BoltSpread = 40f;    // max sideways speed at launch
        public const int MaxBolts = 900;        // hard cap so a lucky gate chain can't stall a phone
        // Red bolts fly high (while the button is held): over the gates and the walkers,
        // they only hit what flies.
        public const float HighFireInterval = 0.09f;
        public const float HighBoltSpeed = 480f;
        public const float HighBoltSpread = 14f;

        // ---------- Units ----------
        public const float BoltRadius = 8f;
        public const float HighBoltRadius = 8f;
        // The zombie chicks are drawn as tall as the hero; this is their body on the ground
        public const float EnemyRadius = 22f;
        public const float EnemySpeed = 58f;
        public const float CrowRadius = 13f;
        public const float CrowSpeed = 62f;
        public const float CrowSway = 45f;      // max sideways speed of a crow's zigzag
        public const float CrowSwayRate = 2.2f; // zigzag frequency (radians per second)

        // Big ones are the same zombie, scaled with their HP: 100 is about twice a walker,
        // 500 a giant almost as wide as the lane
        public static float BossRadius(int hp) => Math.Min(95f, 30f + hp * 0.1f);
        public static float BossSpeed(int hp) => Math.Max(12f, 28f - hp * 0.026f);

        // The alien: 40% bigger than a zombie chick, 100 hits to destroy, a steady walker.
        // It is a big one (HP bar, shoves the walkers, pays BossCoins) with its own size.
        public const float AlienRadius = EnemyRadius * 1.4f;
        public const int AlienHp = 100;
        public const float AlienSpeed = 20f;

        // ---------- Swarm physics ----------
        public const float SeparationStrength = 0.35f; // fraction of the overlap fixed per step
        public const float MaxPush = 2.5f;             // cap on the push in one step (px)
        public const float BossShove = 4f;             // how hard a big one shoves the small ones aside (px per step)
        public const float SideDamping = 3f;           // how fast sideways speed fades (per second)

        // ---------- Gates ----------
        public const float GateThickness = 14f;
        public const float CloneJitter = 10f;

        // ---------- Rewards ----------
        public const int CoinsPerKill = 1;
        public const int CoinsPerCrow = 3;
        public static int BossCoins(int hp) => Math.Max(10, hp / 5);

        // ---------- Time ----------
        public const float MaxStep = 1f / 30f;  // ~33 ms: a hitch can't teleport units
        public const float WaveBreak = 2.5f;    // pause between waves
    }
}
