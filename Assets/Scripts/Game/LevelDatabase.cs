using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using AlchemyMatch.Core;

namespace AlchemyMatch.Game
{
    public static class LevelDatabase
    {
        public static List<LevelData> Levels = new List<LevelData>();
        public static string LoadedSource = "";
        public static bool UnlockAllForReview = true; // Tiện lợi cho giảng viên / sinh viên kiểm tra nhanh cả 50 màn

        public static void LoadLevels(string customFilePath = null)
        {
            string json = null;
            if (!string.IsNullOrEmpty(customFilePath) && File.Exists(customFilePath))
            {
                try
                {
                    json = File.ReadAllText(customFilePath, Encoding.UTF8);
                    LoadedSource = customFilePath;
                }
                catch { json = null; }
            }

            if (string.IsNullOrEmpty(json))
            {
                try
                {
                    string pd = Path.Combine(Application.persistentDataPath, "levels.json");
                    if (File.Exists(pd))
                    {
                        json = File.ReadAllText(pd, Encoding.UTF8);
                        LoadedSource = "PersistentData/levels.json";
                    }
                }
                catch { json = null; }
            }

            if (string.IsNullOrEmpty(json) && !Application.isMobilePlatform)
            {
                try
                {
                    string sa = Path.Combine(Application.streamingAssetsPath, "levels.json");
                    if (File.Exists(sa))
                    {
                        json = File.ReadAllText(sa, Encoding.UTF8);
                        LoadedSource = "StreamingAssets/levels.json";
                    }
                }
                catch { json = null; }
            }

            if (string.IsNullOrEmpty(json))
            {
                TextAsset ta = Resources.Load<TextAsset>("levels");
                if (ta != null)
                {
                    json = ta.text;
                    LoadedSource = "Resources/levels.json";
                }
            }

            Levels.Clear();
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    LevelFile lf = JsonUtility.FromJson<LevelFile>(json);
                    if (lf != null && lf.levels != null && lf.levels.Length > 0)
                    {
                        Levels.AddRange(lf.levels);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("Không đọc được levels.json: " + ex.Message);
                }
            }

            if (Levels.Count == 0)
            {
                // Fallback an toàn nếu file bị xóa nhầm
                LevelData d = new LevelData();
                d.id = 1; d.name = "Lò Luyện Sơ Khai"; d.width = 7; d.height = 7;
                d.layout = new string[] { ".......", ".......", ".......", ".......", ".E.E.E.", ".......", "......." };
                d.moves = 18; d.colors = 4; d.targetElements = 3;
                Levels.Add(d);
                LoadedSource = "Fallback mặc định";
            }

            UnlockAllForReview = PlayerPrefs.GetInt("AM_UnlockAll", 1) == 1;
        }

        public static bool LoadLevelsFromJson(string json, string sourceLabel = "Editor Memory")
        {
            if (string.IsNullOrEmpty(json)) return false;
            try
            {
                LevelFile lf = JsonUtility.FromJson<LevelFile>(json);
                if (lf != null && lf.levels != null && lf.levels.Length > 0)
                {
                    Levels.Clear();
                    Levels.AddRange(lf.levels);
                    LoadedSource = sourceLabel;
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Không đọc được dữ liệu JSON level: " + ex.Message);
            }
            return false;
        }

        public static void UpsertLevel(LevelData lv)
        {
            if (lv == null) return;
            LevelData copy = lv.Copy();
            for (int i = 0; i < Levels.Count; i++)
            {
                if (Levels[i].id == copy.id)
                {
                    Levels[i] = copy;
                    return;
                }
            }
            Levels.Add(copy);
        }

        public static LevelData Get(int id)
        {
            for (int i = 0; i < Levels.Count; i++)
                if (Levels[i].id == id) return Levels[i];
            int idx = Mathf.Clamp(id - 1, 0, Levels.Count - 1);
            return Levels[idx];
        }

        public static int UnlockedMax
        {
            get { return Mathf.Max(1, PlayerPrefs.GetInt("AM_Unlocked", 1)); }
            set { PlayerPrefs.SetInt("AM_Unlocked", Mathf.Max(UnlockedMax, value)); PlayerPrefs.Save(); }
        }

        public static bool IsUnlocked(int id)
        {
            return UnlockAllForReview || id <= UnlockedMax;
        }

        public static void SetUnlockAll(bool val)
        {
            UnlockAllForReview = val;
            PlayerPrefs.SetInt("AM_UnlockAll", val ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static int GetStars(int id) { return PlayerPrefs.GetInt("AM_Stars_" + id, 0); }
        public static int GetBestScore(int id) { return PlayerPrefs.GetInt("AM_Score_" + id, 0); }

        public static void RecordWin(int id, int stars, int score)
        {
            if (stars > GetStars(id)) PlayerPrefs.SetInt("AM_Stars_" + id, stars);
            if (score > GetBestScore(id)) PlayerPrefs.SetInt("AM_Score_" + id, score);
            UnlockedMax = Mathf.Min(Levels.Count, id + 1);
            PlayerPrefs.Save();
        }

        public static int TotalStars()
        {
            int s = 0;
            for (int i = 0; i < Levels.Count; i++) s += GetStars(Levels[i].id);
            return s;
        }
    }
}
