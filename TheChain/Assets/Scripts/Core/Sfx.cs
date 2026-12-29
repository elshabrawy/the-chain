using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // All audio is synthesized at runtime: no audio files needed.
    public static class Sfx
    {
        public const string Click = "click", Wrong = "wrong", Solve = "solve", Shard = "shard", Hint = "hint", Chapter = "chapter", Turn = "turn",
            Pickup = "pickup", Unlock = "unlock", Shatter = "shatter", Slam = "slam", Gem = "gem",
            Growl = "growl", Roar = "roar", Swing = "swing", Hit = "hit", Beat = "beat", Empty = "empty", Load = "load";
        // One shot sound per gun: small and sharp to huge and deep.
        public static string Shot(int gun) => "shot" + gun;
        const int SR = 22050;

        static AudioSource fx;
        static MusicPlayer music;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<int, AudioClip> loops = new Dictionary<int, AudioClip>();

        public static bool MusicOn
        {
            get => PlayerPrefs.GetInt("music", 1) == 1;
            set { PlayerPrefs.SetInt("music", value ? 1 : 0); if (music != null) music.SetMuted(!value); }
        }

        public static bool SoundOn
        {
            get => PlayerPrefs.GetInt("sound", 1) == 1;
            set => PlayerPrefs.SetInt("sound", value ? 1 : 0);
        }

        public static void Init(MonoBehaviour host)
        {
            fx = host.gameObject.AddComponent<AudioSource>();
            fx.playOnAwake = false;
            music = host.gameObject.AddComponent<MusicPlayer>();
            music.SetMuted(!MusicOn);
        }

        public static void Play(string name, float volume = 1f)
        {
            if (rec != null) rec.Add((Time.time - recStart, name, volume));
            if (fx == null || !SoundOn) return;
            if (!clips.TryGetValue(name, out var c)) clips[name] = c = Make(name);
            fx.PlayOneShot(c, volume);
        }

        // Makes a sound ahead of time.
        public static void Warm(string name) { if (!clips.ContainsKey(name)) clips[name] = Make(name); }

        // Tuned wind chimes (0 = lowest). Used by the Shrine of Winds.
        public static readonly float[] ChimeFreqs = { 523.3f, 659.3f, 784f, 1046.5f };
        public static void Chime(int i) => Play("chime" + i);

        // Ambient loop per area: 0 = menu, 1.. = puzzles.
        public static void Music(int index)
        {
            if (recMusic != null) recMusic.Add((Time.time - recStart, index));
            if (music == null) return;
            if (!loops.TryGetValue(index, out var c)) loops[index] = c = MakeAmbient(index);
            music.CrossTo(c);
        }

        // ---------- Recording (the trailer's soundtrack is mixed offline from what the game played) ----------

        static List<(float t, string name, float vol)> rec;
        static List<(float t, int idx)> recMusic;
        static float recStart;

        public static void StartRecording(int ambientNow)
        {
            rec = new List<(float, string, float)>();
            recMusic = new List<(float, int)> { (0f, ambientNow) };
            recStart = Time.time;
        }

        static float[] Samples(AudioClip c) { var d = new float[c.samples]; c.GetData(d, 0); return d; }

        // Sound effects + room ambience + a music bed with a drum hit at each cut.
        public static float[] MixRecording(float dur, float[] cuts)
        {
            int n = (int)(dur * SR);
            var mix = new float[n];
            // ambience, crossfading like the MusicPlayer does
            var gains = new Dictionary<int, float>();
            int cur = recMusic.Count > 0 ? recMusic[0].idx : 0, mi = 0;
            var amb = new Dictionary<int, float[]>();
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                while (mi < recMusic.Count && recMusic[mi].t <= t) { cur = recMusic[mi].idx; mi++; }
                if (!gains.ContainsKey(cur)) gains[cur] = 0;
                var keys = new List<int>(gains.Keys);
                foreach (var k in keys)
                {
                    float target = k == cur ? 0.3f : 0f;
                    gains[k] = Mathf.MoveTowards(gains[k], target, 0.4f / SR);
                    if (gains[k] <= 0) continue;
                    if (!amb.TryGetValue(k, out var a)) amb[k] = a = Samples(MakeAmbient(k));
                    mix[i] += a[i % a.Length] * gains[k];
                }
            }
            foreach (var e in rec)
            {
                if (!clips.TryGetValue(e.name, out var c)) clips[e.name] = c = Make(e.name);
                var d = Samples(c);
                int at = (int)(e.t * SR);
                for (int i = 0; i < d.Length && at + i < n; i++) if (at + i >= 0) mix[at + i] += d[i] * e.vol;
            }
            var bed = TrailerBed(dur, cuts);
            for (int i = 0; i < n; i++) mix[i] += bed[i];
            // soft limiter, then normalise
            float peak = 0;
            for (int i = 0; i < n; i++) { mix[i] = (float)System.Math.Tanh(mix[i] * 1.2f); peak = Mathf.Max(peak, Mathf.Abs(mix[i])); }
            if (peak > 0) for (int i = 0; i < n; i++) mix[i] *= 0.92f / peak;
            // fade in and out
            for (int i = 0; i < n; i++) { float t = i / (float)SR; mix[i] *= Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((dur - t) / 0.8f); }
            rec = null; recMusic = null;
            return mix;
        }

        // Slow D-minor pads, a heartbeat pulse that grows, low hits at every cut and a final chord.
        static float[] TrailerBed(float dur, float[] cuts)
        {
            int n = (int)(dur * SR);
            var d = new float[n];
            float[][] chords = { new[] { 146.8f, 174.6f, 220f, 293.7f }, new[] { 116.5f, 146.8f, 174.6f, 233.1f }, new[] { 174.6f, 220f, 261.6f, 349.2f }, new[] { 130.8f, 164.8f, 196f, 261.6f } };
            const float ChordLen = 3.6f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, v = 0;
                int ci = (int)(t / ChordLen) % 4; float tc = t % ChordLen;
                float env = Mathf.Clamp01(tc / 1.2f) * Mathf.Clamp01((ChordLen - tc) / 0.6f + 0.35f);
                foreach (var f in chords[ci]) v += (Mathf.Sin(2 * Mathf.PI * f * t) + 0.3f * Mathf.Sin(2 * Mathf.PI * f * 2 * t + 1) + 0.12f * Mathf.Sin(2 * Mathf.PI * f * 3 * t)) * env;
                float grow = Mathf.Clamp01(t / (dur * 0.85f));
                v *= 0.035f * (0.6f + 0.6f * grow);
                // heartbeat pulse
                float beat = t % 0.75f, beat2 = (t - 0.18f) % 0.75f;
                v += (Mathf.Sin(2 * Mathf.PI * 52 * beat) * Mathf.Exp(-beat * 18) + (t > 0.18f ? 0.6f * Mathf.Sin(2 * Mathf.PI * 48 * beat2) * Mathf.Exp(-beat2 * 18) : 0)) * 0.22f * grow;
                d[i] = v;
            }
            foreach (var c in cuts)
            {
                int at = (int)(c * SR);
                for (int i = 0; i < SR * 2 && at + i < n; i++)
                {
                    float t = i / (float)SR;
                    d[at + i] += (Mathf.Sin(2 * Mathf.PI * 44 * t) * Mathf.Exp(-t * 3.5f) * 0.5f + (Random.value - 0.5f) * Mathf.Exp(-t * 30) * 0.25f);
                }
            }
            // final chord with bells for the title card
            int fat = (int)((dur - 3.2f) * SR);
            float[] fin = { 146.8f, 220f, 293.7f, 349.2f, 440f, 587.3f };
            for (int i = 0; fat + i < n; i++)
            {
                float t = i / (float)SR, v = 0;
                foreach (var f in fin) v += Bell(f, t, 0.9f);
                d[fat + i] += v * 0.06f + Mathf.Sin(2 * Mathf.PI * 36.7f * t) * Mathf.Exp(-t * 1.5f) * 0.4f;
            }
            return d;
        }

        public static void WriteWav(string path, float[] d)
        {
            using (var f = new System.IO.BinaryWriter(System.IO.File.Create(path)))
            {
                int bytes = d.Length * 2;
                f.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); f.Write(36 + bytes); f.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                f.Write(16); f.Write((short)1); f.Write((short)1); f.Write(SR); f.Write(SR * 2); f.Write((short)2); f.Write((short)16);
                f.Write(System.Text.Encoding.ASCII.GetBytes("data")); f.Write(bytes);
                foreach (var v in d) f.Write((short)(Mathf.Clamp(v, -1, 1) * 32767));
            }
        }

        // ---------- Synthesis ----------

        static AudioClip Clip(string name, float[] d)
        {
            var c = AudioClip.Create(name, d.Length, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        static float Bell(float f, float t, float decay) =>
            Mathf.Exp(-t * decay) * (Mathf.Sin(2 * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2 * Mathf.PI * f * 2.76f * t) * Mathf.Exp(-t * decay * 1.5f) + 0.25f * Mathf.Sin(2 * Mathf.PI * f * 5.4f * t) * Mathf.Exp(-t * decay * 3f));

        static AudioClip Make(string name)
        {
            if (name.StartsWith("chime") && int.TryParse(name.Substring(5), out int ci))
            {
                float f = ChimeFreqs[Mathf.Clamp(ci, 0, ChimeFreqs.Length - 1)];
                var d = new float[(int)(SR * 1.6f)];
                for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; d[i] = Bell(f, t, 2.8f) * 0.3f; }
                return Clip(name, d);
            }
            if (name.StartsWith("shot") && int.TryParse(name.Substring(4), out int gun))
            {
                // a crack of noise, a chest-deep thump and the room answering
                float[] deep = { 95, 120, 70, 88, 110, 48 }, tail = { 6, 8, 4.2f, 4.5f, 7.5f, 2.6f }, bright = { 0.5f, 0.6f, 0.35f, 0.65f, 0.55f, 0.25f };
                gun = Mathf.Clamp(gun, 0, deep.Length - 1);
                var d = new float[(int)(SR * (1.0f + 3f / tail[gun]))];
                var rnd = new System.Random(20 + gun);
                float lp = 0, lp2 = 0;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)SR, n = (float)rnd.NextDouble() * 2 - 1;
                    lp += (n - lp) * bright[gun]; lp2 += (n - lp2) * 0.09f;
                    float v = lp * Mathf.Exp(-t * 42) * 1.6f + lp2 * Mathf.Exp(-t * tail[gun]) * 1.5f + Mathf.Sin(2 * Mathf.PI * deep[gun] * (t - t * t * 0.6f)) * Mathf.Exp(-t * tail[gun] * 2.2f) * 1.1f;
                    float e = t - 0.13f; if (e > 0) v += lp2 * Mathf.Exp(-e * 5) * 0.5f;
                    d[i] = (float)System.Math.Tanh(v * 1.5f) * 0.62f * Mathf.Clamp01((d.Length - i) / 2000f);
                }
                return Clip(name, d);
            }
            switch (name)
            {
                case Empty:
                case Load:
                {
                    // dry click; or two clacks of metal
                    var at = name == Empty ? new[] { 0f } : new[] { 0f, 0.13f };
                    var d = new float[(int)(SR * (name == Empty ? 0.12f : 0.32f))];
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR, v = 0;
                        foreach (var a in at) { float u = t - a; if (u >= 0) v += ((Random.value - 0.5f) * 1.2f * Mathf.Exp(-u * 220) + Mathf.Sin(2 * Mathf.PI * (a > 0 ? 1500 : 1900) * u) * 0.3f * Mathf.Exp(-u * 90)); }
                        d[i] = v * 0.6f;
                    }
                    return Clip(name, d);
                }
                case Pickup:
                {
                    // a bright rising "bloop" with a sparkle on top
                    var d = new float[(int)(SR * 0.45f)];
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR, f = 520 + 900 * Mathf.Min(1, t / 0.08f);
                        d[i] = Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 14) * 0.3f + Bell(1568, Mathf.Max(0, t - 0.06f), 9) * (t > 0.06f ? 0.18f : 0);
                    }
                    return Clip(name, d);
                }
                case Unlock:
                {
                    // two metal clicks and a low thunk
                    var d = new float[(int)(SR * 0.6f)];
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR, v = 0;
                        foreach (var at in new[] { 0f, 0.09f }) { float tt = t - at; if (tt > 0) v += (Mathf.Sin(2 * Mathf.PI * 2400 * tt) * 0.5f + (Random.value - 0.5f)) * Mathf.Exp(-tt * 160) * 0.35f; }
                        float tb = t - 0.16f; if (tb > 0) v += Mathf.Sin(2 * Mathf.PI * 82 * tb) * Mathf.Exp(-tb * 9) * 0.5f;
                        d[i] = v;
                    }
                    return Clip(name, d);
                }
                case Shatter:
                {
                    // glassy crack: a burst of bright noise and falling bell shards
                    var d = new float[(int)(SR * 2.2f)];
                    var rnd = new System.Random(5);
                    float[] notes = { 2637, 2093, 3136, 1760, 2794, 2349 };
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR, v = ((float)rnd.NextDouble() - 0.5f) * Mathf.Exp(-t * 18) * 0.9f;
                        for (int n = 0; n < notes.Length; n++) { float tn = t - 0.03f - n * 0.09f; if (tn > 0) v += Bell(notes[n], tn, 6) * 0.12f; }
                        v += Mathf.Sin(2 * Mathf.PI * 55 * t) * Mathf.Exp(-t * 3) * 0.5f;
                        d[i] = v * 0.6f;
                    }
                    return Clip(name, d);
                }
                case Slam:
                {
                    // a heavy stone door slamming far away
                    var d = new float[(int)(SR * 1.8f)];
                    float lp = 0;
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR; lp += ((Random.value - 0.5f) - lp) * 0.05f;
                        d[i] = (lp * 6f * Mathf.Exp(-t * 6) + Mathf.Sin(2 * Mathf.PI * 46 * t) * Mathf.Exp(-t * 2.5f) * 0.7f) * 0.6f;
                    }
                    return Clip(name, d);
                }
                case Gem:
                {
                    // a part of the Chain Stone: a shimmering chord that swells
                    var d = new float[(int)(SR * 3f)];
                    float[] notes = { 587.3f, 740f, 880f, 1174.7f, 1480f };
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR, v = 0;
                        for (int n = 0; n < notes.Length; n++) { float tn = t - n * 0.08f; if (tn > 0) v += Bell(notes[n], tn, 1.6f) * (1 + 0.3f * Mathf.Sin(tn * 20)); }
                        v += Mathf.Sin(2 * Mathf.PI * 146.8f * t) * Mathf.Clamp01(t / 0.3f) * Mathf.Exp(-t * 1.2f) * 0.6f;
                        d[i] = v * 0.13f;
                    }
                    return Clip(name, d);
                }
                case Growl:
                case Roar:
                {
                    // a throat: a low rough buzz through breathy noise; the roar is longer, louder and falls
                    bool roar = name == Roar;
                    var d = new float[(int)(SR * (roar ? 1.7f : 1.0f))];
                    var rnd = new System.Random(roar ? 3 : 9);
                    float lp = 0, ph = 0, len = d.Length / (float)SR;
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR, k = t / len;
                        float f = (roar ? 125 - 65 * k : 62 + 18 * Mathf.Sin(k * Mathf.PI)) * (1 + 0.08f * Mathf.Sin(2 * Mathf.PI * 27 * t));
                        ph += f / SR;
                        float saw = 2 * (ph - Mathf.Floor(ph)) - 1;
                        lp += (((float)rnd.NextDouble() - 0.5f) - lp) * 0.25f;
                        float env = Mathf.Clamp01(t / 0.08f) * Mathf.Pow(1 - k, 1.3f), rough = 0.65f + 0.35f * Mathf.Sin(2 * Mathf.PI * 33 * t);
                        d[i] = (float)System.Math.Tanh((saw * 0.8f + lp * 1.8f) * rough * 1.6f) * env * (roar ? 0.6f : 0.4f);
                    }
                    return Clip(name, d);
                }
                case Swing:
                {
                    var d = new float[(int)(SR * 0.3f)];
                    float lp = 0;
                    for (int i = 0; i < d.Length; i++) { float k = i / (float)d.Length; lp += ((Random.value - 0.5f) - lp) * (0.15f + 0.5f * Mathf.Sin(k * Mathf.PI)); d[i] = lp * Mathf.Sin(k * Mathf.PI) * 0.7f; }
                    return Clip(name, d);
                }
                case Hit:
                {
                    var d = new float[(int)(SR * 0.4f)];
                    for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; d[i] = (Random.value - 0.5f) * Mathf.Exp(-t * 45) * 0.8f + Mathf.Sin(2 * Mathf.PI * (90 - 60 * t) * t) * Mathf.Exp(-t * 14) * 0.7f + Bell(1244, t, 16) * 0.14f; }
                    return Clip(name, d);
                }
                case Beat:
                {
                    // lub-dub
                    var d = new float[(int)(SR * 0.4f)];
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR, u = t - 0.17f;
                        d[i] = Mathf.Sin(2 * Mathf.PI * 58 * t) * Mathf.Exp(-t * 22) * 0.8f + (u > 0 ? Mathf.Sin(2 * Mathf.PI * 50 * u) * Mathf.Exp(-u * 20) * 0.6f : 0);
                    }
                    return Clip(name, d);
                }
                case Click:
                {
                    var d = new float[(int)(SR * 0.06f)];
                    for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; d[i] = Mathf.Sin(2 * Mathf.PI * 900 * t) * Mathf.Exp(-t * 90) * 0.35f + (Random.value - 0.5f) * Mathf.Exp(-t * 200) * 0.2f; }
                    return Clip(name, d);
                }
                case Turn:
                {
                    var d = new float[(int)(SR * 0.25f)];
                    float lp = 0;
                    for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; lp += ((Random.value - 0.5f) - lp) * 0.08f; d[i] = (lp * 2.5f + Mathf.Sin(2 * Mathf.PI * 70 * t) * 0.3f) * Mathf.Exp(-t * 14); }
                    return Clip(name, d);
                }
                case Wrong:
                {
                    var d = new float[(int)(SR * 0.5f)];
                    for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; d[i] = (Mathf.Sin(2 * Mathf.PI * 98 * t) + 0.6f * Mathf.Sin(2 * Mathf.PI * 104 * t)) * Mathf.Exp(-t * 7) * 0.4f; }
                    return Clip(name, d);
                }
                case Hint:
                {
                    var d = new float[(int)(SR * 0.9f)];
                    for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; d[i] = (Bell(659, t, 5) + Bell(988, Mathf.Max(0, t - 0.12f), 5) * (t > 0.12f ? 1 : 0)) * 0.25f; }
                    return Clip(name, d);
                }
                case Shard:
                {
                    var d = new float[(int)(SR * 1.4f)];
                    float[] notes = { 1175, 1397, 1760, 2349 };
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR, v = 0;
                        for (int n = 0; n < notes.Length; n++) { float tn = t - n * 0.07f; if (tn > 0) v += Bell(notes[n], tn, 4); }
                        d[i] = v * 0.16f;
                    }
                    return Clip(name, d);
                }
                case Solve:
                {
                    var d = new float[(int)(SR * 2.4f)];
                    float[] notes = { 293.7f, 349.2f, 440f, 587.3f, 880f };
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR, v = 0;
                        for (int n = 0; n < notes.Length; n++) { float tn = t - n * 0.11f; if (tn > 0) v += Bell(notes[n], tn, 2.2f); }
                        v += Mathf.Sin(2 * Mathf.PI * 73.4f * t) * Mathf.Exp(-t * 1.5f) * 0.6f; // low stone gong
                        d[i] = v * 0.17f;
                    }
                    return Clip(name, d);
                }
                default: // Chapter
                {
                    var d = new float[(int)(SR * 5f)];
                    float[] chord = { 146.8f, 220f, 293.7f, 349.2f, 440f };
                    float[] bells = { 587.3f, 698.5f, 880f, 1174.7f, 880f, 1174.7f };
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR, v = 0;
                        float env = Mathf.Clamp01(t / 0.8f) * Mathf.Exp(-Mathf.Max(0, t - 2.5f) * 1.2f);
                        foreach (var f in chord) v += Mathf.Sin(2 * Mathf.PI * f * t + Mathf.Sin(t * 3) * 0.3f) * env * 0.12f;
                        for (int n = 0; n < bells.Length; n++) { float tn = t - 0.3f - n * 0.22f; if (tn > 0) v += Bell(bells[n], tn, 2.5f) * 0.2f; }
                        d[i] = v * 0.6f;
                    }
                    return Clip(name, d);
                }
            }
        }

        // Seamless ambient drone: every frequency completes a whole number of cycles in the loop.
        static AudioClip MakeAmbient(int index)
        {
            const float L = 12f;
            int n = (int)(SR * L);
            float[] roots = { 55f, 61.7f, 58.3f, 65.4f, 49f, 51.9f, 55f };
            float root = roots[Mathf.Abs(index) % roots.Length];
            float[] ratios = { 1f, 1.5f, 2f, 3f, 2.4f };
            float[] amps = { 0.35f, 0.22f, 0.16f, 0.07f, 0.05f };
            var fr = new float[ratios.Length];
            for (int k = 0; k < ratios.Length; k++) fr[k] = Mathf.Round(root * ratios[k] * L) / L;

            var d = new float[n];
            var rnd = new System.Random(index * 31 + 7);
            float lp = 0, lp2 = 0;
            var noise = new float[n];
            for (int i = 0; i < n; i++) { lp += ((float)rnd.NextDouble() - 0.5f - lp) * 0.02f; lp2 += (lp - lp2) * 0.05f; noise[i] = lp2; }
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, v = 0;
                for (int k = 0; k < fr.Length; k++)
                {
                    float lfo = 0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * (k + 1) / L * t + k);
                    v += Mathf.Sin(2 * Mathf.PI * fr[k] * t) * amps[k] * lfo;
                }
                // crossfade noise ends so the wind loops too
                float w = i < SR ? i / (float)SR : 1f;
                float wind = noise[i] * w + noise[(i + n - SR) % n] * (1 - w);
                float gust = 0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 2 / L * t);
                d[i] = (v * 0.5f + wind * 6f * gust) * 0.5f;
            }
            return Clip("ambient" + index, d);
        }
    }

    public class MusicPlayer : MonoBehaviour
    {
        AudioSource a, b;
        bool muted;
        const float Volume = 0.45f;

        void Awake()
        {
            a = gameObject.AddComponent<AudioSource>();
            b = gameObject.AddComponent<AudioSource>();
            foreach (var s in new[] { a, b }) { s.loop = true; s.playOnAwake = false; s.volume = 0; }
        }

        public void SetMuted(bool m) { muted = m; }

        public void CrossTo(AudioClip c)
        {
            if (a.clip == c && a.isPlaying) return;
            (a, b) = (b, a); // a becomes the new active source
            a.clip = c; a.volume = 0; a.Play();
        }

        void Update()
        {
            float target = muted ? 0 : Volume;
            a.volume = Mathf.MoveTowards(a.volume, target, Time.deltaTime * 0.4f);
            b.volume = Mathf.MoveTowards(b.volume, 0, Time.deltaTime * 0.4f);
            if (b.volume <= 0 && b.isPlaying) b.Stop();
        }
    }
}
