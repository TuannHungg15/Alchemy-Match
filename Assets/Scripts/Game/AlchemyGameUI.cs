using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using AlchemyMatch.Core;

namespace AlchemyMatch.Game
{
    public class AlchemyGameUI : MonoBehaviour
    {
        public static AlchemyGameUI Instance;

        static readonly Color ColBgDeep    = new Color(0.06f, 0.05f, 0.11f, 1f);
        static readonly Color ColCard      = new Color(0.12f, 0.10f, 0.20f, 0.96f);
        static readonly Color ColCardInner = new Color(0.17f, 0.14f, 0.27f, 0.95f);
        static readonly Color ColGold      = new Color(1.00f, 0.84f, 0.28f, 1f);
        static readonly Color ColGoldDim   = new Color(0.75f, 0.58f, 0.18f, 1f);
        static readonly Color ColViolet    = new Color(0.54f, 0.28f, 0.88f, 1f);
        static readonly Color ColEmerald   = new Color(0.18f, 0.72f, 0.44f, 1f);
        static readonly Color ColCrimson   = new Color(0.86f, 0.24f, 0.28f, 1f);
        static readonly Color ColCyan      = new Color(0.24f, 0.68f, 0.92f, 1f);
        static readonly Color ColMuted     = new Color(0.72f, 0.70f, 0.82f, 1f);

        public bool IsModalOpen
        {
            get
            {
                return (introModal != null && introModal.activeSelf)
                    || (pauseModal != null && pauseModal.activeSelf)
                    || (winModal != null && winModal.activeSelf)
                    || (loseModal != null && loseModal.activeSelf)
                    || (settingsModal != null && settingsModal.activeSelf);
            }
        }

        BoardView board;
        Font uiFont;
        Canvas rootCanvas;
        RectTransform safeRoot;
        Rect lastSafeArea;

        // 3 màn hình chính
        GameObject titleScreen;
        GameObject mapScreen;
        GameObject hudScreen;

        // Các phần tử Map Screen
        RectTransform mapContent;
        Text mapHeaderStats;
        Text mapSourceLabel;
        Text unlockBtnLabel;
        int currentPhaseFilter = 0; // 0 = Tất cả, 1..5 = Chương 1..5
        List<Button> phaseTabBtns = new List<Button>();

        // Các phần tử Gameplay HUD
        Text hudLevelTitle;
        Text hudApiBadge;
        Text hudMovesValue;
        Text hudElementsValue;
        Text hudScoreValue;
        GameObject cauldronGroup;
        Image cauldronFill;
        Text cauldronText;
        Text toastBanner;

        Button btnHammer, btnSwap, btnTransmute;
        Text txtHammerCnt, txtSwapCnt, txtTransmuteCnt;
        Image imgHammerBg, imgSwapBg, imgTransmuteBg;

        // Các Popup Modal
        GameObject introModal, pauseModal, winModal, loseModal, settingsModal;
        Text introTitle, introGoal, introMech, introApiInfo;
        Image[] winStarImgs = new Image[3];
        Text winSummaryTxt;
        Button winNextBtn;
        Text loseReasonTxt;
        Slider musicSlider, sfxSlider;

        int currentLevelId = 1;
        bool resultShownForRun = false;
        Coroutine toastRoutine;

        public int CurrentLevelId { get { return currentLevelId; } }
        public bool IsInGameplay { get { return hudScreen != null && hudScreen.activeSelf; } }

        public void Initialize(BoardView boardView, Font font)
        {
            Instance = this;
            board = boardView;
            uiFont = font;

            board.OnStateChanged = OnBoardStateChanged;
            board.OnBannerToast = ShowToast;

            BuildCanvas();
            BuildTitleScreen();
            BuildMapScreen();
            BuildHudScreen();
            BuildModals();

            ShowTitleScreen();
        }

        void BuildCanvas()
        {
            GameObject cGo = new GameObject("AlchemyUICanvas");
            cGo.transform.SetParent(transform, false);
            rootCanvas = cGo.AddComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 100;

            CanvasScaler cs = cGo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1080f, 1920f);
            cs.matchWidthOrHeight = 0.5f;

            cGo.AddComponent<GraphicRaycaster>();

            // Lưu ý: KHÔNG đặt Image nền toàn màn hình cố định trên ScreenSpaceOverlay Canvas,
            // vì Camera.main đã xóa nền màu ColBgDeep và cần hiển thị bàn cờ World-Space (BoardView) xuyên qua vùng giữa HudScreen!
            GameObject safeGo = MakeRect(cGo.transform, "SafeAreaRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safeRoot = safeGo.GetComponent<RectTransform>();
            ApplySafeArea();

            if (EventSystem.current == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        void ApplySafeArea()
        {
            if (safeRoot == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect sa = Screen.safeArea;
            lastSafeArea = sa;
            Vector2 anchorMin = sa.position;
            Vector2 anchorMax = sa.position + sa.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;
            safeRoot.anchorMin = anchorMin;
            safeRoot.anchorMax = anchorMax;
            safeRoot.offsetMin = Vector2.zero;
            safeRoot.offsetMax = Vector2.zero;
        }

        void Update()
        {
            if (Screen.safeArea != lastSafeArea) ApplySafeArea();

            // Hỗ trợ nút Back vật lý / cử chỉ vuốt Back trên điện thoại Android
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (settingsModal != null && settingsModal.activeSelf) { settingsModal.SetActive(false); return; }
                if (introModal != null && introModal.activeSelf) { introModal.SetActive(false); return; }
                if (pauseModal != null && pauseModal.activeSelf) { pauseModal.SetActive(false); return; }
                if (hudScreen != null && hudScreen.activeSelf && !board.IsBusy && !IsModalOpen) { pauseModal.SetActive(true); return; }
                if (mapScreen != null && mapScreen.activeSelf) { ShowTitleScreen(); return; }
                if (titleScreen != null && titleScreen.activeSelf) { Application.Quit(); }
            }
        }

        // ============================================================ 1. TITLE SCREEN
        void BuildTitleScreen()
        {
            titleScreen = MakeFullPanel(safeRoot, "TitleScreen", ColBgDeep);

            // Vòng hào quang trang trí nền
            Image glow = MakeImage(titleScreen.transform, "Glow", ProceduralSprites.SoftCircle, new Color(0.45f, 0.22f, 0.82f, 0.28f));
            SetRect(glow.rectTransform, new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), Vector2.zero, new Vector2(880f, 880f));

            // Hàng 6 viên ngọc nguyên tố minh họa
            GameObject gemRow = MakeRect(titleScreen.transform, "GemRow", new Vector2(0.5f, 0.76f), new Vector2(0.5f, 0.76f), Vector2.zero, new Vector2(780f, 120f));
            for (int i = 0; i < 6; i++)
            {
                Image gi = MakeImage(gemRow.transform, "G" + i, ProceduralSprites.Gem(i), Color.white);
                float x = (i - 2.5f) * 122f;
                SetRect(gi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(104f, 104f));
            }

            Text subTop = MakeText(titleScreen.transform, "GIẢ KIM THUẬT • PUZZLE MATCH-3", 28, ColGold, FontStyle.Bold);
            SetRect(subTop.rectTransform, new Vector2(0.5f, 0.66f), new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(960f, 50f));

            Text logo = MakeText(titleScreen.transform, "ALCHEMY MATCH", 82, Color.white, FontStyle.Bold);
            SetRect(logo.rectTransform, new Vector2(0.5f, 0.59f), new Vector2(0.5f, 0.59f), Vector2.zero, new Vector2(980f, 120f));
            Outline ol = logo.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.38f, 0.16f, 0.68f, 0.95f);
            ol.effectDistance = new Vector2(4f, -4f);

            Button btnPlay = MakeRoundedButton(titleScreen.transform, "BẮT ĐẦU CHƠI NGAY", ColEmerald, 36, new Vector2(640f, 112f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                int nextLv = Mathf.Clamp(LevelDatabase.UnlockedMax, 1, LevelDatabase.Levels.Count);
                StartLevel(nextLv);
            });
            SetRect(btnPlay.GetComponent<RectTransform>(), new Vector2(0.5f, 0.43f), new Vector2(0.5f, 0.43f), Vector2.zero, new Vector2(640f, 112f));

            Button btnMap = MakeRoundedButton(titleScreen.transform, "BẢN ĐỒ 50 MÀN CHƠI", ColViolet, 33, new Vector2(640f, 102f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                ShowMapScreen();
            });
            SetRect(btnMap.GetComponent<RectTransform>(), new Vector2(0.5f, 0.34f), new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(640f, 102f));

            Button btnSet = MakeRoundedButton(titleScreen.transform, "CÀI ĐẶT ÂM THANH", ColCardInner, 30, new Vector2(640f, 92f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                settingsModal.SetActive(true);
            });
            SetRect(btnSet.GetComponent<RectTransform>(), new Vector2(0.5f, 0.255f), new Vector2(0.5f, 0.255f), Vector2.zero, new Vector2(640f, 92f));

            Button btnQuit = MakeRoundedButton(titleScreen.transform, "THOÁT GAME", new Color(0.28f, 0.16f, 0.24f), 28, new Vector2(420f, 80f), delegate
            {
                Application.Quit();
            });
            SetRect(btnQuit.GetComponent<RectTransform>(), new Vector2(0.5f, 0.17f), new Vector2(0.5f, 0.17f), Vector2.zero, new Vector2(420f, 80f));
        }

        // ============================================================ 2. MAP SCREEN (50 LEVELS)
        void BuildMapScreen()
        {
            mapScreen = MakeFullPanel(safeRoot, "MapScreen", ColBgDeep);

            // Header
            Image topBar = MakeImage(mapScreen.transform, "TopBar", ProceduralSprites.RoundedRect, ColCard);
            topBar.type = Image.Type.Sliced;
            SetRect(topBar.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -95f), new Vector2(-36f, 160f));

            Button btnBack = MakeRoundedButton(topBar.transform, "← TRANG CHÍNH", ColCardInner, 24, new Vector2(230f, 72f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                ShowTitleScreen();
            });
            SetRect(btnBack.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(135f, 22f), new Vector2(230f, 68f));

            Text mapTitle = MakeText(topBar.transform, "CHIẾN DỊCH 50 MÀN CHƠI", 36, ColGold, FontStyle.Bold);
            SetRect(mapTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(45f, 24f), new Vector2(600f, 60f));

            mapHeaderStats = MakeText(topBar.transform, "", 24, ColMuted, FontStyle.Normal);
            SetRect(mapHeaderStats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -36f), new Vector2(960f, 44f));

            // Bộ lọc 5 Chương (Phases)
            GameObject tabRow = MakeRect(mapScreen.transform, "PhaseTabs", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -222f), new Vector2(-36f, 72f));
            HorizontalLayoutGroup hlg = tabRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            string[] tabLabels = { "Tất cả (50)", "C1: Sơ Khai", "C2: Băng", "C3: Đá Cứng", "C4: Xích", "C5: Bom" };
            for (int p = 0; p < 6; p++)
            {
                int captured = p;
                Button tb = MakeRoundedButton(tabRow.transform, tabLabels[p], ColCardInner, 21, new Vector2(150f, 68f), delegate
                {
                    if (SoundController.Instance != null) SoundController.Instance.Click();
                    currentPhaseFilter = captured;
                    PopulateMapGrid();
                });
                phaseTabBtns.Add(tb);
            }

            // Vùng cuộn 50 màn chơi
            GameObject scrollObj = MakeRect(mapScreen.transform, "LevelScroll", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -65f), new Vector2(-40f, -430f));
            Image scrollBg = scrollObj.AddComponent<Image>();
            scrollBg.sprite = ProceduralSprites.RoundedRect;
            scrollBg.type = Image.Type.Sliced;
            scrollBg.color = new Color(0.09f, 0.08f, 0.16f, 0.92f);
            Mask mask = scrollObj.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            ScrollRect sr = scrollObj.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 38f;

            GameObject contentObj = MakeRect(scrollObj.transform, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 1200f));
            mapContent = contentObj.GetComponent<RectTransform>();
            mapContent.pivot = new Vector2(0.5f, 1f);
            sr.content = mapContent;

            GridLayoutGroup grid = contentObj.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(26, 26, 26, 26);
            grid.cellSize = new Vector2(182f, 192f);
            grid.spacing = new Vector2(18f, 20f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.UpperCenter;

            ContentSizeFitter csf = contentObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Thanh công cụ dưới cùng (Mở khóa test + Nạp lại file levels.json từ Level Designer!)
            Image botBar = MakeImage(mapScreen.transform, "MapBottomBar", ProceduralSprites.RoundedRect, ColCard);
            botBar.type = Image.Type.Sliced;
            SetRect(botBar.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 75f), new Vector2(-36f, 132f));

            Button btnUnlock = MakeRoundedButton(botBar.transform, "", ColViolet, 23, new Vector2(470f, 68f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                LevelDatabase.SetUnlockAll(!LevelDatabase.UnlockAllForReview);
                PopulateMapGrid();
            });
            SetRect(btnUnlock.GetComponent<RectTransform>(), new Vector2(0.26f, 0.62f), new Vector2(0.26f, 0.62f), Vector2.zero, new Vector2(480f, 66f));
            unlockBtnLabel = btnUnlock.GetComponentInChildren<Text>();

            Button btnReload = MakeRoundedButton(botBar.transform, "↻ NẠP LẠI FILE LEVELS.JSON", ColCyan, 23, new Vector2(470f, 68f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                LevelDatabase.LoadLevels();
                PopulateMapGrid();
            });
            SetRect(btnReload.GetComponent<RectTransform>(), new Vector2(0.74f, 0.62f), new Vector2(0.74f, 0.62f), Vector2.zero, new Vector2(480f, 66f));

            mapSourceLabel = MakeText(botBar.transform, "", 20, ColMuted, FontStyle.Italic);
            SetRect(mapSourceLabel.rectTransform, new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.16f), Vector2.zero, new Vector2(960f, 36f));
        }

        void PopulateMapGrid()
        {
            for (int i = mapContent.childCount - 1; i >= 0; i--)
                Destroy(mapContent.GetChild(i).gameObject);

            for (int p = 0; p < phaseTabBtns.Count; p++)
            {
                Image img = phaseTabBtns[p].GetComponent<Image>();
                img.color = (p == currentPhaseFilter) ? ColGoldDim : ColCardInner;
            }

            mapHeaderStats.text = string.Format("Tổng Sao: ★ {0} / {1}  •  Nhịp độ Sawtooth 5 Chương (API 18 → 93)",
                LevelDatabase.TotalStars(), LevelDatabase.Levels.Count * 3);
            unlockBtnLabel.text = LevelDatabase.UnlockAllForReview
                ? "✓ ĐANG MỞ KHÓA CẢ 50 MÀN (CHẾ ĐỘ TEST)"
                : "🔒 CHẾ ĐỘ TIẾN TRÌNH (BẤM ĐỂ MỞ 50 MÀN)";
            mapSourceLabel.text = "Nguồn dữ liệu: " + LevelDatabase.LoadedSource + " (sửa bằng Tools/LevelDesigner/LevelDesigner.html)";

            foreach (LevelData lv in LevelDatabase.Levels)
            {
                int phase = (lv.id - 1) / 10 + 1;
                if (currentPhaseFilter != 0 && phase != currentPhaseFilter) continue;

                bool unlocked = LevelDatabase.IsUnlocked(lv.id);
                int stars = LevelDatabase.GetStars(lv.id);
                ApiResult api = Calc.Api(lv);

                Color cardCol = !unlocked ? new Color(0.14f, 0.14f, 0.19f, 0.85f)
                    : (lv.isBoss ? new Color(0.45f, 0.14f, 0.24f, 1f) : ClassColor(api.difficultyClass));

                GameObject cell = new GameObject("Lv_" + lv.id);
                cell.transform.SetParent(mapContent, false);
                Image bg = cell.AddComponent<Image>();
                bg.sprite = ProceduralSprites.RoundedRect;
                bg.type = Image.Type.Sliced;
                bg.color = cardCol;

                Button b = cell.AddComponent<Button>();
                b.interactable = unlocked;
                int capId = lv.id;
                b.onClick.AddListener(delegate
                {
                    if (SoundController.Instance != null) SoundController.Instance.Click();
                    StartLevel(capId);
                });

                if (lv.isBoss)
                {
                    Text crown = MakeText(cell.transform, "★ BOSS ★", 18, ColGold, FontStyle.Bold);
                    SetRect(crown.rectTransform, new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.88f), Vector2.zero, new Vector2(170f, 28f));
                }

                Text num = MakeText(cell.transform, lv.id.ToString(), 44, unlocked ? Color.white : ColMuted, FontStyle.Bold);
                SetRect(num.rectTransform, new Vector2(0.5f, 0.60f), new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(160f, 58f));

                Text apiTxt = MakeText(cell.transform, string.Format("API {0:0}", api.api), 19, new Color(1f, 1f, 1f, 0.88f), FontStyle.Normal);
                SetRect(apiTxt.rectTransform, new Vector2(0.5f, 0.34f), new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(165f, 28f));

                string starStr = unlocked ? new string('★', stars) + new string('☆', 3 - stars) : "🔒 KHÓA";
                Text st = MakeText(cell.transform, starStr, 22, stars > 0 ? ColGold : ColMuted, FontStyle.Bold);
                SetRect(st.rectTransform, new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(165f, 30f));
            }
        }

        Color ClassColor(string cls)
        {
            switch (cls)
            {
                case "Tutorial":  return new Color(0.16f, 0.42f, 0.34f, 1f);
                case "Normal":    return new Color(0.18f, 0.34f, 0.56f, 1f);
                case "Hard":      return new Color(0.52f, 0.32f, 0.14f, 1f);
                case "Very Hard": return new Color(0.54f, 0.18f, 0.28f, 1f);
                default:          return new Color(0.42f, 0.14f, 0.52f, 1f);
            }
        }

        // ============================================================ 3. GAMEPLAY HUD
        void BuildHudScreen()
        {
            hudScreen = MakeRect(safeRoot, "HudScreen", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Top HUD Card
            Image topCard = MakeImage(hudScreen.transform, "TopHud", ProceduralSprites.RoundedRect, ColCard);
            topCard.type = Image.Type.Sliced;
            SetRect(topCard.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -125f), new Vector2(-32f, 220f));

            hudLevelTitle = MakeText(topCard.transform, "MÀN 1", 30, ColGold, FontStyle.Bold);
            hudLevelTitle.alignment = TextAnchor.MiddleLeft;
            SetRect(hudLevelTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-45f, -34f), new Vector2(-150f, 44f));

            hudApiBadge = MakeText(topCard.transform, "API 20.0 • Tutorial", 21, ColMuted, FontStyle.Normal);
            hudApiBadge.alignment = TextAnchor.MiddleLeft;
            SetRect(hudApiBadge.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-45f, -68f), new Vector2(-150f, 32f));

            Button pauseBtn = MakeRoundedButton(topCard.transform, "||", ColCardInner, 30, new Vector2(82f, 82f), delegate
            {
                if (board.IsBusy) return;
                if (SoundController.Instance != null) SoundController.Instance.Click();
                pauseModal.SetActive(true);
            });
            SetRect(pauseBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-58f, -52f), new Vector2(80f, 76f));

            // 3 Ô chỉ số lớn: LƯỢT ĐI | NGUYÊN TỐ MỤC TIÊU | ĐIỂM SỐ
            hudMovesValue = MakeStatBox(topCard.transform, "LƯỢT ĐI", new Vector2(0.18f, 0.28f), new Vector2(290f, 102f), ColCyan);
            hudElementsValue = MakeStatBox(topCard.transform, "NGUYÊN TỐ ▼", new Vector2(0.50f, 0.28f), new Vector2(340f, 102f), ColGold);
            hudScoreValue = MakeStatBox(topCard.transform, "ĐIỂM SỐ", new Vector2(0.82f, 0.28f), new Vector2(290f, 102f), ColViolet);

            // Thanh Lò Luyện Giả Kim (Alchemy Cauldron Bar)
            cauldronGroup = MakeRect(hudScreen.transform, "CauldronBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -268f), new Vector2(880f, 50f));
            Image cBg = cauldronGroup.AddComponent<Image>();
            cBg.sprite = ProceduralSprites.RoundedRect;
            cBg.type = Image.Type.Sliced;
            cBg.color = new Color(0.12f, 0.09f, 0.20f, 0.94f);

            GameObject fillMask = MakeRect(cauldronGroup.transform, "FillArea", new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-12f, -12f));
            cauldronFill = MakeImage(fillMask.transform, "Fill", ProceduralSprites.RoundedRect, new Color(0.68f, 0.34f, 0.98f, 0.95f));
            cauldronFill.type = Image.Type.Filled;
            cauldronFill.fillMethod = Image.FillMethod.Horizontal;
            SetRect(cauldronFill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            cauldronText = MakeText(cauldronGroup.transform, "⚗ LÒ LUYỆN GIẢ KIM: 0 / 30", 21, Color.white, FontStyle.Bold);
            SetRect(cauldronText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Dải thông báo nhanh (Toast Banner)
            toastBanner = MakeText(hudScreen.transform, "", 26, ColGold, FontStyle.Bold);
            toastBanner.raycastTarget = false;
            SetRect(toastBanner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -322f), new Vector2(960f, 44f));
            toastBanner.gameObject.SetActive(false);

            // Thanh Booster dưới đáy màn hình
            Image botCard = MakeImage(hudScreen.transform, "BottomBoosters", ProceduralSprites.RoundedRect, ColCard);
            botCard.type = Image.Type.Sliced;
            SetRect(botCard.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 118f), new Vector2(-32f, 200f));

            Text hintBar = MakeText(botCard.transform, "Đưa Nguyên Tố (viền vàng ▼) chạm đáy bàn cờ để thu thập! Chạm Booster để hỗ trợ:", 20, ColMuted, FontStyle.Normal);
            SetRect(hintBar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(960f, 34f));

            btnHammer = MakeBoosterButton(botCard.transform, "Búa Giả Kim", "Phá 1 ô", ProceduralSprites.Hammer, new Vector2(0.19f, 0.40f),
                out txtHammerCnt, out imgHammerBg, delegate
                {
                    if (SoundController.Instance != null) SoundController.Instance.Click();
                    board.SetBoosterMode(BoosterMode.Hammer);
                });

            btnSwap = MakeBoosterButton(botCard.transform, "Thuốc Tráo", "Đổi 2 ngọc", ProceduralSprites.Swap, new Vector2(0.50f, 0.40f),
                out txtSwapCnt, out imgSwapBg, delegate
                {
                    if (SoundController.Instance != null) SoundController.Instance.Click();
                    board.SetBoosterMode(BoosterMode.Swap);
                });

            btnTransmute = MakeBoosterButton(botCard.transform, "Chuyển Hóa", "Xáo & +Bom", ProceduralSprites.Transmute, new Vector2(0.81f, 0.40f),
                out txtTransmuteCnt, out imgTransmuteBg, delegate
                {
                    board.TriggerTransmuteBooster();
                });
        }

        Text MakeStatBox(Transform parent, string label, Vector2 anchor, Vector2 size, Color accent)
        {
            Image box = MakeImage(parent, "Stat_" + label, ProceduralSprites.RoundedRect, ColCardInner);
            box.type = Image.Type.Sliced;
            SetRect(box.rectTransform, anchor, anchor, Vector2.zero, size);

            Text lb = MakeText(box.transform, label, 19, accent, FontStyle.Bold);
            SetRect(lb.rectTransform, new Vector2(0.5f, 0.74f), new Vector2(0.5f, 0.74f), Vector2.zero, new Vector2(size.x - 16f, 28f));

            Text val = MakeText(box.transform, "0", 40, Color.white, FontStyle.Bold);
            SetRect(val.rectTransform, new Vector2(0.5f, 0.34f), new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(size.x - 16f, 52f));
            return val;
        }

        Button MakeBoosterButton(Transform parent, string title, string sub, Sprite icon, Vector2 anchor,
            out Text countTxt, out Image bgImg, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = MakeRect(parent, "Boost_" + title, anchor, anchor, Vector2.zero, new Vector2(305f, 126f));
            bgImg = go.AddComponent<Image>();
            bgImg.sprite = ProceduralSprites.RoundedRect;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = ColCardInner;

            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            Image ic = MakeImage(go.transform, "Icon", icon, Color.white);
            SetRect(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(84f, 84f));

            Text t1 = MakeText(go.transform, title, 22, Color.white, FontStyle.Bold);
            t1.alignment = TextAnchor.MiddleLeft;
            SetRect(t1.rectTransform, new Vector2(0f, 0.68f), new Vector2(1f, 0.68f), new Vector2(52f, 0f), new Vector2(-115f, 32f));

            Text t2 = MakeText(go.transform, sub, 18, ColMuted, FontStyle.Normal);
            t2.alignment = TextAnchor.MiddleLeft;
            SetRect(t2.rectTransform, new Vector2(0f, 0.36f), new Vector2(1f, 0.36f), new Vector2(52f, 0f), new Vector2(-115f, 28f));

            Image badge = MakeImage(go.transform, "CntBadge", ProceduralSprites.SoftCircle, ColGoldDim);
            SetRect(badge.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-26f, -24f), new Vector2(44f, 44f));
            countTxt = MakeText(badge.transform, "0", 22, Color.white, FontStyle.Bold);
            SetRect(countTxt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return btn;
        }

        // ============================================================ 4. MODALS (INTRO, PAUSE, WIN, LOSE, SETTINGS)
        void BuildModals()
        {
            // Intro / New Mechanic Modal
            introModal = MakeModalBackdrop("IntroModal", new Vector2(860f, 640f), out Transform introBox);
            introTitle = MakeText(introBox, "MÀN 1", 38, ColGold, FontStyle.Bold);
            SetRect(introTitle.rectTransform, new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f), Vector2.zero, new Vector2(780f, 56f));

            introGoal = MakeText(introBox, "", 28, Color.white, FontStyle.Bold);
            SetRect(introGoal.rectTransform, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(760f, 80f));

            Image mechCard = MakeImage(introBox, "MechCard", ProceduralSprites.RoundedRect, ColCardInner);
            mechCard.type = Image.Type.Sliced;
            SetRect(mechCard.rectTransform, new Vector2(0.5f, 0.44f), new Vector2(0.5f, 0.44f), Vector2.zero, new Vector2(760f, 150f));
            introMech = MakeText(mechCard.transform, "", 24, new Color(0.65f, 0.94f, 1f), FontStyle.Normal);
            SetRect(introMech.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-36f, -20f));

            introApiInfo = MakeText(introBox, "", 21, ColMuted, FontStyle.Italic);
            SetRect(introApiInfo.rectTransform, new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(760f, 40f));

            Button btnStartLv = MakeRoundedButton(introBox, "BẮT ĐẦU LUYỆN KIM!", ColEmerald, 32, new Vector2(460f, 94f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                introModal.SetActive(false);
            });
            SetRect(btnStartLv.GetComponent<RectTransform>(), new Vector2(0.5f, 0.11f), new Vector2(0.5f, 0.11f), Vector2.zero, new Vector2(460f, 94f));

            // Pause Modal
            pauseModal = MakeModalBackdrop("PauseModal", new Vector2(760f, 680f), out Transform pBox);
            Text pTitle = MakeText(pBox, "TẠM DỪNG", 42, ColGold, FontStyle.Bold);
            SetRect(pTitle.rectTransform, new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f), Vector2.zero, new Vector2(600f, 60f));

            SetRect(MakeRoundedButton(pBox, "TIẾP TỤC CHƠI", ColEmerald, 30, new Vector2(520f, 88f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                pauseModal.SetActive(false);
            }).GetComponent<RectTransform>(), new Vector2(0.5f, 0.67f), new Vector2(0.5f, 0.67f), Vector2.zero, new Vector2(520f, 88f));

            SetRect(MakeRoundedButton(pBox, "CHƠI LẠI MÀN NÀY", ColCyan, 28, new Vector2(520f, 84f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                pauseModal.SetActive(false);
                StartLevel(currentLevelId, false);
            }).GetComponent<RectTransform>(), new Vector2(0.5f, 0.50f), new Vector2(0.5f, 0.50f), Vector2.zero, new Vector2(520f, 84f));

            SetRect(MakeRoundedButton(pBox, "CÀI ĐẶT ÂM THANH", ColCardInner, 28, new Vector2(520f, 84f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                settingsModal.SetActive(true);
            }).GetComponent<RectTransform>(), new Vector2(0.5f, 0.33f), new Vector2(0.5f, 0.33f), Vector2.zero, new Vector2(520f, 84f));

            SetRect(MakeRoundedButton(pBox, "VỀ BẢN ĐỒ 50 MÀN", ColViolet, 28, new Vector2(520f, 84f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                pauseModal.SetActive(false);
                ShowMapScreen();
            }).GetComponent<RectTransform>(), new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.16f), Vector2.zero, new Vector2(520f, 84f));

            // Win Modal
            winModal = MakeModalBackdrop("WinModal", new Vector2(820f, 700f), out Transform wBox);
            Text wTitle = MakeText(wBox, "LUYỆN KIM THÀNH CÔNG!", 42, ColGold, FontStyle.Bold);
            SetRect(wTitle.rectTransform, new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f), Vector2.zero, new Vector2(740f, 64f));

            for (int s = 0; s < 3; s++)
            {
                Image st = MakeImage(wBox, "Star" + s, ProceduralSprites.Star(true), Color.white);
                SetRect(st.rectTransform, new Vector2(0.5f, 0.67f), new Vector2(0.5f, 0.67f), new Vector2((s - 1) * 135f, s == 1 ? 14f : 0f), new Vector2(112f, 112f));
                winStarImgs[s] = st;
            }

            winSummaryTxt = MakeText(wBox, "", 27, Color.white, FontStyle.Normal);
            SetRect(winSummaryTxt.rectTransform, new Vector2(0.5f, 0.45f), new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(720f, 110f));

            winNextBtn = MakeRoundedButton(wBox, "MÀN TIẾP THEO →", ColEmerald, 32, new Vector2(500f, 94f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                winModal.SetActive(false);
                if (currentLevelId < LevelDatabase.Levels.Count) StartLevel(currentLevelId + 1);
                else ShowMapScreen();
            });
            SetRect(winNextBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(500f, 94f));

            SetRect(MakeRoundedButton(wBox, "BẢN ĐỒ MÀN CHƠI", ColCardInner, 26, new Vector2(360f, 74f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                winModal.SetActive(false);
                ShowMapScreen();
            }).GetComponent<RectTransform>(), new Vector2(0.5f, 0.10f), new Vector2(0.5f, 0.10f), Vector2.zero, new Vector2(360f, 74f));

            // Lose Modal
            loseModal = MakeModalBackdrop("LoseModal", new Vector2(800f, 580f), out Transform lBox);
            Text lTitle = MakeText(lBox, "PHẢN ỨNG THẤT BẠI!", 42, ColCrimson, FontStyle.Bold);
            SetRect(lTitle.rectTransform, new Vector2(0.5f, 0.83f), new Vector2(0.5f, 0.83f), Vector2.zero, new Vector2(720f, 64f));

            loseReasonTxt = MakeText(lBox, "", 27, Color.white, FontStyle.Normal);
            SetRect(loseReasonTxt.rectTransform, new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.56f), Vector2.zero, new Vector2(700f, 120f));

            SetRect(MakeRoundedButton(lBox, "THỬ LẠI NGAY", ColEmerald, 32, new Vector2(480f, 94f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                loseModal.SetActive(false);
                StartLevel(currentLevelId, false);
            }).GetComponent<RectTransform>(), new Vector2(0.5f, 0.29f), new Vector2(0.5f, 0.29f), Vector2.zero, new Vector2(480f, 94f));

            SetRect(MakeRoundedButton(lBox, "CHỌN MÀN KHÁC", ColCardInner, 26, new Vector2(360f, 74f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                loseModal.SetActive(false);
                ShowMapScreen();
            }).GetComponent<RectTransform>(), new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(360f, 74f));

            // Settings Modal
            settingsModal = MakeModalBackdrop("SettingsModal", new Vector2(760f, 520f), out Transform sBox);
            Text sTitle = MakeText(sBox, "CÀI ĐẶT ÂM THANH", 38, ColGold, FontStyle.Bold);
            SetRect(sTitle.rectTransform, new Vector2(0.5f, 0.84f), new Vector2(0.5f, 0.84f), Vector2.zero, new Vector2(640f, 56f));

            musicSlider = MakeLabeledSlider(sBox, "Nhạc nền (BGM)", new Vector2(0.5f, 0.60f),
                SoundController.Instance != null ? SoundController.Instance.MusicVolume : 0.55f,
                delegate(float v) { if (SoundController.Instance != null) SoundController.Instance.SetMusicVolume(v); });

            sfxSlider = MakeLabeledSlider(sBox, "Hiệu ứng (SFX)", new Vector2(0.5f, 0.39f),
                SoundController.Instance != null ? SoundController.Instance.SfxVolume : 0.85f,
                delegate(float v) { if (SoundController.Instance != null) SoundController.Instance.SetSfxVolume(v); });

            SetRect(MakeRoundedButton(sBox, "ĐÓNG", ColViolet, 28, new Vector2(320f, 80f), delegate
            {
                if (SoundController.Instance != null) SoundController.Instance.Click();
                settingsModal.SetActive(false);
            }).GetComponent<RectTransform>(), new Vector2(0.5f, 0.15f), new Vector2(0.5f, 0.15f), Vector2.zero, new Vector2(320f, 80f));

            introModal.SetActive(false);
            pauseModal.SetActive(false);
            winModal.SetActive(false);
            loseModal.SetActive(false);
            settingsModal.SetActive(false);
        }

        Slider MakeLabeledSlider(Transform parent, string label, Vector2 anchor, float initVal, UnityEngine.Events.UnityAction<float> onVal)
        {
            GameObject row = MakeRect(parent, "Row_" + label, anchor, anchor, Vector2.zero, new Vector2(640f, 86f));
            Text lb = MakeText(row.transform, label, 25, Color.white, FontStyle.Bold);
            lb.alignment = TextAnchor.MiddleLeft;
            SetRect(lb.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(130f, 0f), new Vector2(250f, 50f));

            GameObject slObj = MakeRect(row.transform, "Slider", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-185f, 0f), new Vector2(360f, 40f));
            Image bg = MakeImage(slObj.transform, "Bg", ProceduralSprites.RoundedRect, ColCardInner);
            bg.type = Image.Type.Sliced;
            SetRect(bg.rectTransform, new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), Vector2.zero, Vector2.zero);

            GameObject fillArea = MakeRect(slObj.transform, "FillArea", new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), Vector2.zero, new Vector2(-12f, 0f));
            Image fill = MakeImage(fillArea.transform, "Fill", ProceduralSprites.RoundedRect, ColGold);
            fill.type = Image.Type.Sliced;
            SetRect(fill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            GameObject handleArea = MakeRect(slObj.transform, "HandleArea", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-20f, 0f));
            Image handle = MakeImage(handleArea.transform, "Handle", ProceduralSprites.SoftCircle, Color.white);
            SetRect(handle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(42f, 42f));

            Slider s = slObj.AddComponent<Slider>();
            s.minValue = 0f; s.maxValue = 1f;
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.value = initVal;
            s.onValueChanged.AddListener(onVal);
            return s;
        }

        // ============================================================ ĐIỀU HƯỚNG & CẬP NHẬT TRẠNG THÁI
        public void ShowTitleScreen()
        {
            board.gameObject.SetActive(false);
            titleScreen.SetActive(true);
            mapScreen.SetActive(false);
            hudScreen.SetActive(false);
            HideAllModals();
            if (SoundController.Instance != null) SoundController.Instance.EnsureMusicPlaying();
        }

        public void ShowMapScreen()
        {
            board.gameObject.SetActive(false);
            titleScreen.SetActive(false);
            mapScreen.SetActive(true);
            hudScreen.SetActive(false);
            HideAllModals();
            PopulateMapGrid();
            if (SoundController.Instance != null) SoundController.Instance.EnsureMusicPlaying();
        }

        public void StartLevel(int levelId, bool showIntroIfSpecial = true)
        {
            LevelData lv = LevelDatabase.Get(levelId);
            currentLevelId = lv.id;
            resultShownForRun = false;

            HideAllModals();
            titleScreen.SetActive(false);
            mapScreen.SetActive(false);
            hudScreen.SetActive(true);
            board.gameObject.SetActive(true);
            if (SoundController.Instance != null) SoundController.Instance.EnsureMusicPlaying();

            board.LoadLevel(lv);
            OnBoardStateChanged();

            if (showIntroIfSpecial && (!string.IsNullOrEmpty(lv.newMechanic) || lv.isBoss || lv.id == 1))
            {
                ApiResult api = Calc.Api(lv);
                introTitle.text = string.Format("MÀN {0} — {1}", lv.id, lv.name.ToUpperInvariant());
                introGoal.text = string.Format("Mục tiêu: Đưa {0} Nguyên Tố xuống đáy trong {1} lượt!", lv.targetElements, lv.moves);
                introMech.text = !string.IsNullOrEmpty(lv.newMechanic)
                    ? ("★ CƠ CHẾ MỚI:\n" + lv.newMechanic)
                    : ("★ THỬ THÁCH BOSS:\n" + lv.notes);
                introApiInfo.text = string.Format("Chỉ số độ khó API: {0:0.0} ({1}) • Bàn cờ {2}×{3} • {4} màu ngọc",
                    api.api, api.difficultyClass, lv.width, lv.height, lv.colors);
                introModal.SetActive(true);
            }
        }

        public void StartCustomLevel(LevelData lv, bool showIntro = false)
        {
            if (lv == null) return;
            LevelDatabase.UpsertLevel(lv);
            StartLevel(lv.id, showIntro);
        }

        public void RefreshLoadedPackUI(bool reloadCurrentBoardIfPlaying = false)
        {
            if (mapScreen != null && mapScreen.activeSelf)
            {
                PopulateMapGrid();
            }
            else if (reloadCurrentBoardIfPlaying && IsInGameplay)
            {
                StartLevel(currentLevelId, false);
            }
        }

        void HideAllModals()
        {
            introModal.SetActive(false);
            pauseModal.SetActive(false);
            winModal.SetActive(false);
            loseModal.SetActive(false);
            settingsModal.SetActive(false);
        }

        void OnBoardStateChanged()
        {
            MatchEngine e = board.Engine;
            if (e == null) return;
            LevelData lv = e.level;
            ApiResult api = Calc.Api(lv);

            hudLevelTitle.text = string.Format("MÀN {0}: {1}", lv.id, lv.name);
            hudApiBadge.text = string.Format("API {0:0.0} [{1}] • {2}×{3} • {4} màu",
                api.api, api.difficultyClass, lv.width, lv.height, lv.colors);

            hudMovesValue.text = e.movesLeft.ToString();
            hudMovesValue.color = e.movesLeft <= 3 ? ColCrimson : Color.white;
            hudElementsValue.text = string.Format("{0} / {1}", e.collected, lv.targetElements);
            hudScoreValue.text = e.score.ToString();

            if (lv.cauldronCharge > 0)
            {
                cauldronGroup.SetActive(true);
                cauldronFill.fillAmount = Mathf.Clamp01((float)e.cauldron / lv.cauldronCharge);
                cauldronText.text = string.Format("⚗ LÒ LUYỆN GIẢ KIM: {0} / {1} (Đầy sẽ phóng Tia Xúc Tác!)", e.cauldron, lv.cauldronCharge);
            }
            else cauldronGroup.SetActive(false);

            UpdateBoosterSlot(btnHammer, txtHammerCnt, imgHammerBg, e.hammerLeft, board.ActiveBooster == BoosterMode.Hammer);
            UpdateBoosterSlot(btnSwap, txtSwapCnt, imgSwapBg, e.swapLeft, board.ActiveBooster == BoosterMode.Swap);
            UpdateBoosterSlot(btnTransmute, txtTransmuteCnt, imgTransmuteBg, e.transmuteLeft, false);

            if (!board.IsBusy && !resultShownForRun && e.state != GameState.Playing)
            {
                resultShownForRun = true;
                if (e.state == GameState.Won)
                {
                    int stars = e.Stars();
                    LevelDatabase.RecordWin(lv.id, stars, e.score);
                    if (SoundController.Instance != null) SoundController.Instance.Win();
                    for (int s = 0; s < 3; s++) winStarImgs[s].sprite = ProceduralSprites.Star(s < stars);
                    winSummaryTxt.text = string.Format("Điểm giả kim: {0}\nCòn dư {1} lượt đi • Đạt {2}/3 Sao!", e.score, e.movesLeft, stars);
                    winNextBtn.GetComponentInChildren<Text>().text = (lv.id < LevelDatabase.Levels.Count) ? "MÀN TIẾP THEO →" : "HOÀN THÀNH 50 MÀN!";
                    winModal.SetActive(true);
                }
                else
                {
                    if (SoundController.Instance != null) SoundController.Instance.Lose();
                    loseReasonTxt.text = (e.loseReason == "bomb")
                        ? "Một quả Bom Hẹn Giờ đã đếm về 0 và phát nổ!\nMẹo: Hãy ưu tiên ghép Bom hoặc dùng Bình Chuyển Hóa (+3 lượt Bom)."
                        : string.Format("Bạn đã hết lượt đi! (Đã thu thập {0}/{1} Nguyên Tố)\nMẹo: Ghép 4-5 viên tạo Ngọc Xúc Tác hoặc tận dụng Ô Mạch Ma Lực.", e.collected, lv.targetElements);
                    loseModal.SetActive(true);
                }
            }
        }

        void UpdateBoosterSlot(Button btn, Text cnt, Image bg, int left, bool active)
        {
            btn.interactable = left > 0 && !board.IsBusy;
            cnt.text = left.ToString();
            bg.color = active ? new Color(0.62f, 0.45f, 0.14f, 1f) : (left > 0 ? ColCardInner : new Color(0.11f, 0.10f, 0.16f, 0.6f));
        }

        void ShowToast(string msg, Color col)
        {
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(msg, col));
        }

        IEnumerator ToastRoutine(string msg, Color col)
        {
            toastBanner.text = msg;
            toastBanner.color = col;
            toastBanner.gameObject.SetActive(true);
            yield return new WaitForSeconds(2.0f);
            toastBanner.gameObject.SetActive(false);
        }

        // ============================================================ UI HELPERS
        GameObject MakeFullPanel(Transform parent, string name, Color col)
        {
            GameObject go = MakeRect(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image img = go.AddComponent<Image>();
            img.color = col;
            return go;
        }

        GameObject MakeModalBackdrop(string name, Vector2 boxSize, out Transform box)
        {
            GameObject overlay = MakeFullPanel(rootCanvas.transform, name, new Color(0.02f, 0.01f, 0.05f, 0.84f));
            Image card = MakeImage(overlay.transform, "DialogCard", ProceduralSprites.RoundedRect, ColCard);
            card.type = Image.Type.Sliced;
            SetRect(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, boxSize);
            Outline ol = card.gameObject.AddComponent<Outline>();
            ol.effectColor = ColGoldDim;
            ol.effectDistance = new Vector2(2f, -2f);
            box = card.transform;
            return overlay;
        }

        GameObject MakeRect(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            SetRect(rt, aMin, aMax, anchoredPos, sizeDelta);
            return go;
        }

        void SetRect(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        Image MakeImage(Transform parent, string name, Sprite sp, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Image img = go.AddComponent<Image>();
            img.sprite = sp;
            img.color = col;
            return img;
        }

        Text MakeText(Transform parent, string content, int size, Color col, FontStyle style)
        {
            GameObject go = new GameObject("Txt");
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Text t = go.AddComponent<Text>();
            t.font = uiFont;
            t.text = content;
            t.fontSize = size;
            t.color = col;
            t.fontStyle = style;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.65f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        Button MakeRoundedButton(Transform parent, string label, Color bgCol, int fontSize, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = MakeRect(parent, "Btn_" + label, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            Image img = go.AddComponent<Image>();
            img.sprite = ProceduralSprites.RoundedRect;
            img.type = Image.Type.Sliced;
            img.color = bgCol;

            Button b = go.AddComponent<Button>();
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            b.colors = cb;
            b.onClick.AddListener(onClick);

            Text txt = MakeText(go.transform, label, fontSize, Color.white, FontStyle.Bold);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-20f, -10f));
            return b;
        }
    }
}
