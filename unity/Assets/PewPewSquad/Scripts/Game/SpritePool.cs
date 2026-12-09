// Reusable sprites for things drawn in varying numbers each frame (particles,
// stars...): Begin, then Next for each one, then End hides the rest.
// Place puts a sprite over a logical rectangle (y down), like GameView.Place.
using System.Collections.Generic;
using UnityEngine;

namespace PewPewSquad.Game
{
    public sealed class SpritePool
    {
        private readonly string name;
        private readonly int order;
        private readonly Transform parent;
        private readonly Material material;
        private readonly List<SpriteRenderer> items = new List<SpriteRenderer>();
        private int used;

        public SpritePool(string name, int order, Transform parent = null, Material material = null)
        {
            this.name = name;
            this.order = order;
            this.parent = parent;
            this.material = material;
        }

        public void Begin() => used = 0;

        public SpriteRenderer Next()
        {
            if (used == items.Count)
            {
                var go = new GameObject(name);
                if (parent != null) go.transform.SetParent(parent, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = order;
                if (material != null) sr.sharedMaterial = material;
                items.Add(sr);
            }
            var item = items[used++];
            item.enabled = true;
            return item;
        }

        public void End()
        {
            for (int i = used; i < items.Count; i++) items[i].enabled = false;
        }

        public void Hide()
        {
            Begin();
            End();
        }

        // Covers the logical rectangle w x h centred on (cx, cy), turned by angle (radians, clockwise on screen)
        public static void Place(SpriteRenderer sr, Sprite sprite, float cx, float cy, float w, float h, Color color, float angle = 0)
        {
            sr.sprite = sprite;
            sr.color = color;
            Vector2 size = sprite.bounds.size;
            var t = sr.transform;
            t.position = new Vector3(cx, -cy, 0);
            t.rotation = angle == 0 ? Quaternion.identity : Quaternion.Euler(0, 0, -angle * Mathf.Rad2Deg);
            t.localScale = new Vector3(w / size.x, h / size.y, 1);
        }

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
