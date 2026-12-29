using UnityEngine;

namespace TheChain
{
    // Shared base for the Chapter 2 rooms: a stone shrine with a back wall, and the gem reveal.
    public abstract class ShrineRoom : PuzzleRoom
    {
        protected Material stone, dark;

        // Set before Init when the shrine stands inside a walkable level: a lamp of its own instead of a light over
        // the whole level, and nothing invisible to bump into on the floor.
        public bool embedded;

        protected void Shell(Color lightColor, float lightIntensity = 0.8f, float wallZ = 3f)
        {
            stone = Look.Stone(Build.Stone, 2f);
            dark = Look.Stone(Build.DarkStone, 3f);

            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.type = LightType.Directional; l.intensity = lightIntensity; l.color = lightColor;
            l.transform.rotation = Quaternion.Euler(35, 10, 0);
            l.shadows = LightShadows.Soft;
            if (embedded)
            {
                l.type = LightType.Point; l.shadows = LightShadows.None;
                l.range = 11; l.intensity = 0.6f + lightIntensity;
                l.transform.localPosition = new Vector3(0, 3.4f, -1.5f);
            }

            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.05f, 0), new Vector3(14, 0.1f, 10), dark, name: "Floor");
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 3f, wallZ), new Vector3(14, 6f, 0.3f), stone, name: "Wall");
        }

        protected void Inscription(string text, Vector3 pos, float size = 0.032f) =>
            Build.Text(text, transform, pos, size, new Color(0.85f, 0.75f, 0.55f));

        // The gem part rises out of the shrine.
        protected void RevealGem(int gem, Vector3 from, Vector3 to)
        {
            var g = Gems.Make(gem, transform, from);
            g.AddComponent<RiseAndSpin>().target = to;
        }

        // Walks up from a hit collider to find an object named prefix + index.
        protected static int Index(RaycastHit hit, string prefix)
        {
            for (var t = hit.collider.transform; t != null; t = t.parent)
                if (t.name.StartsWith(prefix) && int.TryParse(t.name.Substring(prefix.Length), out int i)) return i;
            return -1;
        }
    }
}
