using System;
using UnityEngine;

namespace TheChain
{
    /// <summary>
    /// Shared Shebo Tech intro (Unity port of SheboTechSplash.kt / .swift from our other apps).
    /// Letters of "Shebo Tech" drop in one by one, a glowing bar sweeps under them, then
    /// "presents [appName]" fades in. Calls onFinished after about 2.8 seconds, then fades out.
    /// </summary>
    public class SheboTechSplash : MonoBehaviour
    {
        // Shebo Tech brand colours: the same in every app, independent of the app's own theme.
        static readonly Color Night = Hex(0x0F0E2A);
        static readonly Color Indigo = Hex(0x1E1B4B);
        static readonly Color Violet = Hex(0x8B5CF6);
        static readonly Color Gold = Hex(0xFACC15);
        static readonly Color Muted = Hex(0xA5B4FC);

        const string Brand = "Shebo Tech";
        const int BrandFirstWord = 5; // "Shebo" in white, "Tech" in gold
        const float LetterDelay = 0.07f, LetterTime = 0.6f;
        const int BrandLength = 10; // "Shebo Tech".Length (string.Length is not a compile-time constant)
        const float BarStart = BrandLength * LetterDelay + 0.15f, BarTime = 0.5f;
        const float SubtitleStart = BarStart + BarTime, SubtitleTime = 0.45f;
        const float FinishTime = SubtitleStart + SubtitleTime + 0.9f, FadeTime = 0.3f;

        string appName;
        Action onFinished;
        float startTime;
        bool finished;
        Texture2D background, bar;
        GUIStyle letterStyle, presentsStyle, nameStyle;

        public static bool IsShowing { get; private set; }

        public static void Show(string appName, Action onFinished)
        {
            var splash = new GameObject("Shebo Tech Splash").AddComponent<SheboTechSplash>();
            splash.appName = appName;
            splash.onFinished = onFinished;
            IsShowing = true;
        }

        void Start()
        {
            startTime = Time.unscaledTime;
            background = Gradient(Night, Indigo, Night, vertical: true);
            bar = Gradient(Violet, Color.Lerp(Violet, Gold, 0.5f), Gold, vertical: false);
        }

        void Update()
        {
            float t = Time.unscaledTime - startTime;
            if (!finished && t >= FinishTime)
            {
                finished = true;
                IsShowing = false;
                onFinished?.Invoke();
            }
            if (t >= FinishTime + FadeTime) Destroy(gameObject);
        }

        void OnDestroy()
        {
            IsShowing = false;
            Destroy(background);
            Destroy(bar);
        }

        void OnGUI()
        {
            GUI.depth = -1000; // above the game HUD
            if (letterStyle == null)
            {
                letterStyle = new GUIStyle { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                presentsStyle = new GUIStyle { fontSize = 14, alignment = TextAnchor.MiddleCenter };
                nameStyle = new GUIStyle { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }

            float t = Time.unscaledTime - startTime;
            float fade = 1f - Mathf.Clamp01((t - FinishTime) / FadeTime);
            float s = Mathf.Max(0.5f, Mathf.Min(Screen.width / 520f, Screen.height / 820f));
            float w = Screen.width / s, h = Screen.height / s;
            var baseMatrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            GUI.matrix = baseMatrix;
            var oldColor = GUI.color;

            GUI.color = new Color(1f, 1f, 1f, fade);
            GUI.DrawTexture(new Rect(0, 0, w, h), background);
            // the screen behind the splash should not react to taps
            GUI.Button(new Rect(0, 0, w, h), GUIContent.none, GUIStyle.none);

            float cx = w / 2f, cy = h / 2f - 40f;

            // "Shebo Tech", letters dropping in with a bouncy spring, whole word pulsing
            float pulse = 1f + 0.02f * (1f - Mathf.Cos(t / 0.7f * Mathf.PI));
            var widths = new float[Brand.Length];
            float total = 0f;
            for (int i = 0; i < Brand.Length; i++)
            {
                widths[i] = letterStyle.CalcSize(new GUIContent(Brand[i].ToString())).x;
                total += widths[i];
            }
            float x = cx - total / 2f;
            for (int i = 0; i < Brand.Length; i++)
            {
                float p = BackOut(Mathf.Clamp01((t - i * LetterDelay) / LetterTime));
                var rect = new Rect(x, cy - 30f + (1f - p) * -60f, widths[i], 60f);
                x += widths[i];
                var pivot = new Vector2(cx, cy);
                GUI.matrix = baseMatrix
                             * Matrix4x4.TRS(pivot, Quaternion.identity, new Vector3(pulse, pulse, 1f))
                             * Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one);
                var center = rect.center;
                GUI.matrix *= Matrix4x4.TRS(center, Quaternion.Euler(0, 0, (1f - p) * -20f), Vector3.one)
                              * Matrix4x4.TRS(-center, Quaternion.identity, Vector3.one);
                var c = i < BrandFirstWord ? Color.white : Gold;
                letterStyle.normal.textColor = new Color(c.r, c.g, c.b, Mathf.Clamp01(p) * fade);
                GUI.Label(rect, Brand[i].ToString(), letterStyle);
            }
            GUI.matrix = baseMatrix;

            // glowing bar sweeping out under the brand
            float barP = EaseInOut(Mathf.Clamp01((t - BarStart) / BarTime));
            float barW = Mathf.Min(w, 520f) * 0.6f * barP;
            if (barW > 0f) GUI.DrawTexture(new Rect(cx - barW / 2f, cy + 36f, barW, 4f), bar);

            // "presents" + app name
            float sub = Mathf.Clamp01((t - SubtitleStart) / SubtitleTime);
            presentsStyle.normal.textColor = new Color(Muted.r, Muted.g, Muted.b, sub * fade);
            GUI.Label(new Rect(0, cy + 68f, w, 20f), "presents", presentsStyle);
            nameStyle.normal.textColor = new Color(1f, 1f, 1f, sub * fade);
            GUI.Label(new Rect(0, cy + 90f + (1f - sub) * 20f, w, 32f), appName, nameStyle);

            GUI.color = oldColor;
        }

        static float BackOut(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        static float EaseInOut(float x) => x * x * (3f - 2f * x);

        static Texture2D Gradient(Color a, Color b, Color c, bool vertical)
        {
            const int n = 64;
            var tex = new Texture2D(vertical ? 1 : n, vertical ? n : 1, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
            };
            for (int i = 0; i < n; i++)
            {
                float f = i / (n - 1f);
                var col = f < 0.5f ? Color.Lerp(a, b, f * 2f) : Color.Lerp(b, c, (f - 0.5f) * 2f);
                if (vertical) tex.SetPixel(0, i, col); else tex.SetPixel(i, 0, col);
            }
            tex.Apply();
            return tex;
        }

        static Color Hex(int rgb) => new Color((rgb >> 16 & 0xFF) / 255f, (rgb >> 8 & 0xFF) / 255f, (rgb & 0xFF) / 255f);
    }
}
