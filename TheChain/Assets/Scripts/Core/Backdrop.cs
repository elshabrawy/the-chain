using UnityEngine;

namespace TheChain
{
    // The temple entrance shown behind the main menu, chapter map and settings.
    public class Backdrop : MonoBehaviour
    {
        public Vector3 CameraPos => new Vector3(0, 2.2f, -7.5f);
        public Vector3 LookAt => new Vector3(0, 2.6f, 2f);
        Transform sigil;

        public void Build()
        {
            var stone = Look.Stone(TheChain.Build.Stone, 3f);
            var dark = Look.Stone(TheChain.Build.DarkStone, 6f);

            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.transform.SetParent(transform, false);
            moon.type = LightType.Directional; moon.intensity = 0.5f; moon.color = new Color(0.55f, 0.65f, 1f);
            moon.transform.rotation = Quaternion.Euler(35, -25, 0);
            moon.shadows = LightShadows.Soft;

            TheChain.Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.05f, 0), new Vector3(30, 0.1f, 30), dark);
            // Steps
            for (int i = 0; i < 3; i++)
                TheChain.Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 0.15f + i * 0.3f, 1.2f + i * 0.5f), new Vector3(7 - i, 0.3f, 1.2f), stone);
            // Facade
            TheChain.Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 4f, 4f), new Vector3(14, 8, 0.6f), stone);
            // Pillars
            for (int s = -1; s <= 1; s += 2)
            {
                TheChain.Build.Prim(PrimitiveType.Cylinder, transform, new Vector3(s * 2.2f, 2.9f, 3.2f), new Vector3(0.75f, 2.1f, 0.75f), stone);
                TheChain.Build.Prim(PrimitiveType.Cube, transform, new Vector3(s * 2.2f, 5.1f, 3.2f), new Vector3(1.1f, 0.3f, 1.1f), stone);
                Look.Torch(transform, new Vector3(s * 3.2f, 2.8f, 3.6f), 9f, 2f);
            }
            TheChain.Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 5.45f, 3.2f), new Vector3(5.6f, 0.45f, 1.2f), stone);
            // Dark doorway with the glowing sigil
            TheChain.Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 2.6f, 3.68f), new Vector3(2.4f, 3.6f, 0.05f), TheChain.Build.Mat(new Color(0.02f, 0.02f, 0.04f)));
            sigil = new GameObject("Sigil").transform;
            sigil.SetParent(transform, false);
            sigil.localPosition = new Vector3(0, 2.9f, 3.6f);
            var glow = TheChain.Build.Glow(TheChain.Build.Gold, 1.4f);
            Vector3[] offs = { new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0, 0), new Vector3(0, -0.45f, 0), new Vector3(-0.45f, 0, 0) };
            for (int i = 0; i < 4; i++) TheChain.Build.Symbol((TheChain.Build.Sym)i, sigil, offs[i], 0.4f, glow);
            var l = new GameObject("SigilLight").AddComponent<Light>();
            l.transform.SetParent(sigil, false);
            l.transform.localPosition = new Vector3(0, 0, -0.8f);
            l.type = LightType.Point; l.range = 4; l.intensity = 1.2f; l.color = TheChain.Build.Gold;

            Look.Dust(transform, new Vector3(0, 2.5f, 0), new Vector3(12, 5, 8));
        }

        void Update()
        {
            if (sigil != null) sigil.localRotation = Quaternion.Euler(0, 0, Time.time * 6f);
        }
    }
}
