using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // Floors, stairs and monsters, for the walkable temples.
    //   - A level is split into floors. Only the floor the player is on is switched on; stairs lead between them.
    //   - Each floor has a monster. It stalks the player, runs when it sees them, and catching them loses the floor.
    //   - The Keeper's Blade pushes it back and wounds it. The first one on a floor drops the key to the next floor and
    //     a power stone that makes the blade stronger. After a while a stronger monster takes its place.
    //   - Every monster killed also drops a gun: see ExploreLevel.Guns.cs.
    //   - It holds still while the player reads, looks closely at something or has a menu open.
    // Levels that add no floors (Library, Tower) are not affected.
    public abstract partial class ExploreLevel
    {
        protected class FloorPlan
        {
            public Rect[] area;                  // where the floor's rooms are, in the xz plane
            public Vector3 start; public float startYaw;  // where a lost player starts again
            public Vector3[] lairs;              // where monsters come from
            public MonsterBody.Kind kind;
            public string monster;               // its name
            public float hp, speed, size = 1;
            public string key, stone;            // what the first one drops (key = null on the top floor)
            public string openFlag;              // set once the stairs up are unlocked
            public string bossFlag;              // set once the floor's first monster has been beaten

            internal Transform root;
            internal NavGrid grid;
            internal int kills;
            internal bool dropped;
            internal float nextSpawn = -1;
            internal float hpLeft;           // wounds stay when the player is caught
        }

        protected readonly List<FloorPlan> floors = new List<FloorPlan>();
        FloorPlan floor;                             // the one the player is on

        const float SwingTime = 2.0f, SwingReach = 2.6f, CatchReach = 0.95f, StunTime = 0.8f, Respite = 75f;

        MonsterBody monster;
        float monsterHp, monsterMax, monsterSpeed;
        float alertUntil, stunUntil, graceUntil, nextFlood, nextSwing, nextBeat, stuckSince;
        Vector3 knock, stuckAt;
        bool alert, lost;
        float lostAt;
        Transform blade; Sword sword; float swingStart = -9, bladeWalk, bladeMoving; Vector3 bladeFrom;

        // Automated runs and films play the puzzles without monsters; -monster-test tests the monsters themselves.
        static bool? monstersOn;
        protected static bool MonstersOn
        {
            get
            {
                if (monstersOn == null)
                {
                    bool on = true;
                    foreach (var a in System.Environment.GetCommandLineArgs())
                        if (a != "-monster-test" && a.StartsWith("-") && (a.EndsWith("-test") || a == "-trailer" || a == "-capture" || a == "-explore-shots" || a == "-cold-shots")) on = false;
                    monstersOn = on;
                }
                return monstersOn.Value;
            }
        }

        protected string AreaStage => currentArea?.stageId;
        protected bool HasBlade => floors.Count > 0 && gm.HasItem("blade");
        // One for the blade, and one for every power stone won in this chapter.
        int Power { get { int p = 1; foreach (var f in floors) if (gm.HasItem(f.stone)) p++; return p; } }
        protected bool BossBeaten(int f) => !MonstersOn || gm.HasFlag(floors[f].bossFlag) || Solved(LastStage);
        protected bool FloorOpen(int f) => f == 0 || !MonstersOn || gm.HasFlag(floors[f - 1].openFlag) || Solved(LastStage);
        string LastStage => chapter.puzzles[chapter.puzzles.Length - 1].id;

        static bool Inside(FloorPlan f, Vector3 p) { foreach (var r in f.area) if (r.Contains(new Vector2(p.x, p.z))) return true; return false; }

        // ---------- Floors ----------

        // After the level is built: everything goes under its own floor, so other floors can be switched off.
        void SetupFloors()
        {
            if (floors.Count == 0) return;
            for (int i = 0; i < floors.Count; i++)
            {
                floors[i].root = new GameObject("Floor" + (i + 1)).transform;
                floors[i].root.SetParent(transform, false);
            }
            var children = new List<Transform>();
            foreach (Transform c in transform) children.Add(c);
            foreach (var c in children)
            {
                if (c == player.transform) continue;
                var f = floors.Find(x => c != x.root && Inside(x, c.position));
                if (f != null && !floors.Exists(x => x.root == c)) c.SetParent(f.root, true);
            }
            player.backSpeed = 0.6f; // no outrunning a monster backwards
            floor = null;
            foreach (var f in floors) f.root.gameObject.SetActive(false);
            UpdateFloor();
            graceUntil = Time.time + 2;
        }

        void UpdateFloor()
        {
            if (floors.Count == 0 || floors[0].root == null) return;
            var f = floors.Find(x => Inside(x, player.transform.position));
            if (f == null || f == floor) return;
            if (floor != null) floor.root.gameObject.SetActive(false);
            RemoveMonster();
            floor = f;
            f.root.gameObject.SetActive(true);
            if (MonstersOn) { MonsterBody.Prepare(f.kind); PrepareGuns(); nextBox = Mathf.Min(nextBox, Time.time + 2); }
            f.nextSpawn = Mathf.Max(f.nextSpawn, Time.time + (f == floors[0] ? 4 : 8));
        }

        // Stairs against a wall: `pos` is the foot of the stairs and `yaw` the way they lead. `to` is the floor index.
        protected void Stairs(Vector3 pos, float yaw, int from, int to, Vector3 arrive, float arriveYaw)
        {
            bool up = to > from;
            var g = new GameObject(up ? "StairsUp" : "StairsDown").transform;
            g.SetParent(transform, false);
            g.position = pos; g.eulerAngles = new Vector3(0, yaw, 0);
            var step = Look.Stone(new Color(0.55f, 0.5f, 0.44f));
            var black = Build.Mat(new Color(0.01f, 0.01f, 0.02f), 0);
            for (int i = 0; i < 5; i++)
            {
                float y = up ? 0.22f * (i + 1) : 0.06f;
                if (up) Build.Prim(PrimitiveType.Cube, g, new Vector3(0, y / 2, 0.17f + i * 0.34f), new Vector3(1.8f, y, 0.34f), step);
                else NoColliders(Build.Prim(PrimitiveType.Cube, g, new Vector3(0, 0.05f - i * 0.009f, 0.17f + i * 0.34f), new Vector3(1.8f, 0.02f, 0.3f), Build.Mat(new Color(0.42f, 0.38f, 0.34f) * (1 - i * 0.22f))));
            }
            NoColliders(Build.Prim(PrimitiveType.Cube, g, new Vector3(0, 1.45f, 1.62f), new Vector3(1.8f, 2.5f, 0.06f), black));
            foreach (var s in new[] { -1, 1 }) Build.Prim(PrimitiveType.Cube, g, new Vector3(s * 1.05f, 1.4f, 0.85f), new Vector3(0.3f, 2.8f, 1.7f), wallMat);
            Build.Prim(PrimitiveType.Cube, g, new Vector3(0, 2.75f, 0.15f), new Vector3(2.4f, 0.4f, 0.3f), wallMat);
            Build.Text(Loc.T("Floor") + " " + (to + 1), g, new Vector3(0, 2.75f, -0.03f), 0.03f, Build.Gold);

            // Bars, until the key turns
            GameObject bars = null;
            var src = floors[Mathf.Min(from, to)];
            if (up && !FloorOpen(to))
            {
                bars = new GameObject("Bars");
                bars.transform.SetParent(g, false);
                var iron = Build.Mat(new Color(0.25f, 0.25f, 0.28f), 0.6f);
                for (int i = 0; i < 7; i++) Build.Prim(PrimitiveType.Cylinder, bars.transform, new Vector3(-0.78f + i * 0.26f, 1.3f, 0), new Vector3(0.06f, 1.3f, 0.06f), iron);
                Build.Prim(PrimitiveType.Cube, bars.transform, new Vector3(0, 1.2f, -0.05f), new Vector3(0.35f, 0.4f, 0.12f), Build.Mat(Build.Gold, 0.6f));
            }
            Spot(g.TransformPoint(new Vector3(0, 0, -0.7f)), up ? "Climb the stairs" : "Go down the stairs", () =>
            {
                if (up && !FloorOpen(to))
                {
                    if (!gm.HasItem(src.key)) { gm.Toast("The stairs are barred. The monster on this floor carries the key.", 3.5f); return; }
                    gm.TakeItem(src.key);
                    gm.SetFlag(src.openFlag);
                    Sfx.Play(Sfx.Unlock); Haptics.Heavy();
                    gm.Toast("The key turns. The stairs are open!");
                }
                if (bars != null) bars.SetActive(false);
                MoveTo(arrive, arriveYaw);
                graceUntil = Time.time + 2;
            }, 1.4f, 2.2f);
        }

        // ---------- Things that help ----------

        // The Keeper's Blade, driven into a stone block. Taking it wakes the first monster.
        protected void BladeStand(Vector3 pos)
        {
            if (gm.HasItem("blade")) return;
            Cube(pos + Vector3.up * 0.4f, new Vector3(0.5f, 0.8f, 0.5f), wallMat, "BladeStand");
            var b = new GameObject("BladePickup");
            b.transform.SetParent(transform, false);
            b.transform.position = pos + Vector3.up * 1.4f;
            b.transform.localEulerAngles = new Vector3(4, 65, 176);
            Sword.Create(b.transform, false).SetPower(2);
            var c = b.AddComponent<BoxCollider>(); c.center = new Vector3(0, 0.15f, 0); c.size = new Vector3(0.35f, 0.9f, 0.35f); c.isTrigger = true;
            Pickup(b, "blade", "You take the KEEPER'S BLADE. Somewhere in the temple, something wakes up.").range = 1.6f;
        }


        // A charm: it breaks instead of the player when a monster catches them.
        protected void Charm(string id, Vector3 pos)
        {
            if (gm.HasItem(id) || gm.HasFlag("used_" + id)) return;
            var g = new GameObject("Charm");
            g.transform.SetParent(transform, false);
            g.transform.position = pos;
            var m = Build.Glow(new Color(0.4f, 1f, 0.6f), 1.6f);
            NoColliders(Build.Prim(PrimitiveType.Cube, g.transform, Vector3.zero, Vector3.one * 0.18f, m, new Vector3(45, 0, 45)));
            g.AddComponent<Spin>();
            var c = g.AddComponent<SphereCollider>(); c.radius = 0.3f; c.isTrigger = true;
            Pickup(g, id, "A GUARDIAN CHARM! If a monster catches you, it breaks instead of you.");
        }

        // A chest opened with a key: a charm and some coins.
        protected void KeyChest(Vector3 pos, float yaw, string name, string key, string openText, string lockedText, string charm, Color tint)
        {
            string flag = "chest_" + charm;
            var g = new GameObject(name).transform;
            g.SetParent(transform, false);
            g.position = pos; g.eulerAngles = new Vector3(0, yaw, 0);
            var metal = Build.Mat(tint, 0.6f);
            Build.Prim(PrimitiveType.Cube, g, new Vector3(0, 0.3f, 0), new Vector3(1.0f, 0.6f, 0.65f), woodMat);
            foreach (var x in new[] { -0.35f, 0.35f }) NoColliders(Build.Prim(PrimitiveType.Cube, g, new Vector3(x, 0.31f, 0), new Vector3(0.09f, 0.63f, 0.68f), metal));
            var lid = new GameObject("Lid").transform;
            lid.SetParent(g, false); lid.localPosition = new Vector3(0, 0.62f, 0.32f);
            Build.Prim(PrimitiveType.Cube, lid, new Vector3(0, 0.06f, -0.32f), new Vector3(1.05f, 0.14f, 0.7f), metal);
            if (gm.HasFlag(flag)) lid.localEulerAngles = new Vector3(-100, 0, 0);
            Spot(g.TransformPoint(new Vector3(0, 0, -0.8f)), openText, () =>
            {
                if (gm.HasFlag(flag)) { gm.Toast("The chest is empty now."); return; }
                if (key != null && !gm.HasItem(key)) { gm.Toast(lockedText); return; }
                if (key != null) gm.TakeItem(key);
                lid.localEulerAngles = new Vector3(-100, 0, 0);
                gm.Save.coins += 40;
                gm.SetFlag(flag);
                Take(charm, "Inside: 40 coins and a GUARDIAN CHARM! If a monster catches you, it breaks instead of you.");
                Sfx.Play(Sfx.Unlock);
                Juice.Burst(pos + Vector3.up * 0.8f, Build.Gold, 40);
            }, 1.2f, 1.1f);
        }

        string NextCharm()
        {
            foreach (var i in gm.Save.items) if (i.StartsWith("charm_")) return i;
            return null;
        }

        int Charms() { int n = 0; foreach (var i in gm.Save.items) if (i.StartsWith("charm_")) n++; return n; }

        static bool ShownInHud(string item) => item == "blade" || Gun.IsGun(item, out _) || item.StartsWith("charm_") || item.Contains("_stone_");

        protected static string MonsterItemText(string item)
        {
            if (item.Contains("_key_")) return "A heavy key, dropped by a monster. It opens the stairs to the next floor.";
            return "";
        }

        // ---------- The monster ----------

        void MonsterTick()
        {
            if (floors.Count == 0) return;
            UpdateFloor();
            UpdateBlade();
            UpdateGun();
            if (!MonstersOn || floor == null || lost) return;
            if (Busy || inspecting != null)
            {
                graceUntil = Mathf.Max(graceUntil, Time.time + 1f);
                floor.nextSpawn += Time.deltaTime;
                if (monster != null) { monster.speed = 0; stunUntil += Time.deltaTime; }
                return;
            }
            if (HasBlade && Input.GetKeyDown(KeyCode.F)) Attack();
            if (AnyGun && Input.GetKeyDown(KeyCode.Q)) NextGun();
            if (Held > 0 && Input.GetKeyDown(KeyCode.R)) Draw(0);
            BulletTick();

            if (monster == null)
            {
                if (gm.HasItem("blade") && Time.time > floor.nextSpawn) SpawnMonster();
                return;
            }

            var grid = floor.grid;
            grid.Refresh(70);
            if (Time.time > nextFlood) { nextFlood = Time.time + 0.25f; grid.Flood(player.transform.position); }

            var pos = monster.transform.position;
            var to = player.transform.position - pos; to.y = 0;
            float d = to.magnitude;
            bool sees = NavGrid.Sees(pos, player.transform.position);
            if ((sees && d < 14) || d < 3)
            {
                alertUntil = Time.time + 5f;
                if (!alert)
                {
                    alert = true;
                    Sfx.Play(Sfx.Growl, Mathf.Clamp01(1.2f - d / 20)); Haptics.Light();
                    if (!gm.HasFlag("seen_monster")) { gm.SetFlag("seen_monster"); gm.Toast("It has seen you. RUN, or strike it with the blade when it comes close!", 5f); }
                }
            }
            else if (Time.time > alertUntil) alert = false;

            Heartbeat(d);

            monster.stunned = Time.time < stunUntil;
            monster.running = alert && !monster.stunned;
            if (monster.stunned)
            {
                monster.speed = 0;
                var next = pos + knock * Time.deltaTime;
                if (NavGrid.Clear(pos, next + knock.normalized * 0.2f)) monster.transform.position = next;
                knock = Vector3.MoveTowards(knock, Vector3.zero, Time.deltaTime * 12);
                return;
            }
            if (Time.time < graceUntil) { monster.speed = 0; return; }

            if (d < CatchReach && NavGrid.Sees(pos, player.transform.position)) { Caught(); return; }

            var goal = d < 10 && sees && NavGrid.Clear(pos, player.transform.position) ? player.transform.position : grid.Step(pos);
            var dir = goal - pos; dir.y = 0;
            float v = alert ? monsterSpeed : monsterSpeed * 0.55f;
            monster.speed = v;
            if (dir.magnitude > 0.02f)
            {
                monster.transform.position = pos + Vector3.ClampMagnitude(dir.normalized * v * Time.deltaTime, dir.magnitude);
                monster.transform.rotation = Quaternion.RotateTowards(monster.transform.rotation, Quaternion.LookRotation(dir), 300 * Time.deltaTime);
            }
            // Never stay wedged against something.
            if ((monster.transform.position - stuckAt).magnitude > 0.3f) { stuckAt = monster.transform.position; stuckSince = Time.time; }
            else if (Time.time - stuckSince > 2.5f) { if (grid.Snap(pos, out var free)) monster.transform.position = free; stuckSince = Time.time; }
        }

        static void MeasureFloor(FloorPlan f)
        {
            if (f.grid != null) return;
            var b = f.area[0];
            foreach (var r in f.area) b = Rect.MinMaxRect(Mathf.Min(b.xMin, r.xMin), Mathf.Min(b.yMin, r.yMin), Mathf.Max(b.xMax, r.xMax), Mathf.Max(b.yMax, r.yMax));
            f.grid = new NavGrid(b);
        }

        void SpawnMonster()
        {
            var f = floor;
            MeasureFloor(f);
            f.grid.Flood(player.transform.position);
            // The lair farthest from the player that it can walk from.
            Vector3 at = Vector3.zero; float far = -1;
            foreach (var l in f.lairs)
            {
                float d = f.grid.Distance(l);
                if (!float.IsInfinity(d) && d > far) { far = d; at = l; }
            }
            if (far < 5) { f.nextSpawn = Time.time + 3; return; }
            f.grid.Snap(at, out at);
            monster = MonsterBody.Create(f.root, at, f.kind, f.size + Mathf.Min(f.kills, 4) * 0.05f);
            monster.target = cam.transform;
            monsterMax = monsterHp = f.kills == 0 ? f.hp : Mathf.Max(f.hp, Power * (3 + Mathf.Min(f.kills, 4)));
            if (f.hpLeft > 0) monsterHp = f.hpLeft;
            monsterSpeed = Mathf.Min(3.05f, f.speed + f.kills * 0.1f); // always a little slower than the player
            alert = false; stunUntil = 0; nextFlood = 0; stuckAt = at; stuckSince = Time.time;
            Sfx.Play(Sfx.Growl, 0.5f);
            gm.Toast(f.kills == 0 ? "Something moves in the dark..." : "Another monster has come. This one is stronger.", 3.5f);
        }

        void RemoveMonster()
        {
            if (monster != null) Destroy(monster.gameObject);
            monster = null; alert = false;
        }

        void Heartbeat(float d)
        {
            if (d > 12 || Time.time < nextBeat) return;
            nextBeat = Time.time + Mathf.Lerp(0.45f, 1.4f, d / 12);
            Sfx.Play(Sfx.Beat, Mathf.Lerp(0.9f, 0.15f, d / 12));
        }

        void Swing()
        {
            if (!HasBlade || Busy || inspecting != null || lost || Time.time < nextSwing) return;
            nextSwing = Time.time + SwingTime;
            swingStart = Time.time;
            Sfx.Play(Sfx.Swing, 0.7f);
            if (monster == null) return;
            var to = monster.transform.position - player.transform.position; to.y = 0;
            if (to.magnitude > SwingReach || Vector3.Dot(player.Forward, to.normalized) < 0.4f || !NavGrid.Sees(player.transform.position, monster.transform.position)) return;

            Wound(Power, to.normalized, StunTime, 6);
        }

        // dir = away from the player; push = how hard it is thrown back
        void Wound(float damage, Vector3 dir, float stun, float push)
        {
            monsterHp -= damage;
            monster.Hurt();
            Juice.Burst(monster.transform.position + Vector3.up * 1.4f - dir * 0.4f, new Color(0.6f, 0.85f, 1f), 40, 3f);
            Sfx.Play(Sfx.Hit); Haptics.Heavy();
            stunUntil = Mathf.Max(stunUntil, Time.time + stun);
            knock = dir * push;
            alert = true; alertUntil = Time.time + 6;
            if (monsterHp <= 0) Slay();
        }

        void Slay()
        {
            var f = floor;
            var at = monster.transform.position;
            monster.dying = true;
            monster.GetComponent<Collider>().enabled = false;
            monster = null; alert = false;
            f.kills++;
            f.hpLeft = 0;
            f.nextSpawn = Time.time + Respite;
            Sfx.Play(Sfx.Roar);
            Juice.Burst(at + Vector3.up, new Color(1f, 0.5f, 0.2f), 120, 4f, 0.09f);

            bool needKey = f.key != null && !gm.HasItem(f.key) && !gm.HasFlag(f.openFlag);
            bool needStone = !gm.HasItem(f.stone);
            f.grid.Snap(at, out at);
            string gun = DropGun(f, at);
            string also = gun == null ? " " + Loc.T("And a big box of bullets!") : " " + Loc.T("And a new gun:") + " " + Loc.T(gun) + "!";
            if (!f.dropped && (needKey || needStone))
            {
                f.dropped = true;
                if (needKey) DropKey(f.key, at + new Vector3(needStone ? -0.25f : 0, 0.5f, 0));
                if (needStone) DropStone(f.stone, at + new Vector3(needKey ? 0.25f : 0, 0.5f, 0));
                gm.Toast(Loc.T(needKey ? "You beat it! It dropped a KEY and a POWER STONE." : "You beat it! It dropped a POWER STONE.") + also, 5f);
            }
            else
            {
                gm.Save.coins += 15;
                gm.Toast(Loc.T("You beat it!") + " +15 " + Loc.T("coins") + "." + also, 5f);
            }
            gm.SetFlag(f.bossFlag);
        }

        GameObject Drop(string name, Vector3 pos)
        {
            var g = new GameObject(name);
            g.transform.SetParent(floor.root, false);
            g.transform.position = pos;
            g.AddComponent<Spin>();
            var c = g.AddComponent<SphereCollider>(); c.radius = 0.35f; c.isTrigger = true;
            var l = new GameObject("Glow").AddComponent<Light>();
            l.transform.SetParent(g.transform, false);
            l.type = LightType.Point; l.range = 3.5f; l.intensity = 1.8f; l.color = Build.Gold;
            return g;
        }

        void DropKey(string item, Vector3 pos)
        {
            var g = Drop("MonsterKey", pos);
            var m = Build.Glow(Build.Gold, 1f);
            void P(Vector3 p, Vector3 s) => NoColliders(Build.Prim(PrimitiveType.Cube, g.transform, p, s, m));
            P(new Vector3(0, 0.02f, 0), new Vector3(0.05f, 0.34f, 0.05f));
            P(new Vector3(0, 0.24f, 0), new Vector3(0.18f, 0.14f, 0.05f));
            P(new Vector3(0.07f, -0.12f, 0), new Vector3(0.1f, 0.04f, 0.05f));
            P(new Vector3(0.07f, -0.04f, 0), new Vector3(0.08f, 0.04f, 0.05f));
            Pickup(g, item, "You take the KEY. It opens the stairs to the next floor.");
        }

        void DropStone(string item, Vector3 pos)
        {
            var g = Drop("PowerStone", pos);
            NoColliders(Build.Prim(PrimitiveType.Cube, g.transform, Vector3.zero, Vector3.one * 0.2f, Build.Glow(new Color(1f, 0.35f, 0.15f), 1.8f), new Vector3(45, 0, 45)));
            Pickup(g, item, "You take the POWER STONE. The blade burns brighter: it hits harder now.");
        }

        void Caught()
        {
            var away = monster.transform.position - player.transform.position; away.y = 0;
            var charm = NextCharm();
            if (charm != null)
            {
                gm.TakeItem(charm); gm.SetFlag("used_" + charm);
                stunUntil = Time.time + 4; knock = away.normalized * 9; graceUntil = Time.time + 4;
                Juice.Burst(player.transform.position + Vector3.up * 1.2f + away.normalized, new Color(0.4f, 1f, 0.6f), 120, 4f, 0.09f);
                Sfx.Play(Sfx.Shatter); Haptics.Heavy();
                gm.Toast("Your charm breaks and throws the monster back. Run!", 4f);
                return;
            }
            lost = true; lostAt = Time.time;
            monster.speed = 0; monster.running = true; monster.stunned = false; monster.lunging = true;
            // Turn the player to face it.
            if (away.sqrMagnitude > 0.001f)
            {
                player.Turn(Mathf.DeltaAngle(player.Yaw, Quaternion.LookRotation(away).eulerAngles.y));
                monster.transform.rotation = Quaternion.LookRotation(-away);
                // a step back, so its face can be seen
                var back = player.transform.position + away.normalized * 1.15f; back.y = 0;
                if (NavGrid.Clear(monster.transform.position, back)) monster.transform.position = back;
            }
            follow.pitch = -3 - (floor.size + Mathf.Min(floor.kills, 4) * 0.05f - 1) * 110; // up to the face of the tall ones
            gm.Toast("", 0);
            Sfx.Play(Sfx.Roar); Haptics.Heavy();
        }

        // Start the floor again. Everything found and solved is kept, and so are the monster's wounds.
        void TryAgain()
        {
            lost = false;
            floor.hpLeft = monsterHp;
            RemoveMonster();
            floor.nextSpawn = Time.time + 10;
            follow.pitch = 14;
            MoveTo(floor.start, floor.startYaw);
            graceUntil = Time.time + 2;
        }

        // ---------- The blade in the player's hand ----------

        void UpdateBlade()
        {
            var moved = player.transform.position - bladeFrom; moved.y = 0; bladeFrom = player.transform.position;
            float d = Mathf.Min(moved.magnitude, 0.5f);
            bladeWalk += d;
            bladeMoving = Mathf.MoveTowards(bladeMoving, d > 0.001f ? 1 : 0, Time.deltaTime * 5);
            bool show = HasBlade && Held == 0 && !cinematic && !lost && inspecting == null;
            if (blade == null)
            {
                if (!show) return;
                blade = new GameObject("Blade").transform;
                blade.SetParent(cam.transform, false);
                sword = Sword.Create(blade, true);
            }
            blade.gameObject.SetActive(show);
            if (!show) return;
            sword.SetPower(Power);
            // it hangs lower until it is ready again
            sword.Hold((Time.time - swingStart) / 0.5f, bladeWalk, bladeMoving, Mathf.Clamp01((nextSwing - Time.time) * 4));
        }

        // ---------- GUI ----------

        Rect AttackRect => new Rect(vw - 230, RefHeight - 385, 190, 120);
        static Texture2D redTex;

        void DrawMonsterHud()
        {
            if (floors.Count == 0 || floor == null) return;
            var small = new GUIStyle(gm.SmallStyle) { alignment = Loc.Arabic ? TextAnchor.UpperRight : TextAnchor.UpperLeft };
            int n = floors.IndexOf(floor) + 1;
            string line = Loc.T("Floor") + " " + n + " / " + floors.Count;
            if (HasBlade) line += "    " + Loc.T("Blade") + ": " + Power + "    " + Loc.T("Charms") + ": " + Charms();
            gm.Text(new Rect(16, 80, 310, 24), line, small, false);
            if (MonstersOn) gm.Text(new Rect(16, 102, 310, 44), Goal(n - 1), small);

            if (HasBlade && inspecting == null)
            {
                float ready = Held > 0 ? Mathf.Clamp01(1 - (nextShot - Time.time) / Gun.All[Held - 1].wait) : Mathf.Clamp01(1 - (nextSwing - Time.time) / SwingTime);
                var c = GUI.color;
                GUI.color = new Color(1, 1, 1, ready < 1 ? 0.45f : 1f);
                GUI.Box(AttackRect, GUIContent.none, gm.ButtonStyle);
                gm.Text(AttackRect, Held > 0 ? "Shoot" : "Attack", new GUIStyle(gm.ButtonStyle) { normal = { background = null, textColor = Build.Gold }, hover = { background = null }, active = { background = null } });
                GUI.color = Build.Gold;
                if (ready < 1) GUI.DrawTexture(new Rect(AttackRect.x + 15, AttackRect.yMax - 18, (AttackRect.width - 30) * ready, 5), Texture2D.whiteTexture);
                GUI.color = c;
                DrawGunHud();
            }

            if (monster == null || lost) return;
            var d = monster.transform.position - player.transform.position; d.y = 0;
            float danger = Mathf.Clamp01(1 - d.magnitude / 9f);
            var c0 = GUI.color;
            if (danger > 0 && Event.current.type == EventType.Repaint)
            {
                if (redTex == null) redTex = MakeEdgeTexture();
                GUI.color = new Color(1, 1, 1, danger * (0.4f + 0.2f * Mathf.Sin(Time.time * 7)));
                GUI.DrawTexture(new Rect(0, 74, vw, RefHeight - 74), redTex, ScaleMode.StretchToFill);
            }
            if (alert)
            {
                var r = new Rect(vw - 316, 84, 300, 14);
                GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = new Color(0.9f, 0.2f, 0.12f); GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(monsterHp / monsterMax), r.height - 4), Texture2D.whiteTexture);
                GUI.color = c0;
                gm.Text(new Rect(r.x, r.y + 16, r.width, 26), floor.monster, new GUIStyle(gm.SmallStyle) { alignment = TextAnchor.UpperRight });
            }
            GUI.color = c0;
        }

        // The next thing to do about the monsters, in a line.
        string Goal(int f)
        {
            if (!gm.HasItem("blade")) return "Find the Keeper's Blade.";
            var fl = floors[f];
            if (fl.key == null) return BossBeaten(f) ? "The way is clear. Finish the temple's last puzzle." : "Beat the master of the temple.";
            if (FloorOpen(f + 1)) return "The stairs up are open.";
            return gm.HasItem(fl.key) ? "Take the key to the stairs." : "Beat the monster to get its key.";
        }

        static Texture2D MakeEdgeTexture()
        {
            const int n = 64;
            var t = new Texture2D(n, n) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float k = new Vector2(x - n / 2f + 0.5f, y - n / 2f + 0.5f).magnitude / (n / 2f);
                    t.SetPixel(x, y, new Color(0.7f, 0.02f, 0.02f, Mathf.Clamp01((k - 0.7f) / 0.6f)));
                }
            t.Apply();
            return t;
        }

        // Returns true when the level was left.
        bool DrawLost()
        {
            if (Time.time - lostAt < 1.6f) return false; // a moment to see its face
            var r = gm.Overlay(620, 330);
            gm.Text(new Rect(r.x, r.y + 22, r.width, 56), "The monster caught you!", gm.TitleStyle);
            gm.Text(new Rect(r.x + 36, r.y + 96, r.width - 72, 120), "You start this floor again. Everything you found and solved is still yours.", new GUIStyle(gm.BodyStyle) { alignment = TextAnchor.UpperCenter });
            if (gm.Btn(new Rect(r.x + 60, r.yMax - 86, 230, 60), "Try again")) TryAgain();
            else if (gm.Btn(new Rect(r.xMax - 290, r.yMax - 86, 230, 60), "Map")) { gm.LeaveToMap(); return true; }
            return false;
        }

        // ---------- Hooks for the automated test ----------
        public bool TestLost => lost;
        public bool TestHasMonster => monster != null;
        public bool TestAlert => alert;
        public Vector3 TestMonsterPos => monster.transform.position;
        public Vector3 TestPlayerPos => player.transform.position;
        public int TestFloor => floors.IndexOf(floor);
        public int TestPower => Power;
        public Vector3 TestFloorStart => floor.start;
        public void TestSpawnNow() { if (floor.nextSpawn > Time.time) floor.nextSpawn = Time.time; }
        public void TestSwing() => Swing();
        public void TestRetry() => TryAgain();
        public void TestFace(Vector3 p) { var d = p - player.transform.position; d.y = 0; if (d.sqrMagnitude > 0.001f) player.Turn(Mathf.DeltaAngle(player.Yaw, Quaternion.LookRotation(d).eulerAngles.y)); }
        // Every usable thing and lair on this floor the player cannot walk up to.
        public List<string> TestUnreachable()
        {
            var bad = new List<string>();
            MeasureFloor(floor);
            floor.grid.Flood(floor.start);
            foreach (var l in floor.lairs) if (float.IsInfinity(floor.grid.Distance(l))) bad.Add("lair " + l);
            foreach (var i in interactables)
            {
                if (i == null || !i.on || !i.gameObject.activeInHierarchy) continue;
                bool ok = false;
                for (int a = 0; a < 16 && !ok; a++)
                    for (float q = 0; q <= 1f && !ok; q += 0.25f)
                    {
                        var p = i.transform.position + Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward * i.range * q; p.y = 0;
                        ok = floor.grid.IsFree(p) && !float.IsInfinity(floor.grid.Distance(p));
                    }
                if (!ok) bad.Add(i.prompt + " " + i.transform.position);
            }
            return bad;
        }
    }
}
