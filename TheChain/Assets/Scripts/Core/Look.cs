using UnityEngine;

namespace TheChain
{
    // Procedural look: textures, torches, dust, fog, and GUI skin textures. No external assets needed.
    public static class Look
    {
        static Texture2D stone, wood, parchment, dot;

        public static Texture2D StoneTex => stone != null ? stone : (stone = MakeStone());
        public static Texture2D WoodTex => wood != null ? wood : (wood = MakeWood());
        public static Texture2D ParchmentTex => parchment != null ? parchment : (parchment = MakeParchment());

        // ---------- Materials ----------
        public static Material Stone(Color tint, float tiling = 1f)
        {
            var m = Build.Mat(tint, 0.08f);
            m.mainTexture = StoneTex;
            m.mainTextureScale = Vector2.one * tiling;
            return m;
        }

        public static Material Wood(Color tint)
        {
            var m = Build.Mat(tint, 0.2f);
            m.mainTexture = WoodTex;
            return m;
        }

        public static Material Parchment(Color tint)
        {
            var m = Build.Mat(tint, 0.02f);
            m.mainTexture = ParchmentTex;
            return m;
        }

        // ---------- Textures ----------
        static Texture2D MakeStone()
        {
            const int n = 256;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // Brick layout: rows of 64px, offset every other row.
                    int row = y / 64;
                    int bx = (x + (row % 2) * 64) % 128;
                    int by = y % 64;
                    bool mortar = bx < 3 || by < 3;
                    float noise = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.5f + Mathf.PerlinNoise(x * 0.2f, y * 0.2f) * 0.3f + Random.value * 0.12f;
                    float block = Mathf.PerlinNoise(row * 3.1f, (x + (row % 2) * 64) / 128 * 2.7f) * 0.25f;
                    float v = mortar ? 0.35f : 0.62f + noise * 0.45f - block;
                    px[y * n + x] = new Color(v, v, v * 0.97f, 1);
                }
            t.SetPixels(px); t.Apply(true);
            return t;
        }

        static Texture2D MakeWood()
        {
            const int n = 256;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float grain = Mathf.Sin((x + Mathf.PerlinNoise(x * 0.02f, y * 0.08f) * 40f) * 0.25f) * 0.5f + 0.5f;
                    float v = 0.65f + grain * 0.25f + Random.value * 0.06f;
                    px[y * n + x] = new Color(v, v * 0.92f, v * 0.85f, 1);
                }
            t.SetPixels(px); t.Apply(true);
            return t;
        }

        static Texture2D MakeParchment()
        {
            const int n = 256;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float edge = Mathf.Min(Mathf.Min(x, n - x), Mathf.Min(y, n - y)) / 40f;
                    float v = 0.8f + Mathf.PerlinNoise(x * 0.04f, y * 0.04f) * 0.2f - (1 - Mathf.Clamp01(edge)) * 0.3f;
                    px[y * n + x] = new Color(v, v, v, 1);
                }
            t.SetPixels(px); t.Apply(true);
            return t;
        }

        public static Texture2D Dot => dot != null ? dot : (dot = MakeDot());

        static Texture2D MakeDot()
        {
            const int n = 32;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1 - d); a *= a;
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            return t;
        }

        // Rounded panel / button texture for GUIStyle 9-slicing.
        public static Texture2D Rounded(Color fill, Color border, int size = 48, int radius = 14, int borderPx = 2)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float outside = Mathf.Clamp01(d - radius + 1f);
                    Color c = d > radius - borderPx ? border : fill;
                    // slight vertical gradient on the fill
                    if (c == fill) c = Color.Lerp(fill, fill * 1.25f, y / (float)size);
                    c.a *= 1 - outside;
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return t;
        }

        public static Texture2D Vignette()
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f, n / 2f)) / (n * 0.7f);
                    t.SetPixel(x, y, new Color(0, 0, 0, Mathf.Clamp01((d - 0.45f) * 1.6f) * 0.85f));
                }
            t.Apply();
            return t;
        }

        // ---------- Scene dressing ----------
        public static void Atmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.045f;
            RenderSettings.fogColor = new Color(0.04f, 0.06f, 0.12f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.18f, 0.22f, 0.36f);
            RenderSettings.ambientEquatorColor = new Color(0.14f, 0.12f, 0.14f);
            RenderSettings.ambientGroundColor = new Color(0.06f, 0.05f, 0.05f);
        }

        // Wall torch: bracket + glowing flame + flickering point light.
        public static void Torch(Transform parent, Vector3 pos, float range = 7f, float intensity = 1.6f)
        {
            var root = new GameObject("Torch").transform;
            root.SetParent(parent, false);
            root.localPosition = pos;
            Build.Prim(PrimitiveType.Cylinder, root, new Vector3(0, -0.25f, 0), new Vector3(0.08f, 0.25f, 0.08f), Wood(new Color(0.35f, 0.22f, 0.12f)));
            var flame = Build.Prim(PrimitiveType.Sphere, root, new Vector3(0, 0.08f, 0), new Vector3(0.16f, 0.24f, 0.16f), Build.Glow(new Color(1f, 0.55f, 0.15f), 3f), name: "Flame");
            Object.Destroy(flame.GetComponent<Collider>());
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.localPosition = new Vector3(0, 0.15f, -0.25f);
            l.type = LightType.Point; l.range = range; l.intensity = intensity;
            l.color = new Color(1f, 0.65f, 0.35f);
            root.gameObject.AddComponent<Flicker>().Init(l, flame.transform);
            Embers(root, new Vector3(0, 0.15f, 0));
        }

        static Material particleMat;
        static Material ParticleMat()
        {
            if (particleMat != null) return particleMat;
            var sh = Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Sprites/Default");
            particleMat = new Material(sh) { mainTexture = Dot };
            return particleMat;
        }

        static void Embers(Transform parent, Vector3 pos)
        {
            var ps = MakeParticles("Embers", parent, pos);
            var main = ps.main;
            main.startLifetime = 1.2f; main.startSpeed = 0.4f; main.startSize = 0.04f;
            main.startColor = new Color(1f, 0.6f, 0.2f, 0.9f); main.maxParticles = 40;
            main.gravityModifier = -0.1f;
            var em = ps.emission; em.rateOverTime = 10;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 15; sh.radius = 0.05f;
            sh.rotation = new Vector3(-90, 0, 0);
            ps.Play();
        }

        // Slow drifting dust in the light, filling the room volume.
        public static void Dust(Transform parent, Vector3 center, Vector3 size)
        {
            var ps = MakeParticles("Dust", parent, center);
            var main = ps.main;
            main.startLifetime = 9f; main.startSpeed = 0.05f; main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.04f);
            main.startColor = new Color(1f, 0.9f, 0.7f, 0.35f); main.maxParticles = 300;
            main.prewarm = true;
            var em = ps.emission; em.rateOverTime = 30;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = size;
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.08f; noise.frequency = 0.3f;
            ps.Play();
        }

        static ParticleSystem MakeParticles(string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = ParticleMat();
            return ps;
        }
    }

    public class Flicker : MonoBehaviour
    {
        Light l; Transform flame; float baseI; float seed;
        public void Init(Light light, Transform f) { l = light; flame = f; baseI = light.intensity; seed = Random.value * 100f; }
        void Update()
        {
            float n = Mathf.PerlinNoise(seed, Time.time * 6f);
            l.intensity = baseI * (0.75f + n * 0.5f);
            flame.localScale = new Vector3(0.16f, 0.2f + n * 0.1f, 0.16f);
        }
    }

    // Gentle idle camera sway so fixed shots feel alive.
    public class CameraSway : MonoBehaviour
    {
        public Vector3 basePos; public Vector3 lookAt;
        public void Set(Vector3 pos, Vector3 look) { basePos = pos; lookAt = look; transform.position = pos; transform.LookAt(look); }
        void LateUpdate()
        {
            float t = Time.time * 0.25f;
            transform.position = basePos + new Vector3(Mathf.Sin(t) * 0.05f, Mathf.Sin(t * 1.3f) * 0.03f, 0);
            transform.LookAt(lookAt);
        }
    }
}
