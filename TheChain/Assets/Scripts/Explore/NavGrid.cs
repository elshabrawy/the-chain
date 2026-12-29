using UnityEngine;

namespace TheChain
{
    // A walkable grid over one floor, measured from the floor's colliders. A monster follows it downhill to the player,
    // so it walks around walls and furniture and through doorways.
    public class NavGrid
    {
        const float Cell = 0.5f;
        const int Unreached = int.MaxValue;
        public const int Mask = ~(1 << 2);  // everything but the explorer
        readonly float x0, z0;
        readonly int w, h;
        readonly bool[] free, ground;
        readonly int[] dist, queue;
        int next;

        public NavGrid(Rect r)
        {
            x0 = r.xMin; z0 = r.yMin;
            w = Mathf.CeilToInt(r.width / Cell); h = Mathf.CeilToInt(r.height / Cell);
            free = new bool[w * h]; ground = new bool[w * h]; dist = new int[w * h]; queue = new int[w * h];
            for (int i = 0; i < free.Length; i++)
            {
                dist[i] = Unreached;
                ground[i] = Physics.Raycast(Center(i) + Vector3.up * 0.1f, Vector3.down, 0.3f, Mask, QueryTriggerInteraction.Ignore)
                    || Physics.CheckSphere(Center(i), 0.1f, Mask, QueryTriggerInteraction.Ignore);
                Measure(i);
            }
        }

        Vector3 Center(int i) => new Vector3(x0 + (i % w + 0.5f) * Cell, 0, z0 + (i / w + 0.5f) * Cell);

        void Measure(int i)
        {
            var c = Center(i);
            free[i] = ground[i] && !Physics.CheckCapsule(c + Vector3.up * 0.55f, c + Vector3.up * 1.4f, 0.3f, Mask, QueryTriggerInteraction.Ignore);
        }

        // Doors open and urns break: a few cells are measured again every frame.
        public void Refresh(int cells) { for (int k = 0; k < cells; k++) { Measure(next); next = (next + 1) % free.Length; } }

        // The free cell at or closest to a point, or -1.
        int Near(Vector3 p, bool reached = false)
        {
            int cx = Mathf.FloorToInt((p.x - x0) / Cell), cz = Mathf.FloorToInt((p.z - z0) / Cell), best = -1;
            float bd = float.MaxValue;
            for (int z = Mathf.Max(0, cz - 3); z <= Mathf.Min(h - 1, cz + 3); z++)
                for (int x = Mathf.Max(0, cx - 3); x <= Mathf.Min(w - 1, cx + 3); x++)
                {
                    int i = z * w + x;
                    if (!free[i] || (reached && dist[i] == Unreached)) continue;
                    var d = Center(i) - p; d.y = 0;
                    if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; best = i; }
                }
            return best;
        }

        // Fills in how many steps every cell is from this point.
        public void Flood(Vector3 from)
        {
            for (int i = 0; i < dist.Length; i++) dist[i] = Unreached;
            int s = Near(from);
            if (s < 0) return;
            int head = 0, tail = 0;
            dist[s] = 0; queue[tail++] = s;
            while (head < tail)
            {
                int i = queue[head++], x = i % w, z = i / w;
                if (x > 0) Visit(i - 1);
                if (x < w - 1) Visit(i + 1);
                if (z > 0) Visit(i - w);
                if (z < h - 1) Visit(i + w);
                void Visit(int j) { if (free[j] && dist[j] == Unreached) { dist[j] = dist[i] + 1; queue[tail++] = j; } }
            }
        }

        // Walking distance in metres to the last flooded point; infinity when there is no way.
        public float Distance(Vector3 p)
        {
            int i = Near(p, true);
            return i < 0 ? float.PositiveInfinity : dist[i] * Cell;
        }

        public bool Snap(Vector3 p, out Vector3 free)
        {
            int i = Near(p, true);
            free = i < 0 ? p : Center(i);
            return i >= 0;
        }

        // A place to leave something: of a handful of cells the walker can reach, the one that scores best. Corners count extra.
        public bool Nook(System.Func<Vector3, float> score, out Vector3 at)
        {
            at = Vector3.zero; float best = 0;
            for (int k = 0; k < 60; k++)
            {
                int i = Random.Range(0, free.Length), x = i % w, z = i / w;
                if (!free[i] || dist[i] == Unreached || x == 0 || z == 0 || x == w - 1 || z == h - 1) continue;
                int walls = 0;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++) if (!free[i + dz * w + dx]) walls++;
                float s = score(Center(i)) + Mathf.Min(walls, 5) * 0.5f;
                if (s > best) { best = s; at = Center(i); }
            }
            return best > 0;
        }

        public bool IsFree(Vector3 p)
        {
            int x = Mathf.FloorToInt((p.x - x0) / Cell), z = Mathf.FloorToInt((p.z - z0) / Cell);
            return x >= 0 && z >= 0 && x < w && z < h && free[z * w + x];
        }

        // Where to walk next from p: a few cells downhill, as far as the way there is straight.
        public Vector3 Step(Vector3 p)
        {
            int i = Near(p, true);
            if (i < 0) return p;
            var best = Center(i);
            for (int k = 0; k < 5; k++)
            {
                int j = Downhill(i);
                if (j == i) break;
                i = j;
                if (k > 0 && !Clear(p, Center(i))) break;
                best = Center(i);
            }
            return best;
        }

        int Downhill(int i)
        {
            int x = i % w, z = i / w, best = i;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, nz = z + dz;
                    if (nx < 0 || nz < 0 || nx >= w || nz >= h) continue;
                    int j = nz * w + nx;
                    if (!free[j] || dist[j] >= dist[best]) continue;
                    if (dx != 0 && dz != 0 && (!free[z * w + nx] || !free[nz * w + x])) continue; // no cutting corners
                    best = j;
                }
            return best;
        }

        // Can a body walk straight from a to b?
        public static bool Clear(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0;
            var d = b - a;
            if (d.magnitude < 0.01f) return true;
            return !Physics.CapsuleCast(a + Vector3.up * 0.55f, a + Vector3.up * 1.4f, 0.28f, d.normalized, d.magnitude, Mask, QueryTriggerInteraction.Ignore);
        }

        // Can something at a see b? (eye height)
        public static bool Sees(Vector3 a, Vector3 b)
        {
            a.y = b.y = 1.6f;
            return !Physics.Linecast(a, b, Mask, QueryTriggerInteraction.Ignore);
        }
    }
}
