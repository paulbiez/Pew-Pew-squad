// Sprites drawn in code at start-up: no image files needed for the bolts,
// crows, the lane, gates, pads, tubes and particles. The chick and the zombie come from art-source.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace PewPewSquad.Game
{
    public static class Shapes
    {
        public static Sprite White { get; private set; }     // 4x4 white square (tinted rectangles)
        public static Sprite Circle { get; private set; }    // anti-aliased white disc
        public static Sprite Shadow { get; private set; }    // soft dark ellipse for drop shadows
        public static Sprite Rounded { get; private set; }   // white rounded rectangle (gates, pads)
        public static Sprite BoltBlue { get; private set; }  // laser shot, low (blue)
        public static Sprite BoltRed { get; private set; }   // laser shot, high (red)
        public static Sprite Crow { get; private set; }      // black bird seen from above, head down
        public static Sprite Ring { get; private set; }      // white circle outline (the high-shot button)
        public static Sprite LaneGradient { get; private set; }
        public static Sprite Coin { get; private set; }

        private static bool built;

        public static void Build()
        {
            if (built) return;
            built = true;
            White = Make(4, 4, (x, y) => Color.white);
            Circle = Make(64, 64, (x, y) => Disc(x, y, 0.5f, 0.5f, 0.48f, 64) * Color.white);
            Shadow = Make(64, 32, (x, y) =>
            {
                float dx = (x - 0.5f) / 0.5f, dy = (y - 0.5f) / 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                return new Color(0, 0, 0, Mathf.Clamp01(1 - d) * 0.8f);
            });
            Rounded = Make(64, 32, (x, y) => new Color(1, 1, 1, RoundRect(x * 64, y * 32, 64, 32, 10)));
            BoltBlue = Bolt(0x3fa9ff);
            BoltRed = Bolt(0xff3b30);
            Crow = Make(96, 64, CrowPixel);
            Ring = Make(96, 96, (x, y) =>
            {
                float d = Mathf.Sqrt((x - 0.5f) * (x - 0.5f) + (y - 0.5f) * (y - 0.5f));
                return new Color(1, 1, 1, Mathf.Clamp01((0.035f - Mathf.Abs(d - 0.45f)) * 96));
            });
            LaneGradient = Make(4, 128, (x, y) => Color.Lerp(Hex(0x7d9bc9), Hex(0x2f3f63), y));
            Coin = Make(32, 32, (x, y) =>
            {
                float a = Disc(x, y, 0.5f, 0.5f, 0.46f, 32);
                float inner = Disc(x, y, 0.5f, 0.5f, 0.32f, 32);
                var c = Color.Lerp(Hex(0xd99a00), Hex(0xffe066), inner);
                c.a = a;
                return c;
            });
        }

        // A laser beam with the given glow colour (0xRRGGBB), made once per colour: the shop's lasers
        private static readonly Dictionary<int, Sprite> bolts = new Dictionary<int, Sprite>();

        public static Sprite Bolt(int glowRgb)
        {
            if (!bolts.TryGetValue(glowRgb, out var s))
            {
                s = Make(24, 56, (x, y) => BoltPixel(x, y, Hex(glowRgb)));
                bolts[glowRgb] = s;
            }
            return s;
        }

        // ---------- Pixel functions (x, y in 0..1, y up) ----------

        // A straight laser beam: white-hot core, coloured glow around it
        private static readonly Vector2[] BoltPath =
        {
            new Vector2(0.5f, 0.97f), new Vector2(0.5f, 0.03f)
        };

        private static Color BoltPixel(float x, float y, Color glow)
        {
            // Distance in pixels (24x56 texture) to the zigzag
            var p = new Vector2(x * 24, y * 56);
            float d = float.MaxValue;
            for (int i = 0; i + 1 < BoltPath.Length; i++)
            {
                Vector2 a = Vector2.Scale(BoltPath[i], new Vector2(24, 56)), b = Vector2.Scale(BoltPath[i + 1], new Vector2(24, 56));
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                d = Mathf.Min(d, Vector2.Distance(p, a + ab * t));
            }
            if (d < 1.6f) return Color.white;
            if (d < 3.2f) return Color.Lerp(Color.white, glow, (d - 1.6f) / 1.6f);
            return WithAlpha(glow, Mathf.Clamp01(1 - (d - 3.2f) / 5f) * 0.6f);
        }

        // A crow seen from above flying down the screen: head and beak at the bottom,
        // wings spread to the sides, fanned tail at the top
        private static Color CrowPixel(float x, float y)
        {
            float ax = Mathf.Abs(x - 0.5f);
            float body = Ellipse(x, y, 0.5f, 0.5f, 0.09f, 0.26f);
            float head = Disc(x, y, 0.5f, 0.26f, 0.085f, 96);
            // Tail: a fan widening towards the top
            float tail = (y > 0.66f && y < 0.95f && ax < 0.05f + (y - 0.66f) * 0.35f) ? 1 : 0;
            // Wings: from the body out to the tips, ragged feathers on the trailing (upper) edge
            float wing = 0;
            if (ax > 0.05f && ax < 0.48f)
            {
                float t = (ax - 0.05f) / 0.43f;
                float lead = 0.42f + 0.16f * t * t;
                float trail = 0.66f - 0.1f * t - (Mathf.Repeat(t * 7, 1) < 0.5f ? 0.04f : 0) * t;
                wing = (y > lead && y < trail) ? 1 : 0;
            }
            float beak = (y > 0.08f && y < 0.2f && ax < (y - 0.08f) * 0.35f) ? 1 : 0;
            float a = Mathf.Max(Mathf.Max(body, head), Mathf.Max(Mathf.Max(tail, wing), beak));
            if (a <= 0) return Color.clear;
            var c = Color.Lerp(Hex(0x14161f), Hex(0x3b4259), Mathf.Clamp01(1 - ax * 3.2f) * 0.8f);
            if (wing > 0 && body <= 0 && head <= 0) c = Color.Lerp(c, Hex(0x262b3d), 0.5f);
            if (beak > 0 && head < 0.5f) c = Hex(0xf2a516);
            // Red eyes on the sides of the head
            if (Disc(x, y, 0.455f, 0.27f, 0.018f, 96) > 0.5f || Disc(x, y, 0.545f, 0.27f, 0.018f, 96) > 0.5f) c = Hex(0xff3b3b);
            c.a = a;
            return c;
        }

        private static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return Mathf.Clamp01((1 - Mathf.Sqrt(dx * dx + dy * dy)) * 20);
        }

        private static float Disc(float x, float y, float cx, float cy, float r, int size)
        {
            float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            return Mathf.Clamp01((r - d) * size);
        }

        private static float RoundRect(float x, float y, float w, float h, float r)
        {
            float qx = Mathf.Max(Mathf.Abs(x - w / 2) - (w / 2 - r), 0);
            float qy = Mathf.Max(Mathf.Abs(y - h / 2) - (h / 2 - r), 0);
            return Mathf.Clamp01(r - Mathf.Sqrt(qx * qx + qy * qy));
        }

        // ---------- Helpers ----------

        private static Sprite Make(int w, int h, Func<float, float, Color> pixel)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = pixel((x + 0.5f) / w, (y + 0.5f) / h);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1);

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
