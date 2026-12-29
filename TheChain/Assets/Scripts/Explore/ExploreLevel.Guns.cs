using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // Guns and bullets, for the levels with monsters.
    //   - Every monster killed drops a gun the player does not have yet (after the sixth, a big box of bullets).
    //   - A gun comes with a few bullets. The rest lie about the floor in boxes: walk over one to take it. A while later
    //     another box turns up somewhere else.
    //   - The blade is always there: an empty gun is put away for it.
    public abstract partial class ExploreLevel
    {
        const int GunBullets = 3, BoxBullets = 4, BigBox = 9, MaxBullets = 60, BoxesOut = 2;
        const float BoxWait = 30f;

        class BulletBox { public GameObject go; public FloorPlan floor; public int bullets; }
        readonly List<BulletBox> boxes = new List<BulletBox>();
        readonly Dictionary<int, GameObject> lyingGuns = new Dictionary<int, GameObject>();
        float nextBox, nextShot, shotAt = -99, drawnAt = -9, blocked;
        Transform gunHolder; Gun gunModel; int gunShown;
        int lastGun = 1;             // the gun to go back to from the blade

        bool HasGun(int i) => gm.HasItem(Gun.Item(i));
        bool AnyGun { get { if (floors.Count > 0) for (int i = 0; i < Gun.All.Length; i++) if (HasGun(i)) return true; return false; } }
        // What is in the hand: 0 = the blade, 1.. = that gun.
        int Held => MonstersOn && gm.Save.gun > 0 && gm.Save.gun <= Gun.All.Length && HasGun(gm.Save.gun - 1) ? gm.Save.gun : 0;

        void Draw(int held)
        {
            if (Held > 0) lastGun = Held;
            gm.Save.gun = held;
            if (held > 0) lastGun = held;
            drawnAt = Time.time; shotAt = -99;
            if (held > 0) Sfx.Warm(Sfx.Shot(held - 1)); // so the first shot does not stutter
            Sfx.Play(held > 0 ? Sfx.Load : Sfx.Swing, 0.5f);
        }

        // The gun button: from the blade back to the last gun, from a gun to the next one.
        void NextGun()
        {
            int from = Held > 0 ? Held : lastGun - 1;
            for (int k = 1; k <= Gun.All.Length; k++)
            {
                int i = (from + k - 1) % Gun.All.Length;
                if (HasGun(i)) { if (i + 1 != Held) Draw(i + 1); return; }
            }
        }

        // A button or a tap on the monster: use what is in the hand.
        void Attack() { if (Held > 0) Shoot(); else Swing(); }

        // Where the gun points. A monster near the line of fire draws the aim: thumbs are not mice.
        Vector3 AimAt(Gun.Spec g, out bool onMonster)
        {
            onMonster = false;
            var eye = player.transform.position + Vector3.up * 1.6f;
            if (monster != null)
            {
                var to = monster.transform.position - player.transform.position; to.y = 0;
                float d = to.magnitude, ahead = Vector3.Dot(player.Forward, to), aside = Vector3.Cross(player.Forward, to).magnitude;
                if (ahead > 0 && aside < 0.5f + g.spread * d && NavGrid.Sees(player.transform.position, monster.transform.position))
                {
                    onMonster = true;
                    return monster.transform.position + Vector3.up * 1.4f;
                }
            }
            var dir = Quaternion.Euler(follow.pitch - 11, player.Yaw, 0) * Vector3.forward;
            return Physics.Raycast(eye, dir, out var hit, 40, NavGrid.Mask, QueryTriggerInteraction.Ignore) ? hit.point : eye + dir * 20;
        }

        void Shoot()
        {
            if (Held == 0 || Busy || inspecting != null || lost || Time.time < nextShot || Time.time < drawnAt + 0.3f) return;
            int i = Held - 1; var g = Gun.All[i];
            if (gm.Save.bullets < g.cost)
            {
                Sfx.Play(Sfx.Empty);
                Draw(0);
                gm.Toast(gm.Save.bullets > 0 ? "Not enough bullets for this gun. You draw the blade." : "Out of bullets! You draw the blade. Find a box of bullets.", 3.5f);
                return;
            }
            gm.Save.bullets -= g.cost;
            nextShot = Time.time + g.wait; shotAt = Time.time;
            Sfx.Play(Sfx.Shot(i), 0.9f); Haptics.Heavy();
            var at = AimAt(g, out bool hit);
            if (gunModel != null && gunShown == i + 1) { gunModel.Fired(); gunModel.Flash(); }
            if (monster == null) { Spark(at); return; }
            alert = true; alertUntil = Time.time + 6; // the whole floor hears it
            if (!hit) { Spark(at); return; }
            var to = monster.transform.position - player.transform.position; to.y = 0;
            float power = g.far > 0 ? Mathf.Clamp(1 - (to.magnitude - g.far) / 6f, 0.25f, 1) : 1;
            Wound(g.damage * power, to.normalized, 0.25f + 0.05f * g.push, g.push);
        }

        void Spark(Vector3 at) => Juice.Burst(at + (cam.transform.position - at).normalized * 0.05f, new Color(1f, 0.75f, 0.4f), 14, 1.6f, 0.04f);

        // ---------- Finding them ----------

        // The first gun, from weak to strong, that is neither in the bag nor lying on the floor. -1 when there is none.
        int NewGun()
        {
            for (int i = 0; i < Gun.All.Length; i++)
                if (!HasGun(i) && !(lyingGuns.TryGetValue(i, out var g) && g != null && g.activeSelf)) return i;
            return -1;
        }

        // Shapes the guns the player has and may find next, while the screen is dark.
        void PrepareGuns()
        {
            int next = 2;
            for (int i = 0; i < Gun.All.Length; i++) if (HasGun(i) || next-- > 0) Gun.Prepare(i);
            Gun.PrepareBox();
        }

        // Beside where a monster fell. Returns the gun's name, or null when bullets fell instead.
        string DropGun(FloorPlan f, Vector3 at)
        {
            var side = at + Vector3.forward * 0.55f;
            foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) if (f.grid.IsFree(at + d * 0.55f) && NavGrid.Clear(at, at + d * 0.55f)) { side = at + d * 0.55f; break; }
            int i = NewGun();
            if (i < 0) { PutBox(f, side, BigBox); return null; }
            var spec = Gun.All[i];
            var g = Drop("Gun", side + Vector3.up * 0.55f);
            var m = Gun.Create(g.transform, i, false).transform;
            m.localEulerAngles = new Vector3(-12, 0, 0); m.localPosition = Quaternion.Euler(-12, 0, 0) * new Vector3(0, -0.02f, -spec.muzzle.z / 2 + (spec.fore != null ? 0.12f : 0.02f));
            var it = Pickup(g, Gun.Item(i), Loc.T("You take the gun:") + " " + Loc.T(spec.name) + ". " + Loc.T(spec.about) + (AnyGun ? "" : " " + Loc.T("Look for boxes of bullets on every floor.")));
            var take = it.use;
            it.use = () => { take(); AddBullets(GunBullets); Draw(i + 1); };
            lyingGuns[i] = g;
            return spec.name;
        }

        void AddBullets(int n) { gm.Save.bullets = Mathf.Min(MaxBullets, gm.Save.bullets + n); SaveSystem.Save(gm.Save); }

        void PutBox(FloorPlan f, Vector3 pos, int bullets)
        {
            pos.y = 0;
            var g = Gun.CreateBox(f.root, pos);
            g.transform.eulerAngles = new Vector3(0, Random.value * 360, 0);
            g.transform.localScale = Vector3.one * (bullets > BoxBullets ? 1.9f : 1.5f);
            Juice.Glint(g, new Color(1f, 0.8f, 0.45f));
            boxes.Add(new BulletBox { go = g, floor = f, bullets = bullets });
        }

        // Boxes turn up in corners, away from the player and from each other.
        void BulletTick()
        {
            if (!AnyGun) return;
            var me = player.transform.position; int here = 0;
            for (int i = boxes.Count - 1; i >= 0; i--)
            {
                var b = boxes[i];
                if (b.floor != floor) continue;
                here++;
                var d = b.go.transform.position - me; d.y = 0;
                if (d.magnitude > 0.95f || gm.Save.bullets >= MaxBullets) continue;
                AddBullets(b.bullets);
                Juice.Burst(b.go.transform.position + Vector3.up * 0.2f, Build.Gold, 25);
                Sfx.Play(Sfx.Load, 0.9f); Haptics.Light();
                gm.Toast("+" + b.bullets + " " + Loc.T("bullets"));
                Destroy(b.go); boxes.RemoveAt(i); here--;
                nextBox = Time.time + BoxWait;
            }
            if (here >= BoxesOut || Time.time < nextBox) return;
            nextBox = Time.time + (here == 0 ? 1 : BoxWait);
            MeasureFloor(floor);
            floor.grid.Flood(me);
            if (floor.grid.Nook(p =>
            {
                float s = Mathf.Min(floor.grid.Distance(p), 12) * 0.25f;
                foreach (var b in boxes) if (b.floor == floor) s += Mathf.Min((b.go.transform.position - p).magnitude, 10) * 0.3f;
                return (p - me).magnitude < 4 ? -9 : s;
            }, out var at)) PutBox(floor, at, BoxBullets);
        }

        // ---------- In the hand ----------

        void UpdateGun()
        {
            int held = Held;
            bool show = held > 0 && !cinematic && !lost && inspecting == null;
            if (gunHolder == null)
            {
                if (!show) return;
                gunHolder = new GameObject("GunHolder").transform;
                gunHolder.SetParent(cam.transform, false);
            }
            gunHolder.gameObject.SetActive(show);
            if (!show) return;
            if (gunShown != held)
            {
                if (gunModel != null) Destroy(gunModel.gameObject);
                gunModel = Gun.Create(gunHolder, held - 1, true);
                gunShown = held;
            }
            var g = Gun.All[held - 1];
            float reach = g.hold.z + g.muzzle.z * 0.6f + 0.12f;
            bool wall = Physics.Raycast(player.transform.position + Vector3.up * 1.4f, player.Forward, reach, NavGrid.Mask, QueryTriggerInteraction.Ignore);
            blocked = Mathf.MoveTowards(blocked, wall ? 1 : 0, Time.deltaTime * 5);
            var aim = AimAt(g, out _);
            // close to a wall the aim point would swing the gun about
            if ((aim - cam.transform.position).magnitude < 2.5f) aim = cam.transform.position + (aim - cam.transform.position).normalized * 2.5f;
            gunModel.Hold(aim, Time.time - shotAt, (Time.time - drawnAt) / 0.35f, bladeWalk, bladeMoving, blocked);
        }

        // ---------- GUI ----------

        Rect GunRect => new Rect(vw - 230, RefHeight - 449, 190, 56);
        Rect BladeRect => new Rect(vw - 336, RefHeight - 353, 98, 56);

        // Presses count at once, like the attack button, so they work while the other thumb walks.
        bool WeaponPress(Vector2 v)
        {
            if (Busy || !HasBlade || inspecting != null) return false;
            if (AttackRect.Contains(v)) { Attack(); return true; }
            if (AnyGun && GunRect.Contains(v)) { NextGun(); return true; }
            if (Held > 0 && BladeRect.Contains(v)) { Draw(0); return true; }
            return false;
        }

        void DrawGunHud()
        {
            if (!MonstersOn || !AnyGun) return;
            int held = Held, shown = held > 0 ? held : HasGun(lastGun - 1) ? lastGun : 0;
            for (int i = 0; shown == 0; i++) if (HasGun(i)) shown = i + 1;
            var plain = new GUIStyle(gm.ButtonStyle) { fontSize = 17, normal = { background = null }, hover = { background = null }, active = { background = null } };
            var c = GUI.color;
            GUI.Box(GunRect, GUIContent.none, gm.ButtonStyle);
            var r = GunRect;
            plain.normal.textColor = held > 0 ? Build.Gold : Color.white;
            gm.Text(new Rect(r.x, r.y + 2, r.width, 30), Gun.All[shown - 1].name, plain);
            plain.normal.textColor = gm.Save.bullets > 0 ? new Color(1, 0.85f, 0.5f) : new Color(1, 0.4f, 0.3f);
            gm.Text(new Rect(r.x, r.y + 25, r.width, 28), Loc.T("Bullets") + ": " + gm.Save.bullets, plain);
            if (held == 0) return;
            GUI.Box(BladeRect, GUIContent.none, gm.ButtonStyle);
            plain.normal.textColor = Color.white;
            gm.Text(BladeRect, "Blade", plain);

            // cross-hairs: red when the shot would hit
            if (Event.current.type != EventType.Repaint) return;
            var s = cam.WorldToScreenPoint(AimAt(Gun.All[held - 1], out bool on));
            if (s.z <= 0) return;
            var p = ToVirtual(s);
            float gap = (on ? 7 : 11) + 14 * Mathf.Clamp01(1 - (Time.time - shotAt) / 0.3f);
            foreach (var (tint, w) in new[] { (new Color(0, 0, 0, 0.5f), 5f), (on ? new Color(1, 0.3f, 0.2f, 0.95f) : new Color(1, 0.95f, 0.85f, 0.75f), 2.5f) })
            {
                GUI.color = tint;
                float l = 10 + (w > 3 ? 2 : 0), o = w > 3 ? 1 : 0;
                GUI.DrawTexture(new Rect(p.x - gap - l + o, p.y - w / 2, l, w), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(p.x + gap - o, p.y - w / 2, l, w), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(p.x - w / 2, p.y - gap - l + o, w, l), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(p.x - w / 2, p.y + gap - o, w, l), Texture2D.whiteTexture);
            }
            GUI.color = c;
        }

        // ---------- Hooks for the automated test ----------
        public int TestHeld => Held;
        public void TestDraw(int held) => Draw(held);
        public void TestNextGun() => NextGun();
        public void TestShoot() => Shoot();
        public float TestMonsterHp => monsterHp;
        public bool TestOnTarget { get { if (Held == 0) return false; AimAt(Gun.All[Held - 1], out bool on); return on; } }
        public List<Vector3> TestBoxes => boxes.FindAll(b => b.floor == floor).ConvertAll(b => b.go.transform.position);
        public void TestBoxNow() => nextBox = 0;
        public bool TestReach(Vector3 p) { floor.grid.Flood(player.transform.position); return !float.IsInfinity(floor.grid.Distance(p)); }
    }
}
