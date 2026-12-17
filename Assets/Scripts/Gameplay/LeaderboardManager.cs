using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Persistent Top-5 High Score & Best Time Leaderboard stored in PlayerPrefs.
    /// </summary>
    public static class LeaderboardManager
    {
        private const int MaxEntries = 5;
        private const string KeyPrefix = "DRRM_LB_";

        public struct Entry
        {
            public int score;
            public float timeSeconds;
            public string mode;
            public string rank;
        }

        public static bool RecordRun(int score, float timeSeconds, string mode, string rank)
        {
            List<Entry> entries = LoadEntries();
            int prevBest = entries.Count > 0 ? entries[0].score : 0;

            entries.Add(new Entry
            {
                score = score,
                timeSeconds = timeSeconds,
                mode = mode,
                rank = rank
            });

            entries.Sort((a, b) =>
            {
                int cmp = b.score.CompareTo(a.score);
                return cmp != 0 ? cmp : a.timeSeconds.CompareTo(b.timeSeconds);
            });

            if (entries.Count > MaxEntries)
            {
                entries.RemoveRange(MaxEntries, entries.Count - MaxEntries);
            }

            for (int i = 0; i < entries.Count; i++)
            {
                PlayerPrefs.SetInt($"{KeyPrefix}S_{i}", entries[i].score);
                PlayerPrefs.SetFloat($"{KeyPrefix}T_{i}", entries[i].timeSeconds);
                PlayerPrefs.SetString($"{KeyPrefix}M_{i}", entries[i].mode);
                PlayerPrefs.SetString($"{KeyPrefix}R_{i}", entries[i].rank);
            }
            PlayerPrefs.SetInt($"{KeyPrefix}Count", entries.Count);
            PlayerPrefs.Save();

            return score > prevBest;
        }

        public static List<Entry> LoadEntries()
        {
            int count = PlayerPrefs.GetInt($"{KeyPrefix}Count", 0);
            List<Entry> list = new List<Entry>();
            for (int i = 0; i < count && i < MaxEntries; i++)
            {
                list.Add(new Entry
                {
                    score = PlayerPrefs.GetInt($"{KeyPrefix}S_{i}", 0),
                    timeSeconds = PlayerPrefs.GetFloat($"{KeyPrefix}T_{i}", 0f),
                    mode = PlayerPrefs.GetString($"{KeyPrefix}M_{i}", "BEGINNER"),
                    rank = PlayerPrefs.GetString($"{KeyPrefix}R_{i}", "RANK B")
                });
            }
            return list;
        }

        public static string BuildLeaderboardText()
        {
            List<Entry> entries = LoadEntries();
            if (entries.Count == 0)
            {
                return "No completed DRRM runs recorded yet.\nComplete all 4 missions to claim #1 on the Leaderboard!";
            }

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                int mins = Mathf.FloorToInt(e.timeSeconds / 60f);
                int secs = Mathf.FloorToInt(e.timeSeconds % 60f);
                sb.AppendLine($"#{i + 1}   {e.score,4} pts  |  {mins:00}:{secs:00}  |  {e.mode}  ({e.rank})");
            }
            return sb.ToString().TrimEnd();
        }
    }
}
