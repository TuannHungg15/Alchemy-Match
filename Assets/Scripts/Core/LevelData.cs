// Alchemy Match - dữ liệu level (khớp Docs/LevelFormat.md).
// Viết theo C# 5 để vừa chạy trong Unity vừa chạy được trong bộ mô phỏng PowerShell.
using System;
using System.Collections.Generic;

namespace AlchemyMatch.Core
{
    [Serializable]
    public class LevelData
    {
        public int id = 1;
        public string name = "";
        public int width = 9;
        public int height = 9;
        public string[] layout = new string[0];
        public int moves = 20;
        public int colors = 5;
        public int targetElements = 3;
        public string[] elementTypes = new string[0];
        public int elementSpawnEvery = 3;
        public int bombTimer = 10;
        public int bombSpawnEvery = 0;
        public int bombSpawnMax = 0;
        public int hammer = 0;
        public int swap = 0;
        public int transmute = 0;
        public int cauldronCharge = 0;
        public string bossHazard = "";
        public int bossEvery = 0;
        public int bossMax = 0;
        public int playTimeSec = 90;
        public bool isBoss = false;
        public float targetAPI = 0f;
        public string intro = "";
        public string newMechanic = "";
        public string notes = "";

        public LevelData Copy()
        {
            LevelData d = (LevelData)MemberwiseClone();
            d.layout = layout != null ? (string[])layout.Clone() : new string[0];
            d.elementTypes = elementTypes != null ? (string[])elementTypes.Clone() : new string[0];
            return d;
        }
    }

    [Serializable]
    public class LevelFile
    {
        public string game = "Alchemy Match";
        public int version = 1;
        public LevelData[] levels = new LevelData[0];
    }

    /// <summary>Kết quả tính Alchemy Pressure Index (API).</summary>
    public class ApiResult
    {
        public int colors, elements, tVal, ice, rock, chain, leylines, initialBombs, bombs, obstacleHp, boardSize, moves;
        public double oFactor, lFactor, api;
        public string difficultyClass;
    }

    public static class Calc
    {
        public static readonly string[] ElementNames = { "Earth", "Water", "Fire", "Wind", "Lightning", "Void" };
        public static readonly string[] ElementViNames = { "Đất", "Nước", "Lửa", "Gió", "Sét", "Hư Không" };

        // API = ((C^2 + T_val) * O_factor * L_factor / M) * 12
        public static ApiResult Api(LevelData lv)
        {
            ApiResult r = new ApiResult();
            r.colors = lv.colors;
            r.elements = lv.targetElements;
            r.tVal = 3 * lv.targetElements;
            if (lv.layout != null)
            {
                for (int y = 0; y < lv.layout.Length; y++)
                {
                    string row = lv.layout[y];
                    if (row == null) continue;
                    for (int x = 0; x < row.Length; x++)
                    {
                        char ch = row[x];
                        if (ch == 'I') r.ice++;
                        else if (ch == 'R') r.rock++;
                        else if (ch == 'C') r.chain++;
                        else if (ch == 'B') r.initialBombs++;
                        else if (ch == 'L') r.leylines++;
                    }
                }
            }
            r.obstacleHp = r.ice + 2 * r.rock + r.chain;
            r.boardSize = Math.Max(1, lv.width * lv.height);
            r.oFactor = 1.0 + (double)r.obstacleHp / r.boardSize;
            r.bombs = r.initialBombs + Math.Max(0, lv.bombSpawnMax);
            r.lFactor = 1.0 + 0.5 * r.bombs;
            r.moves = Math.Max(1, lv.moves);
            r.api = ((double)(lv.colors * lv.colors + r.tVal) * r.oFactor * r.lFactor / r.moves) * 12.0;
            r.difficultyClass = Classify(r.api);
            return r;
        }

        public static string Classify(double api)
        {
            if (api <= 35.0) return "Tutorial";
            if (api <= 55.0) return "Normal";
            if (api <= 75.0) return "Hard";
            if (api <= 90.0) return "Very Hard";
            return "Nightmare";
        }

        // moves = round((C^2 + T_val) * O * L * 12 / targetAPI)
        public static int SolveMoves(LevelData lv, double targetApi)
        {
            ApiResult r = Api(lv);
            double m = (double)(lv.colors * lv.colors + r.tVal) * r.oFactor * r.lFactor * 12.0 / Math.Max(1.0, targetApi);
            return Math.Max(5, (int)Math.Round(m, MidpointRounding.AwayFromZero));
        }
    }
}
