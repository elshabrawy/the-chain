using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // The Daily Chain: one number chain a day, the same for every player. Five links are shown; find the sixth.
    public static class DailyChain
    {
        public const int MaxTries = 4;
        static readonly DateTime First = new DateTime(2026, 12, 1);

        public static DateTime Today => DateTime.Now.Date;
        public static int Number(DateTime day) => (int)(day - First).TotalDays + 1;
        public static string Key(DateTime day) => day.ToString("yyyy-MM-dd");

        public struct Puzzle { public long[] terms; public int family; public long Answer => terms[5]; }

        public static readonly string[] FamilyHints =
        {
            "Each number grows by the same amount.",
            "Each number is about twice the one before.",
            "Think of square numbers: 1, 4, 9, 16, 25...",
            "Each number is the sum of the two before it.",
            "The steps between the numbers take turns.",
            "The gaps between the numbers grow by the same amount each time.",
            "Each number is about three times the one before.",
        };

        public static Puzzle Make(int dayNumber)
        {
            var r = new System.Random(dayNumber * 7919 + 13);
            for (int attempt = 0; ; attempt++)
            {
                int fam = r.Next(FamilyHints.Length);
                var t = new long[6];
                switch (fam)
                {
                    case 0: { long a = r.Next(2, 30), d = r.Next(3, 17); for (int i = 0; i < 6; i++) t[i] = a + d * i; break; }
                    case 1: { long a = r.Next(2, 7); int k = new[] { -1, 1, 2, 3 }[r.Next(4)]; t[0] = a; for (int i = 1; i < 6; i++) t[i] = t[i - 1] * 2 + k; break; }
                    case 2: { int s = r.Next(1, 8), k = r.Next(-3, 6); for (int i = 0; i < 6; i++) t[i] = (long)(s + i) * (s + i) + k; break; }
                    case 3: { t[0] = r.Next(1, 6); t[1] = t[0] + r.Next(1, 6); for (int i = 2; i < 6; i++) t[i] = t[i - 1] + t[i - 2]; break; }
                    case 4: { long a = r.Next(1, 20); int p = r.Next(2, 10), q = r.Next(2, 10); if (p == q) q++; t[0] = a; for (int i = 1; i < 6; i++) t[i] = t[i - 1] + (i % 2 == 1 ? p : q); break; }
                    case 5: { long a = r.Next(1, 15); int d = r.Next(1, 6), g = r.Next(1, 4); t[0] = a; for (int i = 1; i < 6; i++) t[i] = t[i - 1] + d + g * (i - 1); break; }
                    default: { long a = r.Next(1, 5); int k = new[] { -1, 1, 2 }[r.Next(3)]; t[0] = a; for (int i = 1; i < 6; i++) t[i] = t[i - 1] * 3 + k; break; }
                }
                bool ok = t[5] > 0 && t[5] <= 9999;
                for (int i = 0; i < 5; i++) if (t[i] <= 0 || t[i] >= t[i + 1]) ok = false;
                if (ok || attempt > 50) return new Puzzle { terms = t, family = fam };
            }
        }
    }

    // Kept apart from the story save, so "Reset Progress" doesn't wipe the streak.
    [Serializable]
    public class DailySave
    {
        public string day = "";             // the day the fields below belong to
        public List<int> guesses = new List<int>();
        public bool done, won, hint;
        public string lastWin = "";         // for the streak
        public int streak, bestStreak, played, wins;

        const string Key = "thechain_daily_v1";

        public static DailySave Load()
        {
            var json = PlayerPrefs.GetString(Key, "");
            var d = string.IsNullOrEmpty(json) ? new DailySave() : JsonUtility.FromJson<DailySave>(json);
            string today = DailyChain.Key(DailyChain.Today);
            if (d.day != today) { d.day = today; d.guesses.Clear(); d.done = d.won = d.hint = false; }
            // a missed day breaks the streak
            if (d.lastWin != today && d.lastWin != DailyChain.Key(DailyChain.Today.AddDays(-1))) d.streak = 0;
            return d;
        }

        public void Save() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
        public static void Reset() { PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save(); }
    }
}
