using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // Puzzle content lives in Resources/chapter1.json, separate from code.
    [Serializable]
    public class PuzzleDef
    {
        public string id;
        public string title;
        public string type;
        public string difficulty;
        public string intro;
        public string solution;
        public string[] hints;
        public int[] hintCosts;
        public int rewardCoins;
        public string[] journalOnStart;
        public string[] journalOnSolve;
        public string[] rewardItems;
        public string outro;
        public string next;
    }

    [Serializable]
    public class ChapterData
    {
        public string chapterTitle;
        public PuzzleDef[] puzzles;

        public static ChapterData Load(string resource)
        {
            var asset = Resources.Load<TextAsset>(resource);
            return asset == null ? null : JsonUtility.FromJson<ChapterData>(asset.text);
        }
    }

    [Serializable]
    public class PuzzleStat
    {
        public string id;
        public bool solved;
        public bool solvedWithoutHints;
        public bool shard;
        public int hintLevel;
        public int wrongAttempts;

        public int Stars => solved ? 1 + (solvedWithoutHints ? 1 : 0) + (shard ? 1 : 0) : 0;
    }

    [Serializable]
    public class SaveData
    {
        public int coins = 100;
        public string currentPuzzle = "";
        public List<string> journal = new List<string>();
        public List<string> items = new List<string>();
        public List<PuzzleStat> stats = new List<PuzzleStat>();

        public PuzzleStat Stat(string id)
        {
            var s = stats.Find(x => x.id == id);
            if (s == null) { s = new PuzzleStat { id = id }; stats.Add(s); }
            return s;
        }
    }

    public static class SaveSystem
    {
        const string Key = "thechain_save_v1";

        public static SaveData Load()
        {
            var json = PlayerPrefs.GetString(Key, "");
            return string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json);
        }

        public static void Save(SaveData d)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(d));
            PlayerPrefs.Save();
        }

        public static void Reset() { PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save(); }
    }
}
