// The screens around the game (option B: a hub with a tab bar): the hub with the
// big JOGAR button, the shop, the hero (equip what you bought), the missions and
// the result panel. Drawn with IMGUI in the same logical 540x960 area as the game.
// They only report what the player pressed; GameView does it.
using PewPewSquad.Simulation;
using UnityEngine;

namespace PewPewSquad.Game
{
    public enum AppPage { Hub, Shop, Hero, Missions, Playing }

    public enum CommandKind { None, Play, Go, Buy, Equip }

    public struct Command
    {
        public CommandKind Kind;
        public AppPage Page;   // for Go
        public string Item;    // for Buy and Equip
    }

    public sealed class MenuScreens
    {
        private static readonly Color Orange = new Color(1f, 0.48f, 0.18f);
        private static readonly Color Dark = Shapes.Hex(0x1d2433);
        private static readonly Color Panel = new Color(1, 1, 1, 0.94f);
        private static readonly Color Muted = new Color(0.36f, 0.4f, 0.5f);
        private static readonly Color Green = Shapes.Hex(0x2ecc71);
        private static readonly Color Background = Shapes.Hex(0x1b2238);
        private static readonly Color TabBarColor = Shapes.Hex(0x141a2b);

        private static readonly Color PosterBottom = Shapes.Hex(0xf29a3e);

        private readonly Sprite chick;
        private readonly Texture2D poster;
        private GUIStyle title, text, buttonLabel, small;

        public MenuScreens(Sprite chick, Texture2D poster)
        {
            this.chick = chick;
            this.poster = poster;
        }

        // Hub, shop, hero or missions: the tab bar is drawn under each of them
        public Command Draw(AppPage page, Profile p)
        {
            EnsureStyles();
            FillScreen(Background);
            var cmd = new Command();
            BeginLayout();
            switch (page)
            {
                case AppPage.Shop: cmd = Shop(p); break;
                case AppPage.Hero: cmd = Hero(p); break;
                case AppPage.Missions: cmd = Missions(p); break;
                default: cmd = Hub(p); break;
            }
            var tab = TabBar(page);
            if (tab.Kind != CommandKind.None) cmd = tab;
            EndLayout();
            return cmd;
        }

        // The result panel shown over the frozen game, with the two ways out
        public Command DrawResult(bool won, int coins, int kills)
        {
            EnsureStyles();
            BeginLayout();
            var cmd = new Command();
            Text(new Rect(0, 290, 540, 60), won ? "Fase concluída!" : "Fim de jogo", title, won ? Shapes.Hex(0xffd23f) : Shapes.Hex(0xff5a4a), true);
            Text(new Rect(0, 360, 540, 36), $"Moedas: {coins}   Abates: {kills}", text, Color.white, true);
            if (Btn(new Rect(90, 500, 360, 84), "▶ JOGAR DE NOVO", Orange))
                cmd = new Command { Kind = CommandKind.Play };
            if (Btn(new Rect(90, 604, 360, 70), "MENU", Dark))
                cmd = new Command { Kind = CommandKind.Go, Page = AppPage.Hub };
            EndLayout();
            return cmd;
        }

        // ---------- Pages ----------

        private Command Hub(Profile p)
        {
            // The poster (title included) across the full width, then its orange
            // background carries on down to the tab bar
            float ph = poster == null ? 0 : 540f * poster.height / poster.width;
            if (poster != null) GUI.DrawTexture(new Rect(0, 0, 540, ph), poster);
            GUI.color = PosterBottom;
            GUI.DrawTexture(new Rect(0, ph - 1, 540, 860 - ph + 1), Texture2D.whiteTexture);
            GUI.color = Color.white;
            CoinPill(p, 18, 520); // under the poster, not over its title
            if (Btn(new Rect(90, 590, 360, 86), "▶ JOGAR", Color.black))
                return new Command { Kind = CommandKind.Play };
            return new Command();
        }

        private Command Shop(Profile p)
        {
            Header("LOJA", p);
            var cmd = new Command();
            float y = 110;
            cmd = Section("Pintinho", ItemKind.Chick, p, ref y, cmd);
            cmd = Section("Laser", ItemKind.Laser, p, ref y, cmd);
            return cmd;
        }

        private Command Section(string name, ItemKind kind, Profile p, ref float y, Command cmd)
        {
            Text(new Rect(30, y, 480, 30), name, text, Color.white, true);
            y += 40;
            foreach (var it in Catalog.Items)
            {
                if (it.Kind != kind || it.Price == 0) continue;
                var r = new Rect(30, y, 480, 70);
                Card(r);
                if (kind == ItemKind.Chick) DrawChick(new Rect(44, y + 8, 34, 54), it);
                else DrawBolt(new Rect(56, y + 7, 16, 56), it.Color);
                Text(new Rect(96, y + 16, 240, 36), it.Name, text, Dark);
                if (p.IsOwned(it))
                    Text(new Rect(340, y + 16, 150, 36), "Comprado", text, Green);
                else if (Btn(new Rect(340, y + 15, 150, 40), "● " + it.Price, Orange, 22))
                    cmd = new Command { Kind = CommandKind.Buy, Item = it.Id };
                y += 84;
            }
            return cmd;
        }

        private Command Hero(Profile p)
        {
            Header("HERÓI", p);
            var cmd = new Command();
            var equippedChick = Catalog.Find(p.Chick);
            float h = 250, w = h * chick.bounds.size.x / chick.bounds.size.y;
            DrawChick(new Rect(270 - w / 2, 96, w, h), equippedChick);
            Text(new Rect(0, 352, 540, 30), $"{equippedChick.Name} · laser {Catalog.Find(p.Laser).Name}", small, Color.white, true);

            float y = 400;
            cmd = OwnedList("Pintinho", ItemKind.Chick, p, ref y, cmd);
            cmd = OwnedList("Laser", ItemKind.Laser, p, ref y, cmd);
            return cmd;
        }

        private Command OwnedList(string name, ItemKind kind, Profile p, ref float y, Command cmd)
        {
            Text(new Rect(30, y, 480, 30), name, text, Color.white, true);
            y += 40;
            foreach (var it in Catalog.Items)
            {
                if (it.Kind != kind || !p.IsOwned(it)) continue;
                var r = new Rect(30, y, 480, 60);
                Card(r);
                if (kind == ItemKind.Chick) DrawChick(new Rect(44, y + 6, 30, 48), it);
                else DrawBolt(new Rect(56, y + 4, 16, 52), it.Color);
                Text(new Rect(96, y + 12, 240, 36), it.Name, text, Dark);
                bool equipped = kind == ItemKind.Chick ? p.Chick == it.Id : p.Laser == it.Id;
                if (equipped) Text(new Rect(340, y + 12, 150, 36), "Equipado", text, Green);
                else if (Btn(new Rect(340, y + 10, 150, 40), "Equipar", Dark, 22))
                    cmd = new Command { Kind = CommandKind.Equip, Item = it.Id };
                y += 74;
            }
            return cmd;
        }

        private Command Missions(Profile p)
        {
            Header("MISSÕES", p);
            float y = 110;
            foreach (var m in Catalog.Missions)
            {
                var r = new Rect(30, y, 480, 130);
                Card(r);
                int cur = p.Get(m.Stat);
                bool done = p.Claimed.Contains(m.Id);
                Text(new Rect(50, y + 14, 300, 36), m.Title, text, Dark);
                Text(new Rect(330, y + 14, 160, 36), $"{Mathf.Min(cur, m.Goal)}/{m.Goal}", text, Muted);
                // Progress bar
                float frac = Mathf.Clamp01(cur / (float)m.Goal);
                GUI.color = Shapes.Hex(0xd9dde6); GUI.DrawTexture(new Rect(50, y + 62, 440, 16), Texture2D.whiteTexture);
                GUI.color = done ? Green : Orange; GUI.DrawTexture(new Rect(50, y + 62, 440 * frac, 16), Texture2D.whiteTexture);
                GUI.color = Color.white;
                Text(new Rect(50, y + 88, 440, 30),
                    done ? $"Concluída · +{m.Reward} moedas recebidas" : $"Recompensa: {m.Reward} moedas", small, done ? Green : Muted);
                y += 146;
            }
            return new Command();
        }

        // ---------- Parts ----------

        private void Header(string name, Profile p)
        {
            Text(new Rect(0, 26, 540, 50), name, title, Color.white, true);
            CoinPill(p);
        }

        private void CoinPill(Profile p, float x = 18, float y = 18)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.45f);
            GUI.DrawTexture(new Rect(x, y, 130, 40), Texture2D.whiteTexture);
            GUI.color = old;
            Text(new Rect(x, y, 130, 40), $"● {p.Coins}", text, Shapes.Hex(0xffd23f));
        }

        private Command TabBar(AppPage current)
        {
            var old = GUI.color;
            GUI.color = TabBarColor;
            GUI.DrawTexture(new Rect(0, 860, 540, 100), Texture2D.whiteTexture);
            GUI.color = old;
            var cmd = new Command();
            if (Tab(80, "Loja", current == AppPage.Shop)) cmd = new Command { Kind = CommandKind.Go, Page = AppPage.Shop };
            if (Tab(185, "Herói", current == AppPage.Hero)) cmd = new Command { Kind = CommandKind.Go, Page = AppPage.Hero };
            if (Tab(365, "Missões", current == AppPage.Missions)) cmd = new Command { Kind = CommandKind.Go, Page = AppPage.Missions };
            // The middle one is the play button
            if (Btn(new Rect(234, 812, 72, 72), "▶", Color.black, 30, round: true)) cmd = new Command { Kind = CommandKind.Play };
            return cmd;
        }

        private bool Tab(float cx, string label, bool active)
        {
            var r = new Rect(cx - 50, 884, 100, 56);
            bool hit = GUI.Button(r, GUIContent.none, GUIStyle.none);
            Text(r, label, small, active ? Shapes.Hex(0xffd23f) : Color.white);
            return hit;
        }

        private void DrawChick(Rect r, Item item)
        {
            var old = GUI.color;
            GUI.color = item == null ? Color.white : Shapes.Hex(item.Color);
            GUI.DrawTexture(r, chick.texture);
            GUI.color = old;
        }

        private static void DrawBolt(Rect r, int glow)
        {
            var old = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(r, Shapes.Bolt(glow).texture);
            GUI.color = old;
        }

        private static void Card(Rect r)
        {
            var old = GUI.color;
            GUI.color = Panel;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        // A button: a flat coloured box, with an invisible GUI.Button on top for the touch
        private bool Btn(Rect r, string label, Color color, int size = 28, bool round = false)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, round ? Shapes.Circle.texture : Texture2D.whiteTexture);
            GUI.color = old;
            bool hit = GUI.Button(r, GUIContent.none, GUIStyle.none);
            buttonLabel.fontSize = size;
            Text(r, label, buttonLabel, Color.white);
            return hit;
        }

        private void Text(Rect r, string s, GUIStyle st, Color c, bool shadow = false)
        {
            var old = GUI.color;
            if (shadow)
            {
                GUI.color = new Color(0, 0, 0, 0.55f);
                GUI.Label(new Rect(r.x + 2, r.y + 3, r.width, r.height), s, st);
            }
            GUI.color = c;
            GUI.Label(r, s, st);
            GUI.color = old;
        }

        private void FillScreen(Color c)
        {
            GUI.matrix = Matrix4x4.identity;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        // Logical 540x960 area, scaled to fit the screen and centred
        private static void BeginLayout()
        {
            float s = Mathf.Min(Screen.width / Config.Width, Screen.height / Config.Height);
            var offset = new Vector2((Screen.width - Config.Width * s) / 2, (Screen.height - Config.Height * s) / 2);
            GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(s, s, 1));
        }

        private static void EndLayout() => GUI.matrix = Matrix4x4.identity;

        private void EnsureStyles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 40, wordWrap = false };
            text = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, fontSize = 22, wordWrap = false };
            small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 18, wordWrap = false };
            buttonLabel = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 28, wordWrap = false };
        }
    }
}
