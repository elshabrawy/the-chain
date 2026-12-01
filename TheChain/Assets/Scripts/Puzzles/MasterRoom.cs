using UnityEngine;

namespace TheChain
{
    // MASTER — The Altar of the Chain. Three stages, no direct clues:
    //  A) Lock shows STAR MOON EYE SUN ("walk it backward") → 5317.
    //  B) Restore the cracked star with the Star Fragment.
    //  C) Rotate the four plates so they form the Chain Sigil from the letter (each link points to the center).
    public class MasterRoom : PuzzleRoom
    {
        static readonly Vector3[] PlateOffsets = { new Vector3(0, 0.75f, 0), new Vector3(0.75f, 0, 0), new Vector3(0, -0.75f, 0), new Vector3(-0.75f, 0, 0) };
        static readonly int[] CorrectStep = { 0, 3, 2, 1 };

        int stage; // 0 = lock, 1 = star socket, 2 = plates, 3 = done
        readonly int[] code = new int[4];
        readonly int[] plateStep = { 2, 1, 0, 3 };
        readonly Transform[] plates = new Transform[4];
        Transform plateGroup;
        Renderer lockRend, socketRend;
        GameObject socketStar;
        RenderTexture sigilTex;
        Renderer[] sigilFloor;

        public override Vector3 CameraPos => new Vector3(0, 2.6f, -4.8f);
        public override Vector3 CameraLookAt => new Vector3(0, 1.7f, 1f);

        protected override Vector3[] Torches => new[] { new Vector3(-3.2f, 2.6f, 2.75f), new Vector3(3.2f, 2.6f, 2.75f) };

        protected override void BuildRoom()
        {
            var stone = Look.Stone(Build.Stone, 2f);
            var dark = Look.Stone(Build.DarkStone, 3f);
            var gold = Build.Mat(Build.Gold, 0.5f);

            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.transform.SetParent(transform, false);
            moon.type = LightType.Directional; moon.intensity = 0.9f; moon.color = new Color(0.7f, 0.78f, 1f);
            moon.transform.rotation = Quaternion.Euler(55, 20, 0);
            moon.shadows = LightShadows.Soft;

            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.05f, 0), new Vector3(14, 0.1f, 10), dark, name: "Floor");
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 3f, 3f), new Vector3(14, 6f, 0.3f), stone, name: "Wall");

            // Altar
            Build.Prim(PrimitiveType.Cylinder, transform, new Vector3(0, 0.45f, 0), new Vector3(2.4f, 0.45f, 2.4f), stone, name: "Altar");
            Build.Text("\"To close the chain, walk it backward.\"", transform, new Vector3(0, 0.55f, -1.22f), 0.022f, new Color(0.85f, 0.75f, 0.5f));

            // Stage A: lock face with the symbols in reverse order.
            lockRend = Build.Prim(PrimitiveType.Cube, transform, new Vector3(-0.6f, 1.05f, -0.4f), new Vector3(1.1f, 0.3f, 0.5f), Build.Mat(new Color(0.3f, 0.28f, 0.27f)), new Vector3(-20, 0, 0), "Lock").GetComponent<Renderer>();
            Build.Sym[] rev = { Build.Sym.Star, Build.Sym.Moon, Build.Sym.Eye, Build.Sym.Sun };
            for (int i = 0; i < 4; i++)
            {
                var s = Build.Symbol(rev[i], transform, new Vector3(-0.98f + i * 0.25f, 1.35f, -0.5f), 0.25f, gold);
                s.transform.localEulerAngles = new Vector3(-20, 0, 0);
            }

            // Stage B: broken-star socket.
            socketRend = Build.Prim(PrimitiveType.Cylinder, transform, new Vector3(0.65f, 0.93f, -0.35f), new Vector3(0.55f, 0.04f, 0.55f), dark, name: "Socket").GetComponent<Renderer>();
            var cracked = Build.Symbol(Build.Sym.Star, transform, new Vector3(0.65f, 0.98f, -0.35f), 0.45f, Build.Mat(new Color(0.45f, 0.42f, 0.4f)));
            cracked.transform.localEulerAngles = new Vector3(90, 0, 0);
            Destroy(cracked.transform.GetChild(4).gameObject); // the missing point

            // Stage C: four plates on the back slab (hidden until stage C).
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 2.3f, 2.8f), new Vector3(2.8f, 2.8f, 0.1f), Build.Mat(new Color(0.18f, 0.18f, 0.22f)), name: "Slab");
            plateGroup = new GameObject("Plates").transform;
            plateGroup.SetParent(transform, false);
            plateGroup.localPosition = new Vector3(0, 2.3f, 2.65f);
            for (int i = 0; i < 4; i++)
                plates[i] = MakePlate(plateGroup, PlateOffsets[i], (Build.Sym)i, plateStep[i], gold);
            plateGroup.gameObject.SetActive(false);

            // Floor sigil that burns in on completion.
            var floorSigil = new GameObject("FloorSigil").transform;
            floorSigil.SetParent(transform, false);
            floorSigil.localPosition = new Vector3(0, 0.02f, -2.2f);
            floorSigil.localEulerAngles = new Vector3(90, 0, 0);
            for (int i = 0; i < 4; i++) MakePlate(floorSigil, PlateOffsets[i], (Build.Sym)i, CorrectStep[i], Build.Glow(new Color(1f, 0.5f, 0.15f), 0f));
            sigilFloor = floorSigil.GetComponentsInChildren<Renderer>();
            foreach (var c in floorSigil.GetComponentsInChildren<Collider>()) Destroy(c);

            RenderSigilTexture();
        }

        // A plate = a symbol plus a "chain link" bar that points down at step 0.
        Transform MakePlate(Transform parent, Vector3 pos, Build.Sym sym, int step, Material m)
        {
            var t = new GameObject("Plate_" + sym).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localEulerAngles = new Vector3(0, 0, step * 90);
            Build.Prim(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.62f, 0.02f, 0.62f), Build.Mat(new Color(0.25f, 0.22f, 0.2f)), new Vector3(90, 0, 0));
            Build.Symbol(sym, t, new Vector3(0, 0, -0.04f), 0.55f, m);
            Build.Prim(PrimitiveType.Cube, t, new Vector3(0, -0.4f, -0.03f), new Vector3(0.1f, 0.3f, 0.05f), m, name: "Link");
            return t;
        }

        // The letter's sigil, rendered once from a hidden model, shown when the player opens the letter.
        void RenderSigilTexture()
        {
            var root = new GameObject("SigilModel").transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0, -60, 0);
            var ink = Build.Glow(new Color(0.25f, 0.12f, 0.05f), 0.2f);
            for (int i = 0; i < 4; i++)
            {
                var p = MakePlate(root, PlateOffsets[i], (Build.Sym)i, CorrectStep[i], ink);
                Destroy(p.GetChild(0).gameObject); // no stone disc, just ink lines
            }
            var cam = new GameObject("SigilCam").AddComponent<Camera>();
            cam.transform.SetParent(transform, false);
            cam.transform.localPosition = new Vector3(0, -60, -5);
            cam.orthographic = true; cam.orthographicSize = 1.3f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.82f, 0.74f, 0.55f);
            cam.cullingMask = ~0;
            cam.enabled = false;
            var amb = new GameObject("SigilLight").AddComponent<Light>();
            amb.transform.SetParent(cam.transform, false);
            amb.type = LightType.Directional; amb.intensity = 0.4f;
            sigilTex = new RenderTexture(512, 512, 16);
            cam.targetTexture = sigilTex;
            cam.Render();
            root.gameObject.SetActive(false);
            amb.enabled = false;
        }

        void OnDestroy() { if (sigilTex != null) sigilTex.Release(); }

        public override void OnWorldClick(RaycastHit hit)
        {
            base.OnWorldClick(hit);
            if (stage != 2) return;
            for (int i = 0; i < 4; i++)
                if (hit.transform.IsChildOf(plates[i]))
                {
                    plateStep[i] = (plateStep[i] + 1) % 4;
                    Sfx.Play(Sfx.Turn);
                    CheckPlates();
                    return;
                }
        }

        void CheckPlates()
        {
            for (int i = 0; i < 4; i++) if (plateStep[i] != CorrectStep[i]) return;
            stage = 3;
            Solve();
        }

        void SubmitLock()
        {
            string v = "" + code[0] + code[1] + code[2] + code[3];
            if (v == def.solution)
            {
                Build.SetGlow(lockRend, new Color(0.4f, 1f, 0.5f), 1f);
                stage = 1;
                gm.Toast("The lock sinks into the altar. The broken star waits.");
            }
            else Wrong("The altar does not answer.");
        }

        void UseFragment()
        {
            if (!gm.HasItem("star_fragment")) { gm.Toast("You have nothing that fits here."); return; }
            socketStar = Build.Symbol(Build.Sym.Star, transform, new Vector3(0.65f, 1.0f, -0.35f), 0.46f, Build.Glow(Build.Gold, 1.5f));
            socketStar.transform.localEulerAngles = new Vector3(90, 0, 0);
            Build.SetGlow(socketRend, Build.Gold, 0.8f);
            stage = 2;
            plateGroup.gameObject.SetActive(true);
            gm.Toast("The star is whole. Four plates rise behind the altar.");
        }

        void Update()
        {
            for (int i = 0; i < 4; i++)
                plates[i].localRotation = Quaternion.Slerp(plates[i].localRotation, Quaternion.Euler(0, 0, plateStep[i] * 90), Time.deltaTime * 10f);
            if (stage == 3)
                foreach (var r in sigilFloor) Build.SetGlow(r, new Color(1f, 0.5f, 0.15f), Mathf.MoveTowards(r.material.GetColor("_EmissionColor").maxColorComponent, 3f, Time.deltaTime));
        }

        public override void DrawControls(Rect p)
        {
            float y = p.y + 20;
            string[] stageNames = { "Stage A — The Lock", "Stage B — The Broken Star", "Stage C — The Sigil", "The chain is closed." };
            gm.Text(new Rect(p.x + 30, y - 10, 400, 30), stageNames[stage], gm.GoldStyle);
            if (gm.Btn(new Rect(p.xMax - 200, y + 30, 170, 55), "The Letter")) gm.ShowImage(sigilTex, "The Letter's Sigil");

            if (stage == 0)
            {
                float x0 = p.x + 450;
                for (int i = 0; i < 4; i++)
                {
                    float x = x0 + i * 85;
                    if (gm.Btn(new Rect(x, y - 10, 65, 35), "▲")) code[i] = (code[i] + 1) % 10;
                    GUI.Label(new Rect(x, y + 25, 65, 45), code[i].ToString(), new GUIStyle(gm.GoldStyle) { fontSize = 32, alignment = TextAnchor.MiddleCenter });
                    if (gm.Btn(new Rect(x, y + 70, 65, 35), "▼")) code[i] = (code[i] + 9) % 10;
                }
                if (gm.Btn(new Rect(x0 + 350, y + 22, 140, 55), "Press")) SubmitLock();
            }
            else if (stage == 1)
            {
                if (gm.Btn(new Rect(p.x + 450, y + 25, 300, 60), gm.HasItem("star_fragment") ? "Use: Star Fragment" : "Use item...")) UseFragment();
            }
            else if (stage == 2)
            {
                gm.Text(new Rect(p.x + 30, y + 40, 700, 60), "Tap a plate to turn it. Make the shape from the letter.", gm.BodyStyle);
            }
        }
    }
}
