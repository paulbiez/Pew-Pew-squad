// The Unity front end: camera, input, drawing and HUD. All the rules live in
// Simulation/GameSimulation; this only feeds it the finger and the high-shot
// button, and draws its lists.
//
// Coordinates: the simulation uses logical pixels on a 540x960 screen with y
// down; the world is the same with y flipped (world = (x, -y)), and the
// orthographic camera fits the 9:16 area inside any screen.
using System.Collections.Generic;
using PewPewSquad.Simulation;
using UnityEngine;

namespace PewPewSquad.Game
{
    [RequireComponent(typeof(Camera))]
    public sealed class GameView : MonoBehaviour
    {
        // ---------- Sorting orders (back to front) ----------
        private const int OrderBackground = 0, OrderLane = 1, OrderRails = 2, OrderSides = 3, OrderGates = 5,
            OrderShadows = 6, OrderEnemies = 10, OrderBolts = 11, OrderBoss = 12, OrderCrows = 13, OrderHighBolts = 14,
            OrderHero = 15, OrderFx = 20, OrderButton = 25;

        private static readonly Color Gold = Shapes.Hex(0xffd23f);

        private Camera cam;
        private GameSimulation sim;
        private SfxSynth sfx;
        private bool paused;

        // The app: the hub, the shop, the hero, the missions, or a run (Playing)
        private AppPage page = AppPage.Hub;
        private Profile profile;
        private MenuScreens menus;
        private bool runCredited;   // the coins of this run are in the profile already
        private Transform world;    // everything of a run; switched off in the menus
        private Color heroTint = Color.white;
        private Sprite laserSprite;

        private Sprite chickHero;
        private Sprite[] zombieWalk; // the walk cycle, cut from the 4x4 sheet
        private SpritePool shadows, bolts, highBolts, enemies, crows, bosses, bars, gates, fx, tubes;
        private SpriteRenderer hero, heroShadow, muzzle, defenseLine, button, buttonRing, buttonIcon;
        private readonly HashSet<int> buttonFingers = new HashSet<int>(); // touches that started on the button
        private bool mouseOnButton;

        private readonly List<Particle> particles = new List<Particle>();
        private float displayedCoins;
        private float bannerTimer;
        private string bannerText = "";

        private struct Particle
        {
            public float X, Y, VX, VY, Life, MaxLife, Size;
            public Color Color;
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Input.multiTouchEnabled = true; // one finger drags, another can hold the high-shot button

            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Shapes.Hex(0x1b2238);
            cam.transform.position = new Vector3(Config.Width / 2, -Config.Height / 2, -10);

            Shapes.Build();
            chickHero = LoadSprite("Sprites/chick/chick-back");
            zombieWalk = LoadSheet("Sprites/zombie/zombie-walk", 4, 4);

            var worldGo = new GameObject("world");
            worldGo.transform.SetParent(transform, false);
            world = worldGo.transform;

            BuildStatic();
            shadows = new SpritePool("shadow", OrderShadows, world);
            enemies = new SpritePool("enemy", OrderEnemies, world);
            bolts = new SpritePool("bolt", OrderBolts, world);
            highBolts = new SpritePool("high-bolt", OrderHighBolts, world);
            crows = new SpritePool("crow", OrderCrows, world);
            bosses = new SpritePool("boss", OrderBoss, world);
            bars = new SpritePool("bar", OrderBoss + 1, world);
            gates = new SpritePool("gate", OrderGates, world);
            tubes = new SpritePool("tube", OrderSides, world);
            fx = new SpritePool("fx", OrderFx, world);
            heroShadow = MakeRenderer("hero-shadow", OrderShadows);
            hero = MakeRenderer("hero", OrderHero);
            muzzle = MakeRenderer("muzzle", OrderHero + 1);
            button = MakeRenderer("high-shot-button", OrderButton);
            buttonRing = MakeRenderer("high-shot-ring", OrderButton + 1);
            buttonIcon = MakeRenderer("high-shot-icon", OrderButton + 2);

            sfx = new SfxSynth(gameObject);
            profile = ProfileStore.Load();
            var poster = Resources.Load<Texture2D>("Sprites/poster/poster");
            if (poster == null) Debug.LogWarning("[PewPewSquad] missing Sprites/poster/poster: run node unity/Tools/sync-assets.mjs");
            menus = new MenuScreens(chickHero, poster);
            page = AppPage.Hub;
        }

        // A new run: the wave 1 of the level, with the chick and laser the player wears
        private void StartRun()
        {
            sim = new GameSimulation(Levels.Test(), System.Environment.TickCount);
            particles.Clear();
            displayedCoins = 0;
            runCredited = false;
            heroTint = Shapes.Hex(Catalog.Find(profile.Chick).Color);
            laserSprite = Shapes.Bolt(Catalog.Find(profile.Laser).Color);
            page = AppPage.Playing;
            ShowBanner("Onda 1");
        }

        // The run's coins go to the wallet once, however the run ends
        private void CreditRun()
        {
            if (runCredited || sim == null) return;
            runCredited = true;
            profile.AddCoins(sim.Coins);
            ProfileStore.Save(profile);
        }

        private void ApplyMenuCommand(Command c)
        {
            switch (c.Kind)
            {
                case CommandKind.Play: StartRun(); break;
                case CommandKind.Go:
                    if (page == AppPage.Playing) CreditRun();
                    page = c.Page;
                    break;
                case CommandKind.Buy:
                    if (profile.Buy(c.Item)) ProfileStore.Save(profile);
                    break;
                case CommandKind.Equip:
                    if (profile.Equip(c.Item)) ProfileStore.Save(profile);
                    break;
            }
        }

        private static Sprite LoadSprite(string path)
        {
            var s = Resources.Load<Sprite>(path);
            if (s == null) Debug.LogWarning($"[PewPewSquad] missing {path}: run node unity/Tools/sync-assets.mjs");
            return s;
        }

        // Cuts a sheet of cols x rows frames, read left to right, top to bottom
        private static Sprite[] LoadSheet(string path, int cols, int rows)
        {
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null)
            {
                Debug.LogWarning($"[PewPewSquad] missing {path}: run node unity/Tools/sync-assets.mjs");
                return null;
            }
            float w = tex.width / (float)cols, h = tex.height / (float)rows;
            var frames = new Sprite[cols * rows];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(tex, new Rect(i % cols * w, tex.height - (i / cols + 1) * h, w, h), new Vector2(0.5f, 0.5f), 100f);
            return frames;
        }

        private SpriteRenderer MakeRenderer(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            return sr;
        }

        // Things that never move: background, lane, rails, defense line
        private void BuildStatic()
        {
            float laneW = Config.LaneRight - Config.LaneLeft;
            // Background covers more than 9:16 so taller phones see no edge
            SpritePool.Place(MakeRenderer("background", OrderBackground), Shapes.White,
                Config.Width / 2, Config.Height / 2, Config.Width * 3, Config.Height * 2, Shapes.Hex(0x1b2238));
            SpritePool.Place(MakeRenderer("lane", OrderLane), Shapes.LaneGradient,
                Config.LaneCenter, Config.Height / 2, laneW, Config.Height * 1.6f, Color.white);
            // Faint stripes across the lane for a sense of depth
            for (int i = 0; i < 12; i++)
            {
                float y = 40 + i * 80;
                SpritePool.Place(MakeRenderer("stripe", OrderLane), Shapes.White,
                    Config.LaneCenter, y, laneW, 2, Shapes.WithAlpha(Color.white, 0.06f));
            }
            // Stone/metal rails with a highlight
            foreach (float x in new[] { Config.LaneLeft - 7, Config.LaneRight + 7 })
            {
                SpritePool.Place(MakeRenderer("rail", OrderRails), Shapes.White, x, Config.Height / 2, 14, Config.Height * 1.6f, Shapes.Hex(0x5d6475));
                SpritePool.Place(MakeRenderer("rail-light", OrderRails), Shapes.White, x - 3, Config.Height / 2, 3, Config.Height * 1.6f, Shapes.Hex(0x9aa3b5));
                SpritePool.Place(MakeRenderer("rail-dark", OrderRails), Shapes.White, x + 5, Config.Height / 2, 2, Config.Height * 1.6f, Shapes.Hex(0x343947));
            }
            // Defense line just above the hero
            defenseLine = MakeRenderer("defense-line", OrderRails);
            SpritePool.Place(defenseLine, Shapes.White, Config.LaneCenter, Config.DefenseLineY, Config.LaneRight - Config.LaneLeft, 3, Shapes.WithAlpha(Shapes.Hex(0xff4040), 0.5f));
        }

        // Right: three tall glass tubes filling with coins
        private const int TubeCount = 3;
        private const float TubeTop = 170, TubeBottom = 780, TubeWidth = 28;
        private const int CoinsPerTube = 250;
        private static float TubeX(int i) => 448 + i * 34;

        // Bottom-right: hold to fire red bolts high, at the crows
        private const float ButtonX = 480, ButtonY = 872, ButtonRadius = 44;
        private static bool OnButton(Vector2 p) => (p - new Vector2(ButtonX, ButtonY)).sqrMagnitude < (ButtonRadius + 14) * (ButtonRadius + 14);

        // ---------- Frame ----------

        private void Update()
        {
            FitCamera();
            world.gameObject.SetActive(page == AppPage.Playing);
            // The Android back button (or Escape): leave the run, or go back to the hub
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
            if (page != AppPage.Playing) return;

            if (!paused)
            {
                ReadInput();
                sim.Step(Time.deltaTime);
                HandleEvents();
            }
            UpdateParticles(paused ? 0 : Mathf.Min(Time.deltaTime, Config.MaxStep));
            Draw();
        }

        private void Back()
        {
            if (page == AppPage.Playing) CreditRun();
            page = AppPage.Hub;
        }

        private void OnApplicationPause(bool pause)
        {
            paused = pause;
            if (pause && profile != null) ProfileStore.Save(profile);
        }

        private void OnApplicationFocus(bool focus)
        {
            paused = !focus;
            if (!focus && profile != null) ProfileStore.Save(profile);
        }

        // Fits the 540x960 area: full height on wide screens, full width on tall ones
        private void FitCamera()
        {
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            cam.orthographicSize = Mathf.Max(Config.Height / 2, Config.Width / 2 / aspect);
        }

        private Vector2 ToLogical(Vector3 screen)
        {
            var w = cam.ScreenToWorldPoint(screen);
            return new Vector2(w.x, -w.y);
        }

        // Drag anywhere: the hero follows the finger (or mouse, or arrow keys).
        // Holding the bottom-right button (or Space / up arrow) fires red bolts high.
        private void ReadInput()
        {
            bool high = false, dragged = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                var p = ToLogical(t.position);
                if (t.phase == TouchPhase.Began && OnButton(p)) buttonFingers.Add(t.fingerId);
                bool onButton = buttonFingers.Contains(t.fingerId);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    buttonFingers.Remove(t.fingerId);
                    continue;
                }
                if (onButton) high = true;
                else if (!dragged) { sim.SetTarget(p.x); dragged = true; }
            }
            if (Input.touchCount == 0) buttonFingers.Clear();

            if (!dragged && Input.touchCount == 0 && Input.mousePresent)
            {
                var m = ToLogical(Input.mousePosition);
                if (Input.GetMouseButtonDown(0)) mouseOnButton = OnButton(m);
                if (!Input.GetMouseButton(0)) mouseOnButton = false;
                if (mouseOnButton) high = true;
                else if ((Input.GetMouseButton(0) || Input.mousePosition != lastMouse) && !OnButton(m)) sim.SetTarget(m.x);
            }
            lastMouse = Input.mousePosition;

            float k = Input.GetAxisRaw("Horizontal");
            if (k != 0) sim.SetTarget(sim.TargetX + k * 400 * Time.deltaTime);
            high |= Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
            sim.HighFire = high;
        }

        private Vector3 lastMouse;
        private float endTime;

        // Missions count what the player did in the run; a mission that completes says so
        private void CountStat(Stat stat)
        {
            int paid = profile.AddStat(stat, 1);
            if (paid > 0) ShowBanner($"Missão concluída! +{paid}");
        }

        private void HandleEvents()
        {
            foreach (var e in sim.Events)
            {
                switch (e.Kind)
                {
                    case EventKind.Shot: sfx.Play(e.Value == 1 ? "zap" : "shot", 0.1f); break;
                    case EventKind.CrowDown:
                        Burst(e.X, e.Y, 10, Shapes.Hex(0x20232e), 4.5f, 160);
                        Burst(e.X, e.Y, 4, Shapes.Hex(0xff3b30), 3f, 120);
                        sfx.Play("crow");
                        CountStat(Stat.CrowKills);
                        break;
                    case EventKind.Pop:
                        Burst(e.X, e.Y, 5, Shapes.Hex(0xff4a3d), 3.5f, 120);
                        Burst(e.X, e.Y, 2, Shapes.Hex(0xffe14a), 3f, 100);
                        sfx.Play("pop");
                        CountStat(Stat.ZombieKills);
                        break;
                    case EventKind.BossHit:
                        Burst(e.X, e.Y, 1, Gold, 3f, 80);
                        sfx.Play("hit", 0.06f);
                        break;
                    case EventKind.BossDown:
                        // A bigger burst for a bigger one (Value = coins, which grow with HP)
                        Burst(e.X, e.Y, 30 + e.Value, Gold, 6f, 220 + e.Value * 2);
                        Burst(e.X, e.Y, 15 + e.Value / 2, Color.white, 4f, 200 + e.Value * 2);
                        sfx.Play("boss", 0);
                        CountStat(Stat.ZombieKills);
                        ShowBanner($"+{e.Value}");
                        break;
                    case EventKind.GateTriggered: sfx.Play("gate", 0.08f); break;
                    case EventKind.WaveStarted: ShowBanner(e.Value == sim.WaveCount ? "Onda final!" : $"Onda {e.Value}"); break;
                    case EventKind.Won:
                        sfx.Play("win", 0);
                        endTime = Time.unscaledTime;
                        CountStat(Stat.Wins);
                        CreditRun();
                        break;
                    case EventKind.Lost:
                        Burst(e.X, e.Y, 30, Shapes.Hex(0xff4a3d), 5f, 260);
                        sfx.Play("lose", 0);
                        endTime = Time.unscaledTime;
                        CreditRun();
                        break;
                }
            }
        }

        private void ShowBanner(string text)
        {
            bannerText = text;
            bannerTimer = 1.6f;
        }

        // ---------- Particles ----------

        private void Burst(float x, float y, int n, Color color, float size, float speed)
        {
            for (int i = 0; i < n && particles.Count < 1500; i++)
            {
                float a = Random.value * Mathf.PI * 2, s = speed * (0.3f + Random.value * 0.7f);
                float life = 0.35f + Random.value * 0.35f;
                particles.Add(new Particle
                {
                    X = x, Y = y, VX = Mathf.Cos(a) * s, VY = Mathf.Sin(a) * s,
                    Life = life, MaxLife = life, Size = size * (0.6f + Random.value * 0.8f), Color = color
                });
            }
        }

        private void UpdateParticles(float dt)
        {
            int w = 0;
            for (int i = 0; i < particles.Count; i++)
            {
                var p = particles[i];
                p.Life -= dt;
                if (p.Life <= 0) continue;
                p.X += p.VX * dt;
                p.Y += p.VY * dt;
                p.VX *= 1 - 3 * dt;
                p.VY = p.VY * (1 - 3 * dt) + 200 * dt;
                particles[w++] = p;
            }
            particles.RemoveRange(w, particles.Count - w);
            bannerTimer -= dt;
            // The coin counter counts up instead of jumping
            displayedCoins = Mathf.MoveTowards(displayedCoins, sim.Coins, Mathf.Max(30, (sim.Coins - displayedCoins) * 6) * Mathf.Max(dt, 0.016f));
        }

        // ---------- Drawing ----------

        // Slight perspective: things further up the lane are a bit smaller
        private static float Depth(float y) => 0.82f + 0.22f * Mathf.Clamp01(y / Config.Height);

        private void Draw()
        {
            shadows.Begin(); bolts.Begin(); highBolts.Begin(); crows.Begin(); enemies.Begin(); bosses.Begin(); bars.Begin(); gates.Begin(); fx.Begin(); tubes.Begin();

            DrawGates();
            DrawTubes();

            // Zombie chicks, as tall as the hero (the walk cycle has its own bounce)
            foreach (var e in sim.Enemies)
            {
                var z = ZombieRect(e);
                SpritePool.Place(shadows.Next(), Shapes.Shadow, e.X + 2, z.yMax - z.height * 0.03f, z.width * 0.6f, z.height * 0.12f, Color.white);
                DrawZombie(enemies.Next(), e, z, Color.white);
            }

            // Blue laser shots: low, a small shadow right under them
            foreach (var c in sim.Bolts)
            {
                float s = Depth(c.Y), h = 32 * s, flip = 1;
                SpritePool.Place(shadows.Next(), Shapes.Shadow, c.X + 2, c.Y + h * 0.45f, h * 0.35f, h * 0.15f, Shapes.WithAlpha(Color.white, 0.6f));
                SpritePool.Place(bolts.Next(), laserSprite, c.X, c.Y, h * 0.45f * flip, h, Color.white);
            }

            // The big ones are the same zombie, scaled up with their HP
            foreach (var b in sim.Bosses)
            {
                var z = ZombieRect(b);
                SpritePool.Place(shadows.Next(), Shapes.Shadow, b.X + 4, z.yMax - z.height * 0.03f, z.width * 0.6f, z.height * 0.12f, Color.white);
                var tint = Color.Lerp(Color.white, new Color(1, 0.5f, 0.5f), b.HitFlash);
                DrawZombie(bosses.Next(), b, z, tint);
                // HP bar over the head (the number is drawn in OnGUI)
                float bw = z.width * 0.6f, frac = (float)b.Hp / b.MaxHp, by = z.yMin - 4;
                SpritePool.Place(bars.Next(), Shapes.White, b.X, by, bw + 4, 10, Shapes.Hex(0x1a1a1a));
                SpritePool.Place(bars.Next(), Shapes.White, b.X - bw / 2 + bw * frac / 2, by, bw * frac, 6, Shapes.Hex(0xe8322e));
            }

            // Crows and red bolts fly high: bigger, with faint shadows far below them
            foreach (var c in sim.Crows)
            {
                float s = Depth(c.Y), w = c.Radius * 5.6f * s, flap = 0.55f + 0.45f * Mathf.Abs(Mathf.Cos(c.Walk));
                SpritePool.Place(shadows.Next(), Shapes.Shadow, c.X + 16, c.Y + 34, w * flap * 0.8f, w * 0.25f, Shapes.WithAlpha(Color.white, 0.45f));
                SpritePool.Place(crows.Next(), Shapes.Crow, c.X, c.Y, w * flap, w * 0.67f, Color.white, c.VX * 0.004f);
            }
            foreach (var c in sim.HighBolts)
            {
                float s = Depth(c.Y), h = 38 * s, flip = 1;
                SpritePool.Place(shadows.Next(), Shapes.Shadow, c.X + 14, c.Y + 34, h * 0.3f, h * 0.12f, Shapes.WithAlpha(Color.white, 0.4f));
                SpritePool.Place(highBolts.Next(), Shapes.BoltRed, c.X, c.Y, h * 0.45f * flip, h, Color.white);
            }

            DrawHero();
            DrawButton();

            foreach (var p in particles)
            {
                float a = p.Life / p.MaxLife;
                SpritePool.Place(fx.Next(), Shapes.Circle, p.X, p.Y, p.Size * (0.5f + a * 0.5f), p.Size * (0.5f + a * 0.5f), Shapes.WithAlpha(p.Color, a));
            }

            defenseLine.color = Shapes.WithAlpha(Shapes.Hex(0xff4040), 0.35f + 0.2f * Mathf.Sin(Time.time * 4));

            shadows.End(); bolts.End(); highBolts.End(); crows.End(); enemies.End(); bosses.End(); bars.End(); gates.End(); fx.End(); tubes.End();
        }

        // The hero and the zombie walkers are this tall (logical px)
        private const float HeroHeight = 100;
        private const int ZombieFrames = 16;

        // Where a zombie is drawn: feet at the bottom of its body circle, as tall as the
        // hero for a walker, and taller in proportion to the radius for a big one
        private Rect ZombieRect(Unit u)
        {
            float s = Depth(u.Y);
            float h = HeroHeight * (u.Radius / Config.EnemyRadius) * s;
            float w = zombieWalk != null ? h * zombieWalk[0].bounds.size.x / zombieWalk[0].bounds.size.y : h * 0.9f;
            float feet = u.Y + u.Radius * s;
            return new Rect(u.X - w / 2, feet - h, w, h);
        }

        private void DrawZombie(SpriteRenderer sr, Unit u, Rect z, Color tint)
        {
            if (zombieWalk == null)
            {
                SpritePool.Place(sr, Shapes.Circle, z.center.x, z.center.y, z.width * 0.5f, z.width * 0.5f, Shapes.Hex(0x8a9a8a) * tint);
                return;
            }
            // Walk advances 10/s for a walker (5/s for a big one); a cycle is two steps of 2π
            int frame = (int)(u.Walk / (4 * Mathf.PI) * ZombieFrames) % ZombieFrames;
            SpritePool.Place(sr, zombieWalk[frame], z.center.x, z.center.y, z.width, z.height, tint);
            // Lower on the screen = nearer: drawn in front of the others of its kind
            var p = sr.transform.position;
            sr.transform.position = new Vector3(p.x, p.y, -u.Y * 0.001f);
        }

        private void DrawGates()
        {
            foreach (var g in sim.Gates)
            {
                var body = Color.Lerp(Shapes.WithAlpha(Shapes.Hex(0x37d3ff), 0.45f), Shapes.WithAlpha(Color.white, 0.85f), g.Glow);
                // Glow halo when triggered
                if (g.Glow > 0)
                    SpritePool.Place(gates.Next(), Shapes.Rounded, g.X, g.Y, g.Width + 24 * g.Glow, 34 + 16 * g.Glow, Shapes.WithAlpha(Shapes.Hex(0x9ef0ff), 0.35f * g.Glow));
                SpritePool.Place(gates.Next(), Shapes.Rounded, g.X, g.Y, g.Width, 34, body);
                // Posts at both ends
                SpritePool.Place(gates.Next(), Shapes.Rounded, g.X - g.Width / 2, g.Y, 10, 44, Shapes.Hex(0x1f8fc7));
                SpritePool.Place(gates.Next(), Shapes.Rounded, g.X + g.Width / 2, g.Y, 10, 44, Shapes.Hex(0x1f8fc7));
            }
        }

        private void DrawTubes()
        {
            float coins = displayedCoins;
            for (int i = 0; i < TubeCount; i++)
            {
                float x = TubeX(i), h = TubeBottom - TubeTop;
                float fill = Mathf.Clamp01((coins - i * CoinsPerTube) / CoinsPerTube);
                SpritePool.Place(tubes.Next(), Shapes.Rounded, x, (TubeTop + TubeBottom) / 2, TubeWidth, h, Shapes.WithAlpha(Shapes.Hex(0xbfe6ff), 0.18f));
                if (fill > 0)
                {
                    float fh = (h - 6) * fill;
                    SpritePool.Place(tubes.Next(), Shapes.White, x, TubeBottom - 3 - fh / 2, TubeWidth - 8, fh, Gold);
                    SpritePool.Place(tubes.Next(), Shapes.Coin, x, TubeBottom - 3 - fh, TubeWidth - 6, 10, Color.white);
                }
                // Glass highlight
                SpritePool.Place(tubes.Next(), Shapes.White, x - TubeWidth / 2 + 6, (TubeTop + TubeBottom) / 2, 3, h - 16, Shapes.WithAlpha(Color.white, 0.35f));
            }
        }

        private void DrawHero()
        {
            float x = sim.HeroX, y = Config.HeroY + sim.Recoil * 4;
            float h = HeroHeight, w = chickHero != null ? h * chickHero.bounds.size.x / chickHero.bounds.size.y : 48;
            float squash = 1 - sim.Recoil * 0.05f;
            SpritePool.Place(heroShadow, Shapes.Shadow, x + 3, Config.HeroY + h * 0.46f, w * 1.3f, 16, Color.white);
            if (chickHero != null) SpritePool.Place(hero, chickHero, x, y, w * (2 - squash), h * squash, heroTint);
            else SpritePool.Place(hero, Shapes.Circle, x, y, 48, 48, Gold);
            // Spark at the tip of the staff, blue or red like the bolts it fires
            muzzle.enabled = sim.Recoil > 0.6f && sim.State == GameState.Playing;
            if (muzzle.enabled)
                SpritePool.Place(muzzle, Shapes.Circle, sim.MuzzleX, Config.MuzzleY + sim.Recoil * 4, 22 * sim.Recoil, 22 * sim.Recoil,
                    Shapes.WithAlpha(Shapes.Hex(sim.HighFire ? 0xff8a7a : 0x9fd4ff), 0.9f));
        }

        private void DrawButton()
        {
            bool held = sim.HighFire && sim.State != GameState.Won && sim.State != GameState.Lost;
            float r = ButtonRadius * (held ? 0.92f : 1f);
            SpritePool.Place(button, Shapes.Circle, ButtonX, ButtonY, r * 2, r * 2,
                held ? Shapes.Hex(0xff5a4a) : Shapes.WithAlpha(Shapes.Hex(0xb3261e), 0.85f));
            SpritePool.Place(buttonRing, Shapes.Ring, ButtonX, ButtonY, r * 2.1f, r * 2.1f, Shapes.WithAlpha(Color.white, held ? 1f : 0.7f));
            // The bolt icon points up and leans: "shoot high"
            SpritePool.Place(buttonIcon, Shapes.BoltRed, ButtonX, ButtonY - 2, r * 0.75f, r * 1.6f, Color.white, 0.25f);
            buttonIcon.color = held ? Color.white : new Color(1, 0.85f, 0.85f);
        }

        // ---------- HUD (immediate-mode GUI, scaled to the screen) ----------

        private GUIStyle label;

        private void OnGUI()
        {
            if (page != AppPage.Playing)
            {
                ApplyMenuCommand(menus.Draw(page, profile));
                return;
            }
            if (label == null)
                label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false };
            float unit = Screen.height / (2 * cam.orthographicSize); // screen px per logical px

            // Gate multipliers
            foreach (var g in sim.Gates) Text(g.X, g.Y, "x" + g.Multiplier, 26, Color.white, unit);

            // Boss HP above each boss
            foreach (var b in sim.Bosses)
            {
                float size = Mathf.Clamp(b.Radius * 0.5f, 22, 40);
                Text(b.X, ZombieRect(b).yMin - 4 - size * 0.8f, b.Hp.ToString(), size, Color.white, unit);
            }

            // Coins counter over the tubes, wave at the top
            Text(TubeX(1), TubeTop - 40, Mathf.RoundToInt(displayedCoins).ToString(), 30, Gold, unit);
            Text(Config.LaneCenter, 34, $"{sim.Level.Name}  ·  Onda {sim.Wave}/{sim.WaveCount}", 22, Color.white, unit);

            if (bannerTimer > 0 && sim.State != GameState.Won && sim.State != GameState.Lost)
            {
                float a = Mathf.Clamp01(bannerTimer * 2);
                Text(Config.LaneCenter, 300, bannerText, 48, Shapes.WithAlpha(Color.white, a), unit);
            }

            if (sim.State == GameState.Won || sim.State == GameState.Lost)
            {
                var full = new Rect(0, 0, Screen.width, Screen.height);
                var old = GUI.color;
                GUI.color = new Color(0, 0, 0, 0.6f);
                GUI.DrawTexture(full, Texture2D.whiteTexture);
                GUI.color = old;
                // A short delay so the tap that was dragging the hero doesn't press a button at once
                if (Time.unscaledTime - endTime >= 1f)
                    ApplyMenuCommand(menus.DrawResult(sim.State == GameState.Won, sim.Coins, sim.Kills));
            }

            if (paused) Text(Config.Width / 2, Config.Height / 2, "Pausado", 48, Color.white, unit);
        }

        // Centred text at a logical position, with a dark outline so it reads on any background
        private void Text(float x, float y, string text, float size, Color color, float unit)
        {
            var sp = cam.WorldToScreenPoint(new Vector3(x, -y, 0));
            float gx = sp.x, gy = Screen.height - sp.y;
            label.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * unit));
            var r = new Rect(gx - 400, gy - 100, 800, 200);
            float o = Mathf.Max(1, 2 * unit);
            label.normal.textColor = new Color(0, 0, 0, color.a * 0.8f);
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), text, label);
            GUI.Label(new Rect(r.x - o, r.y + o, r.width, r.height), text, label);
            label.normal.textColor = color;
            GUI.Label(r, text, label);
        }
    }
}
