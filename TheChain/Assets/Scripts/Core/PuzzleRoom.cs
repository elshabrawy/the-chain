using UnityEngine;

namespace TheChain
{
    // Base for every puzzle room. A room builds its own 3D scene,
    // draws its controls, and reports solve / wrong attempts to the GameManager.
    public abstract class PuzzleRoom : MonoBehaviour
    {
        protected GameManager gm;
        protected PuzzleDef def;
        protected bool solved;

        public abstract Vector3 CameraPos { get; }
        public abstract Vector3 CameraLookAt { get; }

        public void Init(GameManager g, PuzzleDef d)
        {
            gm = g;
            def = d;
            BuildRoom();
            foreach (var p in Torches) Look.Torch(transform, p);
            Look.Dust(transform, CameraLookAt, new Vector3(7f, 3.5f, 5f));
        }

        // Wall torch positions for this room.
        protected virtual Vector3[] Torches => new Vector3[0];

        protected abstract void BuildRoom();

        // Draw room controls inside the bottom panel (virtual GUI coordinates).
        public virtual void DrawControls(Rect panel) { }

        public virtual void OnWorldClick(RaycastHit hit)
        {
            if (hit.collider.name == "Shard")
            {
                gm.CollectShard(def.id);
                Destroy(hit.collider.gameObject);
            }
        }

        protected GameObject MakeShard(Transform parent, Vector3 localPos)
        {
            if (gm.Save.Stat(def.id).shard) return null;
            var s = Build.Prim(PrimitiveType.Sphere, parent, localPos, Vector3.one * 0.12f, Build.Glow(Build.ShardColor, 2f), name: "Shard");
            s.AddComponent<Bob>();
            s.GetComponent<SphereCollider>().radius = 2.5f; // easier to tap on a phone
            return s;
        }

        protected void Wrong(string message)
        {
            gm.RegisterWrong(def.id);
            gm.Toast(message);
        }

        protected void Solve()
        {
            if (solved) return;
            solved = true;
            gm.SolvePuzzle(def.id);
        }
    }

    public class Bob : MonoBehaviour
    {
        Vector3 start;
        void Start() => start = transform.localPosition;
        void Update()
        {
            transform.localPosition = start + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.03f;
            transform.Rotate(0, 90 * Time.deltaTime, 0);
        }
    }
}
