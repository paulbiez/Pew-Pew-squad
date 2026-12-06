// Saves the Profile on the device (PlayerPrefs, as JSON). Called after the
// changes that matter: a run ends, a purchase, an equip, the app is paused.
using PewPewSquad.Simulation;
using UnityEngine;

namespace PewPewSquad.Game
{
    public static class ProfileStore
    {
        private const string Key = "pewpewsquad.profile";

        public static Profile Load()
        {
            var p = new Profile();
            string json = PlayerPrefs.GetString(Key, "");
            if (json.Length > 0) JsonUtility.FromJsonOverwrite(json, p);
            // A saved id that no longer exists in the shop falls back to the default
            if (Catalog.Find(p.Chick) == null) p.Chick = Catalog.DefaultChick;
            if (Catalog.Find(p.Laser) == null) p.Laser = Catalog.DefaultLaser;
            p.Owned ??= new System.Collections.Generic.List<string>();
            p.Claimed ??= new System.Collections.Generic.List<string>();
            return p;
        }

        public static void Save(Profile p)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(p));
            PlayerPrefs.Save();
        }
    }
}
