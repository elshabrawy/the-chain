using UnityEngine;

namespace TheChain
{
    // Chapter 2: the four parts of the Temple's Heart. Index order = shrine order in chapter2.json.
    public static class Gems
    {
        public const int Water = 0, Fire = 1, Earth = 2, Wind = 3;

        public static readonly string[] Names = { "Sapphire", "Ruby", "Emerald", "Topaz" };
        public static readonly string[] Items = { "gem_water", "gem_fire", "gem_earth", "gem_wind" };
        public static readonly int[] Numbers = { 4, 5, 9, 3 };
        public static readonly Color[] Colors =
        {
            new Color(0.25f, 0.5f, 1f),
            new Color(1f, 0.25f, 0.2f),
            new Color(0.25f, 0.9f, 0.4f),
            new Color(1f, 0.8f, 0.25f),
        };

        // A glowing cut gem (a cube stood on its corner) with its engraved number floating in front.
        public static GameObject Make(int gem, Transform parent, Vector3 pos, float size = 0.35f, bool number = true)
        {
            var root = new GameObject("Gem_" + Names[gem]).transform;
            root.SetParent(parent, false);
            root.localPosition = pos;
            var g = Build.Prim(PrimitiveType.Cube, root, Vector3.zero, Vector3.one * size, Build.Glow(Colors[gem], 1.6f), new Vector3(45, 0, 45), "GemBody");
            Object.Destroy(g.GetComponent<Collider>());
            if (number) Build.Text(Numbers[gem].ToString(), root, new Vector3(0, 0, -size * 0.9f), 0.03f, Color.white);
            var l = new GameObject("GemLight").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.localPosition = new Vector3(0, 0, -0.4f);
            l.type = LightType.Point; l.range = 2.5f; l.intensity = 1.2f; l.color = Colors[gem];
            return root.gameObject;
        }
    }

    // Slowly rises to a target height and spins: used when a shrine gives up its gem.
    public class RiseAndSpin : MonoBehaviour
    {
        public Vector3 target;
        Transform body;
        void Start() => body = transform.Find("GemBody");
        void Update()
        {
            transform.localPosition = Vector3.Lerp(transform.localPosition, target, Time.deltaTime * 1.5f);
            if (body != null) body.Rotate(0, 50 * Time.deltaTime, 0, Space.World); // the number stays readable
        }
    }
}
