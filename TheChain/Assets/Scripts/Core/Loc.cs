using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TheChain
{
    // Localization: English is the key, Arabic is looked up. Includes Arabic letter shaping
    // (contextual forms + lam-alef) and right-to-left line layout, since Unity's text renderers don't do it.
    public static class Loc
    {
        public static bool Arabic { get; private set; } = PlayerPrefs.GetString("lang", DefaultLang()) == "ar";

        static string DefaultLang() => Application.systemLanguage == SystemLanguage.Arabic ? "ar" : "en";

        public static void SetLanguage(string lang)
        {
            PlayerPrefs.SetString("lang", lang);
            PlayerPrefs.Save();
            Arabic = lang == "ar";
        }

        public static string T(string en)
        {
            if (!Arabic || string.IsNullOrEmpty(en)) return en;
            return Ar.TryGetValue(en, out var ar) ? ar : en;
        }

        static readonly Dictionary<string, string> Ar = new Dictionary<string, string>
        {
            // Menus & HUD
            { "THE CHAIN", "السلسلة" }, { "Connected Minds", "عقول متصلة" },
            { "Continue", "متابعة" }, { "Chapters", "الفصول" }, { "Journal", "المفكرة" }, { "Settings", "الإعدادات" },
            { "Coins", "العملات" }, { "coins", "عملة" }, { "Stars", "النجوم" }, { "Language", "اللغة" }, { "English", "English" },
            { "Music", "الموسيقى" }, { "Sound effects", "المؤثرات الصوتية" }, { "On", "تشغيل" }, { "Off", "إيقاف" },
            { "Reset Progress", "إعادة ضبط التقدم" }, { "Progress reset.", "تمت إعادة ضبط التقدم." }, { "Back", "رجوع" },
            { "Locked", "مقفل" }, { "SOLVED", "تم الحل" }, { "Play", "العب" }, { "Replay", "إعادة" }, { "Map", "الخريطة" },
            { "Hint", "تلميح" }, { "Hints", "التلميحات" }, { "Begin", "ابدأ" }, { "Solved!", "تم الحل!" }, { "Solved", "الحل" },
            { "No hints", "بدون تلميحات" }, { "Used hints", "استخدمت تلميحات" }, { "Relic Shard", "شظية أثرية" },
            { "Shard still hidden", "الشظية ما زالت مخفية" }, { "New Journal entries recorded.", "سُجلت ملاحظات جديدة في المفكرة." },
            { "Stay", "البقاء" }, { "Next", "التالي" }, { "Chapter Complete", "اكتمل الفصل" }, { "Close", "إغلاق" },
            { "(locked)", "(مقفل)" }, { "free", "مجاني" }, { "Reveal hint", "اكشف التلميح" },
            { "Using any hint costs the ★ for 'no hints'.", "استخدام أي تلميح يُفقدك نجمة «بدون تلميحات»." },
            { "Nothing recorded yet.", "لا شيء مسجل بعد." }, { "Not enough coins.", "العملات غير كافية." },
            { "Relic Shard found!", "عثرت على شظية أثرية!" }, { "Relic Shard found in", "عُثر على شظية أثرية في" },
            { "Finish the previous chapter to open this one.", "أنهِ الفصل السابق لتفتح هذا الفصل." },
            { "Sealed", "مختوم" }, { "Enter", "ادخل" }, { "Hall", "القاعة" }, { "To the Hall", "إلى القاعة" },

            // Symbols & objects
            { "SUN", "الشمس" }, { "EYE", "العين" }, { "MOON", "القمر" }, { "STAR", "النجمة" }, { "(cracked)", "(مكسورة)" },
            { "Broken Block", "حجر مكسور" }, { "Crown", "التاج" }, { "Urn", "الجرة" },

            // P0
            { "CLOCKWISE", "مع عقارب الساعة" }, { "Lock", "القفل" }, { "The lock does not move.", "القفل لا يتحرك." },
            // P1
            { "Seven lights for the first answer", "سبعة أنوار للإجابة الأولى" },
            { "Tap a piece to place it in the light.", "المس قطعة لتضعها في الضوء." },
            { "Tap a piece to place it on the stage.", "المس قطعة لتضعها على المنصة." },
            // P2
            { "\"Only the light you found may begin.\"", "«وحده النور الذي وجدته يبدأ.»" },
            { "\"The one who sees stands between.\"", "«الذي يرى يقف في المنتصف.»" },
            { "\"The night closes the path.\"", "«الليل يغلق الطريق.»" },
            { "STAR (5) - cracked", "النجمة (5) - مكسورة" },
            { "An eye with a single pupil.", "عين ببؤبؤ واحد." },
            { "The moon, carved in phases: I, II, III.", "القمر منحوت في أطواره: I، II، III." },
            { "The full moon carving slides open...", "نقش البدر ينزلق مفتوحًا..." },
            { "The cracked Star slips out of place. It will not lock.", "النجمة المكسورة تنزلق من مكانها. لن تثبت." },
            { "Some wheels stay dark.", "بعض العجلات تبقى مظلمة." },
            { "Tip: tap the carvings on the door frame to look closer.", "نصيحة: المس النقوش على إطار الباب لتنظر عن قرب." },
            // P3
            { "\"Every answer creates another question.\"", "«كل إجابة تصنع سؤالًا آخر.»" },
            { "The dial will not turn to zero.", "القرص لا يدور إلى الصفر." }, { "The chain breaks after 49.", "السلسلة تنكسر بعد 49." },
            { "Floor dial", "قرص الأرضية" }, { "Turn dial", "أدر القرص" },
            // P4
            { "THE TEMPLE", "المعبد" }, { "ALTAR OF THE CHAIN", "مذبح السلسلة" }, { "Ring", "الحلقة" }, { "Align", "اضبط" },
            { "Some rooms on the map stay dark.", "بعض الغرف على الخريطة تبقى مظلمة." },
            // Master
            { "\"To close the chain, walk it backward.\"", "«لتغلق السلسلة، امشِ فيها إلى الوراء.»" },
            { "Stage A — The Lock", "المرحلة أ — القفل" }, { "Stage B — The Broken Star", "المرحلة ب — النجمة المكسورة" },
            { "Stage C — The Sigil", "المرحلة ج — الختم" }, { "The chain is closed.", "أُغلقت السلسلة." },
            { "The Letter", "الرسالة" }, { "The Letter's Sigil", "ختم الرسالة" }, { "Press", "اضغط" },
            { "Use: Star Fragment", "استخدم: شظية النجمة" }, { "Use item...", "استخدم غرضًا..." },
            { "Tap a plate to turn it. Make the shape from the letter.", "المس لوحًا لتديره. اصنع الشكل الذي في الرسالة." },
            { "The lock sinks into the altar. The broken star waits.", "يغوص القفل في المذبح. النجمة المكسورة تنتظر." },
            { "The altar does not answer.", "المذبح لا يجيب." }, { "You have nothing that fits here.", "لا تملك شيئًا يناسب هذا المكان." },
            { "The star is whole. Four plates rise behind the altar.", "اكتملت النجمة. أربعة ألواح ترتفع خلف المذبح." },
            // Chapter 2 — Water
            { "\"Give the scale half of the sea.\"", "«أعطِ الميزان نصف البحر.»" },
            { "Pour from one vessel into another.", "صب من وعاء إلى آخر." }, { "Refill", "أعد الملء" },
            { "That vessel is empty.", "هذا الوعاء فارغ." }, { "That vessel is already full.", "هذا الوعاء ممتلئ." },
            { "Something glints at the bottom of the empty vessel.", "شيء يلمع في قاع الوعاء الفارغ." },
            // Chapter 2 — Fire
            { "\"Five fires, one heart. Each flame wakes its neighbours.\"", "«خمس نيران، قلب واحد. كل شعلة توقظ جارتيها.»" },
            { "In the darkness, something glows between the braziers.", "في الظلام، شيء يتوهج بين المواقد." },
            { "Touch a brazier (or its button). Light all five.", "المس موقدًا (أو زره). أشعل الخمسة كلها." }, { "Reset", "إعادة" },
            // Chapter 2 — Earth
            { "\"The symbols remember their weight. Balance the nine.\"", "«الرموز تتذكر وزنها. وازن التسعة.»" },
            { "Under the Sun stone, something glints.", "تحت حجر الشمس، شيء يلمع." }, { "The left pan is empty.", "الكفة اليسرى فارغة." },
            { "The left pan rises. Too light.", "ترتفع الكفة اليسرى. خفيفة جدًا." }, { "The left pan sinks. Too heavy.", "تهبط الكفة اليسرى. ثقيلة جدًا." },
            { "Release the scale", "أطلق الميزان" }, { "Put stones on the left pan, then release the scale.", "ضع أحجارًا في الكفة اليسرى، ثم أطلق الميزان." },
            // Chapter 2 — Wind
            { "\"The wind sings three times. Answer it, and it will give.\"", "«الريح تغني ثلاث مرات. أجبها، فتعطيك.»" },
            { "Listen", "استمع" }, { "Listen to the wind first.", "استمع إلى الريح أولًا." },
            { "The wind falls silent. Listen again.", "تصمت الريح. استمع مرة أخرى." }, { "The wind sings again, longer.", "تغني الريح مجددًا، لحنًا أطول." },
            { "The wind is singing...", "الريح تغني..." }, { "Press Listen, then strike the chimes in the same order.", "اضغط «استمع»، ثم اضرب الأجراس بالترتيب نفسه." },
            // Chapter 2 — Heart Gate
            { "\"Where the sun is born, the smallest begins.\"", "«حيث تولد الشمس، يبدأ الأصغر.»" },
            { "\"Follow the sun's path, each greater than the last.\"", "«اتبع طريق الشمس، كل واحد أكبر مما قبله.»" },
            { "North", "الشمال" }, { "East", "الشرق" }, { "South", "الجنوب" }, { "West", "الغرب" }, { "empty", "فارغ" },
            { "Sapphire", "ياقوت أزرق" }, { "Ruby", "ياقوت أحمر" }, { "Emerald", "زمرد" }, { "Topaz", "توباز" },
            { "Every socket needs a gem part.", "كل تجويف يحتاج جزءًا من القلب." }, { "Each part can only be used once.", "كل جزء يُستخدم مرة واحدة فقط." },
            { "Some sockets stay dark.", "بعض التجاويف تبقى مظلمة." }, { "The Heart is cold. Four sockets wait around it.", "القلب بارد. أربعة تجاويف تنتظر حوله." },
            { "Set the Heart", "ركّب القلب" }, { "Tip: each gem part shows the number its shrine gave.", "نصيحة: كل جزء يُظهر الرقم الذي أعطاه مزاره." },
            // Buttons
            { "Turn ◄", "أدر ◄" }, { "Turn ►", "أدر ►" }, { "Flip", "اقلب" }, { "Open", "افتح" }, { "Unlock", "افتح القفل" },
        };

        // ---------- Arabic shaping ----------

        // letter -> (isolated form, number of forms: 1 none, 2 right-joining, 4 dual-joining)
        static readonly Dictionary<char, (int iso, int n)> Forms = new Dictionary<char, (int, int)>
        {
            { 'ء', (0xFE80, 1) }, { 'آ', (0xFE81, 2) }, { 'أ', (0xFE83, 2) }, { 'ؤ', (0xFE85, 2) }, { 'إ', (0xFE87, 2) },
            { 'ئ', (0xFE89, 4) }, { 'ا', (0xFE8D, 2) }, { 'ب', (0xFE8F, 4) }, { 'ة', (0xFE93, 2) }, { 'ت', (0xFE95, 4) },
            { 'ث', (0xFE99, 4) }, { 'ج', (0xFE9D, 4) }, { 'ح', (0xFEA1, 4) }, { 'خ', (0xFEA5, 4) }, { 'د', (0xFEA9, 2) },
            { 'ذ', (0xFEAB, 2) }, { 'ر', (0xFEAD, 2) }, { 'ز', (0xFEAF, 2) }, { 'س', (0xFEB1, 4) }, { 'ش', (0xFEB5, 4) },
            { 'ص', (0xFEB9, 4) }, { 'ض', (0xFEBD, 4) }, { 'ط', (0xFEC1, 4) }, { 'ظ', (0xFEC5, 4) }, { 'ع', (0xFEC9, 4) },
            { 'غ', (0xFECD, 4) }, { 'ف', (0xFED1, 4) }, { 'ق', (0xFED5, 4) }, { 'ك', (0xFED9, 4) }, { 'ل', (0xFEDD, 4) },
            { 'م', (0xFEE1, 4) }, { 'ن', (0xFEE5, 4) }, { 'ه', (0xFEE9, 4) }, { 'و', (0xFEED, 2) }, { 'ى', (0xFEEF, 2) },
            { 'ي', (0xFEF1, 4) },
        };

        static bool IsMark(char c) => (c >= 'ً' && c <= 'ٟ') || c == 'ٰ';
        static bool IsArabicLetter(char c) => Forms.ContainsKey(c) || c == 'ـ';
        static bool JoinsForward(char c) => c == 'ـ' || (Forms.TryGetValue(c, out var f) && f.n == 4);
        static bool JoinsBack(char c) => c == 'ـ' || (Forms.TryGetValue(c, out var f) && f.n > 1);
        static bool IsRtl(char c) => (c >= '؀' && c <= 'ۿ') || (c >= 'ﭐ' && c <= '﻿');
        static bool IsLtr(char c) => char.IsLetterOrDigit(c) && !IsRtl(c);

        static int LamAlef(char alef)
        {
            switch (alef) { case 'آ': return 0xFEF5; case 'أ': return 0xFEF7; case 'إ': return 0xFEF9; case 'ا': return 0xFEFB; default: return 0; }
        }

        // Convert logical Arabic text to contextual presentation forms (still in logical order).
        static string ShapeLogical(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!Forms.TryGetValue(c, out var f)) { sb.Append(c); continue; }

                int p = i - 1; while (p >= 0 && IsMark(s[p])) p--;
                int nx = i + 1; while (nx < s.Length && IsMark(s[nx])) nx++;
                bool prevJoins = p >= 0 && JoinsForward(s[p]);
                bool nextJoins = nx < s.Length && IsArabicLetter(s[nx]) && JoinsBack(s[nx]);

                if (c == 'ل' && nx < s.Length && LamAlef(s[nx]) != 0)
                {
                    sb.Append((char)(LamAlef(s[nx]) + (prevJoins ? 1 : 0)));
                    i = nx;
                    continue;
                }
                int form; // 0 iso, 1 final, 2 initial, 3 medial
                if (f.n == 1) form = 0;
                else if (f.n == 2) form = prevJoins ? 1 : 0;
                else form = prevJoins ? (nextJoins ? 3 : 1) : (nextJoins ? 2 : 0);
                sb.Append((char)(f.iso + form));
            }
            return sb.ToString();
        }

        static readonly Dictionary<char, char> Mirror = new Dictionary<char, char>
        { { '(', ')' }, { ')', '(' }, { '«', '»' }, { '»', '«' }, { '[', ']' }, { ']', '[' }, { '<', '>' }, { '>', '<' } };

        // Reverse one line for display, keeping Latin/number runs in their own order.
        static string VisualLine(string logical)
        {
            var shaped = ShapeLogical(logical);
            var sb = new StringBuilder(shaped.Length);
            int i = shaped.Length - 1;
            while (i >= 0)
            {
                if (IsLtr(shaped[i]))
                {
                    int end = i;
                    // extend the run over LTR chars and inner punctuation like "." ":" between digits
                    while (i >= 0 && (IsLtr(shaped[i]) || ((shaped[i] == '.' || shaped[i] == ':' || shaped[i] == ',' || shaped[i] == ' ' || shaped[i] == '/') && i > 0 && IsLtr(shaped[i - 1]) && end - i < 60))) i--;
                    sb.Append(shaped, i + 1, end - i);
                }
                else
                {
                    char c = shaped[i];
                    sb.Append(Mirror.TryGetValue(c, out var m) ? m : c);
                    i--;
                }
            }
            return sb.ToString();
        }

        static bool HasArabic(string s)
        {
            foreach (var c in s) if (IsRtl(c)) return true;
            return false;
        }

        // Shape a (possibly multi-line) string for single-line renderers like buttons and 3D text.
        public static string Shape(string s)
        {
            if (string.IsNullOrEmpty(s) || !HasArabic(s)) return s;
            var lines = s.Split('\n');
            for (int i = 0; i < lines.Length; i++) lines[i] = VisualLine(lines[i]);
            return string.Join("\n", lines);
        }

        static readonly GUIContent tmp = new GUIContent();

        // IMGUI label with right-to-left word wrapping for Arabic.
        public static void Label(Rect r, string s, GUIStyle style)
        {
            if (string.IsNullOrEmpty(s) || !HasArabic(s)) { GUI.Label(r, s, style); return; }

            var st = new GUIStyle(style) { wordWrap = false, alignment = MirrorAlign(style.alignment) };
            string key = s + "\u0001" + (int)r.width + "\u0001" + style.fontSize + "\u0001" + style.wordWrap;
            if (cache.TryGetValue(key, out var cached)) { GUI.Label(r, cached, st); return; }
            var output = new StringBuilder();
            foreach (var para in s.Split('\n'))
            {
                if (!style.wordWrap) { Append(output, VisualLine(para)); continue; }
                var words = para.Split(' ');
                var line = new StringBuilder();
                foreach (var w in words)
                {
                    string trial = line.Length == 0 ? w : line + " " + w;
                    tmp.text = VisualLine(trial);
                    if (line.Length > 0 && st.CalcSize(tmp).x > r.width - 4)
                    {
                        Append(output, VisualLine(line.ToString()));
                        line.Clear().Append(w);
                    }
                    else { line.Clear().Append(trial); }
                }
                Append(output, VisualLine(line.ToString()));
            }
            if (cache.Count > 500) cache.Clear();
            cache[key] = output.ToString();
            GUI.Label(r, cache[key], st);
        }

        static readonly Dictionary<string, string> cache = new Dictionary<string, string>();

        static void Append(StringBuilder sb, string line) { if (sb.Length > 0) sb.Append('\n'); sb.Append(line); }

        static TextAnchor MirrorAlign(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAnchor.UpperRight;
                case TextAnchor.MiddleLeft: return TextAnchor.MiddleRight;
                case TextAnchor.LowerLeft: return TextAnchor.LowerRight;
                default: return a;
            }
        }
    }
}
