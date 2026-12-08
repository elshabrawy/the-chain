using System.Collections;
using UnityEngine;

namespace TheChain
{
    // The story around the rooms:
    //   - the opening: the Chain Stone shatters in front of the player and its four parts fly off into the temple;
    //   - the finale at the altar: each part goes into the hollow marked with the ANSWER of the room it was found in
    //     (the links in the journal), then the stone joins together again.
    public partial class TempleLevel
    {
        static readonly Color PartColor = new Color(0.9f, 0.3f, 1f);

        // Hollow i around the altar shows the answer of room HollowRoom[i] (0 = attic ... 3 = pillar chamber).
        static readonly int[] HollowRoom = { 2, 0, 3, 1 };
        static readonly string[] RoomIds = { "c1_p0_box", "c1_p1_shadow", "c1_p2_door", "c1_p3_sequence" };
        static readonly Vector3[] HollowPos = { new Vector3(9.2f, 0, 18.7f), new Vector3(14.8f, 0, 18.7f), new Vector3(9.2f, 0, 23.0f), new Vector3(14.8f, 0, 23.0f) };
        readonly GameObject[] hollowPart = new GameObject[4];
        GameObject wholeStone;

        GameObject ChainPart(Transform parent, Vector3 pos, float size)
        {
            var g = Gems.Make(Gems.Water, parent, pos, size, false);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.material = Build.Glow(PartColor, 1.8f);
            foreach (var l in g.GetComponentsInChildren<Light>()) l.color = PartColor;
            return g;
        }

        // ---------------- The opening ----------------

        void MaybeColdOpen()
        {
            if (gm.HasFlag("cold_open") || Solved(Box) || IsToolRun()) return;
            StartCoroutine(ColdOpen());
        }

        static bool IsToolRun()
        {
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a.EndsWith("-test")) return true;
            return false;
        }

        bool SkipPressed() => Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);

        IEnumerator ColdOpen()
        {
            cinematic = true;
            gm.SetFlag("cold_open");
            yield return null;
            var eye = cam.transform.position;
            var fwd = player.Forward;
            var center = eye + fwd * 1.7f + Vector3.down * 0.15f;
            var root = new GameObject("ColdOpenStone").transform;
            root.SetParent(transform, false);
            root.position = center;
            var parts = new Transform[4];
            var dirs = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                float ang = i * Mathf.PI / 2 + Mathf.PI / 4;
                var off = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0) * 0.11f;
                parts[i] = ChainPart(root, off, 0.17f).transform;
                dirs[i] = Quaternion.LookRotation(fwd) * new Vector3(Mathf.Cos(ang) * 1.4f, 0.6f + Mathf.Sin(ang) * 0.6f, 0.8f);
            }
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(root, false);
            glow.type = LightType.Point; glow.range = 6; glow.color = PartColor;
            root.rotation = Quaternion.LookRotation(-fwd);

            bool skip = false;
            caption = "The Chain Stone kept this temple whole.";
            Sfx.Play(Sfx.Gem, 0.8f);
            for (float t = 0; t < 2.2f && !skip; t += Time.deltaTime)
            {
                root.Rotate(0, 0, 40 * Time.deltaTime, Space.Self);
                glow.intensity = 1.5f + Mathf.Sin(t * 9) * 0.8f + t;
                root.position = center + Vector3.up * Mathf.Sin(t * 2) * 0.03f + Random.insideUnitSphere * 0.006f * t * t;
                skip = SkipPressed();
                yield return null;
            }

            // it breaks
            if (!skip)
            {
                Sfx.Play(Sfx.Shatter);
                Haptics.Heavy();
                Juice.Burst(root.position, PartColor, 120, 3.5f, 0.08f);
                caption = "Until it broke into four parts...";
                for (float t = 0; t < 1.6f && !skip; t += Time.deltaTime)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        parts[i].position += dirs[i] * Time.deltaTime * (2.5f + t * 4);
                        parts[i].Rotate(200 * Time.deltaTime, 300 * Time.deltaTime, 0);
                    }
                    glow.intensity = Mathf.MoveTowards(glow.intensity, 0, Time.deltaTime * 4);
                    skip = SkipPressed();
                    yield return null;
                }
            }
            Destroy(root.gameObject);

            if (!skip)
            {
                Sfx.Play(Sfx.Slam);
                Haptics.Heavy();
                caption = "...and the temple sealed itself. Find the four parts. Rebuild the Chain.";
                var basePitch = follow.pitch;
                for (float t = 0; t < 3f && !skip; t += Time.deltaTime)
                {
                    follow.pitch = basePitch + Mathf.Sin(t * 50) * Mathf.Max(0, 0.6f - t) * 3f;
                    skip = t > 0.4f && SkipPressed();
                    yield return null;
                }
                follow.pitch = basePitch;
            }
            caption = null;
            cinematic = false;
        }

        // ---------------- The altar: four hollows marked with the rooms' answers ----------------

        void BuildHollows()
        {
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var p = HollowPos[i];
                Cube(p + new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.9f, 0.6f), wallMat, "Plinth");
                NoColliders(Flat(PrimitiveType.Cylinder, p + new Vector3(0, 0.91f, 0), new Vector3(0.34f, 0.02f, 0.34f), Build.Mat(new Color(0.12f, 0.1f, 0.12f))));
                string ans = GameManager.LinkAnswer(RoomIds[HollowRoom[i]]);
                Words(ans, p + new Vector3(0, 0.55f, -0.32f), ans.Length > 4 ? 0.016f : 0.026f, Build.Gold);
                bool filled = gm.HasFlag("hollow" + i) || Solved(Master);
                hollowPart[i] = ChainPart(transform, p + new Vector3(0, 1.1f, 0), 0.16f);
                hollowPart[i].AddComponent<Spin>().speed = new Vector3(0, 50, 0);
                hollowPart[i].SetActive(filled && !Solved(Master));
                Spot(p + new Vector3(0, 0, -0.75f), "Set a part of the Chain Stone", () => UseHollow(k), 0.9f, 1.3f);
            }
            wholeStone = new GameObject("ChainStoneWhole");
            wholeStone.transform.SetParent(transform, false);
            wholeStone.transform.position = new Vector3(12, 2.0f, 21);
            for (int i = 0; i < 4; i++)
            {
                float ang = i * Mathf.PI / 2 + Mathf.PI / 4;
                ChainPart(wholeStone.transform, new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0) * 0.13f, 0.2f);
            }
            wholeStone.AddComponent<Spin>().speed = new Vector3(0, 30, 0);
            wholeStone.SetActive(Solved(Master));
        }

        void UseHollow(int i)
        {
            if (Solved(Master)) { gm.Toast("The Chain Stone is whole."); return; }
            if (!gm.HasFlag("star_whole")) { gm.Toast("An empty hollow. Under it, carved: an answer you have seen before."); return; }
            if (gm.HasFlag("hollow" + i)) { gm.Toast("This part has settled into place."); return; }
            AskItem("Set which part?", new[] { "chain_gem_1", "chain_gem_2", "chain_gem_3", "chain_gem_4" }, item =>
            {
                string right = "chain_gem_" + (HollowRoom[i] + 1);
                if (item != right) { Wrong(Master, "The part won't settle. This answer belongs to another room."); return; }
                gm.TakeItem(item);
                gm.SetFlag("hollow" + i);
                hollowPart[i].SetActive(true);
                Juice.Burst(HollowPos[i] + new Vector3(0, 1.1f, 0), PartColor, 40);
                Sfx.Play(Sfx.Unlock);
                Haptics.Light();
                for (int k = 0; k < 4; k++) if (!gm.HasFlag("hollow" + k)) { gm.Toast("The part settles into the hollow and glows."); return; }
                StartCoroutine(Finale());
            });
        }

        IEnumerator Finale()
        {
            cinematic = true;
            canSkip = false;
            caption = "The four parts rise...";
            var target = new Vector3(12, 2.0f, 21);
            var start = new Vector3[4];
            for (int i = 0; i < 4; i++) start[i] = hollowPart[i].transform.position;
            Sfx.Play(Sfx.Gem);
            for (float t = 0; t < 2.4f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / 2.4f);
                for (int i = 0; i < 4; i++)
                {
                    var arc = Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.2f;
                    hollowPart[i].transform.position = Vector3.Lerp(start[i], target, k) + arc;
                }
                yield return null;
            }
            for (int i = 0; i < 4; i++) hollowPart[i].SetActive(false);
            wholeStone.SetActive(true);
            Juice.Burst(target, PartColor, 160, 4f, 0.1f);
            Juice.Burst(target, Build.Gold, 80, 2.5f, 0.07f);
            Sfx.Play(Sfx.Shatter, 0.4f);
            Haptics.Heavy();
            caption = "The Chain is whole again.";
            yield return new WaitForSeconds(2.6f);
            caption = null;
            cinematic = false;
            gm.SolvePuzzle(Master);
        }

        PuzzleDef AltarHints()
        {
            if (!Solved(MapId) || Solved(Master)) return null;
            string step; string[] h;
            if (!gm.HasFlag("altar_lock"))
            { step = "lock"; h = new[] { "The words on the wall tell you how to read the lock.", "Walk the chain backward: read the symbols from right to left, and use the map's numbers.", "The code is 5317." }; }
            else if (!gm.HasFlag("star_whole"))
            { step = "star"; h = new[] { "The star on the altar is broken.", "You found a piece of a star in the last ring.", "Use the Star Fragment on the broken star." }; }
            else
            { step = "hollows"; h = new[] { "Each hollow is marked with an answer you already found.", "Open the Journal: every link of the chain lists a room and its answer.", "Put each part where its own room's answer is carved: part 1 (Attic) at 142, part 2 (Hall) at XI, part 3 at SUN · EYE · MOON, part 4 at 97." }; }
            for (int i = 0; i < h.Length; i++) h[i] = Loc.T(h[i]);
            return new PuzzleDef { id = Master + "." + step, title = gm.Def(Master).title, hints = h, hintCosts = new[] { 0, 10, 20 } };
        }
    }
}
