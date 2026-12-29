using UnityEngine;

namespace TheChain
{
    // Small touches that make actions feel good: vibration, sparkles, glints and the screen look.
    public static class Haptics
    {
        public static bool On
        {
            get => PlayerPrefs.GetInt("haptics", 1) == 1;
            set => PlayerPrefs.SetInt("haptics", value ? 1 : 0);
        }

        // A short tick for picking things up and pressing parts.
        public static void Light() => Pulse(18);
        // A stronger buzz for unlocking, finding a part of the Chain Stone or finishing a room.
        public static void Heavy() => Pulse(60);

        static void Pulse(long ms)
        {
            if (!On) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vib = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vib == null) return;
                    int sdk = new AndroidJavaClass("android.os.Build$VERSION").GetStatic<int>("SDK_INT");
                    if (sdk >= 26)
                        using (var fx = new AndroidJavaClass("android.os.VibrationEffect"))
                        using (var eff = fx.CallStatic<AndroidJavaObject>("createOneShot", ms, ms > 30 ? 200 : 90))
                            vib.Call("vibrate", eff);
                    else vib.Call("vibrate", ms);
                }
            }
            catch (System.Exception) { }
#elif UNITY_IOS && !UNITY_EDITOR
            // iOS has no short vibration without a native plugin: keep it for the big moments only.
            if (ms > 30) Handheld.Vibrate();
#endif
        }
    }

    public static class Juice
    {
        static Material sparkMat;
        public static Material SparkMat()
        {
            if (sparkMat != null) return sparkMat;
            var sh = Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Sprites/Default");
            sparkMat = new Material(sh) { mainTexture = Look.Dot };
            return sparkMat;
        }

        // A one-off burst of sparks, cleaned up by itself.
        public static void Burst(Vector3 pos, Color color, int count = 40, float speed = 2.2f, float size = 0.06f)
        {
            var go = new GameObject("Burst");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = SparkMat();
            var main = ps.main;
            main.duration = 0.2f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            main.gravityModifier = 0.25f;
            main.maxParticles = count;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.05f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(color, 0.3f) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = g;
            ps.Play();

            // a quick flash of light
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.range = 3f; l.intensity = 3f;
            go.AddComponent<FadeLight>();
        }

        static Material smokeMat;

        // Powder smoke from a gun, drifting forward and up.
        public static void Puff(Vector3 pos, Vector3 dir, float amount)
        {
            if (smokeMat == null) smokeMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = Look.Dot };
            var go = new GameObject("Smoke");
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = smokeMat;
            int n = 6 + (int)(6 * amount);
            var main = ps.main;
            main.duration = 0.2f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.6f + amount);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.2f + 0.08f * amount);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            main.startColor = new Color(0.62f, 0.58f, 0.54f, 0.3f);
            main.gravityModifier = -0.03f; main.maxParticles = n;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, (short)n) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 14; sh.radius = 0.01f;
            var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.dampen = 0.12f; drag.limit = 0.15f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(1, 2.2f)));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = g;
            ps.Play();
        }

        // A soft twinkle on something worth picking up, so it catches the eye.
        public static void Glint(GameObject target, Color color)
        {
            var go = new GameObject("Glint");
            go.transform.SetParent(target.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = SparkMat();
            var main = ps.main;
            main.startLifetime = 0.7f; main.startSpeed = 0.05f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
            main.startColor = color; main.maxParticles = 12;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 3;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.15f;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.4f, 1), new Keyframe(1, 0)));
            ps.Play();
        }
    }

    public class FadeLight : MonoBehaviour
    {
        Light l;
        void Awake() => l = GetComponent<Light>();
        void Update() { if (l != null) l.intensity = Mathf.MoveTowards(l.intensity, 0, Time.deltaTime * 6f); }
    }

    // The screen look: soft glow around bright things, warm colour grading and a vignette.
    [RequireComponent(typeof(Camera))]
    public class PostFx : MonoBehaviour
    {
        Material mat;
        public float bloom = 0.9f;

        public static bool On
        {
            get => PlayerPrefs.GetInt("postfx", 1) == 1;
            set => PlayerPrefs.SetInt("postfx", value ? 1 : 0);
        }

        void Awake()
        {
            var sh = Resources.Load<Shader>("ChainPost");
            if (sh == null || !sh.isSupported) { enabled = false; return; }
            mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (mat == null || !On) { Graphics.Blit(src, dst); return; }
            int w = src.width / 4, h = src.height / 4;
            var a = RenderTexture.GetTemporary(w, h, 0, src.format);
            var b = RenderTexture.GetTemporary(w, h, 0, src.format);
            Graphics.Blit(src, a, mat, 0);                         // bright parts, quarter size
            mat.SetVector("_Dir", new Vector4(1.5f / w, 0, 0, 0)); Graphics.Blit(a, b, mat, 1);
            mat.SetVector("_Dir", new Vector4(0, 1.5f / h, 0, 0)); Graphics.Blit(b, a, mat, 1);
            mat.SetTexture("_Bloom", a);
            mat.SetFloat("_BloomAmount", bloom);
            Graphics.Blit(src, dst, mat, 2);
            RenderTexture.ReleaseTemporary(a);
            RenderTexture.ReleaseTemporary(b);
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }
    }
}
