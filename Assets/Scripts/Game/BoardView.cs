using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using AlchemyMatch.Core;

namespace AlchemyMatch.Game
{
    public enum BoosterMode { None = 0, Hammer = 1, Swap = 2 }

    public class BoardView : MonoBehaviour
    {
        public MatchEngine Engine { get; private set; }
        public bool IsBusy { get; private set; }
        public BoosterMode ActiveBooster { get; private set; }

        public Action OnStateChanged;
        public Action<string, Color> OnBannerToast;

        class PieceNode
        {
            public int id;
            public GameObject root;
            public SpriteRenderer mainSr;
            public SpriteRenderer specialSr;
            public SpriteRenderer bombSr;
            public TextMesh bombText;
            public PieceKind kind;
            public int color;
            public Special special;
            public int bomb;
            public int elemType;
            public Vector3 baseScale = Vector3.one;
        }

        Transform boardRoot;
        SpriteRenderer[,] blockSrs;
        SpriteRenderer[,] chainSrs;
        SpriteRenderer[,] leylineSrs;
        Dictionary<int, PieceNode> nodes = new Dictionary<int, PieceNode>();
        SpriteRenderer selectSr;
        SpriteRenderer hintSrA, hintSrB;

        float cellSize = 1.0f;
        Vector2 origin;
        Font numberFont;
        int lastScreenW;
        int lastScreenH;

        bool hasSelection;
        int selX, selY;
        bool dragging;
        Vector2 dragStartWorld;
        float idleTimer;
        Move? currentHint;

        public void Initialize(Font dynFont)
        {
            numberFont = dynFont;
            GameObject rootGo = new GameObject("BoardRoot");
            rootGo.transform.SetParent(transform, false);
            boardRoot = rootGo.transform;
        }

        public void LoadLevel(LevelData lv)
        {
            StopAllCoroutines();
            IsBusy = false;
            ActiveBooster = BoosterMode.None;
            hasSelection = false;
            dragging = false;
            idleTimer = 0f;
            currentHint = null;

            ClearBoardVisuals();
            Engine = new MatchEngine(lv, Environment.TickCount ^ (lv.id * 997));
            BuildBoardVisuals();
            if (OnStateChanged != null) OnStateChanged();
        }

        public void SetBoosterMode(BoosterMode mode)
        {
            if (IsBusy || Engine == null || Engine.state != GameState.Playing) return;
            ActiveBooster = (ActiveBooster == mode) ? BoosterMode.None : mode;
            hasSelection = false;
            UpdateSelectionFrame();
            if (OnStateChanged != null) OnStateChanged();
        }

        public void TriggerTransmuteBooster()
        {
            if (IsBusy || Engine == null || Engine.state != GameState.Playing || Engine.transmuteLeft <= 0) return;
            ActiveBooster = BoosterMode.None;
            hasSelection = false;
            UpdateSelectionFrame();
            Engine.ClearEvents();
            if (Engine.UseTransmute())
            {
                if (SoundController.Instance != null) SoundController.Instance.SpecialBurst();
                if (OnBannerToast != null) OnBannerToast("BÌNH CHUYỂN HÓA: Xáo ngọc & +3 lượt Bom!", new Color(0.75f, 0.55f, 1f));
                StartCoroutine(PlayEventsRoutine());
            }
        }

        void ClearBoardVisuals()
        {
            nodes.Clear();
            if (boardRoot != null)
            {
                for (int i = boardRoot.childCount - 1; i >= 0; i--)
                    Destroy(boardRoot.GetChild(i).gameObject);
            }
        }

        Vector3 CellWorld(int x, int y)
        {
            return new Vector3(origin.x + x * cellSize, origin.y + (Engine.H - 1 - y) * cellSize, 0f);
        }

        bool WorldToCell(Vector2 wp, out int gx, out int gy)
        {
            gx = Mathf.RoundToInt((wp.x - origin.x) / cellSize);
            int invY = Mathf.RoundToInt((wp.y - origin.y) / cellSize);
            gy = Engine.H - 1 - invY;
            return gx >= 0 && gy >= 0 && gx < Engine.W && gy < Engine.H && !Engine.cells[gx, gy].hole;
        }

        void ComputeLayoutMetrics()
        {
            lastScreenW = Screen.width;
            lastScreenH = Screen.height;
            Camera cam = Camera.main;
            float ortho = cam != null ? cam.orthographicSize : 5.5f;
            float aspect = cam != null ? cam.aspect : (9f / 16f);
            float worldW = ortho * 2f * aspect;
            float worldH = ortho * 2f;

            // Dành khoảng trống cho Top HUD (24% trên) và Bottom Booster Bar (17% dưới)
            float usableW = worldW * 0.90f;
            float usableH = worldH * 0.56f;
            cellSize = Mathf.Min(usableW / Engine.W, usableH / (Engine.H + 0.55f));
            cellSize = Mathf.Clamp(cellSize, 0.52f, 1.08f);

            float centerY = -ortho * 0.05f;
            origin = new Vector2(
                -(Engine.W - 1) * cellSize * 0.5f,
                centerY - (Engine.H - 1) * cellSize * 0.5f
            );
        }

        void BuildBoardVisuals()
        {
            ComputeLayoutMetrics();
            int W = Engine.W, H = Engine.H;
            blockSrs = new SpriteRenderer[W, H];
            chainSrs = new SpriteRenderer[W, H];
            leylineSrs = new SpriteRenderer[W, H];

            // Khung nền bàn cờ tổng thể
            GameObject backdrop = new GameObject("BoardBackdrop");
            backdrop.transform.SetParent(boardRoot, false);
            backdrop.transform.position = new Vector3(0f, origin.y + (H - 1) * cellSize * 0.5f - cellSize * 0.08f, 0f);
            SpriteRenderer bdSr = backdrop.AddComponent<SpriteRenderer>();
            bdSr.sprite = ProceduralSprites.Tile(false);
            bdSr.color = new Color(0.06f, 0.05f, 0.11f, 0.88f);
            bdSr.sortingOrder = -5;
            backdrop.transform.localScale = new Vector3((W + 0.45f) * cellSize, (H + 0.75f) * cellSize, 1f);

            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    Cell c = Engine.cells[x, y];
                    if (c.hole) continue;
                    Vector3 pos = CellWorld(x, y);

                    // Ô nền bàn cờ
                    GameObject tileGo = new GameObject("Tile_" + x + "_" + y);
                    tileGo.transform.SetParent(boardRoot, false);
                    tileGo.transform.position = pos;
                    tileGo.transform.localScale = Vector3.one * (cellSize * 0.98f);
                    SpriteRenderer tSr = tileGo.AddComponent<SpriteRenderer>();
                    tSr.sprite = ProceduralSprites.Tile((x + y) % 2 == 0);
                    tSr.sortingOrder = 0;

                    // Ô Mạch Ma Lực (Leyline Tile)
                    if (c.leyline)
                    {
                        GameObject leyGo = new GameObject("Leyline_" + x + "_" + y);
                        leyGo.transform.SetParent(boardRoot, false);
                        leyGo.transform.position = pos;
                        leyGo.transform.localScale = Vector3.one * (cellSize * 0.94f);
                        SpriteRenderer lSr = leyGo.AddComponent<SpriteRenderer>();
                        lSr.sprite = ProceduralSprites.Leyline;
                        lSr.sortingOrder = 2;
                        leylineSrs[x, y] = lSr;
                    }

                    // Cổng Thu Thập ở đáy mỗi cột (ô đáy không bị lỗ chặn)
                    if (y == H - 1 || Engine.cells[x, y + 1].hole)
                    {
                        GameObject pGo = new GameObject("Portal_" + x + "_" + y);
                        pGo.transform.SetParent(boardRoot, false);
                        pGo.transform.position = pos + new Vector3(0f, -cellSize * 0.53f, 0f);
                        pGo.transform.localScale = Vector3.one * (cellSize * 0.85f);
                        SpriteRenderer pSr = pGo.AddComponent<SpriteRenderer>();
                        pSr.sprite = ProceduralSprites.Portal;
                        pSr.sortingOrder = 3;
                    }

                    // Lớp Băng / Đá Cứng
                    GameObject blkGo = new GameObject("Block_" + x + "_" + y);
                    blkGo.transform.SetParent(boardRoot, false);
                    blkGo.transform.position = pos;
                    blkGo.transform.localScale = Vector3.one * (cellSize * 0.96f);
                    SpriteRenderer bSr = blkGo.AddComponent<SpriteRenderer>();
                    bSr.sortingOrder = 14;
                    blockSrs[x, y] = bSr;

                    // Lớp Khóa Xích (nằm đè trên ngọc)
                    GameObject chGo = new GameObject("Chain_" + x + "_" + y);
                    chGo.transform.SetParent(boardRoot, false);
                    chGo.transform.position = pos;
                    chGo.transform.localScale = Vector3.one * (cellSize * 0.96f);
                    SpriteRenderer cSr = chGo.AddComponent<SpriteRenderer>();
                    cSr.sortingOrder = 18;
                    chainSrs[x, y] = cSr;

                    RefreshCellBlockers(x, y);

                    if (c.piece != null)
                    {
                        CreatePieceNode(c.piece, pos);
                    }
                }
            }

            selectSr = CreateOverlayFrame("SelectionFrame", new Color(1f, 0.92f, 0.35f, 1f), 26);
            hintSrA = CreateOverlayFrame("HintA", new Color(0.45f, 1f, 0.72f, 0.85f), 25);
            hintSrB = CreateOverlayFrame("HintB", new Color(0.45f, 1f, 0.72f, 0.85f), 25);
            selectSr.enabled = false;
            hintSrA.enabled = false;
            hintSrB.enabled = false;
        }

        SpriteRenderer CreateOverlayFrame(string name, Color col, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(boardRoot, false);
            go.transform.localScale = Vector3.one * (cellSize * 1.04f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.SelectFrame;
            sr.color = col;
            sr.sortingOrder = order;
            return sr;
        }

        void RefreshCellBlockers(int x, int y)
        {
            Cell c = Engine.cells[x, y];
            SpriteRenderer bSr = blockSrs[x, y];
            if (bSr != null)
            {
                if (c.ice > 0) { bSr.enabled = true; bSr.sprite = ProceduralSprites.Ice; }
                else if (c.rock > 0) { bSr.enabled = true; bSr.sprite = ProceduralSprites.Rock(c.rock); }
                else bSr.enabled = false;
            }
            SpriteRenderer cSr = chainSrs[x, y];
            if (cSr != null)
            {
                cSr.enabled = c.chain;
                cSr.sprite = ProceduralSprites.Chain;
            }
        }

        PieceNode CreatePieceNode(Piece p, Vector3 pos)
        {
            PieceNode n = new PieceNode();
            n.id = p.id;
            GameObject go = new GameObject("Piece_" + p.id);
            go.transform.SetParent(boardRoot, false);
            go.transform.position = pos;
            n.baseScale = Vector3.one * (cellSize * 0.92f);
            go.transform.localScale = n.baseScale;
            n.root = go;

            n.mainSr = go.AddComponent<SpriteRenderer>();
            n.mainSr.sortingOrder = 10;

            GameObject spGo = new GameObject("Special");
            spGo.transform.SetParent(go.transform, false);
            n.specialSr = spGo.AddComponent<SpriteRenderer>();
            n.specialSr.sortingOrder = 12;

            GameObject bmGo = new GameObject("BombBadge");
            bmGo.transform.SetParent(go.transform, false);
            bmGo.transform.localPosition = new Vector3(0.24f, -0.22f, 0f);
            bmGo.transform.localScale = Vector3.one * 0.68f;
            n.bombSr = bmGo.AddComponent<SpriteRenderer>();
            n.bombSr.sprite = ProceduralSprites.BombBadge;
            n.bombSr.sortingOrder = 20;

            GameObject txtGo = new GameObject("BombTimer");
            txtGo.transform.SetParent(bmGo.transform, false);
            txtGo.transform.localPosition = new Vector3(0f, -0.04f, 0f);
            n.bombText = txtGo.AddComponent<TextMesh>();
            if (numberFont != null)
            {
                n.bombText.font = numberFont;
                MeshRenderer mr = txtGo.GetComponent<MeshRenderer>();
                mr.sharedMaterial = numberFont.material;
                mr.sortingOrder = 22;
            }
            n.bombText.fontSize = 48;
            n.bombText.characterSize = 0.085f;
            n.bombText.anchor = TextAnchor.MiddleCenter;
            n.bombText.alignment = TextAlignment.Center;
            n.bombText.fontStyle = FontStyle.Bold;

            ApplyPieceAppearance(n, p.kind, p.color, p.special, p.bomb, p.elementType);
            nodes[p.id] = n;
            return n;
        }

        void ApplyPieceAppearance(PieceNode n, PieceKind kind, int color, Special sp, int bomb, int elemType)
        {
            n.kind = kind; n.color = color; n.special = sp; n.bomb = bomb; n.elemType = elemType;
            if (kind == PieceKind.Element)
            {
                n.mainSr.sprite = ProceduralSprites.Element(elemType);
                n.specialSr.enabled = false;
                n.bombSr.gameObject.SetActive(false);
                return;
            }
            if (sp == Special.Stone)
            {
                n.mainSr.sprite = ProceduralSprites.Stone;
                n.specialSr.enabled = false;
            }
            else
            {
                n.mainSr.sprite = ProceduralSprites.Gem(color);
                if (sp == Special.LineH) { n.specialSr.enabled = true; n.specialSr.sprite = ProceduralSprites.LineH; }
                else if (sp == Special.LineV) { n.specialSr.enabled = true; n.specialSr.sprite = ProceduralSprites.LineV; }
                else if (sp == Special.Flask) { n.specialSr.enabled = true; n.specialSr.sprite = ProceduralSprites.FlaskRing; }
                else n.specialSr.enabled = false;
            }

            if (bomb > 0)
            {
                n.bombSr.gameObject.SetActive(true);
                n.bombText.text = bomb.ToString();
                n.bombText.color = bomb <= 3 ? new Color(1f, 0.35f, 0.30f) : Color.white;
            }
            else
            {
                n.bombSr.gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------ Update: hiệu ứng nhịp thở, gợi ý & thao tác vuốt/chạm
        void Update()
        {
            if (Engine == null) return;
            if (!IsBusy && Screen.width > 0 && Screen.height > 0 && (Screen.width != lastScreenW || Screen.height != lastScreenH))
            {
                hasSelection = false;
                ClearBoardVisuals();
                BuildBoardVisuals();
            }
            AnimateAmbient();

            if (IsBusy || Engine.state != GameState.Playing) return;
            if (AlchemyGameUI.Instance != null && AlchemyGameUI.Instance.IsModalOpen) return;

            idleTimer += Time.deltaTime;
            if (idleTimer > 4.2f && !currentHint.HasValue)
            {
                currentHint = Engine.Hint();
            }
            UpdateHintVisuals();
            HandlePointerInput();
        }

        void AnimateAmbient()
        {
            float t = Time.time;
            foreach (KeyValuePair<int, PieceNode> kv in nodes)
            {
                PieceNode n = kv.Value;
                if (n.root == null) continue;
                if (n.kind == PieceKind.Element)
                {
                    float pulse = 1f + 0.055f * Mathf.Sin(t * 4.0f + n.id);
                    n.root.transform.localScale = n.baseScale * pulse;
                }
                else if (n.bomb > 0 && n.bomb <= 3)
                {
                    float warn = 1f + 0.08f * Mathf.Sin(t * 10f);
                    n.root.transform.localScale = n.baseScale * warn;
                }
                else if (n.special != Special.None)
                {
                    float glow = 1f + 0.04f * Mathf.Sin(t * 5.2f + n.id);
                    n.root.transform.localScale = n.baseScale * glow;
                }
            }
            if (leylineSrs != null)
            {
                for (int x = 0; x < Engine.W; x++)
                    for (int y = 0; y < Engine.H; y++)
                        if (leylineSrs[x, y] != null)
                            leylineSrs[x, y].transform.Rotate(0f, 0f, 18f * Time.deltaTime);
            }
        }

        void UpdateHintVisuals()
        {
            if (hintSrA == null || hintSrB == null) return;
            if (!currentHint.HasValue || hasSelection || ActiveBooster != BoosterMode.None)
            {
                hintSrA.enabled = false;
                hintSrB.enabled = false;
                return;
            }
            Move m = currentHint.Value;
            hintSrA.enabled = true;
            hintSrB.enabled = true;
            hintSrA.transform.position = CellWorld(m.x1, m.y1);
            hintSrB.transform.position = CellWorld(m.x2, m.y2);
            float a = 0.45f + 0.45f * Mathf.Sin(Time.time * 5.5f);
            Color c = new Color(0.45f, 1f, 0.72f, a);
            hintSrA.color = c;
            hintSrB.color = c;
            hintSrA.transform.localScale = Vector3.one * (cellSize * (1.02f + 0.06f * Mathf.Sin(Time.time * 5.5f)));
            hintSrB.transform.localScale = hintSrA.transform.localScale;
        }

        void UpdateSelectionFrame()
        {
            if (selectSr == null) return;
            if (hasSelection)
            {
                selectSr.enabled = true;
                selectSr.transform.position = CellWorld(selX, selY);
            }
            else selectSr.enabled = false;
        }

        bool IsPointerBlockedByUI()
        {
            if (EventSystem.current == null) return false;
            if (Input.touchCount > 0)
                return EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
            return EventSystem.current.IsPointerOverGameObject();
        }

        void HandlePointerInput()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            if (Input.GetMouseButtonDown(0))
            {
                if (IsPointerBlockedByUI()) return;
                Vector2 wp = cam.ScreenToWorldPoint(Input.mousePosition);
                int gx, gy;
                if (!WorldToCell(wp, out gx, out gy))
                {
                    hasSelection = false;
                    UpdateSelectionFrame();
                    return;
                }

                idleTimer = 0f;
                currentHint = null;

                // Chế độ Búa Giả Kim: chạm 1 ô là đập ngay!
                if (ActiveBooster == BoosterMode.Hammer)
                {
                    ExecuteHammer(gx, gy);
                    return;
                }

                if (!Engine.CanSwapCell(gx, gy))
                {
                    hasSelection = false;
                    UpdateSelectionFrame();
                    return;
                }

                // Nếu đã chọn 1 ô kề bên trước đó -> thực hiện đổi chỗ ngay!
                if (hasSelection && Mathf.Abs(gx - selX) + Mathf.Abs(gy - selY) == 1)
                {
                    int ax = selX, ay = selY;
                    hasSelection = false;
                    UpdateSelectionFrame();
                    ExecuteSwapOrBooster(ax, ay, gx, gy);
                    return;
                }

                hasSelection = true;
                selX = gx; selY = gy;
                dragging = true;
                dragStartWorld = wp;
                UpdateSelectionFrame();
                if (SoundController.Instance != null) SoundController.Instance.Click();
            }

            if (Input.GetMouseButton(0) && dragging && hasSelection)
            {
                Vector2 wp = cam.ScreenToWorldPoint(Input.mousePosition);
                Vector2 delta = wp - dragStartWorld;
                if (delta.magnitude > cellSize * 0.26f)
                {
                    dragging = false;
                    int tx = selX, ty = selY;
                    if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                        tx += (delta.x > 0f) ? 1 : -1;
                    else
                        ty += (delta.y > 0f) ? -1 : 1; // Vuốt lên (+Y) = giảm chỉ số hàng y!

                    int ax = selX, ay = selY;
                    hasSelection = false;
                    UpdateSelectionFrame();
                    if (tx >= 0 && ty >= 0 && tx < Engine.W && ty < Engine.H && Engine.CanSwapCell(tx, ty))
                    {
                        ExecuteSwapOrBooster(ax, ay, tx, ty);
                    }
                }
            }

            if (Input.GetMouseButtonUp(0))
            {
                dragging = false;
            }
        }

        void ExecuteHammer(int gx, int gy)
        {
            Engine.ClearEvents();
            if (Engine.UseHammer(gx, gy))
            {
                ActiveBooster = BoosterMode.None;
                if (SoundController.Instance != null) SoundController.Instance.SpecialBurst();
                SpawnBurstEffect(CellWorld(gx, gy), new Color(1f, 0.85f, 0.35f), 14);
                StartCoroutine(PlayEventsRoutine());
            }
        }

        void ExecuteSwapOrBooster(int x1, int y1, int x2, int y2)
        {
            Engine.ClearEvents();
            if (ActiveBooster == BoosterMode.Swap)
            {
                if (Engine.UseSwapPotion(x1, y1, x2, y2))
                {
                    ActiveBooster = BoosterMode.None;
                    if (SoundController.Instance != null) SoundController.Instance.Click();
                    StartCoroutine(PlayEventsRoutine());
                }
                return;
            }
            Engine.TrySwap(x1, y1, x2, y2);
            StartCoroutine(PlayEventsRoutine());
        }

        // ------------------------------------------------------------ Diễn hoạt chuỗi sự kiện mượt mà
        IEnumerator PlayEventsRoutine()
        {
            IsBusy = true;
            if (OnStateChanged != null) OnStateChanged();

            List<Ev> evs = new List<Ev>(Engine.events);
            Engine.ClearEvents();

            for (int i = 0; i < evs.Count; i++)
            {
                Ev ev = evs[i];
                switch (ev.type)
                {
                    case EvType.Swap:
                    case EvType.SwapBack:
                        yield return StartCoroutine(AnimMoveItems(ev.items, 0.14f));
                        break;

                    case EvType.Leyline:
                        foreach (EvItem it in ev.items)
                        {
                            SpawnBeamEffect(CellWorld(it.x0, it.y0), CellWorld(it.x1, it.y1), new Color(1f, 0.88f, 0.28f));
                            SpawnFloatingText(CellWorld(it.x0, it.y0), "MẠCH MA LỰC!", new Color(1f, 0.88f, 0.3f));
                        }
                        if (SoundController.Instance != null) SoundController.Instance.SpecialBurst();
                        yield return new WaitForSeconds(0.14f);
                        break;

                    case EvType.Clear:
                        if (SoundController.Instance != null) SoundController.Instance.Match(Mathf.Max(1, ev.cascade));
                        if (ev.cascade >= 2 && ev.items.Count > 0)
                        {
                            Vector3 mid = CellWorld(ev.items[0].x0, ev.items[0].y0);
                            SpawnFloatingText(mid + Vector3.up * 0.25f, "COMBO x" + ev.cascade + "!", new Color(1f, 0.86f, 0.25f));
                        }
                        yield return StartCoroutine(AnimClearItems(ev.items));
                        break;

                    case EvType.Block:
                        foreach (EvItem it in ev.items)
                        {
                            SpawnBurstEffect(CellWorld(it.x0, it.y0), it.aux == 1 ? new Color(0.55f, 0.92f, 1f) : new Color(0.85f, 0.65f, 0.45f), 8);
                        }
                        SyncAllBlockersFromImmediateState(ev.items);
                        break;

                    case EvType.Create:
                        foreach (EvItem it in ev.items)
                        {
                            Piece dummy = new Piece { id = it.id, kind = it.kind, color = it.color, special = it.special, bomb = it.bomb, elementType = it.elementType };
                            PieceNode nn = CreatePieceNode(dummy, CellWorld(it.x0, it.y0));
                            StartCoroutine(PopScaleRoutine(nn.root.transform, nn.baseScale));
                            SpawnBurstEffect(CellWorld(it.x0, it.y0), new Color(1f, 0.95f, 0.55f), 10);
                        }
                        if (SoundController.Instance != null) SoundController.Instance.SpecialBurst();
                        yield return new WaitForSeconds(0.08f);
                        break;

                    case EvType.Fall:
                        yield return StartCoroutine(AnimMoveItems(ev.items, 0.11f));
                        break;

                    case EvType.Collect:
                        if (SoundController.Instance != null) SoundController.Instance.CollectElement();
                        foreach (EvItem it in ev.items)
                        {
                            Vector3 wp = CellWorld(it.x0, it.y0);
                            SpawnFloatingText(wp, "+NGUYÊN TỐ!", new Color(1f, 0.9f, 0.3f));
                            SpawnBurstEffect(wp, new Color(1f, 0.85f, 0.25f), 14);
                            PieceNode cn;
                            if (nodes.TryGetValue(it.id, out cn))
                            {
                                nodes.Remove(it.id);
                                StartCoroutine(FlyCollectRoutine(cn.root));
                            }
                        }
                        if (OnStateChanged != null) OnStateChanged();
                        yield return new WaitForSeconds(0.16f);
                        break;

                    case EvType.Spawn:
                        yield return StartCoroutine(AnimSpawnItems(ev.items));
                        break;

                    case EvType.Cauldron:
                        if (SoundController.Instance != null) SoundController.Instance.SpecialBurst();
                        if (OnBannerToast != null) OnBannerToast("LÒ LUYỆN ĐẦY: Triệu hồi Tia Xúc Tác!", new Color(1f, 0.85f, 0.28f));
                        foreach (EvItem it in ev.items)
                        {
                            PieceNode cn;
                            if (nodes.TryGetValue(it.id, out cn))
                            {
                                ApplyPieceAppearance(cn, it.kind, it.color, it.special, it.aux == 1 ? it.value : it.bomb, it.elementType);
                                StartCoroutine(PopScaleRoutine(cn.root.transform, cn.baseScale));
                                SpawnBurstEffect(CellWorld(it.x0, it.y0), new Color(0.95f, 0.65f, 1f), 12);
                            }
                        }
                        yield return new WaitForSeconds(0.16f);
                        break;

                    case EvType.BombTick:
                    case EvType.Transmute:
                        foreach (EvItem it in ev.items)
                        {
                            PieceNode bn;
                            if (nodes.TryGetValue(it.id, out bn))
                                ApplyPieceAppearance(bn, bn.kind, bn.color, bn.special, it.value, bn.elemType);
                        }
                        break;

                    case EvType.BombNew:
                        foreach (EvItem it in ev.items)
                        {
                            PieceNode bn;
                            if (nodes.TryGetValue(it.id, out bn))
                            {
                                ApplyPieceAppearance(bn, bn.kind, bn.color, bn.special, it.value, bn.elemType);
                                SpawnBurstEffect(CellWorld(it.x0, it.y0), new Color(1f, 0.35f, 0.25f), 10);
                                SpawnFloatingText(CellWorld(it.x0, it.y0), "BOM HẸN GIỜ!", new Color(1f, 0.4f, 0.35f));
                            }
                        }
                        yield return new WaitForSeconds(0.12f);
                        break;

                    case EvType.BossHazard:
                        foreach (EvItem it in ev.items)
                        {
                            Vector3 hp = CellWorld(it.x0, it.y0);
                            if (it.aux == 1 || it.aux == 2)
                            {
                                // Xóa ngọc đang đứng tại ô vừa bị đóng băng / hóa đá
                                RemoveNodeAtPosition(hp);
                            }
                            RefreshCellBlockers(it.x0, it.y0);
                            string msg = it.aux == 1 ? "BOSS ĐÓNG BĂNG!" : (it.aux == 2 ? "BOSS HÓA ĐÁ!" : "BOSS TRÓI XÍCH!");
                            SpawnFloatingText(hp, msg, new Color(1f, 0.55f, 0.3f));
                            SpawnBurstEffect(hp, new Color(0.85f, 0.45f, 1f), 10);
                        }
                        yield return new WaitForSeconds(0.15f);
                        break;

                    case EvType.Shuffle:
                        if (OnBannerToast != null) OnBannerToast("Tự động xáo trộn bàn cờ!", new Color(0.55f, 0.92f, 1f));
                        yield return StartCoroutine(AnimMoveItems(ev.items, 0.26f));
                        break;
                }
            }

            // Đồng bộ cuối cùng với trạng thái chuẩn của Engine để không bao giờ lệch hình ảnh
            HardSyncWithEngine();
            IsBusy = false;
            idleTimer = 0f;
            if (OnStateChanged != null) OnStateChanged();
        }

        void RemoveNodeAtPosition(Vector3 wp)
        {
            int removeId = -1;
            foreach (KeyValuePair<int, PieceNode> kv in nodes)
            {
                if (kv.Value.root != null && Vector3.Distance(kv.Value.root.transform.position, wp) < cellSize * 0.25f)
                { removeId = kv.Key; break; }
            }
            if (removeId >= 0)
            {
                if (nodes[removeId].root != null) Destroy(nodes[removeId].root);
                nodes.Remove(removeId);
            }
        }

        void SyncAllBlockersFromImmediateState(List<EvItem> items)
        {
            foreach (EvItem it in items)
            {
                int x = it.x0, y = it.y0;
                if (it.aux == 3 && chainSrs[x, y] != null) chainSrs[x, y].enabled = false;
                else if (blockSrs[x, y] != null)
                {
                    if (it.value <= 0) blockSrs[x, y].enabled = false;
                    else if (it.aux == 2) blockSrs[x, y].sprite = ProceduralSprites.Rock(it.value);
                }
            }
        }

        void HardSyncWithEngine()
        {
            HashSet<int> alive = new HashSet<int>();
            for (int y = 0; y < Engine.H; y++)
            {
                for (int x = 0; x < Engine.W; x++)
                {
                    Cell c = Engine.cells[x, y];
                    if (c.hole) continue;
                    RefreshCellBlockers(x, y);
                    if (c.piece != null)
                    {
                        alive.Add(c.piece.id);
                        PieceNode n;
                        Vector3 wp = CellWorld(x, y);
                        if (!nodes.TryGetValue(c.piece.id, out n) || n.root == null)
                        {
                            n = CreatePieceNode(c.piece, wp);
                        }
                        else
                        {
                            n.root.transform.position = wp;
                            n.root.transform.localScale = n.baseScale;
                            ApplyPieceAppearance(n, c.piece.kind, c.piece.color, c.piece.special, c.piece.bomb, c.piece.elementType);
                        }
                    }
                }
            }
            List<int> stale = new List<int>();
            foreach (KeyValuePair<int, PieceNode> kv in nodes)
                if (!alive.Contains(kv.Key)) stale.Add(kv.Key);
            foreach (int id in stale)
            {
                if (nodes[id].root != null) Destroy(nodes[id].root);
                nodes.Remove(id);
            }
        }

        IEnumerator AnimMoveItems(List<EvItem> items, float duration)
        {
            if (items.Count == 0) yield break;
            List<PieceNode> list = new List<PieceNode>();
            List<Vector3> starts = new List<Vector3>();
            List<Vector3> ends = new List<Vector3>();
            foreach (EvItem it in items)
            {
                PieceNode n;
                if (nodes.TryGetValue(it.id, out n) && n.root != null)
                {
                    list.Add(n);
                    starts.Add(n.root.transform.position);
                    ends.Add(CellWorld(it.x1, it.y1));
                }
            }
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
                for (int i = 0; i < list.Count; i++)
                    if (list[i].root != null) list[i].root.transform.position = Vector3.Lerp(starts[i], ends[i], u);
                yield return null;
            }
            for (int i = 0; i < list.Count; i++)
                if (list[i].root != null) list[i].root.transform.position = ends[i];
        }

        IEnumerator AnimClearItems(List<EvItem> items)
        {
            List<PieceNode> dying = new List<PieceNode>();
            foreach (EvItem it in items)
            {
                Color col = (it.color >= 0 && it.color < 6) ? ProceduralSprites.GemColors[it.color] : Color.white;
                SpawnBurstEffect(CellWorld(it.x0, it.y0), col, 6);
                PieceNode n;
                if (nodes.TryGetValue(it.id, out n))
                {
                    dying.Add(n);
                    nodes.Remove(it.id);
                }
            }
            float dur = 0.13f, t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float s = 1f - Mathf.Clamp01(t / dur);
                for (int i = 0; i < dying.Count; i++)
                    if (dying[i].root != null) dying[i].root.transform.localScale = dying[i].baseScale * s;
                yield return null;
            }
            for (int i = 0; i < dying.Count; i++)
                if (dying[i].root != null) Destroy(dying[i].root);
        }

        IEnumerator AnimSpawnItems(List<EvItem> items)
        {
            List<PieceNode> created = new List<PieceNode>();
            List<Vector3> starts = new List<Vector3>();
            List<Vector3> ends = new List<Vector3>();
            foreach (EvItem it in items)
            {
                Vector3 end = CellWorld(it.x1, it.y1);
                Vector3 start = end + new Vector3(0f, cellSize * 0.9f, 0f);
                Piece dummy = new Piece { id = it.id, kind = it.kind, color = it.color, special = it.special, bomb = it.bomb, elementType = it.elementType };
                PieceNode n = CreatePieceNode(dummy, start);
                created.Add(n); starts.Add(start); ends.Add(end);
            }
            float dur = 0.11f, t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                for (int i = 0; i < created.Count; i++)
                    if (created[i].root != null) created[i].root.transform.position = Vector3.Lerp(starts[i], ends[i], u);
                yield return null;
            }
            for (int i = 0; i < created.Count; i++)
                if (created[i].root != null) created[i].root.transform.position = ends[i];
        }

        IEnumerator PopScaleRoutine(Transform tr, Vector3 targetScale)
        {
            float dur = 0.18f, t = 0f;
            while (t < dur && tr != null)
            {
                t += Time.deltaTime;
                float u = t / dur;
                float s = u < 0.55f ? Mathf.Lerp(0.2f, 1.25f, u / 0.55f) : Mathf.Lerp(1.25f, 1.0f, (u - 0.55f) / 0.45f);
                tr.localScale = targetScale * s;
                yield return null;
            }
            if (tr != null) tr.localScale = targetScale;
        }

        IEnumerator FlyCollectRoutine(GameObject go)
        {
            if (go == null) yield break;
            Vector3 start = go.transform.position;
            Vector3 end = new Vector3(0f, Camera.main != null ? Camera.main.orthographicSize * 0.72f : 3.8f, 0f);
            Vector3 startScale = go.transform.localScale;
            float dur = 0.36f, t = 0f;
            while (t < dur && go != null)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / dur);
                go.transform.position = Vector3.Lerp(start, end, u) + Vector3.left * Mathf.Sin(u * Mathf.PI) * 0.45f;
                go.transform.localScale = startScale * Mathf.Lerp(1.15f, 0.35f, u);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        // ------------------------------------------------------------ Hiệu ứng hạt nổ, tia ma lực & chữ bay
        void SpawnBurstEffect(Vector3 pos, Color col, int count)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject p = new GameObject("Spark");
                p.transform.SetParent(boardRoot, false);
                p.transform.position = pos;
                p.transform.localScale = Vector3.one * (cellSize * UnityEngine.Random.Range(0.16f, 0.28f));
                SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralSprites.SoftCircle;
                sr.color = Color.Lerp(col, Color.white, 0.35f);
                sr.sortingOrder = 30;
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(1.2f, 3.2f) * cellSize;
                StartCoroutine(SparkRoutine(p.transform, sr, new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * spd));
            }
        }

        IEnumerator SparkRoutine(Transform tr, SpriteRenderer sr, Vector3 vel)
        {
            float dur = 0.28f, t = 0f;
            Color c0 = sr.color;
            Vector3 s0 = tr.localScale;
            while (t < dur && tr != null)
            {
                t += Time.deltaTime;
                tr.position += vel * Time.deltaTime;
                float u = t / dur;
                sr.color = new Color(c0.r, c0.g, c0.b, 1f - u);
                tr.localScale = s0 * (1f - u * 0.7f);
                yield return null;
            }
            if (tr != null) Destroy(tr.gameObject);
        }

        void SpawnBeamEffect(Vector3 from, Vector3 to, Color col)
        {
            GameObject b = new GameObject("LeylineBeam");
            b.transform.SetParent(boardRoot, false);
            Vector3 diff = to - from;
            b.transform.position = (from + to) * 0.5f;
            b.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
            b.transform.localScale = new Vector3(diff.magnitude, cellSize * 0.28f, 1f);
            SpriteRenderer sr = b.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.RoundedRect;
            sr.color = col;
            sr.sortingOrder = 31;
            StartCoroutine(FadeOutDestroy(b, sr, 0.26f));
        }

        IEnumerator FadeOutDestroy(GameObject go, SpriteRenderer sr, float dur)
        {
            float t = 0f; Color c0 = sr.color;
            while (t < dur && go != null)
            {
                t += Time.deltaTime;
                sr.color = new Color(c0.r, c0.g, c0.b, 1f - t / dur);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        void SpawnFloatingText(Vector3 pos, string msg, Color col)
        {
            if (numberFont == null) return;
            GameObject go = new GameObject("FloatTxt");
            go.transform.SetParent(boardRoot, false);
            go.transform.position = pos;
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.font = numberFont;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = numberFont.material;
            mr.sortingOrder = 35;
            tm.text = msg;
            tm.fontSize = 42;
            tm.characterSize = 0.055f * cellSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.fontStyle = FontStyle.Bold;
            tm.color = col;
            StartCoroutine(FloatTextRoutine(go.transform, tm));
        }

        IEnumerator FloatTextRoutine(Transform tr, TextMesh tm)
        {
            float dur = 0.65f, t = 0f;
            Color c0 = tm.color;
            while (t < dur && tr != null)
            {
                t += Time.deltaTime;
                tr.position += Vector3.up * (0.9f * cellSize * Time.deltaTime);
                tm.color = new Color(c0.r, c0.g, c0.b, 1f - Mathf.Pow(t / dur, 1.5f));
                yield return null;
            }
            if (tr != null) Destroy(tr.gameObject);
        }
    }
}
