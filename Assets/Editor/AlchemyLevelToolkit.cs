using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using AlchemyMatch.Core;
using AlchemyMatch.Game;

namespace AlchemyMatch.EditorTools
{
    public enum SymmetryMode
    {
        None = 0,
        Horizontal = 1,
        Vertical = 2,
        Quad = 3
    }

    public enum PaintToolMode
    {
        Brush = 0,
        Rect = 1,
        Bucket = 2
    }

    public enum BoardVisualMode
    {
        GameSprites = 0,
        BlueprintSymbols = 1
    }

    public enum IssueSeverity
    {
        Info = 0,
        Warning = 1,
        Error = 2
    }

    public class LevelIssue
    {
        public IssueSeverity severity;
        public int levelId;
        public int cellX = -1;
        public int cellY = -1;
        public string message;
        public string fixLabel;
        public Action<LevelData> applyFix;
    }

    [Serializable]
    public class LevelSimRecord
    {
        public int id;
        public float winRandom;
        public float winCasual;
        public float winSmart;
        public float avgMovesLeft;
        public int runs;
        public int bombLossesCasual;
        public int moveLossesCasual;
    }

    [Serializable]
    internal class LevelSimRecordListWrapper
    {
        public LevelSimRecord[] items = new LevelSimRecord[0];
    }

    // ========================================================================
    // 1. THAO TÁC BÀN CỜ (VẼ, ĐỐI XỨNG, ĐỔ TRÀN, ĐỔI KÍCH THƯỚC, RẢI NGẪU NHIÊN)
    // ========================================================================
    public static class LevelBoardUtil
    {
        public static readonly char[] ValidTileChars = { '.', '#', 'I', 'R', 'C', 'B', 'E', 'L' };

        public static bool IsValidChar(char c)
        {
            for (int i = 0; i < ValidTileChars.Length; i++)
                if (ValidTileChars[i] == c) return true;
            return false;
        }

        public static void EnsureValidLayout(LevelData lv)
        {
            if (lv == null) return;
            lv.width = Mathf.Clamp(lv.width, 4, 9);
            lv.height = Mathf.Clamp(lv.height, 4, 9);
            lv.colors = Mathf.Clamp(lv.colors, 3, 6);
            lv.moves = Mathf.Max(1, lv.moves);
            lv.targetElements = Mathf.Max(1, lv.targetElements);
            if (lv.elementTypes == null || lv.elementTypes.Length == 0)
                lv.elementTypes = new string[] { "Earth", "Water", "Fire" };

            string[] oldLayout = lv.layout ?? new string[0];
            string[] next = new string[lv.height];
            for (int y = 0; y < lv.height; y++)
            {
                string srcRow = (y < oldLayout.Length && oldLayout[y] != null) ? oldLayout[y] : "";
                char[] rowChars = new char[lv.width];
                for (int x = 0; x < lv.width; x++)
                {
                    char ch = x < srcRow.Length ? srcRow[x] : '.';
                    rowChars[x] = IsValidChar(ch) ? ch : '.';
                }
                next[y] = new string(rowChars);
            }
            lv.layout = next;
        }

        public static char GetCell(LevelData lv, int x, int y)
        {
            EnsureValidLayout(lv);
            if (x < 0 || y < 0 || x >= lv.width || y >= lv.height) return '.';
            return lv.layout[y][x];
        }

        public static bool SetCell(LevelData lv, int x, int y, char ch)
        {
            EnsureValidLayout(lv);
            if (x < 0 || y < 0 || x >= lv.width || y >= lv.height) return false;
            if (!IsValidChar(ch)) ch = '.';
            string row = lv.layout[y];
            if (row[x] == ch) return false;
            char[] arr = row.ToCharArray();
            arr[x] = ch;
            lv.layout[y] = new string(arr);
            return true;
        }

        public static bool PaintWithSymmetry(LevelData lv, int x, int y, char ch, SymmetryMode sym)
        {
            bool changed = SetCell(lv, x, y, ch);
            int mx = lv.width - 1 - x;
            int my = lv.height - 1 - y;
            if (sym == SymmetryMode.Horizontal || sym == SymmetryMode.Quad)
                changed |= SetCell(lv, mx, y, ch);
            if (sym == SymmetryMode.Vertical || sym == SymmetryMode.Quad)
                changed |= SetCell(lv, x, my, ch);
            if (sym == SymmetryMode.Quad)
                changed |= SetCell(lv, mx, my, ch);
            return changed;
        }

        public static bool PaintRectWithSymmetry(LevelData lv, int x0, int y0, int x1, int y1, char ch, SymmetryMode sym)
        {
            int minX = Mathf.Min(x0, x1), maxX = Mathf.Max(x0, x1);
            int minY = Mathf.Min(y0, y1), maxY = Mathf.Max(y0, y1);
            bool changed = false;
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    changed |= PaintWithSymmetry(lv, x, y, ch, sym);
            return changed;
        }

        public static bool FloodFill(LevelData lv, int startX, int startY, char replacement)
        {
            EnsureValidLayout(lv);
            if (startX < 0 || startY < 0 || startX >= lv.width || startY >= lv.height) return false;
            char target = GetCell(lv, startX, startY);
            if (target == replacement) return false;

            Queue< Vector2Int > q = new Queue<Vector2Int>();
            q.Enqueue(new Vector2Int(startX, startY));
            bool changed = false;
            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };

            while (q.Count > 0)
            {
                Vector2Int p = q.Dequeue();
                if (GetCell(lv, p.x, p.y) != target) continue;
                changed |= SetCell(lv, p.x, p.y, replacement);
                for (int d = 0; d < 4; d++)
                {
                    int nx = p.x + dx[d], ny = p.y + dy[d];
                    if (nx >= 0 && ny >= 0 && nx < lv.width && ny < lv.height && GetCell(lv, nx, ny) == target)
                        q.Enqueue(new Vector2Int(nx, ny));
                }
            }
            return changed;
        }

        public static void ResizeBoard(LevelData lv, int newW, int newH)
        {
            EnsureValidLayout(lv);
            newW = Mathf.Clamp(newW, 4, 9);
            newH = Mathf.Clamp(newH, 4, 9);
            if (lv.width == newW && lv.height == newH) return;
            string[] old = lv.layout;
            int oldW = lv.width, oldH = lv.height;
            lv.width = newW;
            lv.height = newH;
            string[] next = new string[newH];
            for (int y = 0; y < newH; y++)
            {
                char[] row = new char[newW];
                for (int x = 0; x < newW; x++)
                    row[x] = (y < oldH && x < oldW) ? old[y][x] : '.';
                next[y] = new string(row);
            }
            lv.layout = next;
        }

        public static void FlipHorizontal(LevelData lv)
        {
            EnsureValidLayout(lv);
            for (int y = 0; y < lv.height; y++)
            {
                char[] arr = lv.layout[y].ToCharArray();
                Array.Reverse(arr);
                lv.layout[y] = new string(arr);
            }
        }

        public static void FlipVertical(LevelData lv)
        {
            EnsureValidLayout(lv);
            Array.Reverse(lv.layout);
        }

        public static void ClearBoard(LevelData lv, char fill = '.')
        {
            EnsureValidLayout(lv);
            string row = new string(fill, lv.width);
            for (int y = 0; y < lv.height; y++) lv.layout[y] = row;
        }

        public static bool IsPortalBottomCell(LevelData lv, int x, int y)
        {
            if (GetCell(lv, x, y) == '#') return false;
            return y == lv.height - 1 || GetCell(lv, x, y + 1) == '#';
        }

        public static int ScatterRandom(LevelData lv, char ch, int percent, SymmetryMode sym)
        {
            EnsureValidLayout(lv);
            percent = Mathf.Clamp(percent, 1, 90);
            List<Vector2Int> candidates = new List<Vector2Int>();
            for (int y = 0; y < lv.height; y++)
            {
                for (int x = 0; x < lv.width; x++)
                {
                    if (GetCell(lv, x, y) != '.') continue;
                    if (ch == 'E' && IsPortalBottomCell(lv, x, y)) continue;
                    candidates.Add(new Vector2Int(x, y));
                }
            }
            if (candidates.Count == 0) return 0;

            System.Random rng = new System.Random(Environment.TickCount ^ (lv.id * 313));
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                Vector2Int tmp = candidates[i];
                candidates[i] = candidates[j];
                candidates[j] = tmp;
            }

            int targetToPlace = Mathf.Max(1, Mathf.RoundToInt(candidates.Count * (percent / 100f)));
            int placed = 0;
            for (int i = 0; i < candidates.Count && placed < targetToPlace; i++)
            {
                Vector2Int pos = candidates[i];
                if (GetCell(lv, pos.x, pos.y) != '.') continue;
                int before = CountChar(lv, ch);
                PaintWithSymmetry(lv, pos.x, pos.y, ch, sym);
                placed += Mathf.Max(1, CountChar(lv, ch) - before);
            }
            return placed;
        }

        public static int CountChar(LevelData lv, char target)
        {
            if (lv == null || lv.layout == null) return 0;
            int cnt = 0;
            for (int y = 0; y < lv.layout.Length; y++)
            {
                string r = lv.layout[y];
                if (r == null) continue;
                for (int x = 0; x < r.Length; x++)
                    if (r[x] == target) cnt++;
            }
            return cnt;
        }

        public static string LayoutToText(LevelData lv)
        {
            EnsureValidLayout(lv);
            return string.Join("\n", lv.layout);
        }

        public static bool ApplyTextToLayout(LevelData lv, string text)
        {
            if (lv == null || string.IsNullOrWhiteSpace(text)) return false;
            string[] rawLines = text.Replace("\r", "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            List<string> clean = new List<string>();
            int maxW = 0;
            foreach (string raw in rawLines)
            {
                string trimmed = raw.Trim().Trim('"', ',', '[', ']');
                if (string.IsNullOrEmpty(trimmed)) continue;
                StringBuilder sb = new StringBuilder();
                foreach (char c in trimmed)
                {
                    if (c == ' ' || c == '\t') continue;
                    sb.Append(IsValidChar(c) ? c : '.');
                }
                if (sb.Length > 0)
                {
                    clean.Add(sb.ToString());
                    if (sb.Length > maxW) maxW = sb.Length;
                }
            }
            if (clean.Count == 0) return false;
            lv.width = Mathf.Clamp(maxW, 4, 9);
            lv.height = Mathf.Clamp(clean.Count, 4, 9);
            lv.layout = clean.ToArray();
            EnsureValidLayout(lv);
            return true;
        }

        public static void RenumberLevels(List<LevelData> levels)
        {
            if (levels == null) return;
            for (int i = 0; i < levels.Count; i++)
                levels[i].id = i + 1;
        }
    }

    // ========================================================================
    // 2. QUẢN LÝ FILE JSON, ĐỒNG BỘ GAME TỨC THÌ & XUẤT BÁO CÁO CSV
    // ========================================================================
    public static class LevelFileManager
    {
        public const string ResourcesJsonRel = "Assets/Resources/levels.json";
        public const string StreamingJsonRel = "Assets/StreamingAssets/levels.json";
        public const string HtmlToolJsonRel = "Tools/LevelDesigner/levels.json";
        public const string DefaultSimJsonRel = "Tools/LevelDesigner/levels_sim.json";

        const string PrefLastFile = "AM_LD_LastFilePath";
        const string PrefRecentFiles = "AM_LD_RecentFiles";

        public static string ProjectRoot
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); }
        }

        public static string ToAbsolutePath(string relOrAbs)
        {
            if (string.IsNullOrEmpty(relOrAbs)) return "";
            if (Path.IsPathRooted(relOrAbs)) return Path.GetFullPath(relOrAbs);
            return Path.GetFullPath(Path.Combine(ProjectRoot, relOrAbs));
        }

        public static string ToDisplayPath(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath)) return "(Chưa chọn file)";
            try
            {
                string normRoot = ProjectRoot.Replace('\\', '/').TrimEnd('/') + "/";
                string normPath = Path.GetFullPath(fullPath).Replace('\\', '/');
                if (normPath.StartsWith(normRoot, StringComparison.OrdinalIgnoreCase))
                    return normPath.Substring(normRoot.Length);
                return normPath;
            }
            catch
            {
                return fullPath;
            }
        }

        public static string GetInitialFilePath()
        {
            string last = EditorPrefs.GetString(PrefLastFile, "");
            if (!string.IsNullOrEmpty(last) && File.Exists(last))
                return Path.GetFullPath(last);

            string sa = ToAbsolutePath(StreamingJsonRel);
            if (File.Exists(sa)) return sa;

            return ToAbsolutePath(ResourcesJsonRel);
        }

        public static void SetLastOpenedFile(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            string full = Path.GetFullPath(path);
            EditorPrefs.SetString(PrefLastFile, full);
            AddRecentFile(full);
        }

        public static List<string> GetRecentFiles()
        {
            string raw = EditorPrefs.GetString(PrefRecentFiles, "");
            List<string> list = new List<string>();
            if (!string.IsNullOrEmpty(raw))
            {
                string[] parts = raw.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string p in parts)
                {
                    if (File.Exists(p) && !ContainsPath(list, p))
                        list.Add(p);
                }
            }
            return list;
        }

        public static void AddRecentFile(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath)) return;
            List<string> list = GetRecentFiles();
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (string.Equals(list[i], fullPath, StringComparison.OrdinalIgnoreCase))
                    list.RemoveAt(i);
            }
            list.Insert(0, fullPath);
            while (list.Count > 8) list.RemoveAt(list.Count - 1);
            EditorPrefs.SetString(PrefRecentFiles, string.Join("|", list.ToArray()));
        }

        static bool ContainsPath(List<string> list, string p)
        {
            for (int i = 0; i < list.Count; i++)
                if (string.Equals(list[i], p, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static bool LoadFromFile(string filePath, out List<LevelData> levels, out string message)
        {
            levels = new List<LevelData>();
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                message = "Không tìm thấy file: " + filePath;
                return false;
            }
            try
            {
                string json = File.ReadAllText(filePath, Encoding.UTF8);
                if (!string.IsNullOrEmpty(json) && json[0] == '\uFEFF')
                    json = json.Substring(1);

                LevelFile lf = JsonUtility.FromJson<LevelFile>(json);
                if (lf == null || lf.levels == null || lf.levels.Length == 0)
                {
                    message = "File JSON không chứa danh sách 'levels' hợp lệ.";
                    return false;
                }
                for (int i = 0; i < lf.levels.Length; i++)
                {
                    LevelData lv = lf.levels[i] ?? new LevelData();
                    if (lv.id <= 0) lv.id = i + 1;
                    LevelBoardUtil.EnsureValidLayout(lv);
                    levels.Add(lv);
                }
                SetLastOpenedFile(filePath);
                message = string.Format("Đã nạp {0} level từ {1}", levels.Count, ToDisplayPath(filePath));
                return true;
            }
            catch (Exception ex)
            {
                message = "Lỗi đọc JSON: " + ex.Message;
                return false;
            }
        }

        public static string SerializeLevelsToJson(List<LevelData> levels)
        {
            StringBuilder sb = new StringBuilder(levels.Count * 600);
            sb.Append("{\n");
            sb.Append("  \"game\": \"Alchemy Match\",\n");
            sb.Append("  \"version\": 1,\n");
            sb.Append("  \"levels\": [\n");

            for (int i = 0; i < levels.Count; i++)
            {
                LevelData lv = levels[i];
                LevelBoardUtil.EnsureValidLayout(lv);
                sb.Append("    {\n");
                sb.AppendFormat("      \"id\": {0},\n", lv.id);
                sb.AppendFormat("      \"name\": \"{0}\",\n", EscapeJson(lv.name));
                sb.AppendFormat("      \"width\": {0},\n", lv.width);
                sb.AppendFormat("      \"height\": {0},\n", lv.height);

                sb.Append("      \"layout\": [");
                for (int r = 0; r < lv.layout.Length; r++)
                {
                    if (r > 0) sb.Append(", ");
                    sb.Append('"').Append(EscapeJson(lv.layout[r])).Append('"');
                }
                sb.Append("],\n");

                sb.AppendFormat("      \"moves\": {0},\n", lv.moves);
                sb.AppendFormat("      \"colors\": {0},\n", lv.colors);
                sb.AppendFormat("      \"targetElements\": {0},\n", lv.targetElements);

                sb.Append("      \"elementTypes\": [");
                string[] et = lv.elementTypes ?? new string[0];
                for (int t = 0; t < et.Length; t++)
                {
                    if (t > 0) sb.Append(", ");
                    sb.Append('"').Append(EscapeJson(et[t])).Append('"');
                }
                sb.Append("],\n");

                sb.AppendFormat("      \"elementSpawnEvery\": {0},\n", lv.elementSpawnEvery);
                sb.AppendFormat("      \"bombTimer\": {0},\n", lv.bombTimer);
                sb.AppendFormat("      \"bombSpawnEvery\": {0},\n", lv.bombSpawnEvery);
                sb.AppendFormat("      \"bombSpawnMax\": {0},\n", lv.bombSpawnMax);
                sb.AppendFormat("      \"hammer\": {0},\n", lv.hammer);
                sb.AppendFormat("      \"swap\": {0},\n", lv.swap);
                sb.AppendFormat("      \"transmute\": {0},\n", lv.transmute);
                sb.AppendFormat("      \"cauldronCharge\": {0},\n", lv.cauldronCharge);
                sb.AppendFormat("      \"bossHazard\": \"{0}\",\n", EscapeJson(lv.bossHazard));
                sb.AppendFormat("      \"bossEvery\": {0},\n", lv.bossEvery);
                sb.AppendFormat("      \"bossMax\": {0},\n", lv.bossMax);
                sb.AppendFormat("      \"playTimeSec\": {0},\n", lv.playTimeSec);
                sb.AppendFormat("      \"isBoss\": {0},\n", lv.isBoss ? "true" : "false");
                sb.AppendFormat(CultureInfo.InvariantCulture, "      \"targetAPI\": {0:0.##},\n", lv.targetAPI);
                sb.AppendFormat("      \"intro\": \"{0}\",\n", EscapeJson(lv.intro));
                sb.AppendFormat("      \"newMechanic\": \"{0}\",\n", EscapeJson(lv.newMechanic));
                sb.AppendFormat("      \"notes\": \"{0}\"\n", EscapeJson(lv.notes));
                sb.Append(i < levels.Count - 1 ? "    },\n" : "    }\n");
            }

            sb.Append("  ]\n");
            sb.Append("}\n");
            return sb.ToString();
        }

        static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ') sb.AppendFormat("\\u{0:x4}", (int)c);
                        else sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// Lưu ra file chỉ định VÀ (nếu syncToGame = true) đồng bộ ngay vào cả Resources & StreamingAssets + bộ nhớ game để chơi luôn!
        /// </summary>
        public static bool SaveAndSync(List<LevelData> levels, string targetPath, bool syncToGame, bool syncToHtmlTool, out string message)
        {
            if (levels == null || levels.Count == 0)
            {
                message = "Danh sách level đang trống, không thể lưu.";
                return false;
            }
            try
            {
                string json = SerializeLevelsToJson(levels);
                UTF8Encoding utf8NoBom = new UTF8Encoding(false);

                string fullTarget = ToAbsolutePath(string.IsNullOrEmpty(targetPath) ? StreamingJsonRel : targetPath);
                EnsureParentDir(fullTarget);
                File.WriteAllText(fullTarget, json, utf8NoBom);
                SetLastOpenedFile(fullTarget);

                List<string> syncedTargets = new List<string>();
                syncedTargets.Add(ToDisplayPath(fullTarget));

                if (syncToGame)
                {
                    string resAbs = ToAbsolutePath(ResourcesJsonRel);
                    string saAbs = ToAbsolutePath(StreamingJsonRel);

                    if (!string.Equals(fullTarget, resAbs, StringComparison.OrdinalIgnoreCase))
                    {
                        EnsureParentDir(resAbs);
                        File.WriteAllText(resAbs, json, utf8NoBom);
                        syncedTargets.Add(ResourcesJsonRel);
                    }
                    if (!string.Equals(fullTarget, saAbs, StringComparison.OrdinalIgnoreCase))
                    {
                        EnsureParentDir(saAbs);
                        File.WriteAllText(saAbs, json, utf8NoBom);
                        syncedTargets.Add(StreamingJsonRel);
                    }

                    if (syncToHtmlTool)
                    {
                        string htmlAbs = ToAbsolutePath(HtmlToolJsonRel);
                        if (Directory.Exists(Path.GetDirectoryName(htmlAbs)) &&
                            !string.Equals(fullTarget, htmlAbs, StringComparison.OrdinalIgnoreCase))
                        {
                            File.WriteAllText(htmlAbs, json, utf8NoBom);
                            syncedTargets.Add(HtmlToolJsonRel);
                        }
                    }

                    AssetDatabase.ImportAsset(ResourcesJsonRel);
                    if (File.Exists(saAbs)) AssetDatabase.ImportAsset(StreamingJsonRel);

                    LevelDatabase.LoadLevelsFromJson(json, ToDisplayPath(fullTarget));
                    if (EditorApplication.isPlaying && AlchemyGameUI.Instance != null)
                    {
                        AlchemyGameUI.Instance.RefreshLoadedPackUI(false);
                    }
                }

                message = string.Format("Đã lưu {0} level → {1}", levels.Count, string.Join(" + ", syncedTargets.ToArray()));
                return true;
            }
            catch (Exception ex)
            {
                message = "Lỗi lưu file: " + ex.Message;
                return false;
            }
        }

        static void EnsureParentDir(string filePath)
        {
            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
        }

        public static bool LoadSimRecords(string path, out Dictionary<int, LevelSimRecord> map, out string message)
        {
            map = new Dictionary<int, LevelSimRecord>();
            string full = ToAbsolutePath(path);
            if (!File.Exists(full))
            {
                message = "Chưa có file mô phỏng: " + ToDisplayPath(full);
                return false;
            }
            try
            {
                string raw = File.ReadAllText(full, Encoding.UTF8).Trim();
                if (!string.IsNullOrEmpty(raw) && raw[0] == '\uFEFF') raw = raw.Substring(1).Trim();
                string wrapped = raw.StartsWith("[") ? ("{\"items\":" + raw + "}") : raw;
                LevelSimRecordListWrapper w = JsonUtility.FromJson<LevelSimRecordListWrapper>(wrapped);
                if (w == null || w.items == null)
                {
                    message = "Định dạng file levels_sim.json không hợp lệ.";
                    return false;
                }
                foreach (LevelSimRecord rec in w.items)
                {
                    if (rec != null && rec.id > 0) map[rec.id] = rec;
                }
                message = string.Format("Đã nạp dữ liệu Bot Sim cho {0} level từ {1}", map.Count, ToDisplayPath(full));
                return true;
            }
            catch (Exception ex)
            {
                message = "Lỗi nạp levels_sim.json: " + ex.Message;
                return false;
            }
        }

        public static bool SaveSimRecords(string path, Dictionary<int, LevelSimRecord> map, out string message)
        {
            try
            {
                string full = ToAbsolutePath(path);
                EnsureParentDir(full);
                List<int> ids = new List<int>(map.Keys);
                ids.Sort();

                StringBuilder sb = new StringBuilder();
                sb.Append("[\n");
                for (int i = 0; i < ids.Count; i++)
                {
                    LevelSimRecord r = map[ids[i]];
                    sb.AppendFormat(CultureInfo.InvariantCulture,
                        "  {{ \"id\": {0}, \"winRandom\": {1:0.00}, \"winCasual\": {2:0.00}, \"winSmart\": {3:0.00}, \"avgMovesLeft\": {4:0.1} }}",
                        r.id, r.winRandom, r.winCasual, r.winSmart, r.avgMovesLeft);
                    sb.Append(i < ids.Count - 1 ? ",\n" : "\n");
                }
                sb.Append("]\n");

                File.WriteAllText(full, sb.ToString(), new UTF8Encoding(false));
                message = string.Format("Đã lưu kết quả mô phỏng ({0} màn) → {1}", ids.Count, ToDisplayPath(full));
                return true;
            }
            catch (Exception ex)
            {
                message = "Lỗi lưu levels_sim.json: " + ex.Message;
                return false;
            }
        }

        public static bool ExportCsv(string path, List<LevelData> levels, Dictionary<int, LevelSimRecord> sims, out string message)
        {
            try
            {
                string full = ToAbsolutePath(path);
                EnsureParentDir(full);
                StringBuilder sb = new StringBuilder(levels.Count * 180);
                sb.AppendLine("ID,TenLevel,KichThuoc,Moves,Colors,TargetElements,SpawnEvery,Ice(I),Rock(R),Chain(C),Bomb(B),Element(E),Leyline(L),Hole(#),ObstacleHP,Hammer,Swap,Transmute,Cauldron,BossHazard,BossEvery,BossMax,IsBoss,TargetAPI,ActualAPI,DifficultyClass,WinRandom%,WinCasual%,WinSmart%,AvgMovesLeft");

                for (int i = 0; i < levels.Count; i++)
                {
                    LevelData lv = levels[i];
                    ApiResult api = Calc.Api(lv);
                    int cntE = LevelBoardUtil.CountChar(lv, 'E');
                    int cntHole = LevelBoardUtil.CountChar(lv, '#');
                    LevelSimRecord sim = null;
                    if (sims != null) sims.TryGetValue(lv.id, out sim);

                    sb.AppendFormat(CultureInfo.InvariantCulture,
                        "{0},\"{1}\",{2}x{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15},{16},{17},{18},{19},\"{20}\",{21},{22},{23},{24:0.0},{25:0.0},\"{26}\",{27},{28},{29},{30}\n",
                        lv.id,
                        (lv.name ?? "").Replace("\"", "\"\""),
                        lv.width, lv.height,
                        lv.moves, lv.colors, lv.targetElements, lv.elementSpawnEvery,
                        api.ice, api.rock, api.chain, api.initialBombs, cntE, api.leylines, cntHole, api.obstacleHp,
                        lv.hammer, lv.swap, lv.transmute, lv.cauldronCharge,
                        lv.bossHazard ?? "", lv.bossEvery, lv.bossMax, lv.isBoss ? "Yes" : "No",
                        lv.targetAPI, api.api, api.difficultyClass,
                        sim != null ? (sim.winRandom * 100f).ToString("0.0", CultureInfo.InvariantCulture) : "",
                        sim != null ? (sim.winCasual * 100f).ToString("0.0", CultureInfo.InvariantCulture) : "",
                        sim != null ? (sim.winSmart * 100f).ToString("0.0", CultureInfo.InvariantCulture) : "",
                        sim != null ? sim.avgMovesLeft.ToString("0.1", CultureInfo.InvariantCulture) : "");
                }

                // UTF-8 BOM để mở thẳng bằng Microsoft Excel hiển thị chuẩn tiếng Việt
                File.WriteAllText(full, sb.ToString(), new UTF8Encoding(true));
                message = "Đã xuất báo cáo CSV chuẩn Excel → " + ToDisplayPath(full);
                return true;
            }
            catch (Exception ex)
            {
                message = "Lỗi xuất CSV: " + ex.Message;
                return false;
            }
        }
    }

    // ========================================================================
    // 3. BỘ KIỂM TRA LỖI LOGIC BÀN CỜ & GỢI Ý SỬA NHANH 1-CLICK
    // ========================================================================
    public static class LevelValidator
    {
        public static List<LevelIssue> Validate(LevelData lv)
        {
            List<LevelIssue> list = new List<LevelIssue>();
            if (lv == null) return list;
            LevelBoardUtil.EnsureValidLayout(lv);

            int W = lv.width, H = lv.height;
            int playableGems = 0;
            int placedE = 0;
            int placedB = 0;
            int topSpawners = 0;

            for (int x = 0; x < W; x++)
            {
                if (LevelBoardUtil.GetCell(lv, x, 0) != '#')
                    topSpawners++;
            }

            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    char c = LevelBoardUtil.GetCell(lv, x, y);
                    if (c == '.' || c == 'L' || c == 'C' || c == 'B') playableGems++;
                    if (c == 'B') placedB++;
                    if (c == 'E')
                    {
                        placedE++;
                        if (LevelBoardUtil.IsPortalBottomCell(lv, x, y))
                        {
                            int cx = x, cy = y;
                            list.Add(new LevelIssue
                            {
                                severity = IssueSeverity.Warning,
                                levelId = lv.id,
                                cellX = cx,
                                cellY = cy,
                                message = string.Format("Nguyên Tố E tại ({0},{1}) nằm ngay ô cổng đáy nên sẽ tự thu thập ngay khi bắt đầu ván.", cx + 1, cy + 1),
                                fixLabel = "Đổi thành ô thường",
                                applyFix = d => LevelBoardUtil.SetCell(d, cx, cy, '.')
                            });
                        }
                    }

                    if (c == 'I' || c == 'R')
                    {
                        int openNeighbors = 0;
                        int[] dx = { 1, -1, 0, 0 };
                        int[] dy = { 0, 0, 1, -1 };
                        for (int k = 0; k < 4; k++)
                        {
                            int nx = x + dx[k], ny = y + dy[k];
                            if (nx >= 0 && ny >= 0 && nx < W && ny < H && LevelBoardUtil.GetCell(lv, nx, ny) != '#')
                                openNeighbors++;
                        }
                        if (openNeighbors == 0)
                        {
                            int cx = x, cy = y;
                            list.Add(new LevelIssue
                            {
                                severity = IssueSeverity.Warning,
                                levelId = lv.id,
                                cellX = cx,
                                cellY = cy,
                                message = string.Format("Vật cản '{0}' tại ({1},{2}) bị cô lập hoàn toàn bởi ô Lỗ '#', không thể ghép kề bên để phá.", c, cx + 1, cy + 1),
                                fixLabel = "Xóa vật cản",
                                applyFix = d => LevelBoardUtil.SetCell(d, cx, cy, '.')
                            });
                        }
                    }
                }
            }

            if (playableGems < 6)
            {
                list.Add(new LevelIssue
                {
                    severity = IssueSeverity.Error,
                    levelId = lv.id,
                    message = string.Format("Bàn cờ chỉ có {0} ô chứa ngọc (cần tối thiểu 6 ô) nên không đủ chỗ ghép Match-3.", playableGems),
                    fixLabel = "Xóa bớt vật cản",
                    applyFix = d => LevelBoardUtil.ClearBoard(d, '.')
                });
            }
            else
            {
                // Thử khởi tạo MatchEngine trên 3 seed để chắc chắn bàn cờ luôn sinh được nước đi hợp lệ
                bool anyMovePossible = false;
                for (int s = 0; s < 3; s++)
                {
                    MatchEngine testEngine = new MatchEngine(lv, 1001 + s * 37);
                    if (testEngine.FindMoves().Count > 0) { anyMovePossible = true; break; }
                }
                if (!anyMovePossible)
                {
                    list.Add(new LevelIssue
                    {
                        severity = IssueSeverity.Error,
                        levelId = lv.id,
                        message = "Cấu trúc vật cản/ô lỗ quá chật khiến bàn cờ không thể tạo bất kỳ nước đi hợp lệ nào khi vào ván!"
                    });
                }
            }

            if (placedE > lv.targetElements)
            {
                int countNow = placedE;
                list.Add(new LevelIssue
                {
                    severity = IssueSeverity.Warning,
                    levelId = lv.id,
                    message = string.Format("Đang đặt {0} Nguyên Tố 'E' trên bàn nhưng mục tiêu targetElements chỉ có {1}.", placedE, lv.targetElements),
                    fixLabel = "Đặt targetElements = " + countNow,
                    applyFix = d => d.targetElements = countNow
                });
            }

            if (placedE < lv.targetElements && lv.elementSpawnEvery <= 0)
            {
                list.Add(new LevelIssue
                {
                    severity = IssueSeverity.Error,
                    levelId = lv.id,
                    message = string.Format("Chỉ đặt sẵn {0}/{1} Nguyên Tố trên bàn nhưng elementSpawnEvery = 0 nên sẽ không bao giờ rơi đủ Nguyên Tố để thắng!", placedE, lv.targetElements),
                    fixLabel = "Đặt SpawnEvery = 3",
                    applyFix = d => d.elementSpawnEvery = 3
                });
            }

            if (placedE < lv.targetElements && lv.elementSpawnEvery > 0 && topSpawners == 0)
            {
                list.Add(new LevelIssue
                {
                    severity = IssueSeverity.Warning,
                    levelId = lv.id,
                    cellX = 0,
                    cellY = 0,
                    message = "Toàn bộ hàng trên cùng (hàng 1) đều là ô Lỗ '#' — hãy kiểm tra điểm rơi sinh quân mới."
                });
            }

            if ((placedB > 0 || lv.bombSpawnMax > 0) && lv.bombTimer < 3)
            {
                list.Add(new LevelIssue
                {
                    severity = IssueSeverity.Warning,
                    levelId = lv.id,
                    message = string.Format("Màn có Bom nhưng bombTimer = {0} (< 3 lượt) khiến người chơi gần như chắc chắn nổ Bom!", lv.bombTimer),
                    fixLabel = "Đặt bombTimer = 8",
                    applyFix = d => d.bombTimer = 8
                });
            }

            if (lv.bombSpawnEvery > 0 && lv.bombSpawnMax <= 0)
            {
                list.Add(new LevelIssue
                {
                    severity = IssueSeverity.Warning,
                    levelId = lv.id,
                    message = "Đã đặt chu kỳ sinh Bom (bombSpawnEvery > 0) nhưng bombSpawnMax = 0 nên Bom mới không sinh ra.",
                    fixLabel = "Đặt bombSpawnMax = 2",
                    applyFix = d => d.bombSpawnMax = 2
                });
            }
            else if (lv.bombSpawnMax > 0 && lv.bombSpawnEvery <= 0)
            {
                list.Add(new LevelIssue
                {
                    severity = IssueSeverity.Warning,
                    levelId = lv.id,
                    message = "Đã đặt bombSpawnMax > 0 nhưng bombSpawnEvery = 0 nên Bom mới không sinh ra.",
                    fixLabel = "Đặt bombSpawnEvery = 5",
                    applyFix = d => d.bombSpawnEvery = 5
                });
            }

            string hz = (lv.bossHazard ?? "").Trim().ToLowerInvariant();
            if (!string.IsNullOrEmpty(hz))
            {
                if (hz != "ice" && hz != "rock" && hz != "chain")
                {
                    list.Add(new LevelIssue
                    {
                        severity = IssueSeverity.Error,
                        levelId = lv.id,
                        message = string.Format("Giá trị bossHazard '{0}' không hợp lệ (chỉ nhận '', 'ice', 'rock', 'chain').", lv.bossHazard),
                        fixLabel = "Đặt thành 'ice'",
                        applyFix = d => d.bossHazard = "ice"
                    });
                }
                else if (lv.bossEvery <= 0 || lv.bossMax <= 0)
                {
                    list.Add(new LevelIssue
                    {
                        severity = IssueSeverity.Warning,
                        levelId = lv.id,
                        message = string.Format("Đã chọn Boss quấy rối '{0}' nhưng bossEvery ({1}) hoặc bossMax ({2}) đang bằng 0.", hz, lv.bossEvery, lv.bossMax),
                        fixLabel = "Đặt mỗi 3 lượt, tối đa 5",
                        applyFix = d => { d.bossEvery = 3; d.bossMax = 5; }
                    });
                }
            }
            else if (lv.bossEvery > 0 || lv.bossMax > 0)
            {
                list.Add(new LevelIssue
                {
                    severity = IssueSeverity.Info,
                    levelId = lv.id,
                    message = "Có thông số bossEvery/bossMax > 0 nhưng chưa chọn loại vật cản Boss (bossHazard đang tắt).",
                    fixLabel = "Đặt về 0",
                    applyFix = d => { d.bossEvery = 0; d.bossMax = 0; }
                });
            }

            ApiResult api = Calc.Api(lv);
            if (lv.targetAPI > 1f)
            {
                double diff = Math.Abs(api.api - lv.targetAPI);
                if (diff > Math.Max(7.0, lv.targetAPI * 0.20))
                {
                    int solved = Calc.SolveMoves(lv, lv.targetAPI);
                    if (solved != lv.moves)
                    {
                        list.Add(new LevelIssue
                        {
                            severity = IssueSeverity.Info,
                            levelId = lv.id,
                            message = string.Format("Chỉ số API thực tế ({0:0.1}) lệch {1:0.1} điểm so với Target API ({2:0.1}).", api.api, diff, lv.targetAPI),
                            fixLabel = string.Format("Giải Moves → {0} lượt", solved),
                            applyFix = d => d.moves = solved
                        });
                    }
                }
            }

            return list;
        }
    }

    // ========================================================================
    // 4. ĐƯỜNG CONG ĐỘ KHÓ RĂNG CƯA (SAWTOOTH DIFFICULTY CURVE)
    // ========================================================================
    [Serializable]
    public class PhaseApiCurve
    {
        public string label;
        public float startApi;
        public float preBossApi;
        public float bossApi;

        public PhaseApiCurve(string lbl, float s, float pre, float boss)
        {
            label = lbl; startApi = s; preBossApi = pre; bossApi = boss;
        }
    }

    public static class SawtoothBalancer
    {
        public static PhaseApiCurve[] CreateDefaultPhases()
        {
            return new PhaseApiCurve[]
            {
                new PhaseApiCurve("Phase 1 (Lv 1–10: Nhập môn & Lò Luyện)", 19.5f, 36.0f, 42.0f),
                new PhaseApiCurve("Phase 2 (Lv 11–20: Khối Băng Frost)",    32.0f, 52.0f, 60.0f),
                new PhaseApiCurve("Phase 3 (Lv 21–30: Đá Cứng & Xúc Tác)",  44.0f, 66.0f, 76.0f),
                new PhaseApiCurve("Phase 4 (Lv 31–40: Khóa Xích Giả Kim)",  54.0f, 78.0f, 88.0f),
                new PhaseApiCurve("Phase 5 (Lv 41–50: Bom Hẹn Giờ & Đỉnh)", 64.0f, 88.0f, 98.0f)
            };
        }

        public static void ApplyCurve(List<LevelData> levels, PhaseApiCurve[] phases, bool alsoSolveMoves, bool markEvery10thBoss)
        {
            if (levels == null || phases == null || phases.Length == 0) return;
            for (int i = 0; i < levels.Count; i++)
            {
                LevelData lv = levels[i];
                int phaseIdx = Mathf.Clamp(i / 10, 0, phases.Length - 1);
                int posInPhase = i % 10; // 0..9 (9 là màn thứ 10 - Boss)
                PhaseApiCurve p = phases[phaseIdx];

                float target;
                if (posInPhase == 9)
                {
                    target = p.bossApi;
                    if (markEvery10thBoss) lv.isBoss = true;
                }
                else
                {
                    // Nhịp răng cưa: tăng dần từ 0..8, có nhịp thở nhẹ ở màn thứ 6 (posInPhase == 5)
                    float t = posInPhase / 8f;
                    target = Mathf.Lerp(p.startApi, p.preBossApi, t);
                    if (posInPhase == 5) target -= (p.preBossApi - p.startApi) * 0.12f;
                }

                lv.targetAPI = Mathf.Round(target * 2f) * 0.5f;
                if (alsoSolveMoves)
                {
                    lv.moves = Calc.SolveMoves(lv, lv.targetAPI);
                }
            }
        }
    }

    // ========================================================================
    // 5. BỘ CHẠY BOT MÔ PHỎNG ĐA LUỒNG CHẠY NGẦM (KHÔNG ĐƠ UNITY EDITOR)
    // ========================================================================
    public class AsyncBotRunner
    {
        volatile bool isRunning;
        int completedUnits;
        int totalUnits;
        string currentStatus = "";
        CancellationTokenSource cts;
        readonly ConcurrentQueue<LevelSimRecord> finishedQueue = new ConcurrentQueue<LevelSimRecord>();

        public bool IsRunning { get { return isRunning; } }
        public float Progress { get { return totalUnits > 0 ? Mathf.Clamp01((float)completedUnits / totalUnits) : 0f; } }
        public string StatusText { get { return currentStatus; } }

        public void StartSimulation(List<LevelData> sourceLevels, int runsPerProfile, Action<LevelSimRecord> onEachRecord, Action onAllDone)
        {
            Cancel();
            if (sourceLevels == null || sourceLevels.Count == 0) return;

            runsPerProfile = Mathf.Clamp(runsPerProfile, 10, 2000);
            List<LevelData> snapshots = new List<LevelData>(sourceLevels.Count);
            for (int i = 0; i < sourceLevels.Count; i++)
                snapshots.Add(sourceLevels[i].Copy());

            while (finishedQueue.TryDequeue(out _)) { }

            totalUnits = snapshots.Count;
            completedUnits = 0;
            isRunning = true;
            currentStatus = string.Format("Đang mô phỏng 0 / {0} màn ({1} ván × 3 Bot)...", totalUnits, runsPerProfile);
            cts = new CancellationTokenSource();
            CancellationToken token = cts.Token;

            EditorApplication.CallbackFunction pump = null;
            pump = () =>
            {
                bool any = false;
                while (finishedQueue.TryDequeue(out LevelSimRecord rec))
                {
                    any = true;
                    if (onEachRecord != null) onEachRecord(rec);
                }
                if (!isRunning && finishedQueue.IsEmpty)
                {
                    EditorApplication.update -= pump;
                    if (onAllDone != null) onAllDone();
                }
                else if (any)
                {
                    InternalEditorUtilityRepaint();
                }
            };
            EditorApplication.update += pump;

            Task.Run(() =>
            {
                try
                {
                    ParallelOptions po = new ParallelOptions
                    {
                        CancellationToken = token,
                        MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1)
                    };

                    Parallel.For(0, snapshots.Count, po, idx =>
                    {
                        token.ThrowIfCancellationRequested();
                        LevelData lv = snapshots[idx];
                        int seedBase = 202600 + lv.id * 97;

                        SimSummary sRand = Bot.Summarize(lv, runsPerProfile, 1.00, seedBase);
                        token.ThrowIfCancellationRequested();
                        SimSummary sCas = Bot.Summarize(lv, runsPerProfile, 0.25, seedBase + 17);
                        token.ThrowIfCancellationRequested();
                        SimSummary sSmart = Bot.Summarize(lv, runsPerProfile, 0.00, seedBase + 31);

                        LevelSimRecord rec = new LevelSimRecord
                        {
                            id = lv.id,
                            winRandom = (float)sRand.winRate,
                            winCasual = (float)sCas.winRate,
                            winSmart = (float)sSmart.winRate,
                            avgMovesLeft = (float)sCas.avgMovesLeft,
                            runs = runsPerProfile,
                            bombLossesCasual = sCas.bombLosses,
                            moveLossesCasual = sCas.moveLosses
                        };
                        finishedQueue.Enqueue(rec);

                        int done = Interlocked.Increment(ref completedUnits);
                        currentStatus = string.Format("Đang mô phỏng {0} / {1} màn (Xong Lv{2}: Casual {3:0}%)...",
                            done, totalUnits, lv.id, rec.winCasual * 100f);
                    });
                }
                catch (OperationCanceledException)
                {
                    currentStatus = "Đã dừng mô phỏng.";
                }
                catch (Exception ex)
                {
                    currentStatus = "Lỗi mô phỏng: " + ex.Message;
                }
                finally
                {
                    isRunning = false;
                }
            }, token);
        }

        public void Cancel()
        {
            if (cts != null)
            {
                try { cts.Cancel(); } catch { }
                cts = null;
            }
            isRunning = false;
        }

        static void InternalEditorUtilityRepaint()
        {
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }
    }
}
