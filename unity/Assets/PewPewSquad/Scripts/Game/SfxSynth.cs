// Small synthesised sound effects, rendered once into AudioClips at start-up
// (no audio files), like Breakitthru's SfxSynth.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace PewPewSquad.Game
{
    public sealed class SfxSynth
    {
        private const int SampleRate = 44100;
        private readonly AudioSource source;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        public SfxSynth(GameObject host)
        {
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            // name, start Hz, end Hz, seconds, volume, square wave?, noise amount
            Add("shot", 900, 500, 0.03f, 0.08f, false, 0.0f);
            Add("zap", 1600, 700, 0.04f, 0.08f, true, 0.2f);
            Add("crow", 620, 330, 0.14f, 0.22f, true, 0.35f);
            Add("pop", 700, 180, 0.07f, 0.25f, true, 0.3f);
            Add("gate", 500, 1100, 0.09f, 0.2f, false, 0f);
            Add("hit", 200, 120, 0.05f, 0.25f, true, 0.5f);
            Add("boss", 160, 40, 0.5f, 0.6f, false, 0.6f);
            Add("win", 523, 1046, 0.6f, 0.4f, false, 0f);
            Add("lose", 300, 80, 0.7f, 0.4f, true, 0.1f);
        }

        // gap: minimum seconds between two plays of the same sound, so 50 pops in one frame are one pop
        public void Play(string name, float gap = 0.04f)
        {
            if (!clips.TryGetValue(name, out var clip)) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(name, out var last) && now - last < gap) return;
            lastPlayed[name] = now;
            source.PlayOneShot(clip);
        }

        private void Add(string name, float f0, float f1, float seconds, float volume, bool square, float noise)
        {
            int n = Mathf.Max(1, (int)(SampleRate * seconds));
            var data = new float[n];
            var rng = new System.Random(name.GetHashCode());
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                double f = f0 * Math.Pow(f1 / f0, t); // exponential sweep
                phase += 2 * Math.PI * f / SampleRate;
                float s = (float)Math.Sin(phase);
                if (square) s = s >= 0 ? 0.6f : -0.6f;
                s = Mathf.Lerp(s, (float)(rng.NextDouble() * 2 - 1), noise);
                float env = Mathf.Min(1, i / (SampleRate * 0.004f)) * (1 - t) * (1 - t);
                data[i] = s * env * volume;
            }
            var clip = AudioClip.Create(name, n, 1, SampleRate, false);
            clip.SetData(data, 0);
            clips[name] = clip;
        }
    }
}
