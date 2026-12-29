using UnityEngine;

namespace TheChain
{
    // The Symbol Chamber: one big room, several linked puzzles.
    //   1. Levers: set the three levers like the mural (up, down, up). The cage opens: the TROWEL.
    //   2. Dig in the sand pit with the trowel: the STAR POINT.
    //   3. Fit the point into the cracked star: a slab opens below it: the EYE STONE.
    //   4. Set the eye stone into the eye on the south wall. It casts a beam onto a mirror:
    //      turn the mirror until the beam lights the three moons. The door's wheels wake up.
    //   5. Turn the wheels to SUN, EYE, MOON (the inscription). The great door opens on part 3 of the Chain Stone.
    public partial class TempleLevel
    {
        readonly bool[] leverUp = new bool[3];
        static readonly bool[] LeverTarget = { true, false, true };
        readonly Transform[] leverPivot = new Transform[3];
        GameObject cageBars, trowel, sandMound, starPointInSand, starPointFixed, starSlab, eyeStoneInNiche, eyeStoneSet, gem3;
        Transform mirror; LineBeam beamIn, beamOut;
        Renderer[] moons = new Renderer[3];
        int mirrorDir = 6, digs;
        const int MirrorTarget = 1;
        static readonly Vector3 MirrorPos = new Vector3(21, 1.6f, -3);
        static readonly Vector3 EyePos = new Vector3(21, 1.6f, -9.8f);

        bool Flag(string f) => gm.HasFlag(f) || Solved(Door);

        void BuildSymbolChamber()
        {
            // Shell: 10 x 14. West door from the hall, the great door north.
            Cube(new Vector3(24, -0.1f, -3), new Vector3(10, 0.2f, 14), floorMat, "Floor");
            WallX(4, 19, 29, H, new Gap(24, 3));
            WallX(-10, 19, 29, H, new Gap(23, 1.8f)); // down to the ossuary
            WallZ(29, -10, 4, H);
            WallZ(19, -10, 4, H, new Gap(0, 2));
            AddArea(Door, new Rect(19, -10, 10, 14));
            Look.Torch(transform, new Vector3(22.0f, 2.4f, 3.75f));
            Look.Torch(transform, new Vector3(26.0f, 2.4f, 3.75f));
            Lamp(new Vector3(24, 2.6f, -6.5f));

            BuildGreatDoor();
            BuildLevers();
            BuildSandPit();
            BuildCrackedStar();
            BuildEyeAndMirror();

            Shard(Door, new Vector3(28.3f, 0.3f, -9.3f));
        }

        // ---------------- The great door, its wheels and the inscription ----------------

        void BuildGreatDoor()
        {
            g3 = MakeGate(new Vector3(24, 0, 4), 3, true, Look.Stone(new Color(0.4f, 0.37f, 0.35f)), "GreatDoor");
            var wheelMat = Build.Mat(new Color(0.25f, 0.22f, 0.2f));
            string[] which = { "Turn the left wheel", "Turn the middle wheel", "Turn the right wheel" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                float x = 23f + i;
                Build.Prim(PrimitiveType.Cylinder, g3.transform, new Vector3(x - 24, 1.6f, -0.2f), new Vector3(0.8f, 0.04f, 0.8f), wheelMat, new Vector3(90, 0, 0), "Wheel" + i);
                wheelSym[i] = new GameObject("Sym").transform;
                wheelSym[i].SetParent(g3.transform, false);
                wheelSym[i].localPosition = new Vector3(x - 24, 1.6f, -0.26f);
                wheelLabel[i] = Build.Text("", g3.transform, new Vector3(x - 24, 1.05f, -0.2f), 0.014f, Build.Gold);
                Spot(new Vector3(x, 0, 3.15f), which[i], () => TurnWheel(k), 0.75f, 2.4f);
            }

            var faint = new Color(0.85f, 0.75f, 0.5f);
            Cube(new Vector3(20.8f, 1.6f, 3.82f), new Vector3(1.9f, 1.2f, 0.05f), Look.Stone(new Color(0.5f, 0.46f, 0.4f)));
            Words("Only the light you found may begin.\nThe one who sees stands between.\nThe night closes the path.", new Vector3(20.8f, 1.6f, 3.78f), 0.011f, faint);
            Spot(new Vector3(20.8f, 0, 3.1f), "Read the inscription", () => ShowNote("The Inscription",
                "\"Only the light you found may begin.\"\n\"The one who sees stands between.\"\n\"The night closes the path.\""), 0.9f, 2.4f);

            // Part 3 of the Chain Stone waits in the doorway, behind the door.
            gem3 = Gems.Make(Gems.Water, transform, new Vector3(24, 1.2f, 4.9f), 0.2f, false);
            foreach (var r in gem3.GetComponentsInChildren<Renderer>()) r.material = Build.Glow(new Color(0.9f, 0.3f, 1f), 1.8f);
            foreach (var l in gem3.GetComponentsInChildren<Light>()) l.color = new Color(0.9f, 0.3f, 1f);
            gem3.AddComponent<Spin>().speed = new Vector3(0, 60, 0);
            Pickup(gem3, "chain_gem_3", "You found PART 3 of the CHAIN STONE!").markerHeight = 0.4f;
            gem3.SetActive(Solved(Door) && !gm.HasItem("chain_gem_3") && !gm.HasFlag("gem3_taken"));

            if (Solved(Door)) { wheel[0] = 0; wheel[1] = 1; wheel[2] = 2; g3.Open(true); }
            ShowWheels();
        }

        void ShowWheels()
        {
            for (int i = 0; i < 3; i++)
            {
                foreach (Transform c in wheelSym[i]) Destroy(c.gameObject);
                SymbolAt(wheel[i], wheelSym[i], Vector3.zero, 0.55f, Flag("moons_lit") ? goldGlow : Build.Mat(new Color(0.45f, 0.4f, 0.3f)));
                wheelLabel[i].text = Loc.Shape(Loc.T(SymNames[wheel[i]]));
            }
        }

        void TurnWheel(int i)
        {
            if (Solved(Door)) return;
            if (!gm.HasFlag("moons_lit")) { gm.Toast("The wheels are locked. The door is dark, as if it waits for light."); return; }
            wheel[i] = (wheel[i] + 1) % 4;
            ShowWheels();
            Sfx.Play(Sfx.Turn);
            if (wheel[i] == 3) gm.Toast("The cracked Star slips out of place. It will not lock.");
            if (wheel[0] == 0 && wheel[1] == 1 && wheel[2] == 2)
            {
                g3.Open();
                gem3.SetActive(true);
                gm.SolvePuzzle(Door);
            }
        }

        // ---------------- Levers, the mural and the cage ----------------

        void BuildLevers()
        {
            var iron = Build.Mat(new Color(0.3f, 0.3f, 0.32f), 0.6f);
            var plate = Look.Stone(new Color(0.4f, 0.37f, 0.33f));
            for (int i = 0; i < 3; i++)
            {
                float z = -6.4f - i * 0.6f;
                Cube(new Vector3(19.2f, 1.2f, z), new Vector3(0.1f, 0.5f, 0.3f), plate);
                leverPivot[i] = new GameObject("LeverPivot" + i).transform;
                leverPivot[i].SetParent(transform, false);
                leverPivot[i].position = new Vector3(19.28f, 1.2f, z);
                Build.Prim(PrimitiveType.Cylinder, leverPivot[i], new Vector3(0, 0.22f, 0), new Vector3(0.06f, 0.22f, 0.06f), iron, name: "Lever" + i);
                Build.Prim(PrimitiveType.Sphere, leverPivot[i], new Vector3(0, 0.46f, 0), Vector3.one * 0.12f, Build.Mat(new Color(0.55f, 0.15f, 0.1f)), name: "Lever" + i);
                leverUp[i] = Flag("levers_done") ? LeverTarget[i] : false;
            }
            ShowLevers();

            // Mural: three keepers, arms raised, lowered, raised.
            var m = Look.Stone(new Color(0.5f, 0.46f, 0.4f));
            Cube(new Vector3(25.5f, 1.6f, -9.83f), new Vector3(2.2f, 1.4f, 0.05f), m, "Mural");
            var gold = Build.Glow(Build.Gold, 0.9f);
            for (int i = 0; i < 3; i++)
            {
                // seen from the room, left to right = east to west... the viewer faces south, so +x is on the left
                float x = 26.2f - i * 0.7f;
                NoColliders(Flat(PrimitiveType.Capsule, new Vector3(x, 1.45f, -9.8f), new Vector3(0.18f, 0.3f, 0.05f), gold));
                NoColliders(Flat(PrimitiveType.Sphere, new Vector3(x, 1.95f, -9.8f), Vector3.one * 0.16f, gold));
                bool up = LeverTarget[i];
                foreach (var side in new[] { -1, 1 })
                    NoColliders(Flat(PrimitiveType.Cube, new Vector3(x + side * 0.15f, up ? 1.85f : 1.3f, -9.8f), new Vector3(0.05f, 0.3f, 0.04f), gold, new Vector3(0, 0, side * (up ? 20 : -20))));
            }
            Words("The keepers greet the light.", new Vector3(25.5f, 1.05f, -9.8f), 0.009f, new Color(0.85f, 0.75f, 0.5f), new Vector3(0, 180, 0));
            Spot(new Vector3(25.5f, 0, -8.9f), "Look at the mural", () => ShowNote("The Mural",
                "Three stone keepers stand side by side. From left to right: the first raises his arms, the second lowers them, the third raises them.\n\nBelow: \"The keepers greet the light.\""), 1.0f, 2.4f);

            // The cage in the south-west corner, with a trowel inside.
            var cage = Group("Cage", new Vector3(20.0f, 0, -9.0f));
            Part(cage, PrimitiveType.Cube, new Vector3(0, 0.05f, 0), new Vector3(1.0f, 0.1f, 1.0f), iron);
            Part(cage, PrimitiveType.Cube, new Vector3(0, 1.1f, 0), new Vector3(1.0f, 0.06f, 1.0f), iron);
            cageBars = new GameObject("CageBars");
            cageBars.transform.SetParent(cage, false);
            for (int i = 0; i < 6; i++)
            {
                Part(cageBars.transform, PrimitiveType.Cylinder, new Vector3(-0.45f + i * 0.18f, 0.58f, 0.48f), new Vector3(0.04f, 0.5f, 0.04f), iron, "CageBars");
                Part(cageBars.transform, PrimitiveType.Cylinder, new Vector3(0.48f, 0.58f, -0.45f + i * 0.18f), new Vector3(0.04f, 0.5f, 0.04f), iron, "CageBars");
            }
            trowel = new GameObject("Trowel");
            trowel.transform.SetParent(cage, false);
            trowel.transform.localPosition = new Vector3(0, 0.15f, 0);
            Part(trowel.transform, PrimitiveType.Cube, new Vector3(0.1f, 0, 0), new Vector3(0.22f, 0.02f, 0.14f), Build.Mat(new Color(0.6f, 0.6f, 0.62f), 0.7f), "Trowel");
            Part(trowel.transform, PrimitiveType.Cylinder, new Vector3(-0.1f, 0, 0), new Vector3(0.04f, 0.1f, 0.04f), woodMat, "Trowel", new Vector3(0, 0, 90));
            cageBars.SetActive(!Flag("levers_done"));
            trowel.SetActive(!gm.HasItem("trowel") && !Flag("dug"));

            Spot(new Vector3(20.3f, 0, -7.4f), "Look closer: Levers", () => OpenInspect(new Inspect
            {
                title = "Levers",
                eyes = new[] { new Vector3(21.6f, 1.6f, -6.9f), new Vector3(21.2f, 1.3f, -8.2f) },
                looks = new[] { new Vector3(19.3f, 1.25f, -7.0f), new Vector3(20.0f, 0.4f, -9.0f) },
                tap = TapLevers,
            }), 1.3f, 2.0f);
        }

        void ShowLevers()
        {
            for (int i = 0; i < 3; i++) leverPivot[i].localEulerAngles = new Vector3(0, 0, leverUp[i] ? -35 : -145);
        }

        void TapLevers(string part)
        {
            if (part.StartsWith("Lever"))
            {
                if (Flag("levers_done")) { gm.Toast("The levers are locked in place."); return; }
                int i = part[5] - '0';
                leverUp[i] = !leverUp[i];
                ShowLevers();
                Sfx.Play(Sfx.Turn, 0.6f);
                for (int k = 0; k < 3; k++) if (leverUp[k] != LeverTarget[k]) return;
                gm.SetFlag("levers_done");
                cageBars.SetActive(false);
                Sfx.Play(Sfx.Solve, 0.7f);
                gm.Toast("Clunk. The cage bars rise into the ceiling.");
                SetView(1);
            }
            else if (part == "CageBars") gm.Toast("Iron bars. Something inside works them.");
            else if (part == "Trowel" && trowel.activeSelf)
            {
                if (cageBars.activeSelf) { gm.Toast("You can't reach it through the bars."); return; }
                trowel.SetActive(false);
                Take("trowel", "You take a small TROWEL.");
            }
        }

        // ---------------- The sand pit ----------------

        void BuildSandPit()
        {
            var sp = Group("SandPit", new Vector3(26.5f, 0, -6.5f));
            var stone = Look.Stone(new Color(0.42f, 0.4f, 0.37f));
            var sand = Build.Mat(new Color(0.78f, 0.66f, 0.45f));
            Part(sp, PrimitiveType.Cube, new Vector3(0, 0.15f, 0.8f), new Vector3(1.8f, 0.3f, 0.15f), stone);
            Part(sp, PrimitiveType.Cube, new Vector3(0, 0.15f, -0.8f), new Vector3(1.8f, 0.3f, 0.15f), stone);
            Part(sp, PrimitiveType.Cube, new Vector3(0.85f, 0.15f, 0), new Vector3(0.15f, 0.3f, 1.6f), stone);
            Part(sp, PrimitiveType.Cube, new Vector3(-0.85f, 0.15f, 0), new Vector3(0.15f, 0.3f, 1.6f), stone);
            Part(sp, PrimitiveType.Cube, new Vector3(0, 0.12f, 0), new Vector3(1.6f, 0.2f, 1.5f), sand, "Sand");
            sandMound = Part(sp, PrimitiveType.Sphere, new Vector3(0.3f, 0.22f, -0.2f), new Vector3(0.7f, 0.25f, 0.6f), sand, "Sand");
            starPointInSand = Part(sp, PrimitiveType.Cube, new Vector3(0.3f, 0.25f, -0.2f), new Vector3(0.08f, 0.04f, 0.2f), Build.Mat(new Color(0.8f, 0.75f, 0.6f)), "StarPoint", new Vector3(0, 30, 0));
            sandMound.SetActive(!Flag("dug"));
            starPointInSand.SetActive(Flag("dug") && !gm.HasItem("star_point") && !Flag("star_fixed"));

            Spot(new Vector3(26.5f, 0, -5.0f), "Look closer: Sand Pit", () => OpenInspect(new Inspect
            {
                title = "Sand Pit",
                eyes = new[] { new Vector3(26.5f, 1.5f, -5.3f) },
                looks = new[] { new Vector3(26.6f, 0.15f, -6.6f) },
                tap = part =>
                {
                    if (part == "StarPoint" && starPointInSand.activeSelf)
                    {
                        starPointInSand.SetActive(false);
                        Take("star_point", "You take a broken STAR POINT, carved from pale stone.");
                        return;
                    }
                    if (part != "Sand" || Flag("dug")) { if (part == "Sand") gm.Toast("Only sand now."); return; }
                    if (!gm.HasItem("trowel")) { gm.Toast("Fine sand. Something is buried here, but your hands slip. You need a tool."); return; }
                    digs++;
                    Sfx.Play(Sfx.Click, 0.6f);
                    sandMound.transform.localScale = Vector3.Scale(sandMound.transform.localScale, new Vector3(1, 0.6f, 1));
                    if (digs < 3) { gm.Toast(digs == 1 ? "You dig into the sand." : "Your trowel scrapes stone!"); return; }
                    gm.SetFlag("dug"); gm.TakeItem("trowel");
                    sandMound.SetActive(false);
                    starPointInSand.SetActive(true);
                    gm.Toast("Under the sand: a broken point of a stone star.");
                }
            }), 1.3f, 0.8f);
        }

        // ---------------- The cracked star and its hidden slab ----------------

        void BuildCrackedStar()
        {
            var starRoot = new GameObject("CrackedStar").transform;
            starRoot.SetParent(transform, false);
            starRoot.position = new Vector3(28.8f, 1.9f, 0);
            starRoot.localEulerAngles = new Vector3(0, 90, 0);
            var star = SymbolAt(3, starRoot, Vector3.zero, 1.0f, Build.Mat(new Color(0.8f, 0.75f, 0.6f)));
            starPointFixed = star.transform.GetChild(0).gameObject; // the broken point
            starPointFixed.SetActive(Flag("star_fixed"));
            if (Flag("star_fixed")) foreach (var r in star.GetComponentsInChildren<Renderer>()) Build.SetGlow(r, Build.Gold, 1.5f);
            var hit = Cube(new Vector3(28.82f, 1.9f, 0), new Vector3(0.05f, 1.1f, 1.1f), Build.Mat(new Color(0, 0, 0, 0)), "Star");
            hit.GetComponent<Renderer>().enabled = false;

            // Niche below the star, closed by a slab
            Cube(new Vector3(28.84f, 0.8f, 0), new Vector3(0.04f, 0.5f, 0.6f), Build.Mat(new Color(0.08f, 0.06f, 0.05f)));
            eyeStoneInNiche = Flat(PrimitiveType.Sphere, new Vector3(28.7f, 0.75f, 0), Vector3.one * 0.18f, Build.Glow(new Color(0.3f, 0.7f, 1f), 1.5f));
            eyeStoneInNiche.name = "EyeStone";
            starSlab = Cube(new Vector3(28.78f, 0.8f, 0), new Vector3(0.06f, 0.54f, 0.64f), wallMat, "Slab");
            starSlab.SetActive(!Flag("star_fixed"));
            eyeStoneInNiche.SetActive(Flag("star_fixed") && !gm.HasItem("eye_stone") && !Flag("eye_set"));

            Spot(new Vector3(27.6f, 0, 0), "Look closer: Cracked Star", () => OpenInspect(new Inspect
            {
                title = "Cracked Star",
                eyes = new[] { new Vector3(27.2f, 1.6f, 0) },
                looks = new[] { new Vector3(28.8f, 1.35f, 0) },
                tap = part =>
                {
                    switch (part)
                    {
                        case "Star":
                            if (Flag("star_fixed")) { gm.Toast("The star is whole again."); break; }
                            if (!gm.HasItem("star_point")) { ShowNote("The Cracked Star", "A star with five points. One point has broken off, and it is nowhere to be seen."); break; }
                            gm.TakeItem("star_point"); gm.SetFlag("star_fixed");
                            starPointFixed.SetActive(true);
                            foreach (var r in starPointFixed.transform.parent.GetComponentsInChildren<Renderer>()) Build.SetGlow(r, Build.Gold, 1.5f);
                            starSlab.SetActive(false); eyeStoneInNiche.SetActive(true);
                            Sfx.Play(Sfx.Solve, 0.7f);
                            gm.Toast("The point clicks into place. The star glows, and a slab below it slides away!", 4f);
                            break;
                        case "Slab": gm.Toast("A stone slab, fitted tight under the star."); break;
                        case "EyeStone":
                            eyeStoneInNiche.SetActive(false);
                            Take("eye_stone", "You take the EYE STONE. Light moves inside it.");
                            break;
                    }
                }
            }), 1.3f, 2.6f);
        }

        // ---------------- The eye, the mirror and the moons ----------------

        void BuildEyeAndMirror()
        {
            // The eye carving on the south wall, with an empty socket
            SymbolAt(1, transform, EyePos + new Vector3(0, 0, -0.02f), 0.6f, Build.Mat(new Color(0.8f, 0.75f, 0.6f)));
            var socket = Cube(EyePos + new Vector3(0, 0, 0.04f), new Vector3(0.6f, 0.6f, 0.05f), Build.Mat(new Color(0, 0, 0, 0)), "EyeSocket");
            socket.GetComponent<Renderer>().enabled = false;
            eyeStoneSet = Flat(PrimitiveType.Sphere, EyePos + new Vector3(0, 0, 0.08f), Vector3.one * 0.16f, Build.Glow(new Color(0.3f, 0.7f, 1f), 2.5f));
            NoColliders(eyeStoneSet);
            eyeStoneSet.SetActive(Flag("eye_set"));
            Spot(new Vector3(21, 0, -8.6f), "Look closer: Eye", () => OpenInspect(new Inspect
            {
                title = "Eye",
                eyes = new[] { new Vector3(21, 1.6f, -8.3f) },
                looks = new[] { EyePos },
                tap = part =>
                {
                    if (part != "EyeSocket") return;
                    if (Flag("eye_set")) { gm.Toast("The eye shines a beam of light across the room."); return; }
                    if (!gm.HasItem("eye_stone")) { ShowNote("The Eye", "A great carved eye. Its pupil is an empty round socket.\n\nAcross the room stands a bronze mirror."); return; }
                    gm.TakeItem("eye_stone"); gm.SetFlag("eye_set");
                    eyeStoneSet.SetActive(true);
                    Sfx.Play(Sfx.Solve, 0.7f);
                    gm.Toast("The eye opens! A beam of light strikes the mirror.", 4f);
                    UpdateBeam();
                }
            }), 1.2f, 2.3f);

            // The mirror on a stand
            Flat(PrimitiveType.Cylinder, new Vector3(MirrorPos.x, 0.6f, MirrorPos.z), new Vector3(0.12f, 0.6f, 0.12f), Build.Mat(new Color(0.45f, 0.32f, 0.18f), 0.5f));
            mirror = new GameObject("Mirror").transform;
            mirror.SetParent(transform, false);
            mirror.position = MirrorPos;
            var face = Build.Prim(PrimitiveType.Cube, mirror, Vector3.zero, new Vector3(0.7f, 0.7f, 0.05f), Build.Mat(new Color(0.85f, 0.8f, 0.65f), 0.95f), name: "MirrorFace");
            Use(face, "Turn the mirror", TurnMirror, 1.6f, 0.7f);

            // The moons on the north wall, right of the door
            var faint = new Color(0.85f, 0.75f, 0.5f);
            for (int i = 0; i < 3; i++)
            {
                var g = Flat(PrimitiveType.Cylinder, new Vector3(27.25f + i * 0.6f, 1.6f, 3.83f), new Vector3(0.4f, 0.02f, 0.4f), Build.Glow(new Color(0.75f, 0.8f, 1f), 0.15f), new Vector3(90, 0, 0));
                NoColliders(g);
                moons[i] = g.GetComponent<Renderer>();
            }
            Words("I  II  III", new Vector3(27.85f, 1.1f, 3.8f), 0.012f, faint);
            Spot(new Vector3(27.85f, 0, 3.0f), "Examine the moons", () => ShowNote("The Moons",
                gm.HasFlag("moons_lit") || Solved(Door) ? "The three moons shine. Behind the great door, something hums." : "Three dark moons, marked I, II and III. They look like they are waiting to catch the light."), 1.0f, 2.4f);

            beamIn = new LineBeam(transform, new Color(0.5f, 0.85f, 1f));
            beamOut = new LineBeam(transform, new Color(0.5f, 0.85f, 1f));
            if (Flag("moons_lit")) mirrorDir = MirrorTarget;
            UpdateBeam();
        }

        void TurnMirror()
        {
            if (Flag("moons_lit")) { gm.Toast("The mirror is locked in place. The moons shine."); return; }
            mirrorDir = (mirrorDir + 1) % 8;
            Sfx.Play(Sfx.Turn, 0.6f);
            UpdateBeam();
            if (!gm.HasFlag("eye_set")) { gm.Toast("The mirror turns. Nothing shines on it."); return; }
            if (mirrorDir == MirrorTarget)
            {
                gm.SetFlag("moons_lit");
                ShowWheels();
                Sfx.Play(Sfx.Solve, 0.7f);
                gm.Toast("The beam strikes the moons. They blaze, and the door's wheels glow!", 4f);
            }
        }

        void UpdateBeam()
        {
            float outYaw = mirrorDir * 45f;
            // The mirror faces halfway between the incoming light (from the south) and where it sends it.
            mirror.localEulerAngles = new Vector3(0, (180 + outYaw) / 2f, 0);
            bool on = Flag("eye_set");
            beamIn.Show(on, EyePos + new Vector3(0, 0, 0.1f), MirrorPos);
            if (!on) { beamOut.Show(false, Vector3.zero, Vector3.zero); }
            else
            {
                var dir = Quaternion.Euler(0, outYaw, 0) * Vector3.forward;
                var end = MirrorPos + dir * 12f;
                if (Physics.Raycast(MirrorPos + dir * 0.3f, dir, out var hit, 12f, ~(1 << 2), QueryTriggerInteraction.Ignore)) end = hit.point;
                beamOut.Show(true, MirrorPos, end);
            }
            bool lit = Flag("moons_lit");
            foreach (var m in moons) Build.SetGlow(m, lit ? new Color(0.75f, 0.85f, 1f) : new Color(0.75f, 0.8f, 1f), lit ? 2.5f : 0.15f);
        }

        // A thin glowing rod between two points.
        class LineBeam
        {
            readonly GameObject g;
            public LineBeam(Transform parent, Color c)
            {
                g = Build.Prim(PrimitiveType.Cylinder, parent, Vector3.zero, Vector3.one, Build.Glow(c, 2.5f), name: "Beam");
                foreach (var col in g.GetComponentsInChildren<Collider>()) Object.Destroy(col);
                g.SetActive(false);
            }
            public void Show(bool on, Vector3 a, Vector3 b)
            {
                g.SetActive(on);
                if (!on) return;
                g.transform.position = (a + b) / 2;
                g.transform.rotation = Quaternion.FromToRotation(Vector3.up, b - a);
                g.transform.localScale = new Vector3(0.035f, (b - a).magnitude / 2, 0.035f);
            }
        }

        // ---------------- Hints for the step the player is on ----------------

        PuzzleDef SymbolHints()
        {
            if (Solved(Door)) return PillarHints();
            string step; string[] h;
            if (!gm.HasFlag("levers_done"))
            {
                step = "levers";
                h = new[] { "A trowel sits in the cage in the south-west corner. The levers next to it work the cage.",
                            "The mural on the south wall shows how the keepers hold their arms.",
                            "Set the levers: up, down, up." };
            }
            else if (!gm.HasItem("trowel") && !gm.HasFlag("dug"))
            { step = "trowel"; h = new[] { "The cage is open.", "Take the trowel from the cage.", "Look closer at the levers, turn to the cage and tap the trowel." }; }
            else if (!gm.HasItem("star_point") && !gm.HasFlag("star_fixed"))
            { step = "dig"; h = new[] { "Something is buried in this room.", "Dig in the sand pit with the trowel.", "Look closer at the sand pit and tap the sand three times, then take the star point." }; }
            else if (!gm.HasFlag("star_fixed"))
            { step = "star"; h = new[] { "The star point belongs to something broken.", "The cracked star on the east wall is missing a point.", "Look closer at the cracked star and tap it." }; }
            else if (!gm.HasItem("eye_stone") && !gm.HasFlag("eye_set"))
            { step = "slab"; h = new[] { "Fixing the star opened something.", "Look below the star.", "Take the eye stone from the niche under the star." }; }
            else if (!gm.HasFlag("eye_set"))
            { step = "eye"; h = new[] { "The eye stone is the pupil of an eye.", "The great eye is carved on the south wall.", "Look closer at the eye and tap the empty socket." }; }
            else if (!gm.HasFlag("moons_lit"))
            { step = "mirror"; h = new[] { "The beam from the eye hits the mirror. Where should the light go?", "The three moons on the north wall are waiting for light.", "Turn the mirror until the beam points north-east, onto the moons." }; }
            else
            { step = "wheels"; h = new[] { "The wheels on the great door can turn now. Read the inscription.",
                                           "The light you found first was the Sun. The one who sees is the Eye. The night is the Moon.",
                                           "Set the wheels to SUN, EYE, MOON." }; }
            for (int i = 0; i < h.Length; i++) h[i] = Loc.T(h[i]);
            return new PuzzleDef { id = Door + "." + step, title = gm.Def(Door).title, hints = h, hintCosts = new[] { 0, 10, 20 } };
        }
    }
}
