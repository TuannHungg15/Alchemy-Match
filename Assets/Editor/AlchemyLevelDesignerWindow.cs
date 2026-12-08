using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using AlchemyMatch.Core;
using AlchemyMatch.Game;

namespace AlchemyMatch.EditorTools
{
    public class AlchemyLevelDesignerWindow : EditorWindow
    {
        // ====================================================================
        // BẢNG MÀU STUDIO GIẢ KIM (ĐỒNG BỘ THEME VỚI GAME)
        // ====================================================================
        static readonly Color ColWinBg      = new Color(0.08f, 0.07f, 0.13f, 1f);
        static readonly Color ColPanelBg    = new Color(0.12f, 0.11f, 0.19f, 1f);
        static readonly Color ColCardBg     = new Color(0.16f, 0.14f, 0.25f, 1f);
        static readonly Color ColBorder     = new Color(0.28f, 0.24f, 0.42f, 1f);
        static readonly Color ColGold       = new Color(1.00f, 0.84f, 0.28f, 1f);
        static readonly Color ColViolet     = new Color(0.58f, 0.34f, 0.92f, 1f);
        static readonly Color ColEmerald    = new Color(0.18f, 0.74f, 0.45f, 1f);
        static readonly Color ColCyan       = new Color(0.24f, 0.70f, 0.94f, 1f);
        static readonly Color ColAmber      = new Color(0.96f, 0.64f, 0.18f, 1f);
        static readonly Color ColCrimson    = new Color(0.90f, 0.26f, 0.30f, 1f);
        static readonly Color ColMuted      = new Color(0.70f, 0.68f, 0.80f, 1f);

        struct BrushDef
        {
            public char ch;
            public string shortName;
            public string fullName;
            public string hotkeyLabel;
            public Color color;
            public string tooltip;
        }

        static readonly BrushDef[] Brushes = new BrushDef[]
        {
            new BrushDef { ch = '.', shortName = "Ngọc",      fullName = "Ngọc thường (.)",      hotkeyLabel = "1", color = new Color(0.28f, 0.32f, 0.46f), tooltip = "Ô bình thường sinh ngọc màu ngẫu nhiên khi bắt đầu ván." },
            new BrushDef { ch = '#', shortName = "Ô Lỗ",      fullName = "Ô Lỗ trống (#)",       hotkeyLabel = "2", color = new Color(0.12f, 0.11f, 0.16f), tooltip = "Ô khuyết không tồn tại (dùng cắt góc, tạo hình bàn cờ). Ô ngay phía trên '#' trở thành cổng thu thập đáy." },
            new BrushDef { ch = 'I', shortName = "Băng 1HP",  fullName = "Khối Băng (I - 1HP)",  hotkeyLabel = "3", color = new Color(0.26f, 0.74f, 0.96f), tooltip = "Chặn swap & rơi; vỡ sau 1 lần ghép match kề bên." },
            new BrushDef { ch = 'R', shortName = "Đá 2HP",    fullName = "Đá Cứng (R - 2HP)",    hotkeyLabel = "4", color = new Color(0.56f, 0.52f, 0.60f), tooltip = "Chặn swap & rơi; vỡ sau 2 lần ghép match kề bên." },
            new BrushDef { ch = 'C', shortName = "Xích",      fullName = "Khóa Xích (C - 1HP)",  hotkeyLabel = "5", color = new Color(0.76f, 0.62f, 0.92f), tooltip = "Giữ viên ngọc đứng yên; phá xích khi viên ngọc đó tham gia 1 match." },
            new BrushDef { ch = 'B', shortName = "Bom",       fullName = "Bom Hẹn Giờ (B)",      hotkeyLabel = "6", color = new Color(0.92f, 0.30f, 0.30f), tooltip = "Ngọc đếm ngược từ bombTimer mỗi lượt; về 0 sẽ phát nổ và thua." },
            new BrushDef { ch = 'E', shortName = "Nguyên Tố", fullName = "Nguyên Tố mục tiêu (E)", hotkeyLabel = "7", color = new Color(0.98f, 0.78f, 0.20f), tooltip = "Vật phẩm mục tiêu đặt sẵn trên bàn; thu thập khi rơi chạm cổng đáy cột." },
            new BrushDef { ch = 'L', shortName = "Mạch L",    fullName = "Mạch Ma Lực (L)",      hotkeyLabel = "8", color = new Color(0.88f, 0.62f, 0.14f), tooltip = "Nền ô viền vàng: khi có match đi qua ô L, phóng tia phá 1 ô dưới chân Nguyên Tố!" }
        };

        // ====================================================================
        // DỮ LIỆU & TRẠNG THÁI CỬA SỔ
        // ====================================================================
        List<LevelData> levels = new List<LevelData>();
        Dictionary<int, LevelSimRecord> simRecords = new Dictionary<int, LevelSimRecord>();
        int selectedIndex = 0;
        string currentFilePath = "";
        bool isDirty = false;
        string statusBanner = "Sẵn sàng.";
        double statusTime = 0;

        // Cài đặt tiện ích lưu trong EditorPrefs
        bool syncToGameOnSave = true;
        bool syncToHtmlOnSave = true;
        bool autoSaveBeforePlaytest = true;
        bool showIntroOnPlaytest = false;
        bool liveSyncInPlayMode = true;
        BoardVisualMode visualMode = BoardVisualMode.GameSprites;
        bool showCornerBadgeInSpriteMode = true;
        bool showBottomChart = true;

        // Bộ lọc danh sách trái
        string searchQuery = "";
        int phaseFilter = 0; // 0 = Tất cả, 1..5 = Phase 1..5
        Vector2 leftListScroll;

        // Bộ cọ vẽ bàn cờ giữa
        char activeBrush = 'I';
        PaintToolMode paintTool = PaintToolMode.Brush;
        SymmetryMode symmetry = SymmetryMode.None;
        bool isDraggingBoard = false;
        int dragButton = 0;
        Vector2Int rectDragStart = new Vector2Int(-1, -1);
        Vector2Int hoverCell = new Vector2Int(-1, -1);

        // Rải ngẫu nhiên
        int scatterBrushIdx = 2; // Mặc định Băng 'I'
        int scatterPercent = 15;

        // Nhấp nháy ô lỗi khi click từ tab Kiểm tra
        Vector2Int highlightCell = new Vector2Int(-1, -1);
        double highlightUntil = 0;

        // Cột phải (4 Tab)
        int rightTab = 0; // 0: Thông số, 1: API & Sawtooth, 2: Bot Sim, 3: Kiểm tra
        Vector2 rightScroll;
        PhaseApiCurve[] sawtoothPhases;
        bool sawtoothMarkBoss = true;
        bool showLayoutTextModal = false;
        string layoutTextBuffer = "";

        // Bot Sim
        readonly AsyncBotRunner botRunner = new AsyncBotRunner();
        int simRunsSingle = 200;
        int simRunsAll = 100;

        // Kiểm tra toàn bộ 50 màn
        List<LevelIssue> cachedCurrentIssues = new List<LevelIssue>();
        List<LevelIssue> allPackIssues = null;
        bool issuesDirty = true;

        // Undo / Redo nội bộ mượt mà (tới 100 bước)
        class UndoSnapshot
        {
            public string json;
            public int selectedIdx;
            public string label;
        }
        readonly List<UndoSnapshot> undoStack = new List<UndoSnapshot>();
        readonly List<UndoSnapshot> redoStack = new List<UndoSnapshot>();

        // Texture & Style cache
        static Texture2D whiteTex;
        GUIStyle styleCard, styleHeader, styleBadge, styleCellSymbol, styleCellSub, styleMiniLabel;
        bool stylesReady;

        // ====================================================================
        // MENU MỞ CỬA SỔ
        // ====================================================================
        [MenuItem("Alchemy Match/🧪 Công cụ Xếp Level (Level Designer) %#l", false, 0)]
        public static void OpenWindow()
        {
            AlchemyLevelDesignerWindow win = GetWindow<AlchemyLevelDesignerWindow>("⚗ Level Designer");
            win.minSize = new Vector2(1060f, 660f);
            win.Show();
        }

        void OnEnable()
        {
            wantsMouseMove = true;
            LoadPrefs();
            if (sawtoothPhases == null || sawtoothPhases.Length != 5)
                sawtoothPhases = SawtoothBalancer.CreateDefaultPhases();

            EnsureSpritesLoaded();

            if (levels == null || levels.Count == 0)
            {
                string initPath = LevelFileManager.GetInitialFilePath();
                LoadLevelPack(initPath, false);
            }

            // Tự động nạp kèm levels_sim.json nếu có sẵn trong dự án
            if (simRecords.Count == 0)
            {
                string simPath = LevelFileManager.ToAbsolutePath(LevelFileManager.DefaultSimJsonRel);
                if (File.Exists(simPath))
                {
                    if (LevelFileManager.LoadSimRecords(simPath, out Dictionary<int, LevelSimRecord> loaded, out _))
                        simRecords = loaded;
                }
            }

            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        void OnDisable()
        {
            SavePrefs();
            botRunner.Cancel();
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        }

        void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode || state == PlayModeStateChange.EnteredPlayMode)
            {
                EnsureSpritesLoaded();
                Repaint();
            }
        }

        void LoadPrefs()
        {
            syncToGameOnSave = EditorPrefs.GetBool("AM_LD_SyncGame", true);
            syncToHtmlOnSave = EditorPrefs.GetBool("AM_LD_SyncHtml", true);
            autoSaveBeforePlaytest = EditorPrefs.GetBool("AM_LD_AutoSavePlay", true);
            showIntroOnPlaytest = EditorPrefs.GetBool("AM_LD_ShowIntroPlay", false);
            liveSyncInPlayMode = EditorPrefs.GetBool("AM_LD_LiveSync", true);
            visualMode = (BoardVisualMode)EditorPrefs.GetInt("AM_LD_VisMode", 0);
            showCornerBadgeInSpriteMode = EditorPrefs.GetBool("AM_LD_CornerBadge", true);
            showBottomChart = EditorPrefs.GetBool("AM_LD_BottomChart", true);
        }

        void SavePrefs()
        {
            EditorPrefs.SetBool("AM_LD_SyncGame", syncToGameOnSave);
            EditorPrefs.SetBool("AM_LD_SyncHtml", syncToHtmlOnSave);
            EditorPrefs.SetBool("AM_LD_AutoSavePlay", autoSaveBeforePlaytest);
            EditorPrefs.SetBool("AM_LD_ShowIntroPlay", showIntroOnPlaytest);
            EditorPrefs.SetBool("AM_LD_LiveSync", liveSyncInPlayMode);
            EditorPrefs.SetInt("AM_LD_VisMode", (int)visualMode);
            EditorPrefs.SetBool("AM_LD_CornerBadge", showCornerBadgeInSpriteMode);
            EditorPrefs.SetBool("AM_LD_BottomChart", showBottomChart);
        }

        static void EnsureSpritesLoaded()
        {
            AlchemyTheme theme = AssetDatabase.LoadAssetAtPath<AlchemyTheme>("Assets/Resources/AlchemyTheme.asset");
            if (theme == null) theme = Resources.Load<AlchemyTheme>("AlchemyTheme");
            ProceduralSprites.EnsureInitialized(theme);
            if (whiteTex == null)
            {
                whiteTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                whiteTex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
                whiteTex.Apply();
            }
        }

        void EnsureStyles()
        {
            if (stylesReady && styleCard != null) return;

            styleCard = new GUIStyle(EditorStyles.helpBox)
            {
                padding = new RectOffset(10, 10, 8, 8),
                margin = new RectOffset(4, 4, 4, 4)
            };

            styleHeader = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 13,
                normal = { textColor = Color.white }
            };

            styleBadge = new GUIStyle(EditorStyles.miniBoldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11,
                normal = { textColor = Color.white }
            };

            styleCellSymbol = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 17,
                normal = { textColor = Color.white }
            };

            styleCellSub = new GUIStyle(EditorStyles.miniBoldLabel)
            {
                alignment = TextAnchor.LowerRight,
                fontSize = 10,
                padding = new RectOffset(0, 3, 0, 2),
                normal = { textColor = new Color(1f, 0.95f, 0.75f, 0.95f) }
            };

            styleMiniLabel = new GUIStyle(EditorStyles.miniLabel)
            {
                wordWrap = true,
                richText = true,
                normal = { textColor = new Color(0.86f, 0.85f, 0.93f) }
            };

            stylesReady = true;
        }

        LevelData CurrentLevel
        {
            get
            {
                if (levels == null || levels.Count == 0) return null;
                selectedIndex = Mathf.Clamp(selectedIndex, 0, levels.Count - 1);
                return levels[selectedIndex];
            }
        }

        void SetStatus(string msg)
        {
            statusBanner = msg;
            statusTime = EditorApplication.timeSinceStartup;
            Repaint();
        }

        // ====================================================================
        // UNDO / REDO & ĐỒNG BỘ LIVE SYNC
        // ====================================================================
        void RecordUndo(string actionLabel)
        {
            string snap = LevelFileManager.SerializeLevelsToJson(levels);
            if (undoStack.Count > 0 && undoStack[undoStack.Count - 1].json == snap) return;
            undoStack.Add(new UndoSnapshot { json = snap, selectedIdx = selectedIndex, label = actionLabel });
            if (undoStack.Count > 100) undoStack.RemoveAt(0);
            redoStack.Clear();
        }

        void MarkModified(bool triggerLivePlayReload = true)
        {
            isDirty = true;
            issuesDirty = true;
            allPackIssues = null;
            if (triggerLivePlayReload && liveSyncInPlayMode && EditorApplication.isPlaying && AlchemyGameUI.Instance != null && CurrentLevel != null)
            {
                LevelDatabase.UpsertLevel(CurrentLevel);
                if (AlchemyGameUI.Instance.IsInGameplay && AlchemyGameUI.Instance.CurrentLevelId == CurrentLevel.id)
                {
                    AlchemyGameUI.Instance.StartCustomLevel(CurrentLevel, false);
                }
            }
            Repaint();
        }

        void PerformUndo()
        {
            if (undoStack.Count == 0) { SetStatus("Không còn bước nào để Hoàn tác (Undo)."); return; }
            UndoSnapshot current = new UndoSnapshot
            {
                json = LevelFileManager.SerializeLevelsToJson(levels),
                selectedIdx = selectedIndex,
                label = "Current"
            };
            redoStack.Add(current);

            UndoSnapshot prev = undoStack[undoStack.Count - 1];
            undoStack.RemoveAt(undoStack.Count - 1);
            RestoreSnapshot(prev);
            SetStatus("↩ Đã hoàn tác: " + prev.label);
        }

        void PerformRedo()
        {
            if (redoStack.Count == 0) { SetStatus("Không có bước nào để Làm lại (Redo)."); return; }
            UndoSnapshot current = new UndoSnapshot
            {
                json = LevelFileManager.SerializeLevelsToJson(levels),
                selectedIdx = selectedIndex,
                label = "Undo"
            };
            undoStack.Add(current);

            UndoSnapshot next = redoStack[redoStack.Count - 1];
            redoStack.RemoveAt(redoStack.Count - 1);
            RestoreSnapshot(next);
            SetStatus("↪ Đã làm lại (Redo).");
        }

        void RestoreSnapshot(UndoSnapshot snap)
        {
            LevelFile lf = JsonUtility.FromJson<LevelFile>(snap.json);
            if (lf != null && lf.levels != null && lf.levels.Length > 0)
            {
                levels.Clear();
                foreach (LevelData lv in lf.levels)
                {
                    LevelBoardUtil.EnsureValidLayout(lv);
                    levels.Add(lv);
                }
                selectedIndex = Mathf.Clamp(snap.selectedIdx, 0, levels.Count - 1);
                MarkModified(true);
            }
        }

        // ====================================================================
        // NẠP / LƯU / CHƠI THỬ (PLAYTEST)
        // ====================================================================
        void LoadLevelPack(string path, bool confirmIfDirty = true)
        {
            if (confirmIfDirty && isDirty)
            {
                int choice = EditorUtility.DisplayDialogComplex(
                    "Chưa lưu thay đổi",
                    "Bộ level hiện tại có thay đổi chưa lưu. Bạn muốn lưu trước khi nạp file khác không?",
                    "Lưu & Mở file mới", "Bỏ qua không lưu", "Hủy");
                if (choice == 2) return;
                if (choice == 0) SaveCurrentPack();
            }

            if (LevelFileManager.LoadFromFile(path, out List<LevelData> loaded, out string msg))
            {
                levels = loaded;
                currentFilePath = Path.GetFullPath(path);
                selectedIndex = 0;
                isDirty = false;
                issuesDirty = true;
                allPackIssues = null;
                undoStack.Clear();
                redoStack.Clear();
                SetStatus("✓ " + msg);
            }
            else
            {
                if (levels.Count == 0)
                {
                    LevelData starter = new LevelData
                    {
                        id = 1,
                        name = "Lò Luyện Sơ Khai - Màn 1",
                        width = 7,
                        height = 7,
                        moves = 16,
                        colors = 4,
                        targetElements = 3,
                        elementTypes = new[] { "Earth", "Water", "Fire" },
                        elementSpawnEvery = 3,
                        targetAPI = 20f,
                        intro = "Đưa 3 Nguyên Tố xuống đáy trong 16 lượt!"
                    };
                    LevelBoardUtil.EnsureValidLayout(starter);
                    levels.Add(starter);
                    currentFilePath = LevelFileManager.ToAbsolutePath(LevelFileManager.StreamingJsonRel);
                }
                SetStatus("⚠ " + msg);
            }
        }

        void PromptOpenFile()
        {
            string startDir = !string.IsNullOrEmpty(currentFilePath) && File.Exists(currentFilePath)
                ? Path.GetDirectoryName(currentFilePath)
                : LevelFileManager.ProjectRoot;
            string chosen = EditorUtility.OpenFilePanel("Chọn file Level JSON (Alchemy Match)", startDir, "json");
            if (!string.IsNullOrEmpty(chosen))
            {
                TryOpenDroppedOrChosenJson(chosen);
            }
        }

        void TryOpenDroppedOrChosenJson(string fullPath)
        {
            try
            {
                string head = File.ReadAllText(fullPath).TrimStart();
                if (head.StartsWith("["))
                {
                    if (LevelFileManager.LoadSimRecords(fullPath, out Dictionary<int, LevelSimRecord> loadedSim, out string simMsg))
                    {
                        simRecords = loadedSim;
                        SetStatus("📈 " + simMsg);
                    }
                    else
                    {
                        EditorUtility.DisplayDialog("Không đọc được file", simMsg, "Đóng");
                    }
                    return;
                }
            }
            catch { }

            LoadLevelPack(fullPath, true);
        }

        void SaveCurrentPack()
        {
            if (string.IsNullOrEmpty(currentFilePath))
                currentFilePath = LevelFileManager.ToAbsolutePath(LevelFileManager.StreamingJsonRel);

            if (LevelFileManager.SaveAndSync(levels, currentFilePath, syncToGameOnSave, syncToHtmlOnSave, out string msg))
            {
                isDirty = false;
                SetStatus("💾 " + msg + (syncToGameOnSave ? " — Sẵn sàng bấm Play chơi ngay!" : ""));
            }
            else
            {
                EditorUtility.DisplayDialog("Lỗi khi Lưu", msg, "Đóng");
            }
        }

        void SavePackAs()
        {
            string startDir = !string.IsNullOrEmpty(currentFilePath)
                ? Path.GetDirectoryName(currentFilePath)
                : LevelFileManager.ProjectRoot;
            string defaultName = !string.IsNullOrEmpty(currentFilePath)
                ? Path.GetFileName(currentFilePath)
                : "levels_custom.json";

            string savePath = EditorUtility.SaveFilePanel(
                "Lưu bộ Level ra file JSON (có thể Load lại bất cứ lúc nào)",
                startDir, defaultName, "json");
            if (string.IsNullOrEmpty(savePath)) return;

            currentFilePath = Path.GetFullPath(savePath);
            SaveCurrentPack();
        }

        void PlaytestCurrentLevel()
        {
            LevelData lv = CurrentLevel;
            if (lv == null) return;

            if (autoSaveBeforePlaytest)
            {
                SaveCurrentPack();
            }

            if (EditorApplication.isPlaying)
            {
                string memJson = LevelFileManager.SerializeLevelsToJson(levels);
                LevelDatabase.LoadLevelsFromJson(memJson, "Level Designer (Live)");
                if (AlchemyGameUI.Instance != null)
                {
                    AlchemyGameUI.Instance.StartCustomLevel(lv, showIntroOnPlaytest);
                    SetStatus(string.Format("▶ Đã nạp nóng Màn {0}: {1} vào cửa sổ Game!", lv.id, lv.name));
                }
                GUIUtility.ExitGUI();
                return;
            }

            // Đang ở Edit Mode -> Lưu gói JSON vào SessionState để nhảy thẳng vào màn khi vừa vào Play Mode!
            string packJson = LevelFileManager.SerializeLevelsToJson(levels);
            SessionState.SetString("AM_EditorPlaytestPackJson", packJson);
            SessionState.SetInt("AM_EditorPlaytestLevelId", lv.id);
            SessionState.SetBool("AM_EditorPlaytestShowIntro", showIntroOnPlaytest);
            SessionState.SetBool("AM_EditorPlaytestActive", true);

            // Bảo đảm đang mở SampleScene nếu cần
            EditorApplication.isPlaying = true;
            SetStatus(string.Format("▶ Đang khởi động Play Mode → Màn {0}: {1}...", lv.id, lv.name));
        }

        // ====================================================================
        // VÒNG LẶP VẼ GIAO DIỆN CHÍNH (OnGUI)
        // ====================================================================
        void OnGUI()
        {
            EnsureStyles();
            EnsureSpritesLoaded();
            DrawSolidRect(new Rect(0, 0, position.width, position.height), ColWinBg);

            HandleDragAndDropFiles();
            HandleKeyboardShortcuts();

            if (issuesDirty && CurrentLevel != null)
            {
                cachedCurrentIssues = LevelValidator.Validate(CurrentLevel);
                issuesDirty = false;
            }

            if (highlightUntil > EditorApplication.timeSinceStartup)
                Repaint();

            EditorGUILayout.BeginVertical();
            {
                DrawTopCommandBar();
                DrawSubFileStatusStrip();

                float chartHeight = showBottomChart ? 152f : 26f;
                float mainHeight = Mathf.Max(320f, position.height - 86f - chartHeight);

                EditorGUILayout.BeginHorizontal(GUILayout.Height(mainHeight));
                {
                    DrawLeftLevelListPanel(mainHeight);
                    DrawCenterBoardPanel(mainHeight);
                    DrawRightInspectorPanel(mainHeight);
                }
                EditorGUILayout.EndHorizontal();

                DrawBottomChartDrawer(chartHeight);
            }
            EditorGUILayout.EndVertical();
        }

        // ====================================================================
        // THANH CÔNG CỤ TRÊN CÙNG (TOP COMMAND BAR)
        // ====================================================================
        void DrawTopCommandBar()
        {
            Rect barRect = EditorGUILayout.BeginHorizontal(GUILayout.Height(38f));
            DrawSolidRect(barRect, ColPanelBg);
            DrawHorizontalLine(barRect.yMax - 1f, ColBorder);

            GUILayout.Space(8f);

            // 1) Nhóm Mở / Chọn nhanh file Level
            if (StyledButton("📂 Mở File...", new Color(0.22f, 0.24f, 0.36f), 96f, 28f, "Mở bất kỳ file .json level nào từ máy tính để chỉnh sửa"))
            {
                PromptOpenFile();
            }

            if (StyledButton("▾ Nguồn / Gần đây", new Color(0.20f, 0.22f, 0.33f), 124f, 28f, "Chọn nhanh file Level của Game hoặc các file đã mở/lưu gần đây"))
            {
                ShowQuickLoadMenu();
            }

            GUILayout.Space(6f);

            // 2) Nhóm Lưu & Đồng bộ để Chơi ngay
            string saveLabel = isDirty ? "💾 Lưu & Chơi luôn *" : "💾 Lưu & Chơi luôn";
            Color saveCol = isDirty ? new Color(0.84f, 0.54f, 0.10f) : new Color(0.18f, 0.52f, 0.36f);
            if (StyledButton(saveLabel, saveCol, 146f, 28f, "Lưu vào file hiện tại VÀ đồng bộ ngay vào Game (Resources + StreamingAssets) để chơi được luôn (Ctrl+S)"))
            {
                SaveCurrentPack();
            }

            if (StyledButton("💾 Lưu riêng...", new Color(0.22f, 0.24f, 0.36f), 102f, 28f, "Lưu thành một file .json riêng (Save As) để dự phòng hoặc quản lý nhiều bản thiết kế"))
            {
                SavePackAs();
            }

            if (StyledButton("📤 Xuất ▾", new Color(0.22f, 0.24f, 0.36f), 78f, 28f, "Xuất báo cáo Excel (CSV), nhập/xuất kết quả Bot Sim hoặc copy ma trận text"))
            {
                ShowExportMenu();
            }

            GUILayout.Space(8f);

            // Undo / Redo
            GUI.enabled = undoStack.Count > 0;
            if (StyledButton("↩", new Color(0.20f, 0.20f, 0.30f), 28f, 28f, "Hoàn tác (Ctrl+Z)")) PerformUndo();
            GUI.enabled = redoStack.Count > 0;
            if (StyledButton("↪", new Color(0.20f, 0.20f, 0.30f), 28f, 28f, "Làm lại (Ctrl+Y)")) PerformRedo();
            GUI.enabled = true;

            GUILayout.FlexibleSpace();

            // 3) NÚT CHUYỂN ĐỔI 2 CHẾ ĐỘ HIỂN THỊ (SPRITE GAME <-> KÝ HIỆU)
            bool isSprite = (visualMode == BoardVisualMode.GameSprites);
            string visBtnText = isSprite ? "🎨 Chế độ: Sprite Game" : "🔤 Chế độ: Ký hiệu";
            Color visBtnCol = isSprite ? new Color(0.44f, 0.26f, 0.76f) : new Color(0.18f, 0.48f, 0.72f);
            if (StyledButton(visBtnText, visBtnCol, 166f, 28f, "Bấm để chuyển đổi qua lại giữa chế độ Sprite thực tế trong game và chế độ Ký hiệu thiết kế (Blueprint)"))
            {
                visualMode = isSprite ? BoardVisualMode.BlueprintSymbols : BoardVisualMode.GameSprites;
                SavePrefs();
            }

            GUILayout.Space(10f);

            // 4) NHÓM PLAYTEST 1-CLICK & LIVE SYNC
            LevelData cur = CurrentLevel;
            int curId = cur != null ? cur.id : 1;
            string playText = EditorApplication.isPlaying
                ? string.Format("↻ Nạp nóng Màn {0}", curId)
                : string.Format("▶ Chơi thử Màn {0}", curId);
            if (StyledButton(playText, ColEmerald, 144f, 28f, "Lưu tự động và nhảy thẳng vào bàn cờ của màn đang chọn để chơi thử ngay lập tức!"))
            {
                PlaytestCurrentLevel();
            }

            if (EditorApplication.isPlaying)
            {
                if (StyledButton("⏹ Dừng", ColCrimson, 66f, 28f, "Thoát khỏi chế độ Play Mode"))
                {
                    EditorApplication.isPlaying = false;
                }
            }

            GUILayout.Space(8f);
            EditorGUILayout.EndHorizontal();
        }

        void DrawSubFileStatusStrip()
        {
            Rect r = EditorGUILayout.BeginHorizontal(GUILayout.Height(24f));
            DrawSolidRect(r, new Color(0.10f, 0.09f, 0.16f));
            DrawHorizontalLine(r.yMax - 1f, ColBorder);

            GUILayout.Space(10f);
            string dispFile = LevelFileManager.ToDisplayPath(currentFilePath);
            GUIStyle fileLbl = new GUIStyle(EditorStyles.miniLabel)
            {
                normal = { textColor = isDirty ? ColGold : ColCyan }
            };
            GUILayout.Label("📄 Đang mở: " + dispFile + (isDirty ? "  (Chưa lưu)" : "  (Đã lưu)"), fileLbl, GUILayout.ExpandWidth(false));

            GUILayout.Space(14f);
            bool newSyncGame = GUILayout.Toggle(syncToGameOnSave, new GUIContent("Đồng bộ vào Game khi Lưu", "Tự động cập nhật cả Assets/Resources/levels.json và Assets/StreamingAssets/levels.json để lưu xong chơi được luôn"), EditorStyles.miniButton);
            if (newSyncGame != syncToGameOnSave) { syncToGameOnSave = newSyncGame; SavePrefs(); }

            bool newAutoSave = GUILayout.Toggle(autoSaveBeforePlaytest, new GUIContent("Tự Lưu khi bấm Chơi thử", "Tự lưu file trước khi vào Play Mode"), EditorStyles.miniButton);
            if (newAutoSave != autoSaveBeforePlaytest) { autoSaveBeforePlaytest = newAutoSave; SavePrefs(); }

            bool newLiveSync = GUILayout.Toggle(liveSyncInPlayMode, new GUIContent("⚡ Live Sync khi đang Play", "Khi đang trong Play Mode, vẽ ô hoặc đổi thông số sẽ cập nhật bàn cờ trong Game ngay tức thì!"), EditorStyles.miniButton);
            if (newLiveSync != liveSyncInPlayMode) { liveSyncInPlayMode = newLiveSync; SavePrefs(); }

            bool newShowIntro = GUILayout.Toggle(showIntroOnPlaytest, new GUIContent("Hiện Popup Intro", "Hiện hộp thoại giới thiệu đầu màn khi bấm Chơi thử"), EditorStyles.miniButton);
            if (newShowIntro != showIntroOnPlaytest) { showIntroOnPlaytest = newShowIntro; SavePrefs(); }

            GUILayout.FlexibleSpace();

            GUIStyle stStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = (EditorApplication.timeSinceStartup - statusTime < 5.0) ? ColGold : ColMuted }
            };
            GUILayout.Label(statusBanner, stStyle);
            GUILayout.Space(10f);
            EditorGUILayout.EndHorizontal();
        }

        void ShowQuickLoadMenu()
        {
            GenericMenu menu = new GenericMenu();

            string saPath = LevelFileManager.ToAbsolutePath(LevelFileManager.StreamingJsonRel);
            string resPath = LevelFileManager.ToAbsolutePath(LevelFileManager.ResourcesJsonRel);
            string htmlPath = LevelFileManager.ToAbsolutePath(LevelFileManager.HtmlToolJsonRel);

            if (File.Exists(saPath))
                menu.AddItem(new GUIContent("🎮 File Game ưu tiên (Assets/StreamingAssets/levels.json)"), PathsEqual(currentFilePath, saPath), () => LoadLevelPack(saPath));
            if (File.Exists(resPath))
                menu.AddItem(new GUIContent("📦 File Game gốc (Assets/Resources/levels.json)"), PathsEqual(currentFilePath, resPath), () => LoadLevelPack(resPath));
            if (File.Exists(htmlPath))
                menu.AddItem(new GUIContent("🌐 File công cụ Web (Tools/LevelDesigner/levels.json)"), PathsEqual(currentFilePath, htmlPath), () => LoadLevelPack(htmlPath));

            List<string> recents = LevelFileManager.GetRecentFiles();
            if (recents.Count > 0)
            {
                menu.AddSeparator("");
                for (int i = 0; i < recents.Count; i++)
                {
                    string p = recents[i];
                    string label = string.Format("🕘 Gần đây/{0}. {1}", i + 1, LevelFileManager.ToDisplayPath(p).Replace('/', '\\'));
                    menu.AddItem(new GUIContent(label), PathsEqual(currentFilePath, p), () => LoadLevelPack(p));
                }
            }

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("✨ Tạo bộ Level mới tinh (1 màn mẫu)..."), false, CreateFreshPack);
            if (!string.IsNullOrEmpty(currentFilePath) && File.Exists(currentFilePath))
            {
                menu.AddItem(new GUIContent("📁 Hiển thị file đang mở trong Explorer"), false, () => EditorUtility.RevealInFinder(currentFilePath));
            }
            menu.ShowAsContext();
        }

        void ShowExportMenu()
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("📊 Xuất bảng tổng hợp CSV (Mở bằng Excel chuẩn tiếng Việt)..."), false, () =>
            {
                string path = EditorUtility.SaveFilePanel("Xuất báo cáo Level CSV", LevelFileManager.ProjectRoot, "AlchemyMatch_Levels_Report.csv", "csv");
                if (!string.IsNullOrEmpty(path))
                {
                    if (LevelFileManager.ExportCsv(path, levels, simRecords, out string msg))
                    {
                        SetStatus("📊 " + msg);
                        EditorUtility.RevealInFinder(path);
                    }
                    else EditorUtility.DisplayDialog("Lỗi xuất CSV", msg, "Đóng");
                }
            });

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("🤖 Nạp file kết quả mô phỏng (levels_sim.json)..."), false, () =>
            {
                string path = EditorUtility.OpenFilePanel("Chọn file levels_sim.json", LevelFileManager.ProjectRoot, "json");
                if (!string.IsNullOrEmpty(path))
                {
                    if (LevelFileManager.LoadSimRecords(path, out Dictionary<int, LevelSimRecord> map, out string msg))
                    {
                        simRecords = map;
                        SetStatus("📈 " + msg);
                    }
                    else EditorUtility.DisplayDialog("Lỗi nạp file mô phỏng", msg, "Đóng");
                }
            });

            menu.AddItem(new GUIContent("💾 Lưu kết quả mô phỏng ra levels_sim.json..."), false, () =>
            {
                if (simRecords.Count == 0)
                {
                    EditorUtility.DisplayDialog("Chưa có dữ liệu mô phỏng", "Hãy chạy Bot Sim ở tab '🤖 Bot Sim' trước khi xuất file.", "Đóng");
                    return;
                }
                string defDir = Path.GetDirectoryName(LevelFileManager.ToAbsolutePath(LevelFileManager.DefaultSimJsonRel));
                string path = EditorUtility.SaveFilePanel("Lưu kết quả Bot Sim", defDir, "levels_sim.json", "json");
                if (!string.IsNullOrEmpty(path))
                {
                    if (LevelFileManager.SaveSimRecords(path, simRecords, out string msg))
                        SetStatus("💾 " + msg);
                }
            });

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("📋 Copy Layout bàn cờ hiện tại (dạng chữ)"), false, () =>
            {
                if (CurrentLevel != null)
                {
                    EditorGUIUtility.systemCopyBuffer = LevelBoardUtil.LayoutToText(CurrentLevel);
                    SetStatus("📋 Đã copy ma trận bàn cờ vào Clipboard!");
                }
            });
            menu.AddItem(new GUIContent("📥 Nhập / Sửa Layout bàn cờ bằng văn bản..."), false, () =>
            {
                if (CurrentLevel != null)
                {
                    layoutTextBuffer = LevelBoardUtil.LayoutToText(CurrentLevel);
                    showLayoutTextModal = true;
                    rightTab = 0;
                }
            });
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("🔄 Đồng bộ kèm sang Tools/LevelDesigner/levels.json khi Lưu"), syncToHtmlOnSave, () =>
            {
                syncToHtmlOnSave = !syncToHtmlOnSave;
                SavePrefs();
            });
            menu.ShowAsContext();
        }

        void CreateFreshPack()
        {
            if (isDirty && !EditorUtility.DisplayDialog("Tạo bộ Level mới", "Thay đổi chưa lưu của bộ hiện tại sẽ bị mất. Tiếp tục?", "Tạo mới", "Hủy"))
                return;

            string savePath = EditorUtility.SaveFilePanel("Chọn nơi lưu file Level mới", LevelFileManager.ProjectRoot, "levels_new.json", "json");
            if (string.IsNullOrEmpty(savePath)) return;

            levels.Clear();
            LevelData lv = new LevelData
            {
                id = 1,
                name = "Màn Khởi Đầu",
                width = 7,
                height = 7,
                moves = 16,
                colors = 4,
                targetElements = 3,
                elementTypes = new[] { "Earth", "Water", "Fire" },
                elementSpawnEvery = 3,
                targetAPI = 20f,
                intro = "Đưa 3 Nguyên Tố xuống đáy trong 16 lượt!"
            };
            LevelBoardUtil.EnsureValidLayout(lv);
            levels.Add(lv);
            selectedIndex = 0;
            currentFilePath = Path.GetFullPath(savePath);
            undoStack.Clear();
            redoStack.Clear();
            SaveCurrentPack();
        }

        static bool PathsEqual(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            try { return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase); }
            catch { return false; }
        }

        // ====================================================================
        // CỘT TRÁI: DANH SÁCH LEVEL (TÌM KIẾM, LỌC PHASE, THÊM/XÓA/SẮP XẾP)
        // ====================================================================
        void DrawLeftLevelListPanel(float panelHeight)
        {
            Rect colRect = EditorGUILayout.BeginVertical(GUILayout.Width(252f), GUILayout.Height(panelHeight));
            DrawSolidRect(colRect, ColPanelBg);

            GUILayout.Space(6f);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(6f);
            GUILayout.Label(string.Format("DANH SÁCH LEVEL ({0})", levels.Count), styleHeader);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            // Ô tìm kiếm
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(6f);
            GUILayout.Label("🔍", GUILayout.Width(18f));
            searchQuery = EditorGUILayout.TextField(searchQuery, EditorStyles.toolbarSearchField);
            if (!string.IsNullOrEmpty(searchQuery) && GUILayout.Button("✕", EditorStyles.miniButton, GUILayout.Width(20f)))
            {
                searchQuery = "";
                GUI.FocusControl(null);
            }
            GUILayout.Space(6f);
            EditorGUILayout.EndHorizontal();

            // Lọc nhanh theo Phase 1..5
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(6f);
            string[] phaseTabs = { "Tất cả", "P1", "P2", "P3", "P4", "P5" };
            for (int p = 0; p < phaseTabs.Length; p++)
            {
                Color c = (phaseFilter == p) ? ColViolet : new Color(0.20f, 0.19f, 0.29f);
                if (StyledMiniButton(phaseTabs[p], c, p == 0 ? 48f : 35f))
                    phaseFilter = p;
            }
            GUILayout.Space(6f);
            EditorGUILayout.EndHorizontal();

            // Thanh nút Thêm / Nhân đôi / Lên / Xuống / Xóa
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(6f);
            if (StyledMiniButton("➕ Thêm", ColEmerald, 56f, "Thêm level mới vào cuối hoặc sau màn đang chọn")) AddNewLevel();
            if (StyledMiniButton("⧉ Bản sao", new Color(0.25f, 0.45f, 0.74f), 64f, "Nhân đôi level đang chọn (Ctrl+D)")) DuplicateSelectedLevel();
            if (StyledMiniButton("▲", new Color(0.24f, 0.23f, 0.34f), 26f, "Đưa level lên trên (Alt+↑)")) MoveSelectedLevel(-1);
            if (StyledMiniButton("▼", new Color(0.24f, 0.23f, 0.34f), 26f, "Đưa level xuống dưới (Alt+↓)")) MoveSelectedLevel(1);
            if (StyledMiniButton("🗑", new Color(0.55f, 0.20f, 0.24f), 28f, "Xóa level đang chọn")) DeleteSelectedLevel();
            GUILayout.Space(6f);
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(4f);

            // Cuộn danh sách level
            leftListScroll = EditorGUILayout.BeginScrollView(leftListScroll);
            string q = (searchQuery ?? "").Trim().ToLowerInvariant();

            for (int i = 0; i < levels.Count; i++)
            {
                LevelData lv = levels[i];
                if (phaseFilter > 0)
                {
                    int pMin = (phaseFilter - 1) * 10 + 1;
                    int pMax = phaseFilter * 10;
                    if (lv.id < pMin || lv.id > pMax) continue;
                }
                if (!string.IsNullOrEmpty(q))
                {
                    bool matchId = lv.id.ToString().Contains(q);
                    bool matchName = !string.IsNullOrEmpty(lv.name) && lv.name.ToLowerInvariant().Contains(q);
                    if (!matchId && !matchName) continue;
                }

                DrawLevelListItem(i, lv);
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        void DrawLevelListItem(int index, LevelData lv)
        {
            bool selected = (index == selectedIndex);
            ApiResult api = Calc.Api(lv);
            Color diffCol = GetDifficultyColor(api.api);

            Rect rowRect = GUILayoutUtility.GetRect(230f, 40f, GUILayout.ExpandWidth(true));
            rowRect.xMin += 6f;
            rowRect.xMax -= 6f;
            rowRect.yMin += 1f;
            rowRect.yMax -= 1f;

            Color bg = selected ? new Color(0.28f, 0.22f, 0.46f, 1f) : new Color(0.16f, 0.15f, 0.24f, 0.95f);
            if (!selected && rowRect.Contains(Event.current.mousePosition))
                bg = new Color(0.21f, 0.19f, 0.32f, 1f);

            DrawSolidRect(rowRect, bg);
            // Vạch màu độ khó bên trái
            DrawSolidRect(new Rect(rowRect.x, rowRect.y, 4f, rowRect.height), selected ? ColGold : diffCol);
            if (selected) DrawRectBorder(rowRect, ColGold, 1f);

            // Dòng 1: #ID + Tên màn
            string title = string.Format("#{0:00} {1}{2}",
                lv.id,
                lv.isBoss ? "👑 " : "",
                string.IsNullOrEmpty(lv.name) ? "(Chưa đặt tên)" : lv.name);
            GUIStyle titleSt = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 11,
                clipping = TextClipping.Clip,
                normal = { textColor = selected ? ColGold : Color.white }
            };
            GUI.Label(new Rect(rowRect.x + 10f, rowRect.y + 3f, rowRect.width - 16f, 16f), title, titleSt);

            // Dòng 2: Kích thước, Moves, API & tỉ lệ thắng Casual nếu có
            simRecords.TryGetValue(lv.id, out LevelSimRecord sim);
            string sub = string.Format("{0}×{1} • {2}M • API {3:0.0}", lv.width, lv.height, lv.moves, api.api);
            if (sim != null) sub += string.Format(" • Cas {0:0}%", sim.winCasual * 100f);

            GUIStyle subSt = new GUIStyle(EditorStyles.miniLabel)
            {
                fontSize = 10,
                normal = { textColor = ColMuted }
            };
            GUI.Label(new Rect(rowRect.x + 10f, rowRect.y + 20f, rowRect.width - 16f, 15f), sub, subSt);

            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && rowRect.Contains(Event.current.mousePosition))
            {
                GUI.FocusControl(null);
                SelectLevelIndex(index);
                Event.current.Use();
            }
        }

        void SelectLevelIndex(int index)
        {
            if (levels.Count == 0) return;
            selectedIndex = Mathf.Clamp(index, 0, levels.Count - 1);
            issuesDirty = true;
            highlightUntil = 0;
            if (liveSyncInPlayMode && EditorApplication.isPlaying && AlchemyGameUI.Instance != null && AlchemyGameUI.Instance.IsInGameplay)
            {
                AlchemyGameUI.Instance.StartCustomLevel(CurrentLevel, false);
            }
            Repaint();
        }

        void AddNewLevel()
        {
            RecordUndo("Thêm Level mới");
            LevelData template = CurrentLevel != null ? CurrentLevel.Copy() : new LevelData();
            int insertPos = levels.Count > 0 ? selectedIndex + 1 : 0;
            template.name = "Màn mới " + (insertPos + 1);
            template.isBoss = false;
            LevelBoardUtil.EnsureValidLayout(template);
            levels.Insert(insertPos, template);
            LevelBoardUtil.RenumberLevels(levels);
            selectedIndex = insertPos;
            MarkModified(false);
            SetStatus("➕ Đã thêm Màn " + template.id);
        }

        void DuplicateSelectedLevel()
        {
            if (CurrentLevel == null) return;
            RecordUndo("Nhân đôi Level");
            LevelData copy = CurrentLevel.Copy();
            copy.name = copy.name + " (Bản sao)";
            int insertPos = selectedIndex + 1;
            levels.Insert(insertPos, copy);
            LevelBoardUtil.RenumberLevels(levels);
            selectedIndex = insertPos;
            MarkModified(false);
            SetStatus("⧉ Đã nhân đôi thành Màn " + copy.id);
        }

        void MoveSelectedLevel(int dir)
        {
            if (levels.Count < 2) return;
            int target = selectedIndex + dir;
            if (target < 0 || target >= levels.Count) return;
            RecordUndo("Đổi thứ tự Level");
            LevelData item = levels[selectedIndex];
            levels.RemoveAt(selectedIndex);
            levels.Insert(target, item);
            LevelBoardUtil.RenumberLevels(levels);
            selectedIndex = target;
            MarkModified(false);
            SetStatus("↕ Đã chuyển màn sang vị trí #" + (selectedIndex + 1));
        }

        void DeleteSelectedLevel()
        {
            if (levels.Count <= 1)
            {
                EditorUtility.DisplayDialog("Không thể xóa", "Bộ level phải có ít nhất 1 màn chơi.", "Đóng");
                return;
            }
            LevelData cur = CurrentLevel;
            if (!EditorUtility.DisplayDialog("Xóa Level", string.Format("Bạn có chắc muốn xóa Màn #{0}: {1}?", cur.id, cur.name), "Xóa", "Hủy"))
                return;

            RecordUndo("Xóa Level");
            levels.RemoveAt(selectedIndex);
            LevelBoardUtil.RenumberLevels(levels);
            selectedIndex = Mathf.Clamp(selectedIndex, 0, levels.Count - 1);
            MarkModified(false);
            SetStatus("🗑 Đã xóa level và đánh lại số thứ tự 1.." + levels.Count);
        }

        // ====================================================================
        // KHUNG GIỮA: CỌ VẼ, ĐỐI XỨNG & BÀN CỜ TRỰC QUAN 2 CHẾ ĐỘ
        // ====================================================================
        void DrawCenterBoardPanel(float panelHeight)
        {
            EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true), GUILayout.Height(panelHeight));
            LevelData lv = CurrentLevel;
            if (lv == null)
            {
                GUILayout.FlexibleSpace();
                GUILayout.Label("Chưa có level nào được nạp.", EditorStyles.centeredGreyMiniLabel);
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndVertical();
                return;
            }
            LevelBoardUtil.EnsureValidLayout(lv);

            GUILayout.Space(6f);
            DrawBrushPaletteBar(lv);
            GUILayout.Space(4f);
            DrawPaintToolsAndSizeStrip(lv);
            GUILayout.Space(4f);

            // Vùng vẽ Bàn cờ co giãn tự động ở chính giữa
            Rect canvasArea = GUILayoutUtility.GetRect(200f, 200f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            DrawInteractiveBoardCanvas(canvasArea, lv);

            DrawBoardBottomQuickBar(lv);
            GUILayout.Space(4f);
            EditorGUILayout.EndVertical();
        }

        void DrawBrushPaletteBar(LevelData lv)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(8f);
            for (int i = 0; i < Brushes.Length; i++)
            {
                BrushDef b = Brushes[i];
                bool active = (activeBrush == b.ch);
                int count = LevelBoardUtil.CountChar(lv, b.ch);
                string lbl = string.Format("[{0}] {1} ({2})", b.hotkeyLabel, b.shortName, count);

                Rect btnR = GUILayoutUtility.GetRect(new GUIContent(lbl, b.tooltip), EditorStyles.miniButton, GUILayout.Height(28f), GUILayout.ExpandWidth(true));
                Color bg = active ? Color.Lerp(b.color, ColGold, 0.25f) : Color.Lerp(b.color, ColPanelBg, 0.45f);
                DrawSolidRect(btnR, bg);
                DrawRectBorder(btnR, active ? ColGold : ColBorder, active ? 2f : 1f);

                GUIStyle st = new GUIStyle(EditorStyles.miniBoldLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 11,
                    normal = { textColor = active ? Color.white : new Color(0.90f, 0.90f, 0.95f) }
                };
                GUI.Label(btnR, new GUIContent(lbl, b.tooltip), st);

                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && btnR.Contains(Event.current.mousePosition))
                {
                    activeBrush = b.ch;
                    Event.current.Use();
                    Repaint();
                }
            }
            GUILayout.Space(8f);
            EditorGUILayout.EndHorizontal();
        }

        void DrawPaintToolsAndSizeStrip(LevelData lv)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(8f);

            // Công cụ vẽ: Cọ đơn / Chữ nhật / Đổ tràn
            if (StyledMiniButton("✏ Cọ (D)", paintTool == PaintToolMode.Brush ? ColViolet : ColCardBg, 68f, "Vẽ từng ô hoặc kéo chuột liên tục (Chuột phải để tẩy nhanh về '.')"))
                paintTool = PaintToolMode.Brush;
            if (StyledMiniButton("▭ Khung (R)", paintTool == PaintToolMode.Rect ? ColViolet : ColCardBg, 80f, "Kéo thả để tô cả vùng hình chữ nhật"))
                paintTool = PaintToolMode.Rect;
            if (StyledMiniButton("🪣 Đổ tràn (F)", paintTool == PaintToolMode.Bucket ? ColViolet : ColCardBg, 88f, "Tô đầy vùng các ô cùng loại liền kề"))
                paintTool = PaintToolMode.Bucket;

            GUILayout.Space(10f);

            // Chế độ đối xứng
            GUILayout.Label("Đối xứng:", EditorStyles.miniLabel, GUILayout.Width(54f));
            string[] symLabels = { "Tắt", "↔ Ngang", "↕ Dọc", "✛ 4 Góc" };
            for (int s = 0; s < 4; s++)
            {
                bool on = ((int)symmetry == s);
                if (StyledMiniButton(symLabels[s], on ? ColAmber : ColCardBg, s == 0 ? 36f : 58f))
                    symmetry = (SymmetryMode)s;
            }

            GUILayout.FlexibleSpace();

            if (visualMode == BoardVisualMode.GameSprites)
            {
                bool newBadge = GUILayout.Toggle(showCornerBadgeInSpriteMode, new GUIContent("Nhãn ký tự", "Hiện chữ cái nhỏ I/R/C/B/E/L ở góc ô khi đang ở chế độ Sprite"), EditorStyles.miniButton, GUILayout.Width(76f));
                if (newBadge != showCornerBadgeInSpriteMode) { showCornerBadgeInSpriteMode = newBadge; SavePrefs(); }
                GUILayout.Space(8f);
            }

            // Kích thước bàn cờ 4..9
            GUILayout.Label("Cỡ bàn:", EditorStyles.miniLabel, GUILayout.Width(44f));
            int newW = EditorGUILayout.IntPopup(lv.width, new[] { "4", "5", "6", "7", "8", "9" }, new[] { 4, 5, 6, 7, 8, 9 }, GUILayout.Width(38f));
            GUILayout.Label("×", EditorStyles.miniBoldLabel, GUILayout.Width(12f));
            int newH = EditorGUILayout.IntPopup(lv.height, new[] { "4", "5", "6", "7", "8", "9" }, new[] { 4, 5, 6, 7, 8, 9 }, GUILayout.Width(38f));
            if (newW != lv.width || newH != lv.height)
            {
                RecordUndo("Đổi kích thước bàn cờ");
                LevelBoardUtil.ResizeBoard(lv, newW, newH);
                MarkModified(true);
            }

            GUILayout.Space(8f);
            EditorGUILayout.EndHorizontal();
        }

        void DrawInteractiveBoardCanvas(Rect area, LevelData lv)
        {
            Rect padArea = new Rect(area.x + 8f, area.y + 2f, area.width - 16f, area.height - 4f);
            DrawSolidRect(padArea, new Color(0.06f, 0.05f, 0.10f, 1f));
            DrawRectBorder(padArea, ColBorder, 1f);

            int W = lv.width;
            int H = lv.height;
            float availW = padArea.width - 36f;
            float availH = padArea.height - 42f;
            float cellPx = Mathf.Floor(Mathf.Min(availW / W, availH / H));
            cellPx = Mathf.Clamp(cellPx, 28f, 76f);

            float boardW = cellPx * W;
            float boardH = cellPx * H;
            float startX = Mathf.Floor(padArea.x + (padArea.width - boardW) * 0.5f);
            float startY = Mathf.Floor(padArea.y + (padArea.height - boardH) * 0.5f + 6f);
            Rect boardRect = new Rect(startX, startY, boardW, boardH);

            // Khung nền bàn cờ
            DrawSolidRect(new Rect(boardRect.x - 6f, boardRect.y - 6f, boardRect.width + 12f, boardRect.height + 16f), new Color(0.11f, 0.09f, 0.19f, 1f));
            DrawRectBorder(new Rect(boardRect.x - 6f, boardRect.y - 6f, boardRect.width + 12f, boardRect.height + 16f), lv.isBoss ? ColCrimson : ColBorder, lv.isBoss ? 2f : 1f);

            // Chỉ số cột (1..W) và hàng (1..H)
            GUIStyle idxStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                normal = { textColor = new Color(0.58f, 0.56f, 0.72f) }
            };
            for (int x = 0; x < W; x++)
                GUI.Label(new Rect(startX + x * cellPx, startY - 18f, cellPx, 14f), (x + 1).ToString(), idxStyle);
            for (int y = 0; y < H; y++)
                GUI.Label(new Rect(startX - 20f, startY + y * cellPx, 16f, cellPx), (y + 1).ToString(), idxStyle);

            // Tính thứ tự Element để hiển thị đúng hệ nguyên tố của level
            int elemSeq = 0;
            Event ev = Event.current;
            hoverCell = new Vector2Int(-1, -1);

            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    Rect cellR = new Rect(startX + x * cellPx + 1f, startY + y * cellPx + 1f, cellPx - 2f, cellPx - 2f);
                    if (cellR.Contains(ev.mousePosition))
                        hoverCell = new Vector2Int(x, y);

                    char ch = LevelBoardUtil.GetCell(lv, x, y);
                    bool isBottomPortal = LevelBoardUtil.IsPortalBottomCell(lv, x, y);
                    int elemTypeIdx = 0;
                    if (ch == 'E')
                    {
                        elemTypeIdx = GetPreviewElementTypeIndex(lv, elemSeq);
                        elemSeq++;
                    }

                    if (visualMode == BoardVisualMode.GameSprites)
                        DrawCellGameSpriteMode(cellR, lv, x, y, ch, isBottomPortal, elemTypeIdx);
                    else
                        DrawCellBlueprintMode(cellR, lv, x, y, ch, isBottomPortal);

                    // Hiệu ứng nhấp nháy ô đang bị cảnh báo lỗi khi bấm từ tab Kiểm tra
                    if (highlightCell.x == x && highlightCell.y == y && highlightUntil > EditorApplication.timeSinceStartup)
                    {
                        float pulse = 0.5f + 0.5f * Mathf.Sin((float)EditorApplication.timeSinceStartup * 12f);
                        DrawRectBorder(cellR, Color.Lerp(ColGold, ColCrimson, pulse), 3f);
                    }
                }
            }

            // Vạch trục đối xứng hỗ trợ căn chỉnh
            if (symmetry == SymmetryMode.Horizontal || symmetry == SymmetryMode.Quad)
                DrawSolidRect(new Rect(boardRect.center.x - 0.5f, boardRect.y, 1f, boardRect.height), new Color(1f, 0.84f, 0.28f, 0.45f));
            if (symmetry == SymmetryMode.Vertical || symmetry == SymmetryMode.Quad)
                DrawSolidRect(new Rect(boardRect.x, boardRect.center.y - 0.5f, boardRect.width, 1f), new Color(1f, 0.84f, 0.28f, 0.45f));

            // Khung preview khi đang kéo công cụ Chữ nhật (Rect)
            if (isDraggingBoard && paintTool == PaintToolMode.Rect && rectDragStart.x >= 0 && hoverCell.x >= 0)
            {
                int minX = Mathf.Min(rectDragStart.x, hoverCell.x);
                int maxX = Mathf.Max(rectDragStart.x, hoverCell.x);
                int minY = Mathf.Min(rectDragStart.y, hoverCell.y);
                int maxY = Mathf.Max(rectDragStart.y, hoverCell.y);
                Rect previewR = new Rect(
                    startX + minX * cellPx,
                    startY + minY * cellPx,
                    (maxX - minX + 1) * cellPx,
                    (maxY - minY + 1) * cellPx);
                DrawSolidRect(previewR, new Color(1f, 0.85f, 0.3f, 0.16f));
                DrawRectBorder(previewR, ColGold, 2f);
            }
            else if (hoverCell.x >= 0)
            {
                Rect hr = new Rect(startX + hoverCell.x * cellPx + 1f, startY + hoverCell.y * cellPx + 1f, cellPx - 2f, cellPx - 2f);
                DrawRectBorder(hr, new Color(1f, 1f, 1f, 0.65f), 1.5f);
            }

            // Góc dưới khung vẽ hiển thị tọa độ ô đang trỏ chuột
            string hoverInfo = hoverCell.x >= 0
                ? string.Format("Ô ({0}, {1}) = '{2}'  |  Chuột trái: Vẽ '{3}'  •  Chuột phải: Tẩy về '.'", hoverCell.x + 1, hoverCell.y + 1, LevelBoardUtil.GetCell(lv, hoverCell.x, hoverCell.y), activeBrush)
                : string.Format("Màn #{0}: {1} ({2}×{3})  •  Chuột phải lên ô bất kỳ để tẩy nhanh về '.'", lv.id, lv.name, W, H);
            GUI.Label(new Rect(padArea.x + 8f, padArea.yMax - 18f, padArea.width - 16f, 16f), hoverInfo, idxStyle);

            // Xử lý sự kiện chuột vẽ bàn cờ
            HandleBoardMouseEvents(ev, lv, boardRect);
        }

        int GetPreviewElementTypeIndex(LevelData lv, int seq)
        {
            if (lv.elementTypes != null && lv.elementTypes.Length > 0)
            {
                string tName = lv.elementTypes[seq % lv.elementTypes.Length];
                for (int i = 0; i < Calc.ElementNames.Length; i++)
                    if (string.Equals(Calc.ElementNames[i], tName, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return seq % 6;
        }

        void DrawCellGameSpriteMode(Rect r, LevelData lv, int x, int y, char ch, bool isBottomPortal, int elemTypeIdx)
        {
            if (ch == '#')
            {
                DrawSolidRect(r, new Color(0.04f, 0.03f, 0.07f, 0.95f));
                DrawRectBorder(r, new Color(0.20f, 0.18f, 0.28f, 0.45f), 1f);
                if (showCornerBadgeInSpriteMode)
                    GUI.Label(r, "#", new GUIStyle(styleCellSub) { alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.45f, 0.42f, 0.58f, 0.6f) } });
                return;
            }

            // Nền gạch bàn cờ giống hệt BoardView
            Sprite tileSp = ProceduralSprites.Tile((x + y) % 2 == 0);
            if (tileSp != null && tileSp.texture != null)
                GUI.DrawTexture(r, tileSp.texture, ScaleMode.StretchToFill, true);
            else
                DrawSolidRect(r, ((x + y) % 2 == 0) ? new Color(0.15f, 0.13f, 0.23f) : new Color(0.11f, 0.10f, 0.18f));

            // Vòng sáng Mạch Ma Lực (Leyline)
            if (ch == 'L')
            {
                Rect leyR = InsetRect(r, r.width * 0.04f);
                if (ProceduralSprites.Leyline != null && ProceduralSprites.Leyline.texture != null)
                    GUI.DrawTexture(leyR, ProceduralSprites.Leyline.texture, ScaleMode.ScaleToFit, true);
            }

            int sampleGemCol = (x * 3 + y * 5 + lv.id) % Mathf.Max(3, lv.colors);
            Rect pieceR = InsetRect(r, r.width * 0.08f);

            switch (ch)
            {
                case '.':
                case 'L':
                {
                    Sprite gem = ProceduralSprites.Gem(sampleGemCol);
                    if (gem != null && gem.texture != null)
                    {
                        Color prev = GUI.color;
                        GUI.color = new Color(1f, 1f, 1f, ch == 'L' ? 0.55f : 0.34f);
                        GUI.DrawTexture(pieceR, gem.texture, ScaleMode.ScaleToFit, true);
                        GUI.color = prev;
                    }
                    break;
                }
                case 'I':
                {
                    if (ProceduralSprites.Ice != null && ProceduralSprites.Ice.texture != null)
                        GUI.DrawTexture(InsetRect(r, r.width * 0.04f), ProceduralSprites.Ice.texture, ScaleMode.ScaleToFit, true);
                    break;
                }
                case 'R':
                {
                    Sprite rock = ProceduralSprites.Rock(2);
                    if (rock != null && rock.texture != null)
                        GUI.DrawTexture(InsetRect(r, r.width * 0.04f), rock.texture, ScaleMode.ScaleToFit, true);
                    break;
                }
                case 'C':
                {
                    Sprite gem = ProceduralSprites.Gem(sampleGemCol);
                    if (gem != null && gem.texture != null)
                        GUI.DrawTexture(pieceR, gem.texture, ScaleMode.ScaleToFit, true);
                    if (ProceduralSprites.Chain != null && ProceduralSprites.Chain.texture != null)
                        GUI.DrawTexture(InsetRect(r, r.width * 0.03f), ProceduralSprites.Chain.texture, ScaleMode.ScaleToFit, true);
                    break;
                }
                case 'B':
                {
                    Sprite gem = ProceduralSprites.Gem(sampleGemCol);
                    if (gem != null && gem.texture != null)
                        GUI.DrawTexture(pieceR, gem.texture, ScaleMode.ScaleToFit, true);
                    Rect badgeR = new Rect(r.xMax - r.width * 0.48f, r.y + 2f, r.width * 0.45f, r.height * 0.45f);
                    if (ProceduralSprites.BombBadge != null && ProceduralSprites.BombBadge.texture != null)
                        GUI.DrawTexture(badgeR, ProceduralSprites.BombBadge.texture, ScaleMode.ScaleToFit, true);
                    GUIStyle timerSt = new GUIStyle(EditorStyles.boldLabel)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        fontSize = Mathf.Clamp(Mathf.RoundToInt(r.width * 0.22f), 9, 13),
                        normal = { textColor = Color.white }
                    };
                    GUI.Label(badgeR, Mathf.Max(2, lv.bombTimer).ToString(), timerSt);
                    break;
                }
                case 'E':
                {
                    Sprite el = ProceduralSprites.Element(elemTypeIdx);
                    if (el != null && el.texture != null)
                        GUI.DrawTexture(InsetRect(r, r.width * 0.04f), el.texture, ScaleMode.ScaleToFit, true);
                    break;
                }
            }

            // Cổng thu thập Nguyên Tố ở đáy cột (giống hệt BoardView trong game)
            if (isBottomPortal && ProceduralSprites.Portal != null && ProceduralSprites.Portal.texture != null)
            {
                float ph = Mathf.Max(8f, r.height * 0.26f);
                Rect portalR = new Rect(r.x + r.width * 0.12f, r.yMax - ph * 0.65f, r.width * 0.76f, ph);
                GUI.DrawTexture(portalR, ProceduralSprites.Portal.texture, ScaleMode.ScaleToFit, true);
            }

            if (showCornerBadgeInSpriteMode && ch != '.')
            {
                Rect tagR = new Rect(r.x + 2f, r.y + 2f, 16f, 15f);
                DrawSolidRect(tagR, new Color(0.05f, 0.04f, 0.09f, 0.78f));
                GUIStyle tagSt = new GUIStyle(EditorStyles.miniBoldLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 10,
                    normal = { textColor = ColGold }
                };
                GUI.Label(tagR, ch.ToString(), tagSt);
            }
        }

        void DrawCellBlueprintMode(Rect r, LevelData lv, int x, int y, char ch, bool isBottomPortal)
        {
            Color bg;
            Color border;
            string mainSym;
            string subInfo = "";
            Color textCol = Color.white;

            switch (ch)
            {
                case '#':
                    bg = new Color(0.05f, 0.04f, 0.08f, 1f);
                    border = new Color(0.22f, 0.20f, 0.30f, 0.6f);
                    mainSym = "#";
                    textCol = new Color(0.42f, 0.40f, 0.52f);
                    break;
                case 'I':
                    bg = new Color(0.14f, 0.48f, 0.72f, 1f);
                    border = new Color(0.45f, 0.85f, 1.00f, 1f);
                    mainSym = "I";
                    subInfo = "1HP";
                    break;
                case 'R':
                    bg = new Color(0.36f, 0.33f, 0.42f, 1f);
                    border = new Color(0.72f, 0.70f, 0.80f, 1f);
                    mainSym = "R";
                    subInfo = "2HP";
                    break;
                case 'C':
                    bg = new Color(0.38f, 0.25f, 0.58f, 1f);
                    border = new Color(0.82f, 0.68f, 0.98f, 1f);
                    mainSym = "C";
                    subInfo = "Xích";
                    break;
                case 'B':
                    bg = new Color(0.64f, 0.16f, 0.20f, 1f);
                    border = new Color(1.00f, 0.46f, 0.46f, 1f);
                    mainSym = "B";
                    subInfo = "⏱" + Mathf.Max(2, lv.bombTimer);
                    break;
                case 'E':
                    bg = new Color(0.62f, 0.46f, 0.08f, 1f);
                    border = ColGold;
                    mainSym = "E";
                    subInfo = "▼Đáy";
                    textCol = new Color(1f, 0.96f, 0.78f);
                    break;
                case 'L':
                    bg = new Color(0.34f, 0.26f, 0.10f, 1f);
                    border = ColGold;
                    mainSym = "L";
                    subInfo = "Mạch";
                    textCol = ColGold;
                    break;
                default:
                    bg = ((x + y) % 2 == 0) ? new Color(0.18f, 0.16f, 0.27f, 1f) : new Color(0.14f, 0.13f, 0.22f, 1f);
                    border = new Color(0.28f, 0.25f, 0.40f, 0.8f);
                    mainSym = "·";
                    textCol = new Color(0.55f, 0.53f, 0.68f);
                    break;
            }

            DrawSolidRect(r, bg);
            DrawRectBorder(r, border, (ch == 'L' || ch == 'E') ? 2f : 1f);

            styleCellSymbol.fontSize = Mathf.Clamp(Mathf.RoundToInt(r.width * 0.36f), 12, 20);
            styleCellSymbol.normal.textColor = textCol;
            GUI.Label(r, mainSym, styleCellSymbol);

            if (!string.IsNullOrEmpty(subInfo) && r.width >= 36f)
                GUI.Label(r, subInfo, styleCellSub);

            if (isBottomPortal)
            {
                DrawSolidRect(new Rect(r.x + 4f, r.yMax - 3f, r.width - 8f, 3f), ColCyan);
            }
        }

        void HandleBoardMouseEvents(Event ev, LevelData lv, Rect boardRect)
        {
            if (ev.type == EventType.MouseDown && hoverCell.x >= 0 && (ev.button == 0 || ev.button == 1))
            {
                GUI.FocusControl(null);
                isDraggingBoard = true;
                dragButton = ev.button;
                char paintChar = (ev.button == 1) ? '.' : activeBrush;

                if (paintTool == PaintToolMode.Bucket && ev.button == 0)
                {
                    RecordUndo("Đổ tràn bàn cờ");
                    if (LevelBoardUtil.FloodFill(lv, hoverCell.x, hoverCell.y, paintChar))
                        MarkModified(true);
                    isDraggingBoard = false;
                }
                else if (paintTool == PaintToolMode.Rect && ev.button == 0)
                {
                    rectDragStart = hoverCell;
                }
                else
                {
                    RecordUndo("Vẽ ô bàn cờ");
                    if (LevelBoardUtil.PaintWithSymmetry(lv, hoverCell.x, hoverCell.y, paintChar, symmetry))
                        MarkModified(true);
                }
                ev.Use();
            }
            else if (ev.type == EventType.MouseDrag && isDraggingBoard)
            {
                if (hoverCell.x >= 0 && (paintTool == PaintToolMode.Brush || dragButton == 1))
                {
                    char paintChar = (dragButton == 1) ? '.' : activeBrush;
                    if (LevelBoardUtil.PaintWithSymmetry(lv, hoverCell.x, hoverCell.y, paintChar, symmetry))
                        MarkModified(true);
                }
                Repaint();
                ev.Use();
            }
            else if (ev.type == EventType.MouseUp && isDraggingBoard)
            {
                if (paintTool == PaintToolMode.Rect && dragButton == 0 && rectDragStart.x >= 0 && hoverCell.x >= 0)
                {
                    RecordUndo("Vẽ khung chữ nhật");
                    if (LevelBoardUtil.PaintRectWithSymmetry(lv, rectDragStart.x, rectDragStart.y, hoverCell.x, hoverCell.y, activeBrush, symmetry))
                        MarkModified(true);
                }
                isDraggingBoard = false;
                rectDragStart = new Vector2Int(-1, -1);
                ev.Use();
            }
            else if (ev.type == EventType.MouseMove && boardRect.Contains(ev.mousePosition))
            {
                Repaint();
            }
        }

        void DrawBoardBottomQuickBar(LevelData lv)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(8f);

            if (StyledMiniButton("🧹 Xóa sạch", new Color(0.32f, 0.20f, 0.26f), 76f, "Đưa toàn bộ bàn cờ về ô ngọc thường '.'"))
            {
                RecordUndo("Xóa sạch bàn cờ");
                LevelBoardUtil.ClearBoard(lv, '.');
                MarkModified(true);
            }
            if (StyledMiniButton("↔ Lật ngang", ColCardBg, 78f))
            {
                RecordUndo("Lật ngang bàn cờ");
                LevelBoardUtil.FlipHorizontal(lv);
                MarkModified(true);
            }
            if (StyledMiniButton("↕ Lật dọc", ColCardBg, 70f))
            {
                RecordUndo("Lật dọc bàn cờ");
                LevelBoardUtil.FlipVertical(lv);
                MarkModified(true);
            }

            GUILayout.FlexibleSpace();

            // Rải ngẫu nhiên vật cản theo %
            GUILayout.Label("🎲 Rải nhanh:", EditorStyles.miniLabel, GUILayout.Width(72f));
            string[] scatterNames = { "# Ô Lỗ", "I Băng", "R Đá", "C Xích", "B Bom", "E Nguyên Tố", "L Mạch" };
            char[] scatterChars   = { '#',      'I',      'R',    'C',      'B',     'E',           'L' };
            scatterBrushIdx = Mathf.Clamp(scatterBrushIdx, 0, scatterNames.Length - 1);
            scatterBrushIdx = EditorGUILayout.Popup(scatterBrushIdx, scatterNames, GUILayout.Width(86f));
            scatterPercent = EditorGUILayout.IntSlider(scatterPercent, 5, 50, GUILayout.Width(115f));
            GUILayout.Label("%", EditorStyles.miniLabel, GUILayout.Width(14f));
            if (StyledMiniButton("Rải!", ColViolet, 42f, "Rải ngẫu nhiên loại ô đã chọn lên các ô trống '.' (tôn trọng chế độ Đối xứng đang bật)"))
            {
                RecordUndo("Rải ngẫu nhiên " + scatterNames[scatterBrushIdx]);
                int added = LevelBoardUtil.ScatterRandom(lv, scatterChars[scatterBrushIdx], scatterPercent, symmetry);
                MarkModified(true);
                SetStatus(string.Format("🎲 Đã rải thêm {0} ô '{1}' lên bàn cờ.", added, scatterChars[scatterBrushIdx]));
            }

            GUILayout.Space(8f);
            EditorGUILayout.EndHorizontal();
        }

        // ====================================================================
        // CỘT PHẢI: 4 TAB (THÔNG SỐ / API & SAWTOOTH / BOT SIM / KIỂM TRA)
        // ====================================================================
        void DrawRightInspectorPanel(float panelHeight)
        {
            Rect colRect = EditorGUILayout.BeginVertical(GUILayout.Width(356f), GUILayout.Height(panelHeight));
            DrawSolidRect(colRect, ColPanelBg);

            LevelData lv = CurrentLevel;
            if (lv == null)
            {
                EditorGUILayout.EndVertical();
                return;
            }

            GUILayout.Space(6f);

            // 4 Tab chuyển đổi
            int errCnt = cachedCurrentIssues != null ? cachedCurrentIssues.Count : 0;
            string checkTabTitle = errCnt > 0 ? string.Format("⚠ Kiểm tra ({0})", errCnt) : "✔ Kiểm tra";

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(6f);
            if (StyledTabButton("⚙ Thông số", rightTab == 0, 82f)) rightTab = 0;
            if (StyledTabButton("📐 Độ khó API", rightTab == 1, 88f)) rightTab = 1;
            if (StyledTabButton("🤖 Bot Sim", rightTab == 2, 80f)) rightTab = 2;
            Color chkCol = errCnt > 0 ? new Color(0.62f, 0.36f, 0.12f) : ColCardBg;
            if (StyledTabButton(checkTabTitle, rightTab == 3, 92f, chkCol)) rightTab = 3;
            GUILayout.Space(6f);
            EditorGUILayout.EndHorizontal();

            // Tóm tắt nhanh API luôn hiển thị đầu cột phải
            DrawCompactApiHeaderCard(lv);

            rightScroll = EditorGUILayout.BeginScrollView(rightScroll);
            switch (rightTab)
            {
                case 0: DrawTabParameters(lv); break;
                case 1: DrawTabApiAndSawtooth(lv); break;
                case 2: DrawTabBotSimulation(lv); break;
                case 3: DrawTabValidation(lv); break;
            }
            GUILayout.Space(10f);
            EditorGUILayout.EndScrollView();

            EditorGUILayout.EndVertical();
        }

        void DrawCompactApiHeaderCard(LevelData lv)
        {
            ApiResult api = Calc.Api(lv);
            Color dCol = GetDifficultyColor(api.api);

            Rect card = GUILayoutUtility.GetRect(336f, 44f, GUILayout.ExpandWidth(true));
            card.xMin += 6f; card.xMax -= 6f; card.yMin += 3f; card.yMax -= 2f;
            DrawSolidRect(card, ColCardBg);
            DrawSolidRect(new Rect(card.x, card.y, 5f, card.height), dCol);

            GUIStyle bigApi = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 14,
                normal = { textColor = dCol }
            };
            GUI.Label(new Rect(card.x + 12f, card.y + 3f, 200f, 18f),
                string.Format("API: {0:0.1}  [{1}]", api.api, api.difficultyClass), bigApi);

            string targetStr = lv.targetAPI > 0
                ? string.Format("Target: {0:0.1}  |  HP cản: {1}  |  Bom: {2}", lv.targetAPI, api.obstacleHp, api.bombs)
                : string.Format("Chưa đặt Target API  |  HP cản: {0}  |  Bom: {1}", api.obstacleHp, api.bombs);
            GUI.Label(new Rect(card.x + 12f, card.y + 21f, 235f, 16f), targetStr, styleMiniLabel);

            if (lv.targetAPI > 1f)
            {
                int solved = Calc.SolveMoves(lv, lv.targetAPI);
                Rect btnR = new Rect(card.xMax - 92f, card.y + 8f, 86f, 24f);
                DrawSolidRect(btnR, solved == lv.moves ? new Color(0.20f, 0.35f, 0.26f) : ColViolet);
                if (GUI.Button(btnR, new GUIContent(string.Format("Giải → {0}M", solved), "Tự động đặt số lượt đi (Moves) khớp với Target API"), styleBadge))
                {
                    RecordUndo("Giải Moves theo Target API");
                    lv.moves = solved;
                    MarkModified(true);
                    SetStatus(string.Format("🧮 Đã đặt Moves = {0} cho khớp Target API {1:0.1}", solved, lv.targetAPI));
                }
            }
        }

        // --------------------------------------------------------------------
        // TAB 1: THÔNG SỐ LEVEL ĐẦY ĐỦ
        // --------------------------------------------------------------------
        void DrawTabParameters(LevelData lv)
        {
            if (showLayoutTextModal)
            {
                BeginSectionCard("📋 Sửa trực tiếp Layout dạng Văn bản");
                EditorGUILayout.LabelField("Mỗi dòng là 1 hàng bàn cờ (ký tự hợp lệ: . # I R C B E L):", styleMiniLabel);
                layoutTextBuffer = EditorGUILayout.TextArea(layoutTextBuffer, GUILayout.Height(125f));
                EditorGUILayout.BeginHorizontal();
                if (StyledMiniButton("✔ Áp dụng vào bàn cờ", ColEmerald, 145f))
                {
                    RecordUndo("Dán Layout từ văn bản");
                    if (LevelBoardUtil.ApplyTextToLayout(lv, layoutTextBuffer))
                    {
                        MarkModified(true);
                        showLayoutTextModal = false;
                        SetStatus("✔ Đã cập nhật bàn cờ từ văn bản.");
                    }
                }
                if (StyledMiniButton("Đóng", ColCardBg, 70f)) showLayoutTextModal = false;
                EditorGUILayout.EndHorizontal();
                EndSectionCard();
            }

            // 1. Thông tin cơ bản
            BeginSectionCard("1. Thông tin cơ bản");
            EditorGUI.BeginChangeCheck();
            string nextName = EditorGUILayout.TextField("Tên màn chơi", lv.name);
            int nextMoves = EditorGUILayout.IntSlider("Số lượt đi (Moves)", lv.moves, 5, 60);
            int nextColors = EditorGUILayout.IntSlider("Số màu ngọc (3–6)", lv.colors, 3, 6);
            float nextTargetApi = EditorGUILayout.FloatField("Target API (Độ khó đích)", lv.targetAPI);
            int nextPlayTime = EditorGUILayout.IntSlider("Thời gian dự kiến (giây)", lv.playTimeSec, 30, 300);
            bool nextBoss = EditorGUILayout.Toggle("👑 Đánh dấu Màn Boss", lv.isBoss);
            if (EditorGUI.EndChangeCheck())
            {
                RecordUndo("Sửa thông số cơ bản");
                lv.name = nextName;
                lv.moves = nextMoves;
                lv.colors = nextColors;
                lv.targetAPI = Mathf.Max(0f, nextTargetApi);
                lv.playTimeSec = nextPlayTime;
                lv.isBoss = nextBoss;
                MarkModified(true);
            }
            EndSectionCard();

            // 2. Nguyên Tố mục tiêu (Elements)
            BeginSectionCard("2. Nguyên Tố mục tiêu (Elements)");
            EditorGUI.BeginChangeCheck();
            int nextTargetEl = EditorGUILayout.IntSlider("Số Nguyên Tố cần thu", lv.targetElements, 1, 20);
            int nextElEvery = EditorGUILayout.IntSlider(new GUIContent("Rơi thêm mỗi N lượt", "0 = không sinh thêm (chỉ thu thập số 'E' đặt sẵn trên bàn)"), lv.elementSpawnEvery, 0, 10);
            if (EditorGUI.EndChangeCheck())
            {
                RecordUndo("Sửa cấu hình Nguyên Tố");
                lv.targetElements = nextTargetEl;
                lv.elementSpawnEvery = nextElEvery;
                MarkModified(true);
            }

            EditorGUILayout.LabelField("Hệ Nguyên Tố xuất hiện trong màn:", styleMiniLabel);
            HashSet<string> activeTypes = new HashSet<string>(lv.elementTypes ?? new string[0], StringComparer.OrdinalIgnoreCase);
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < Calc.ElementNames.Length; i++)
            {
                if (i == 3)
                {
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.BeginHorizontal();
                }
                string eng = Calc.ElementNames[i];
                string vi = Calc.ElementViNames[i];
                bool has = activeTypes.Contains(eng);
                Color chipCol = has ? ProceduralSprites.GemColors[i] * 0.75f : new Color(0.18f, 0.17f, 0.25f);
                chipCol.a = 1f;
                if (StyledMiniButton((has ? "✓ " : "") + vi, chipCol, 102f))
                {
                    RecordUndo("Đổi hệ Nguyên Tố");
                    if (has && activeTypes.Count > 1) activeTypes.Remove(eng);
                    else activeTypes.Add(eng);

                    List<string> ordered = new List<string>();
                    foreach (string n in Calc.ElementNames)
                        if (activeTypes.Contains(n)) ordered.Add(n);
                    lv.elementTypes = ordered.ToArray();
                    MarkModified(true);
                }
            }
            EditorGUILayout.EndHorizontal();
            EndSectionCard();

            // 3. Bom Hẹn Giờ & Lò Luyện Giả Kim
            BeginSectionCard("3. Bom Hẹn Giờ & Lò Luyện Giả Kim");
            EditorGUI.BeginChangeCheck();
            int nextBombTimer = EditorGUILayout.IntSlider("Đếm ngược Bom (lượt)", Mathf.Max(2, lv.bombTimer), 3, 25);
            int nextBombEvery = EditorGUILayout.IntSlider("Sinh Bom mỗi N lượt", lv.bombSpawnEvery, 0, 15);
            int nextBombMax = EditorGUILayout.IntSlider("Tối đa Bom sinh thêm", lv.bombSpawnMax, 0, 10);
            int nextCauldron = EditorGUILayout.IntSlider(new GUIContent("Ngưỡng Lò Luyện", "0 = Tắt; 28–32 = Khi phá đủ ngọc sẽ phóng Tia Xúc Tác & cộng +2 lượt Bom"), lv.cauldronCharge, 0, 60);
            if (EditorGUI.EndChangeCheck())
            {
                RecordUndo("Sửa Bom & Lò Luyện");
                lv.bombTimer = nextBombTimer;
                lv.bombSpawnEvery = nextBombEvery;
                lv.bombSpawnMax = nextBombMax;
                lv.cauldronCharge = nextCauldron;
                MarkModified(true);
            }
            EditorGUILayout.BeginHorizontal();
            if (StyledMiniButton("Tắt Lò Luyện (0)", ColCardBg, 110f)) { RecordUndo("Tắt Lò Luyện"); lv.cauldronCharge = 0; MarkModified(true); }
            if (StyledMiniButton("Chuẩn Giả Kim (30)", ColCardBg, 125f)) { RecordUndo("Bật Lò Luyện 30"); lv.cauldronCharge = 30; MarkModified(true); }
            EditorGUILayout.EndHorizontal();
            EndSectionCard();

            // 4. Booster miễn phí cấp đầu màn
            BeginSectionCard("4. Booster miễn phí đầu màn");
            EditorGUI.BeginChangeCheck();
            int nextHammer = EditorGUILayout.IntSlider("🔨 Búa Giả Kim", lv.hammer, 0, 5);
            int nextSwap = EditorGUILayout.IntSlider("🔄 Thuốc Tráo Đổi", lv.swap, 0, 5);
            int nextTrans = EditorGUILayout.IntSlider("⚗ Bình Chuyển Hóa", lv.transmute, 0, 5);
            if (EditorGUI.EndChangeCheck())
            {
                RecordUndo("Sửa số lượng Booster");
                lv.hammer = nextHammer;
                lv.swap = nextSwap;
                lv.transmute = nextTrans;
                MarkModified(true);
            }
            EndSectionCard();

            // 5. Kỹ năng Boss quấy rối
            BeginSectionCard("5. Cơ chế Boss quấy rối định kỳ");
            string[] hzValues = { "", "ice", "rock", "chain" };
            string[] hzLabels = { "Không (Tắt)", "Đóng Băng ('ice')", "Hóa Đá ('rock')", "Trói Xích ('chain')" };
            int curHzIdx = 0;
            for (int i = 1; i < hzValues.Length; i++)
                if (string.Equals(lv.bossHazard, hzValues[i], StringComparison.OrdinalIgnoreCase)) curHzIdx = i;

            EditorGUI.BeginChangeCheck();
            int nextHzIdx = EditorGUILayout.Popup("Kỹ năng quấy rối", curHzIdx, hzLabels);
            int nextBossEvery = EditorGUILayout.IntSlider("Quấy rối mỗi N lượt", lv.bossEvery, 0, 12);
            int nextBossMax = EditorGUILayout.IntSlider("Số lần tối đa", lv.bossMax, 0, 15);
            if (EditorGUI.EndChangeCheck())
            {
                RecordUndo("Sửa kỹ năng Boss");
                lv.bossHazard = hzValues[nextHzIdx];
                if (nextHzIdx > 0 && nextBossEvery == 0) nextBossEvery = 3;
                if (nextHzIdx > 0 && nextBossMax == 0) nextBossMax = 5;
                lv.bossEvery = nextBossEvery;
                lv.bossMax = nextBossMax;
                if (nextHzIdx > 0) lv.isBoss = true;
                MarkModified(true);
            }
            EndSectionCard();

            // 6. Câu hướng dẫn & ghi chú thiết kế
            BeginSectionCard("6. Lời dẫn Intro & Hướng dẫn cơ chế");
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Câu mục tiêu (Intro):", styleMiniLabel);
            if (StyledMiniButton("✨ Tự điền chuẩn", ColViolet, 108f))
            {
                RecordUndo("Tự tạo câu Intro");
                lv.intro = string.Format("Thu thập {0} Nguyên Tố trong {1} lượt!", lv.targetElements, lv.moves);
                MarkModified(false);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUI.BeginChangeCheck();
            string nextIntro = EditorGUILayout.TextField(lv.intro ?? "");
            EditorGUILayout.LabelField("Cơ chế mới (Hiện popup hướng dẫn đầu màn nếu có):", styleMiniLabel);
            string nextMech = EditorGUILayout.TextArea(lv.newMechanic ?? "", GUILayout.Height(38f));
            EditorGUILayout.LabelField("Ghi chú thiết kế (Notes / Mô tả Boss):", styleMiniLabel);
            string nextNotes = EditorGUILayout.TextArea(lv.notes ?? "", GUILayout.Height(38f));
            if (EditorGUI.EndChangeCheck())
            {
                RecordUndo("Sửa văn bản mô tả");
                lv.intro = nextIntro;
                lv.newMechanic = nextMech;
                lv.notes = nextNotes;
                MarkModified(false);
            }
            EndSectionCard();
        }

        // --------------------------------------------------------------------
        // TAB 2: PHÂN TÍCH CÔNG THỨC API & ĐƯỜNG CONG RĂNG CƯA SAWTOOTH
        // --------------------------------------------------------------------
        void DrawTabApiAndSawtooth(LevelData lv)
        {
            ApiResult r = Calc.Api(lv);

            BeginSectionCard("📐 Chi tiết chỉ số Alchemy Pressure Index (API)");
            EditorGUILayout.LabelField(string.Format(
                "• Không gian màu (C²): {0}² = {1}\n" +
                "• Áp lực mục tiêu (T_val = 3×E): 3 × {2} = {3}\n" +
                "• Điểm cản trở (HP = I + 2R + C): {4} + 2×{5} + {6} = {7}\n" +
                "• Hệ số cản (O_factor = 1 + HP/{8}): {9:0.000}\n" +
                "• Hệ số Bom (L_factor = 1 + 0.5×{10}): {11:0.00}\n" +
                "• Số lượt đi (Moves): {12}\n" +
                "➜ API = (({1} + {3}) × {9:0.00} × {11:0.00} / {12}) × 12 = {13:0.2}",
                r.colors, r.colors * r.colors,
                r.elements, r.tVal,
                r.ice, r.rock, r.chain, r.obstacleHp,
                r.boardSize, r.oFactor,
                r.bombs, r.lFactor,
                r.moves, r.api), styleMiniLabel);

            GUILayout.Space(4f);
            EditorGUI.BeginChangeCheck();
            float tApi = EditorGUILayout.Slider("Target API màn này", lv.targetAPI, 10f, 120f);
            if (EditorGUI.EndChangeCheck())
            {
                RecordUndo("Đổi Target API");
                lv.targetAPI = tApi;
                MarkModified(false);
            }

            int solvedMoves = Calc.SolveMoves(lv, Mathf.Max(10f, lv.targetAPI));
            if (StyledButton(string.Format("🧮 Giải số Moves cho Màn #{0} → {1} lượt", lv.id, solvedMoves), ColViolet, 310f, 26f))
            {
                RecordUndo("Giải Moves màn " + lv.id);
                lv.moves = solvedMoves;
                MarkModified(true);
                SetStatus(string.Format("🧮 Đã giải Moves = {0} lượt (API mới: {1:0.1})", lv.moves, Calc.Api(lv).api));
            }
            EndSectionCard();

            BeginSectionCard("📈 Cân bằng toàn bộ theo Đường cong Răng cưa (Sawtooth)");
            EditorGUILayout.LabelField("Thiết lập nhịp tăng độ khó và hạ nhiệt sau mỗi màn Boss (10 màn / Phase):", styleMiniLabel);

            for (int i = 0; i < sawtoothPhases.Length; i++)
            {
                PhaseApiCurve p = sawtoothPhases[i];
                GUILayout.Space(3f);
                EditorGUILayout.LabelField(p.label, EditorStyles.miniBoldLabel);
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Đầu:", EditorStyles.miniLabel, GUILayout.Width(28f));
                p.startApi = EditorGUILayout.FloatField(p.startApi, GUILayout.Width(44f));
                GUILayout.Label("Màn 9:", EditorStyles.miniLabel, GUILayout.Width(40f));
                p.preBossApi = EditorGUILayout.FloatField(p.preBossApi, GUILayout.Width(44f));
                GUILayout.Label("👑Boss:", EditorStyles.miniLabel, GUILayout.Width(48f));
                p.bossApi = EditorGUILayout.FloatField(p.bossApi, GUILayout.Width(44f));
                EditorGUILayout.EndHorizontal();
            }

            GUILayout.Space(4f);
            sawtoothMarkBoss = EditorGUILayout.ToggleLeft("Tự đánh dấu Màn 10, 20, 30, 40, 50 là Màn Boss (👑)", sawtoothMarkBoss);

            GUILayout.Space(4f);
            if (StyledButton("1. Chỉ gán Target API cho tất cả Level", new Color(0.24f, 0.36f, 0.62f), 310f, 26f))
            {
                RecordUndo("Áp dụng Sawtooth Target API");
                SawtoothBalancer.ApplyCurve(levels, sawtoothPhases, false, sawtoothMarkBoss);
                MarkModified(false);
                SetStatus("📐 Đã áp dụng đường cong Target API Sawtooth cho " + levels.Count + " level.");
            }
            GUILayout.Space(3f);
            if (StyledButton("2. Gán Target API & Giải Moves cho TẤT CẢ Level", ColEmerald, 310f, 28f))
            {
                RecordUndo("Cân bằng Sawtooth & Giải Moves toàn bộ");
                SawtoothBalancer.ApplyCurve(levels, sawtoothPhases, true, sawtoothMarkBoss);
                MarkModified(true);
                SetStatus("🧮 Đã cân bằng Target API và giải số Moves cho toàn bộ " + levels.Count + " level!");
            }
            GUILayout.Space(3f);
            if (StyledButton("🧮 Chỉ Giải Moves theo Target API sẵn có (Tất cả)", ColCardBg, 310f, 24f))
            {
                RecordUndo("Giải Moves toàn bộ theo Target API sẵn có");
                int cnt = 0;
                foreach (LevelData item in levels)
                {
                    if (item.targetAPI > 1f) { item.moves = Calc.SolveMoves(item, item.targetAPI); cnt++; }
                }
                MarkModified(true);
                SetStatus(string.Format("🧮 Đã giải lại Moves cho {0} level có Target API.", cnt));
            }
            EndSectionCard();
        }

        // --------------------------------------------------------------------
        // TAB 3: CHẠY AI BOT MÔ PHỎNG ĐA LUỒNG (Bot.cs)
        // --------------------------------------------------------------------
        void DrawTabBotSimulation(LevelData lv)
        {
            BeginSectionCard("🤖 Mô phỏng Tỉ lệ thắng Thực nghiệm (Bot.cs)");
            EditorGUILayout.LabelField(
                "Chạy ngầm đa luồng 3 hồ sơ người chơi thật trên MatchEngine:\n" +
                "• Random (ε=1.0): Đổi ngọc ngẫu nhiên\n" +
                "• Casual (ε=0.25): Người chơi phổ thông (biết dùng Booster cứu nguy)\n" +
                "• Smart (ε=0.0): Cao thủ tối ưu điểm & phá cản", styleMiniLabel);

            GUILayout.Space(6f);

            if (botRunner.IsRunning)
            {
                Rect progR = GUILayoutUtility.GetRect(300f, 22f, GUILayout.ExpandWidth(true));
                EditorGUI.ProgressBar(progR, botRunner.Progress, botRunner.StatusText);
                GUILayout.Space(4f);
                if (StyledButton("⏹ Dừng mô phỏng", ColCrimson, 310f, 26f))
                {
                    botRunner.Cancel();
                    SetStatus("⏹ Đã dừng Bot mô phỏng.");
                }
                Repaint();
            }
            else
            {
                simRunsSingle = EditorGUILayout.IntSlider("Số ván thử (1 màn)", simRunsSingle, 50, 1000);
                if (StyledButton(string.Format("▶ Chạy Bot cho Màn #{0} ({1} ván × 3 Bot)", lv.id, simRunsSingle), ColEmerald, 310f, 28f))
                {
                    RunBotForLevels(new List<LevelData> { lv }, simRunsSingle);
                }

                GUILayout.Space(6f);
                simRunsAll = EditorGUILayout.IntSlider("Số ván thử (Toàn bộ)", simRunsAll, 30, 500);
                if (StyledButton(string.Format("⚡ Chạy Bot cho TẤT CẢ {0} Màn ({1} ván × 3)", levels.Count, simRunsAll), ColViolet, 310f, 28f))
                {
                    RunBotForLevels(levels, simRunsAll);
                }
            }
            EndSectionCard();

            // Hiển thị kết quả mô phỏng của màn đang chọn
            BeginSectionCard(string.Format("📊 Kết quả thực nghiệm — Màn #{0}", lv.id));
            if (simRecords.TryGetValue(lv.id, out LevelSimRecord rec))
            {
                DrawWinRateBar("Random (Ngẫu nhiên)", rec.winRandom, new Color(0.55f, 0.58f, 0.72f));
                DrawWinRateBar("Casual (Phổ thông)",  rec.winCasual, ColCyan);
                DrawWinRateBar("Smart (Cao thủ)",     rec.winSmart,  ColEmerald);

                GUILayout.Space(4f);
                string extra = string.Format("• Dư trung bình khi thắng: {0:0.1} lượt", rec.avgMovesLeft);
                if (rec.runs > 0)
                {
                    int losses = rec.bombLossesCasual + rec.moveLossesCasual;
                    extra += string.Format("\n• Thua Casual ({0}/{1} ván): Hết lượt {2} | Nổ Bom {3}",
                        losses, rec.runs, rec.moveLossesCasual, rec.bombLossesCasual);
                }
                EditorGUILayout.LabelField(extra, styleMiniLabel);

                // Nhận xét cân bằng tự động + Nút tinh chỉnh nhanh Moves
                GUILayout.Space(4f);
                string advice = DiagnoseSimBalance(lv, rec, out Color adviceCol);
                GUIStyle advStyle = new GUIStyle(styleMiniLabel) { fontStyle = FontStyle.Bold, normal = { textColor = adviceCol } };
                EditorGUILayout.LabelField("💡 Đánh giá: " + advice, advStyle);

                GUILayout.Space(4f);
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Tinh chỉnh nhanh:", EditorStyles.miniLabel, GUILayout.Width(96f));
                if (StyledMiniButton("-2 Lượt", ColCardBg, 54f)) { RecordUndo("Giảm 2 Moves"); lv.moves = Mathf.Max(5, lv.moves - 2); MarkModified(true); }
                if (StyledMiniButton("-1 Lượt", ColCardBg, 54f)) { RecordUndo("Giảm 1 Move"); lv.moves = Mathf.Max(5, lv.moves - 1); MarkModified(true); }
                if (StyledMiniButton("+1 Lượt", ColCardBg, 54f)) { RecordUndo("Tăng 1 Move"); lv.moves++; MarkModified(true); }
                if (StyledMiniButton("+2 Lượt", ColCardBg, 54f)) { RecordUndo("Tăng 2 Moves"); lv.moves += 2; MarkModified(true); }
                EditorGUILayout.EndHorizontal();
            }
            else
            {
                EditorGUILayout.LabelField("Chưa có dữ liệu mô phỏng cho màn này. Bấm '▶ Chạy Bot' ở trên để đo tỉ lệ thắng thực tế ngay!", styleMiniLabel);
            }

            if (simRecords.Count > 0)
            {
                GUILayout.Space(6f);
                if (StyledMiniButton("💾 Lưu kết quả vào Tools/LevelDesigner/levels_sim.json", new Color(0.20f, 0.38f, 0.30f), 310f))
                {
                    string path = LevelFileManager.ToAbsolutePath(LevelFileManager.DefaultSimJsonRel);
                    if (LevelFileManager.SaveSimRecords(path, simRecords, out string msg))
                        SetStatus("💾 " + msg);
                }
            }
            EndSectionCard();
        }

        void RunBotForLevels(List<LevelData> targetList, int runs)
        {
            SetStatus("🤖 Đang chạy Bot mô phỏng đa luồng...");
            botRunner.StartSimulation(targetList, runs,
                rec => { simRecords[rec.id] = rec; },
                () =>
                {
                    SetStatus(string.Format("✓ Hoàn tất mô phỏng Bot ({0} màn × {1} ván)!", targetList.Count, runs));
                    Repaint();
                });
        }

        void DrawWinRateBar(string label, float rate01, Color barCol)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(label, EditorStyles.miniLabel, GUILayout.Width(122f));
            Rect r = GUILayoutUtility.GetRect(120f, 16f, GUILayout.ExpandWidth(true));
            DrawSolidRect(r, new Color(0.08f, 0.07f, 0.12f));
            DrawSolidRect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(rate01), r.height), barCol);
            DrawRectBorder(r, ColBorder, 1f);
            GUI.Label(r, string.Format("{0:0.0}%", rate01 * 100f), styleBadge);
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(2f);
        }

        static string DiagnoseSimBalance(LevelData lv, LevelSimRecord rec, out Color col)
        {
            if (rec.winSmart < 0.35f)
            {
                col = ColCrimson;
                return "Quá khắc nghiệt (Smart < 35%)! Nên tăng +2..4 lượt đi, thêm Mạch L hoặc cấp Booster.";
            }
            if (lv.isBoss)
            {
                if (rec.winCasual > 0.85f)
                {
                    col = ColAmber;
                    return "Màn Boss hơi dễ (Casual > 85%). Có thể giảm 2 lượt hoặc tăng nhẹ vật cản.";
                }
                if (rec.winCasual < 0.20f)
                {
                    col = ColAmber;
                    return "Màn Boss khá gắt với người chơi thường (Casual < 20%). Cân nhắc +1..2 lượt.";
                }
                col = ColEmerald;
                return "Độ khó Boss rất đẹp (đủ thử thách nhưng Smart Bot vẫn giải tốt)!";
            }
            if (lv.id <= 5 && rec.winCasual < 0.70f)
            {
                col = ColAmber;
                return "Màn đầu nhập môn nên để Casual thắng ≥ 75% cho mượt trải nghiệm.";
            }
            if (rec.winCasual > 0.96f && lv.id > 15)
            {
                col = ColCyan;
                return "Màn khá nhẹ tay (Casual > 96%), phù hợp làm màn xả hơi hoặc có thể giảm 1–2 lượt.";
            }
            col = ColEmerald;
            return "Tỉ lệ thắng cân bằng tốt theo chuẩn Match-3!";
        }

        // --------------------------------------------------------------------
        // TAB 4: KIỂM TRA LỖI LOGIC & SỬA NHANH 1-CLICK
        // --------------------------------------------------------------------
        void DrawTabValidation(LevelData lv)
        {
            BeginSectionCard(string.Format("🔎 Kiểm tra Màn #{0}: {1}", lv.id, lv.name));
            if (cachedCurrentIssues == null || cachedCurrentIssues.Count == 0)
            {
                GUIStyle okSt = new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = ColEmerald }, wordWrap = true };
                EditorGUILayout.LabelField("✓ Màn chơi hợp lệ 100%! Không phát hiện lỗi hay cảnh báo logic nào.", okSt);
            }
            else
            {
                for (int i = 0; i < cachedCurrentIssues.Count; i++)
                {
                    DrawIssueCard(cachedCurrentIssues[i], lv);
                }
            }
            EndSectionCard();

            BeginSectionCard("🛡 Quét lỗi toàn bộ gói Level (" + levels.Count + " màn)");
            if (StyledButton("🔍 Quét kiểm tra toàn bộ " + levels.Count + " màn ngay", ColViolet, 310f, 26f))
            {
                allPackIssues = new List<LevelIssue>();
                for (int i = 0; i < levels.Count; i++)
                {
                    List<LevelIssue> sub = LevelValidator.Validate(levels[i]);
                    allPackIssues.AddRange(sub);
                }
                SetStatus(string.Format("🔍 Đã quét {0} màn: tìm thấy {1} mục lưu ý.", levels.Count, allPackIssues.Count));
            }

            if (allPackIssues != null)
            {
                GUILayout.Space(4f);
                if (allPackIssues.Count == 0)
                {
                    EditorGUILayout.LabelField("🎉 Tuyệt vời! Cả " + levels.Count + " màn đều sạch lỗi!", new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = ColEmerald } });
                }
                else
                {
                    EditorGUILayout.LabelField(string.Format("Phát hiện {0} mục trên toàn bộ gói (bấm để nhảy tới màn đó):", allPackIssues.Count), styleMiniLabel);
                    int shown = Mathf.Min(allPackIssues.Count, 30);
                    for (int i = 0; i < shown; i++)
                    {
                        LevelIssue iss = allPackIssues[i];
                        string prefix = iss.severity == IssueSeverity.Error ? "✖ " : (iss.severity == IssueSeverity.Warning ? "⚠ " : "ℹ ");
                        if (GUILayout.Button(string.Format("{0}[Màn #{1}] {2}", prefix, iss.levelId, iss.message), EditorStyles.helpBox))
                        {
                            int idx = levels.FindIndex(x => x.id == iss.levelId);
                            if (idx >= 0)
                            {
                                SelectLevelIndex(idx);
                                if (iss.cellX >= 0)
                                {
                                    highlightCell = new Vector2Int(iss.cellX, iss.cellY);
                                    highlightUntil = EditorApplication.timeSinceStartup + 3.5;
                                }
                            }
                        }
                    }
                }
            }
            EndSectionCard();
        }

        void DrawIssueCard(LevelIssue iss, LevelData lv)
        {
            Color c = iss.severity == IssueSeverity.Error ? ColCrimson : (iss.severity == IssueSeverity.Warning ? ColAmber : ColCyan);
            string icon = iss.severity == IssueSeverity.Error ? "✖ LỖI: " : (iss.severity == IssueSeverity.Warning ? "⚠ CẢNH BÁO: " : "ℹ GỢI Ý: ");

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUIStyle msgSt = new GUIStyle(styleMiniLabel) { normal = { textColor = c }, fontStyle = FontStyle.Bold };
            EditorGUILayout.LabelField(icon + iss.message, msgSt);

            EditorGUILayout.BeginHorizontal();
            if (iss.cellX >= 0 && iss.cellY >= 0)
            {
                if (StyledMiniButton(string.Format("🎯 Nháy ô ({0},{1})", iss.cellX + 1, iss.cellY + 1), ColCardBg, 108f))
                {
                    highlightCell = new Vector2Int(iss.cellX, iss.cellY);
                    highlightUntil = EditorApplication.timeSinceStartup + 3.5;
                    Repaint();
                }
            }
            if (iss.applyFix != null && !string.IsNullOrEmpty(iss.fixLabel))
            {
                if (StyledMiniButton("🔧 " + iss.fixLabel, ColEmerald, 165f))
                {
                    RecordUndo("Sửa nhanh: " + iss.fixLabel);
                    iss.applyFix(lv);
                    MarkModified(true);
                    SetStatus("🔧 Đã sửa nhanh: " + iss.fixLabel);
                }
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            GUILayout.Space(2f);
        }

        // ====================================================================
        // NGĂN DƯỚI CÙNG: BIỂU ĐỒ ĐƯỜNG CONG ĐỘ KHÓ SAWTOOTH & WIN-RATE (50 MÀN)
        // ====================================================================
        void DrawBottomChartDrawer(float height)
        {
            Rect area = EditorGUILayout.BeginVertical(GUILayout.Height(height));
            DrawSolidRect(area, new Color(0.09f, 0.08f, 0.15f));
            DrawHorizontalLine(area.y, ColBorder);

            EditorGUILayout.BeginHorizontal(GUILayout.Height(22f));
            GUILayout.Space(8f);
            string toggleTxt = showBottomChart
                ? "▼ 📈 BIỂU ĐỒ ĐƯỜNG CONG ĐỘ KHÓ SAWTOOTH & TỈ LỆ THẮNG BOT (Click vào điểm bất kỳ để chọn nhanh Level)"
                : "▲ 📈 Mở biểu đồ Đường cong Độ khó Sawtooth & Win-Rate (" + levels.Count + " Level)";
            if (GUILayout.Button(toggleTxt, EditorStyles.miniBoldLabel))
            {
                showBottomChart = !showBottomChart;
                SavePrefs();
            }
            GUILayout.FlexibleSpace();
            if (showBottomChart)
            {
                DrawLegendDot(ColGold, "API Thực tế");
                DrawLegendDot(ColViolet, "Target API");
                if (simRecords.Count > 0)
                {
                    DrawLegendDot(ColCyan, "Casual Win%");
                    DrawLegendDot(ColEmerald, "Smart Win%");
                }
                GUILayout.Space(10f);
            }
            EditorGUILayout.EndHorizontal();

            if (showBottomChart && levels.Count > 0)
            {
                Rect plot = GUILayoutUtility.GetRect(position.width - 20f, height - 28f, GUILayout.ExpandWidth(true));
                plot.xMin += 38f;
                plot.xMax -= 36f;
                plot.yMin += 4f;
                plot.yMax -= 16f;
                DrawSawtoothInteractivePlot(plot);
            }

            EditorGUILayout.EndVertical();
        }

        void DrawLegendDot(Color c, string text)
        {
            Rect r = GUILayoutUtility.GetRect(12f, 14f, GUILayout.Width(12f));
            DrawSolidRect(new Rect(r.x + 2f, r.y + 4f, 8f, 8f), c);
            GUILayout.Label(text, EditorStyles.miniLabel, GUILayout.ExpandWidth(false));
            GUILayout.Space(8f);
        }

        void DrawSawtoothInteractivePlot(Rect plot)
        {
            DrawSolidRect(plot, new Color(0.06f, 0.05f, 0.10f));
            DrawRectBorder(plot, ColBorder, 1f);

            int N = levels.Count;
            float maxApi = 100f;
            for (int i = 0; i < N; i++)
            {
                float a = (float)Calc.Api(levels[i]).api;
                if (a > maxApi) maxApi = a;
                if (levels[i].targetAPI > maxApi) maxApi = levels[i].targetAPI;
            }
            maxApi = Mathf.Ceil(maxApi / 10f) * 10f;

            // Vạch ngang mức độ khó (35 Tutorial, 55 Normal, 75 Hard, 90 Very Hard)
            float[] bands = { 35f, 55f, 75f, 90f };
            GUIStyle axisSt = new GUIStyle(EditorStyles.miniLabel) { fontSize = 9, alignment = TextAnchor.MiddleRight, normal = { textColor = ColMuted } };
            foreach (float b in bands)
            {
                if (b >= maxApi) continue;
                float y = plot.yMax - (b / maxApi) * plot.height;
                DrawSolidRect(new Rect(plot.x, y, plot.width, 1f), new Color(1f, 1f, 1f, 0.07f));
                GUI.Label(new Rect(plot.x - 34f, y - 7f, 30f, 14f), b.ToString("0"), axisSt);
            }

            // Trục phải % WinRate nếu có dữ liệu Sim
            if (simRecords.Count > 0)
            {
                GUIStyle rAxis = new GUIStyle(axisSt) { alignment = TextAnchor.MiddleLeft, normal = { textColor = ColCyan } };
                GUI.Label(new Rect(plot.xMax + 4f, plot.y - 4f, 32f, 14f), "100%", rAxis);
                GUI.Label(new Rect(plot.xMax + 4f, plot.center.y - 7f, 32f, 14f), "50%", rAxis);
                GUI.Label(new Rect(plot.xMax + 4f, plot.yMax - 10f, 32f, 14f), "0%", rAxis);
            }

            // Vạch chia Phase mỗi 10 màn & Highlight màn đang chọn
            for (int i = 0; i < N; i++)
            {
                float x = N == 1 ? plot.center.x : Mathf.Lerp(plot.x + 8f, plot.xMax - 8f, (float)i / (N - 1));
                if (i > 0 && i % 10 == 0)
                    DrawSolidRect(new Rect(x, plot.y, 1f, plot.height), new Color(0.6f, 0.5f, 0.9f, 0.18f));

                if (i == selectedIndex)
                    DrawSolidRect(new Rect(x - 4f, plot.y, 8f, plot.height), new Color(1f, 0.84f, 0.28f, 0.16f));

                if (i == 0 || (i + 1) % 5 == 0 || i == N - 1)
                {
                    GUIStyle xLbl = new GUIStyle(EditorStyles.miniLabel) { fontSize = 9, alignment = TextAnchor.UpperCenter, normal = { textColor = (i == selectedIndex) ? ColGold : ColMuted } };
                    GUI.Label(new Rect(x - 14f, plot.yMax + 1f, 28f, 13f), (i + 1).ToString(), xLbl);
                }
            }

            if (Event.current.type == EventType.Repaint)
            {
                Handles.BeginGUI();
                Vector3[] actualPts = new Vector3[N];
                List<Vector3> targetPts = new List<Vector3>(N);
                List<Vector3> casualPts = new List<Vector3>(N);
                List<Vector3> smartPts = new List<Vector3>(N);

                for (int i = 0; i < N; i++)
                {
                    LevelData lv = levels[i];
                    float x = N == 1 ? plot.center.x : Mathf.Lerp(plot.x + 8f, plot.xMax - 8f, (float)i / (N - 1));
                    float apiVal = (float)Calc.Api(lv).api;
                    float yApi = plot.yMax - Mathf.Clamp01(apiVal / maxApi) * plot.height;
                    actualPts[i] = new Vector3(x, yApi, 0f);

                    if (lv.targetAPI > 0f)
                    {
                        float yT = plot.yMax - Mathf.Clamp01(lv.targetAPI / maxApi) * plot.height;
                        targetPts.Add(new Vector3(x, yT, 0f));
                    }

                    if (simRecords.TryGetValue(lv.id, out LevelSimRecord sim))
                    {
                        casualPts.Add(new Vector3(x, plot.yMax - Mathf.Clamp01(sim.winCasual) * plot.height, 0f));
                        smartPts.Add(new Vector3(x, plot.yMax - Mathf.Clamp01(sim.winSmart) * plot.height, 0f));
                    }
                }

                if (targetPts.Count >= 2)
                {
                    Handles.color = new Color(ColViolet.r, ColViolet.g, ColViolet.b, 0.75f);
                    Handles.DrawAAPolyLine(2f, targetPts.ToArray());
                }
                if (smartPts.Count >= 2)
                {
                    Handles.color = new Color(ColEmerald.r, ColEmerald.g, ColEmerald.b, 0.65f);
                    Handles.DrawAAPolyLine(1.8f, smartPts.ToArray());
                }
                if (casualPts.Count >= 2)
                {
                    Handles.color = new Color(ColCyan.r, ColCyan.g, ColCyan.b, 0.85f);
                    Handles.DrawAAPolyLine(2f, casualPts.ToArray());
                }
                if (N >= 2)
                {
                    Handles.color = ColGold;
                    Handles.DrawAAPolyLine(2.6f, actualPts);
                }

                for (int i = 0; i < N; i++)
                {
                    Vector3 p = actualPts[i];
                    bool isSel = (i == selectedIndex);
                    float sz = isSel ? 7f : (levels[i].isBoss ? 5.5f : 3.5f);
                    Color ptCol = isSel ? Color.white : (levels[i].isBoss ? ColCrimson : ColGold);
                    DrawSolidRect(new Rect(p.x - sz * 0.5f, p.y - sz * 0.5f, sz, sz), ptCol);
                }
                Handles.EndGUI();
            }

            // Click hoặc kéo chuột trên biểu đồ để nhảy nhanh tới level tương ứng
            if ((Event.current.type == EventType.MouseDown || Event.current.type == EventType.MouseDrag) &&
                Event.current.button == 0 && plot.Contains(Event.current.mousePosition))
            {
                float t = Mathf.InverseLerp(plot.x + 8f, plot.xMax - 8f, Event.current.mousePosition.x);
                int picked = Mathf.Clamp(Mathf.RoundToInt(t * (N - 1)), 0, N - 1);
                if (picked != selectedIndex) SelectLevelIndex(picked);
                Event.current.Use();
            }
        }

        // ====================================================================
        // PHÍM TẮT BÀN PHÍM & KÉO THẢ FILE JSON TRỰC TIẾP VÀO CỬA SỔ
        // ====================================================================
        void HandleDragAndDropFiles()
        {
            Event ev = Event.current;
            if (ev.type != EventType.DragUpdated && ev.type != EventType.DragPerform) return;
            if (DragAndDrop.paths == null || DragAndDrop.paths.Length == 0) return;

            string firstJson = null;
            foreach (string p in DragAndDrop.paths)
            {
                if (!string.IsNullOrEmpty(p) && p.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                {
                    firstJson = p;
                    break;
                }
            }
            if (firstJson == null) return;

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (ev.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                TryOpenDroppedOrChosenJson(Path.GetFullPath(firstJson));
            }
            ev.Use();
        }

        void HandleKeyboardShortcuts()
        {
            Event ev = Event.current;
            if (ev.type != EventType.KeyDown) return;

            bool ctrl = ev.control || ev.command;
            if (ctrl && ev.keyCode == KeyCode.S)
            {
                if (ev.shift) SavePackAs();
                else SaveCurrentPack();
                ev.Use();
                return;
            }
            if (ctrl && ev.keyCode == KeyCode.O)
            {
                PromptOpenFile();
                ev.Use();
                return;
            }
            if (ctrl && ev.keyCode == KeyCode.Z)
            {
                PerformUndo();
                ev.Use();
                return;
            }
            if (ctrl && ev.keyCode == KeyCode.Y)
            {
                PerformRedo();
                ev.Use();
                return;
            }
            if (ctrl && ev.keyCode == KeyCode.D)
            {
                DuplicateSelectedLevel();
                ev.Use();
                return;
            }

            // Không bắt phím đơn khi người dùng đang gõ chữ/số vào ô nhập liệu!
            if (EditorGUIUtility.editingTextField) return;

            if (ev.alt && ev.keyCode == KeyCode.UpArrow) { MoveSelectedLevel(-1); ev.Use(); return; }
            if (ev.alt && ev.keyCode == KeyCode.DownArrow) { MoveSelectedLevel(1); ev.Use(); return; }

            if (ev.keyCode == KeyCode.LeftBracket) { SelectLevelIndex(selectedIndex - 1); ev.Use(); return; }
            if (ev.keyCode == KeyCode.RightBracket) { SelectLevelIndex(selectedIndex + 1); ev.Use(); return; }

            // Phím 1..8 chọn nhanh loại cọ
            if (ev.keyCode >= KeyCode.Alpha1 && ev.keyCode <= KeyCode.Alpha8)
            {
                int idx = ev.keyCode - KeyCode.Alpha1;
                if (idx < Brushes.Length) { activeBrush = Brushes[idx].ch; ev.Use(); Repaint(); return; }
            }
            if (ev.keyCode == KeyCode.Alpha9 || ev.keyCode == KeyCode.X) { activeBrush = '.'; ev.Use(); Repaint(); return; }

            switch (ev.keyCode)
            {
                case KeyCode.D: paintTool = PaintToolMode.Brush; ev.Use(); Repaint(); break;
                case KeyCode.R: paintTool = PaintToolMode.Rect; ev.Use(); Repaint(); break;
                case KeyCode.F: paintTool = PaintToolMode.Bucket; ev.Use(); Repaint(); break;
                case KeyCode.H:
                    symmetry = (symmetry == SymmetryMode.Horizontal) ? SymmetryMode.None
                             : (symmetry == SymmetryMode.Vertical ? SymmetryMode.Quad : SymmetryMode.Horizontal);
                    ev.Use(); Repaint();
                    break;
                case KeyCode.V:
                    symmetry = (symmetry == SymmetryMode.Vertical) ? SymmetryMode.None
                             : (symmetry == SymmetryMode.Horizontal ? SymmetryMode.Quad : SymmetryMode.Vertical);
                    ev.Use(); Repaint();
                    break;
            }
        }

        // ====================================================================
        // HÀM DỰNG UI HELPER SẮC NÉT
        // ====================================================================
        static Color GetDifficultyColor(double api)
        {
            if (api <= 35.0) return ColEmerald;
            if (api <= 55.0) return ColCyan;
            if (api <= 75.0) return ColAmber;
            if (api <= 90.0) return new Color(0.96f, 0.42f, 0.20f);
            return ColCrimson;
        }

        static Rect InsetRect(Rect r, float pad)
        {
            return new Rect(r.x + pad, r.y + pad, Mathf.Max(2f, r.width - pad * 2f), Mathf.Max(2f, r.height - pad * 2f));
        }

        static void DrawSolidRect(Rect r, Color col)
        {
            if (Event.current.type != EventType.Repaint) return;
            EditorGUI.DrawRect(r, col);
        }

        static void DrawHorizontalLine(float y, Color col)
        {
            if (Event.current.type != EventType.Repaint) return;
            EditorGUI.DrawRect(new Rect(0f, y, 5000f, 1f), col);
        }

        static void DrawRectBorder(Rect r, Color col, float thickness)
        {
            if (Event.current.type != EventType.Repaint) return;
            EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, thickness), col);
            EditorGUI.DrawRect(new Rect(r.x, r.yMax - thickness, r.width, thickness), col);
            EditorGUI.DrawRect(new Rect(r.x, r.y, thickness, r.height), col);
            EditorGUI.DrawRect(new Rect(r.xMax - thickness, r.y, thickness, r.height), col);
        }

        bool StyledButton(string label, Color bgCol, float width, float height, string tooltip = "")
        {
            Rect r = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            bool hover = r.Contains(Event.current.mousePosition) && GUI.enabled;
            Color drawCol = !GUI.enabled ? new Color(bgCol.r * 0.4f, bgCol.g * 0.4f, bgCol.b * 0.4f, 0.5f)
                          : (hover ? Color.Lerp(bgCol, Color.white, 0.14f) : bgCol);
            DrawSolidRect(r, drawCol);
            DrawRectBorder(r, hover ? ColGold : new Color(1f, 1f, 1f, 0.18f), 1f);

            GUIStyle st = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11,
                normal = { textColor = GUI.enabled ? Color.white : new Color(0.6f, 0.6f, 0.6f) }
            };
            return GUI.Button(r, new GUIContent(label, tooltip), st);
        }

        bool StyledMiniButton(string label, Color bgCol, float width, string tooltip = "")
        {
            return StyledButton(label, bgCol, width, 21f, tooltip);
        }

        bool StyledTabButton(string label, bool active, float width, Color? customBg = null)
        {
            Color baseCol = active ? ColViolet : (customBg ?? ColCardBg);
            Rect r = GUILayoutUtility.GetRect(width, 25f, GUILayout.Width(width), GUILayout.Height(25f));
            bool hover = r.Contains(Event.current.mousePosition);
            DrawSolidRect(r, hover && !active ? Color.Lerp(baseCol, Color.white, 0.1f) : baseCol);
            if (active) DrawSolidRect(new Rect(r.x, r.yMax - 3f, r.width, 3f), ColGold);
            else DrawRectBorder(r, ColBorder, 1f);

            GUIStyle st = new GUIStyle(EditorStyles.miniBoldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11,
                normal = { textColor = active ? ColGold : Color.white }
            };
            return GUI.Button(r, label, st);
        }

        void BeginSectionCard(string title)
        {
            GUILayout.Space(4f);
            EditorGUILayout.BeginVertical(styleCard);
            GUIStyle st = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 12,
                normal = { textColor = ColGold }
            };
            EditorGUILayout.LabelField(title, st);
            GUILayout.Space(2f);
        }

        void EndSectionCard()
        {
            GUILayout.Space(2f);
            EditorGUILayout.EndVertical();
        }
    }
}
