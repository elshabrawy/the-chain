using System.Collections;
using UnityEngine;

namespace TheChain
{
    // The Daily Chain screen, and the picture players share (a daily result or their chapter progress).
    public partial class GameManager
    {
        DailySave daily;
        DailyChain.Puzzle dailyPuzzle;
        string dailyInput = "", dailyFeedback;
        bool dailyShowHint;

        const string StoreLinkIos = "https://apps.apple.com/app/id6841796640";
        const string StoreLinkAndroid = "https://play.google.com/store/apps/details?id=com.shebotech.thechain";
        static string StoreLink => Application.platform == RuntimePlatform.IPhonePlayer ? StoreLinkIos : StoreLinkAndroid;

        int DailyNumber => DailyChain.Number(DailyChain.Today);

        void OpenDaily()
        {
            daily = DailySave.Load();
            dailyPuzzle = DailyChain.Make(DailyNumber);
            dailyInput = ""; dailyFeedback = null; dailyShowHint = daily.hint;
            GoTo(View.Daily);
        }

        // One guess. Returns true when the chain is finished (won or out of tries).
        public bool DailyGuess(int value)
        {
            if (daily == null || daily.done) return true;
            daily.guesses.Add(value);
            long ans = dailyPuzzle.Answer;
            if (value == ans)
            {
                daily.done = daily.won = true;
                daily.played++; daily.wins++;
                daily.streak = daily.lastWin == DailyChain.Key(DailyChain.Today.AddDays(-1)) ? daily.streak + 1 : 1;
                daily.lastWin = DailyChain.Key(DailyChain.Today);
                daily.bestStreak = Mathf.Max(daily.bestStreak, daily.streak);
                int reward = 25 + (daily.guesses.Count == 1 ? 10 : 0);
                Save.coins += reward; SaveSystem.Save(Save);
                dailyFeedback = Loc.T("The chain holds!") + "  +" + reward + " " + Loc.T("coins");
                Sfx.Play(Sfx.Solve); Haptics.Heavy();
            }
            else
            {
                dailyFeedback = value + "  —  " + Loc.T(value > ans ? "too high" : "too low");
                Sfx.Play(Sfx.Wrong); Haptics.Light();
                if (daily.guesses.Count >= DailyChain.MaxTries)
                {
                    daily.done = true; daily.played++; daily.streak = 0;
                    dailyFeedback = Loc.T("The chain broke. Come back tomorrow for a new one.");
                }
            }
            daily.Save();
            return daily.done;
        }

        void DrawDaily()
        {
            if (daily == null) OpenDaily();
            if (daily.day != DailyChain.Key(DailyChain.Today)) OpenDaily(); // midnight passed
            if (Btn(new Rect(20, 20, 130, 52), "Back")) { GoTo(View.Menu); return; }
            Text(new Rect(0, 22, vw, 50), Loc.T("Daily Chain") + " #" + DailyNumber, title, false);
            Text(new Rect(vw - 330, 20, 310, 52), Loc.T("Streak") + ": " + daily.streak, new GUIStyle(gold) { alignment = TextAnchor.MiddleRight }, false);

            DrawChainTiles(new Rect(0, 110, vw, 130), daily.done, daily.won);

            float y = 270;
            if (!daily.done)
            {
                Text(new Rect(0, y, vw, 34), "What is the next link of the chain?", new GUIStyle(body) { alignment = TextAnchor.MiddleCenter });
                // the number being typed
                var box = new Rect(vw / 2 - 130, y + 42, 260, 64);
                GUI.Box(box, GUIContent.none, panelStyle);
                GUI.Label(box, dailyInput.Length == 0 ? "_" : dailyInput, new GUIStyle(title) { fontSize = 40, font = null });

                float bw = 74, gap = 10, total = 10 * bw + 9 * gap, x0 = vw / 2 - total / 2, ky = y + 124;
                for (int d = 0; d < 10; d++)
                {
                    int digit = (d + 1) % 10;
                    if (Btn(new Rect(x0 + d * (bw + gap), ky, bw, 64), digit.ToString()) && dailyInput.Length < 4) dailyInput += digit;
                }
                float ry = ky + 76;
                if (Btn(new Rect(vw / 2 - 330, ry, 200, 60), "Delete") && dailyInput.Length > 0) dailyInput = dailyInput.Substring(0, dailyInput.Length - 1);
                GUI.enabled = dailyInput.Length > 0;
                if (Btn(new Rect(vw / 2 - 110, ry, 220, 60), "Try")) { int v = int.Parse(dailyInput); dailyInput = ""; DailyGuess(v); }
                GUI.enabled = true;
                if (Btn(new Rect(vw / 2 + 130, ry, 200, 60), dailyShowHint ? "Hint shown" : "Hint")) { dailyShowHint = true; daily.hint = true; daily.Save(); Sfx.Play(Sfx.Hint); }

                string tries = ""; for (int i = 0; i < DailyChain.MaxTries; i++) tries += i < daily.guesses.Count ? "● " : "○ ";
                Text(new Rect(0, ry + 72, vw, 30), Loc.T("Tries") + ":  " + tries.Trim(), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, font = null }, false);
                string line = dailyShowHint ? Loc.T("Hint") + ": " + Loc.T(DailyChain.FamilyHints[dailyPuzzle.family]) : dailyFeedback;
                if (dailyShowHint && dailyFeedback != null) line = dailyFeedback + "     " + line;
                if (line != null) Text(new Rect(40, ry + 104, vw - 80, 34), line, new GUIStyle(gold) { alignment = TextAnchor.MiddleCenter, fontSize = 20 }, false);
                // keyboard, for desktop
                var e = Event.current;
                if (e.type == EventType.KeyDown)
                {
                    if (e.keyCode >= KeyCode.Alpha0 && e.keyCode <= KeyCode.Alpha9 && dailyInput.Length < 4) dailyInput += (char)('0' + (e.keyCode - KeyCode.Alpha0));
                    else if (e.keyCode == KeyCode.Backspace && dailyInput.Length > 0) dailyInput = dailyInput.Substring(0, dailyInput.Length - 1);
                    else if ((e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && dailyInput.Length > 0) { int v = int.Parse(dailyInput); dailyInput = ""; DailyGuess(v); }
                }
                return;
            }

            // finished for today
            var r = new Rect(vw / 2 - 360, y, 720, 400);
            GUI.Box(r, GUIContent.none, panelStyle);
            Text(new Rect(r.x, r.y + 14, r.width, 48), daily.won ? "Solved!" : "The chain broke", title);
            string sub = daily.won ? Loc.T("Solved in") + " " + daily.guesses.Count + " / " + DailyChain.MaxTries + (daily.hint ? "  (" + Loc.T("with a hint") + ")" : "")
                                   : Loc.T("The answer was") + " " + dailyPuzzle.Answer;
            Text(new Rect(r.x, r.y + 66, r.width, 32), sub, new GUIStyle(body) { alignment = TextAnchor.MiddleCenter }, false);
            Text(new Rect(r.x, r.y + 104, r.width, 32), Loc.T("Streak") + ": " + daily.streak + "     " + Loc.T("Best") + ": " + daily.bestStreak + "     " + Loc.T("Won") + ": " + daily.wins + " / " + daily.played,
                 new GUIStyle(gold) { alignment = TextAnchor.MiddleCenter, fontSize = 20 }, false);
            Text(new Rect(r.x, r.y + 140, r.width, 30), Loc.T("Why") + ": " + Loc.T(DailyChain.FamilyHints[dailyPuzzle.family]), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter }, false);
            var left = DailyChain.Today.AddDays(1) - System.DateTime.Now;
            Text(new Rect(r.x, r.y + 186, r.width, 34), Loc.T("Next chain in") + " " + left.Hours.ToString("00") + ":" + left.Minutes.ToString("00") + ":" + left.Seconds.ToString("00"), new GUIStyle(body) { alignment = TextAnchor.MiddleCenter }, false);
            if (Btn(new Rect(r.x + r.width / 2 - 260, r.yMax - 100, 250, 64), "Share")) ShareCard("daily");
            if (Btn(new Rect(r.x + r.width / 2 + 10, r.yMax - 100, 250, 64), "Back")) GoTo(View.Menu);
        }

        // Five numbers joined by chain links, and the "?" link.
        void DrawChainTiles(Rect area, bool done, bool won)
        {
            float w = 150, h = area.height - 10, gap = 34, total = 6 * w + 5 * gap, x0 = area.x + area.width / 2 - total / 2;
            var c0 = GUI.color;
            for (int k = 0; k < 6; k++)
            {
                int i = Loc.Arabic ? 5 - k : k;
                var r = new Rect(x0 + k * (w + gap), area.y, w, h);
                if (k < 5)
                {
                    GUI.color = new Color(0.85f, 0.68f, 0.3f, 0.9f);
                    GUI.DrawTexture(new Rect(r.xMax + 2, r.center.y - 9, gap - 4, 6), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(r.xMax + 2, r.center.y + 3, gap - 4, 6), Texture2D.whiteTexture);
                    GUI.color = c0;
                }
                GUI.Box(r, GUIContent.none, panelStyle);
                string s; Color col = Build.Gold;
                if (i < 5) s = dailyPuzzle.terms[i].ToString();
                else if (done && shareMode == null) { s = dailyPuzzle.Answer.ToString(); col = won ? new Color(0.5f, 0.95f, 0.55f) : new Color(1f, 0.45f, 0.4f); }
                else s = "?";
                GUI.Label(r, s, new GUIStyle(title) { fontSize = s.Length > 3 ? 38 : 48, font = null, normal = { textColor = col } });
            }
        }

        // ---------------- Sharing ----------------

        string shareMode;
        Texture2D shareBg;

        public void ShareCard(string mode)
        {
            if (shareMode != null) return;
            StartCoroutine(DoShare(mode));
        }

        IEnumerator DoShare(string mode)
        {
            shareMode = mode;
            yield return null;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            shareMode = null;
            var png = tex.EncodeToPNG();
            Destroy(tex);
            Share.Image(png, ShareText(mode), Loc.T("Share"));
        }

        string ShareText(string mode)
        {
            if (mode == "daily")
            {
                string res = daily.won ? Loc.T("solved in") + " " + daily.guesses.Count + "/" + DailyChain.MaxTries : Loc.T("the chain broke");
                return Loc.T("The Chain") + " · " + Loc.T("Daily Chain") + " #" + DailyNumber + " — " + res + " · " + Loc.T("Streak") + " " + daily.streak + "\n"
                       + Loc.T("Can you find the next link?") + " " + StoreLink;
            }
            int parts = 0; for (int i = 1; i <= 4; i++) if (HasItem("chain_gem_" + i) || Save.Stat("c1_master").solved) parts++;
            return Loc.T("The Chain") + " · " + Loc.T("I found") + " " + parts + "/4 " + Loc.T("parts of the Chain Stone") + " · ★ " + ChapterStars(0) + "/" + chapters[0].puzzles.Length * 3 + "\n"
                   + Loc.T("Can you rebuild the chain?") + " " + StoreLink;
        }

        int ChapterStars(int c) { int n = 0; foreach (var p in chapters[c].puzzles) n += Save.Stat(p.id).Stars; return n; }

        // Drawn alone, for one frame, and captured as the shared picture.
        void DrawShareCard()
        {
            if (shareBg == null)
            {
                shareBg = new Texture2D(1, 64) { wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < 64; i++) shareBg.SetPixel(0, i, Color.Lerp(new Color(0.02f, 0.03f, 0.08f), new Color(0.1f, 0.12f, 0.24f), Mathf.Sin(i / 63f * Mathf.PI)));
                shareBg.Apply();
            }
            GUI.DrawTexture(new Rect(0, 0, vw, vh), shareBg);
            GUI.DrawTexture(new Rect(0, 0, vw, vh), vignette);
            Text(new Rect(0, 26, vw, 80), "THE CHAIN", new GUIStyle(title) { fontSize = 64 });
            Text(new Rect(0, 100, vw, 34), "Connected Minds", new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Italic, normal = { textColor = new Color(0.8f, 0.75f, 0.6f) } });

            if (shareMode == "daily")
            {
                Text(new Rect(0, 150, vw, 44), Loc.T("Daily Chain") + " #" + DailyNumber, new GUIStyle(gold) { alignment = TextAnchor.MiddleCenter, fontSize = 30 }, false);
                DrawChainTiles(new Rect(0, 210, vw, 130), true, daily.won);
                // one dot per try: red = wrong, green = the answer, grey = not used
                float dx = 64, x0 = vw / 2 - dx * DailyChain.MaxTries / 2;
                for (int i = 0; i < DailyChain.MaxTries; i++)
                {
                    Color c = i >= daily.guesses.Count ? new Color(0.4f, 0.4f, 0.45f) : daily.guesses[i] == dailyPuzzle.Answer ? new Color(0.45f, 0.95f, 0.5f) : new Color(1f, 0.4f, 0.35f);
                    GUI.Label(new Rect(x0 + i * dx, 370, dx, 60), "●", new GUIStyle(title) { fontSize = 52, font = null, normal = { textColor = c } });
                }
                string res = daily.won ? Loc.T("Solved in") + " " + daily.guesses.Count + " / " + DailyChain.MaxTries : Loc.T("The chain broke");
                Text(new Rect(0, 440, vw, 40), res + "     " + Loc.T("Streak") + ": " + daily.streak, new GUIStyle(gold) { alignment = TextAnchor.MiddleCenter, fontSize = 26 }, false);
                Text(new Rect(0, 500, vw, 40), "Can you find the next link?", new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontSize = 24 });
            }
            else
            {
                var ps = chapters[0].puzzles;
                float rowH = 46, y0 = 160;
                for (int i = 0; i < ps.Length; i++)
                {
                    var s = Save.Stat(ps[i].id);
                    var row = new Rect(vw / 2 - 330, y0 + i * rowH, 660, rowH - 6);
                    GUI.Box(row, GUIContent.none, panelStyle);
                    Text(new Rect(row.x + 20, row.y, 440, row.height), ps[i].title, new GUIStyle(body) { alignment = Loc.Arabic ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft }, false);
                    GUI.Label(new Rect(row.xMax - 170, row.y, 150, row.height), Stars(s.Stars), new GUIStyle(title) { fontSize = 28, font = null });
                }
                int parts = 0; for (int i = 1; i <= 4; i++) if (HasItem("chain_gem_" + i) || Save.Stat("c1_master").solved) parts++;
                string dots = ""; for (int i = 0; i < 4; i++) dots += i < parts ? "● " : "○ ";
                float yb = y0 + ps.Length * rowH + 14;
                GUI.Label(new Rect(0, yb, vw, 56), dots.Trim(), new GUIStyle(title) { fontSize = 44, font = null, normal = { textColor = new Color(0.85f, 0.45f, 1f) } });
                Text(new Rect(0, yb + 58, vw, 34), Loc.T("Chain Stone") + ": " + parts + " / 4      ★ " + ChapterStars(0) + " / " + ps.Length * 3, new GUIStyle(gold) { alignment = TextAnchor.MiddleCenter, fontSize = 24 }, false);
            }
            Text(new Rect(0, vh - 70, vw, 30), "Free on the App Store and Google Play", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            Text(new Rect(0, vh - 42, vw, 26), "Shebo Tech", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 14 });
        }
    }
}
