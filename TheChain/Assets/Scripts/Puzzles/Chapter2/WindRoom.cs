using System.Collections;
using UnityEngine;

namespace TheChain
{
    // Shrine of Winds. Four chimes. The wind sings a melody; strike the chimes in the same order.
    // It sings three times, each song longer (3, 4, 5 notes). The chimes also light up, so it can be played without sound.
    // Shard: appears on the chime frame after the first song is repeated.
    public class WindRoom : ShrineRoom
    {
        static readonly int[][] Songs = { new[] { 0, 2, 1 }, new[] { 3, 1, 0, 2 }, new[] { 2, 0, 3, 1, 2 } };
        static readonly string[] Roman = { "I", "II", "III", "IV" };
        static readonly Color ChimeGlow = new Color(0.7f, 0.95f, 1f);

        Renderer[] chimes;
        Renderer[] lamps;
        float[] glowUntil = new float[4];
        int song, pos;
        bool playing, heardOnce;
        bool shardShown;

        public override Vector3 CameraPos => new Vector3(0, 2.6f, -5f);
        public override Vector3 CameraLookAt => new Vector3(0, 2.2f, 0.8f);

        float X(int i) => -1.8f + i * 1.2f;

        protected override void BuildRoom()
        {
            Shell(new Color(0.8f, 0.9f, 1f), 0.7f);
            Inscription("\"The wind sings three times. Answer it, and it will give.\"", new Vector3(0, 4.9f, 2.8f));

            var wood = Look.Wood(new Color(0.5f, 0.35f, 0.2f));
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 4.1f, 0.8f), new Vector3(5.4f, 0.18f, 0.25f), wood, name: "Frame");
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(-2.7f, 2.05f, 0.8f), new Vector3(0.2f, 4.1f, 0.2f), wood);
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(2.7f, 2.05f, 0.8f), new Vector3(0.2f, 4.1f, 0.2f), wood);

            chimes = new Renderer[4];
            var metal = new Color(0.75f, 0.78f, 0.82f);
            for (int i = 0; i < 4; i++)
            {
                float len = 1.9f - i * 0.35f; // longer chime = lower note
                Build.Prim(PrimitiveType.Cylinder, transform, new Vector3(X(i), 4.0f - 0.15f, 0.8f), new Vector3(0.02f, 0.15f, 0.02f), Build.Mat(Color.gray));
                var c = Build.Prim(PrimitiveType.Cylinder, transform, new Vector3(X(i), 3.7f - len / 2, 0.8f), new Vector3(0.22f, len / 2, 0.22f), Build.Mat(metal, 0.8f), name: "Chime" + i);
                c.GetComponent<CapsuleCollider>().radius = 1.4f; // easier to tap
                chimes[i] = c.GetComponent<Renderer>();
                Build.Text(Roman[i], transform, new Vector3(X(i), 3.55f - len, 0.6f), 0.04f, Build.Gold);
            }

            // Three lamps on the wall count the songs answered.
            lamps = new Renderer[3];
            for (int i = 0; i < 3; i++)
                lamps[i] = Build.Prim(PrimitiveType.Sphere, transform, new Vector3(-0.5f + i * 0.5f, 4.45f, 2.8f), Vector3.one * 0.25f, Build.Mat(new Color(0.3f, 0.3f, 0.32f))).GetComponent<Renderer>();
        }

        void Update()
        {
            for (int i = 0; i < 4; i++)
            {
                bool on = Time.time < glowUntil[i];
                Build.SetGlow(chimes[i], ChimeGlow, on ? 2.2f : 0f);
            }
        }

        void Ring(int i, float seconds = 0.45f)
        {
            glowUntil[i] = Time.time + seconds;
            Sfx.Chime(i);
        }

        IEnumerator Sing()
        {
            playing = true;
            pos = 0;
            yield return new WaitForSeconds(0.5f);
            foreach (var n in Songs[song])
            {
                Ring(n);
                yield return new WaitForSeconds(0.75f);
            }
            playing = false;
            heardOnce = true;
        }

        void Listen()
        {
            if (playing || song >= Songs.Length) return;
            StartCoroutine(Sing());
        }

        void Strike(int i)
        {
            if (playing) return;
            Ring(i, 0.3f);
            if (song >= Songs.Length) return; // already solved: the chimes still ring
            if (!heardOnce) { gm.Toast("Listen to the wind first."); return; }

            if (Songs[song][pos] != i)
            {
                pos = 0;
                Wrong("The wind falls silent. Listen again.");
                return;
            }
            if (++pos < Songs[song].Length) return;

            Build.SetGlow(lamps[song], ChimeGlow, 2f);
            song++;
            pos = 0;
            heardOnce = false;
            if (song == 1 && !shardShown)
            {
                shardShown = true;
                MakeShard(transform, new Vector3(2.7f, 4.45f, 0.6f));
            }
            if (song >= Songs.Length)
            {
                RevealGem(Gems.Wind, new Vector3(0, 0.1f, 0.6f), new Vector3(0, 1.3f, 0.6f));
                Solve();
            }
            else
            {
                gm.Toast("The wind sings again, longer.");
                StartCoroutine(Sing());
            }
        }

        public override void OnWorldClick(RaycastHit hit)
        {
            base.OnWorldClick(hit);
            int i = Index(hit, "Chime");
            if (i >= 0) Strike(i);
        }

        public override void DrawControls(Rect p)
        {
            float bw = 100, gap = 12, total = 180 + 30 + 4 * bw + 3 * gap, x = p.x + p.width / 2 - total / 2;
            GUI.enabled = !playing && song < Songs.Length;
            if (gm.Btn(new Rect(x, p.y + 18, 180, 55), "Listen")) Listen();
            GUI.enabled = !playing;
            for (int i = 0; i < 4; i++)
                if (gm.Btn(new Rect(x + 210 + i * (bw + gap), p.y + 18, bw, 55), Roman[i])) Strike(i);
            GUI.enabled = true;
            string msg = playing ? "The wind is singing..." : "Press Listen, then strike the chimes in the same order.";
            gm.Text(new Rect(p.x + 30, p.y + 88, p.width - 60, 40), msg, new GUIStyle(gm.BodyStyle) { fontSize = 16, alignment = TextAnchor.MiddleCenter });
        }
    }
}
