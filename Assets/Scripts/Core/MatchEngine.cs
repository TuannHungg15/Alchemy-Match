// Alchemy Match - lõi luật chơi (không phụ thuộc Unity). Viết theo C# 5.
// Engine tính toàn bộ kết quả của một nước đi và trả về danh sách sự kiện (Ev) để lớp hiển thị diễn hoạt.
// Cùng engine này được bot mô phỏng dùng để ước lượng tỉ lệ thắng thực nghiệm của từng level.
using System;
using System.Collections.Generic;

namespace AlchemyMatch.Core
{
    public enum Special { None = 0, LineH = 1, LineV = 2, Flask = 3, Stone = 4 }
    public enum PieceKind { Gem = 0, Element = 1 }
    public enum GameState { Playing = 0, Won = 1, Lost = 2 }
    public enum EvType
    {
        Swap, SwapBack, Clear, Create, Fall, Spawn, Block, Collect,
        BombTick, BombNew, Shuffle, Leyline, Cauldron, BossHazard, Transmute
    }

    public class Piece
    {
        public int id;
        public PieceKind kind;
        public int color;          // 0..5, -1 cho Đá Triết Gia (Stone), -2 cho Element
        public Special special;
        public int bomb;           // >0: Bom hẹn giờ, giá trị = số lượt còn lại
        public int elementType;    // chỉ dùng cho Element (0..5)
        public Piece Clone() { return (Piece)MemberwiseClone(); }
    }

    public class Cell
    {
        public bool hole;
        public int ice;            // 1 hit
        public int rock;           // 2 hit
        public bool chain;         // xích trên ngọc
        public bool leyline;       // Ô Mạch Ma Lực (nền ô cộng hưởng giả kim)
        public Piece piece;
        public bool Solid { get { return hole || ice > 0 || rock > 0; } }
        public Cell Clone()
        {
            Cell c = (Cell)MemberwiseClone();
            if (piece != null) c.piece = piece.Clone();
            return c;
        }
    }

    public struct Move
    {
        public int x1, y1, x2, y2;
        public Move(int ax, int ay, int bx, int by) { x1 = ax; y1 = ay; x2 = bx; y2 = by; }
    }

    public class EvItem
    {
        public int id;
        public int x0, y0, x1, y1;
        public PieceKind kind;
        public int color;
        public Special special;
        public int bomb;
        public int elementType;
        public int value;   // Block: HP còn lại; BombTick: timer mới; Cauldron: +timer
        public int aux;     // Block/BossHazard: 1 băng, 2 đá, 3 xích
    }

    public class Ev
    {
        public EvType type;
        public int cascade;
        public List<EvItem> items = new List<EvItem>();
        public Ev(EvType t) { type = t; }
    }

    public class MatchEngine
    {
        public readonly LevelData level;
        public readonly int W, H, colorCount;
        public Cell[,] cells;
        public bool record = true;
        public List<Ev> events = new List<Ev>();

        public GameState state = GameState.Playing;
        public string loseReason = "";
        public int movesLeft, movesMade, collected, elementsSpawned, score;
        public int hammerLeft, swapLeft, transmuteLeft;
        public int bombsSpawned, bossHazardsSpawned;
        public int cauldron;
        public int lastCascade;

        // thống kê cho bot / báo cáo
        public int statCleared, statBlockHits, statBombsDefused, statSpecialsMade, statShuffles, statCascadesTotal, statLeylines, statCauldrons;

        public static int LineFrom = 4, FlaskFrom = 14, StoneFrom = 24;

        Random rng;
        int nextId = 1;
        int movesSinceElement;
        bool[,] bombFlag;

        public MatchEngine(LevelData lv, int seed)
        {
            level = lv;
            W = Math.Max(4, Math.Min(12, lv.width));
            H = Math.Max(4, Math.Min(12, lv.height));
            colorCount = Math.Max(3, Math.Min(6, lv.colors));
            rng = new Random(seed);
            movesLeft = lv.moves;
            hammerLeft = lv.hammer;
            swapLeft = lv.swap;
            transmuteLeft = lv.transmute;
            Init();
        }

        MatchEngine(MatchEngine o, int seed)
        {
            level = o.level; W = o.W; H = o.H; colorCount = o.colorCount;
            cells = new Cell[W, H];
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) cells[x, y] = o.cells[x, y].Clone();
            record = false;
            state = o.state; loseReason = o.loseReason; movesLeft = o.movesLeft; movesMade = o.movesMade;
            collected = o.collected; elementsSpawned = o.elementsSpawned; score = o.score;
            hammerLeft = o.hammerLeft; swapLeft = o.swapLeft; transmuteLeft = o.transmuteLeft;
            bombsSpawned = o.bombsSpawned; bossHazardsSpawned = o.bossHazardsSpawned; cauldron = o.cauldron;
            statCleared = o.statCleared; statBlockHits = o.statBlockHits; statBombsDefused = o.statBombsDefused;
            statSpecialsMade = o.statSpecialsMade; statShuffles = o.statShuffles; statCascadesTotal = o.statCascadesTotal;
            statLeylines = o.statLeylines; statCauldrons = o.statCauldrons;
            nextId = o.nextId; movesSinceElement = o.movesSinceElement;
            rng = new Random(seed);
        }

        /// <summary>Bản sao sâu (dùng cho bot thử nước đi). Không ghi sự kiện.</summary>
        public MatchEngine Clone(int seed) { return new MatchEngine(this, seed); }

        // ------------------------------------------------------------ khởi tạo
        public int ElementTypeIndex(int k)
        {
            string[] t = level.elementTypes;
            if (t == null || t.Length == 0) return k % 3;
            string n = t[k % t.Length];
            for (int i = 0; i < Calc.ElementNames.Length; i++)
                if (string.Equals(Calc.ElementNames[i], n, StringComparison.OrdinalIgnoreCase)) return i;
            return k % 6;
        }

        void Init()
        {
            cells = new Cell[W, H];
            bombFlag = new bool[W, H];
            int elemCount = 0;
            for (int y = 0; y < H; y++)
            {
                string row = (level.layout != null && y < level.layout.Length && level.layout[y] != null) ? level.layout[y] : "";
                for (int x = 0; x < W; x++)
                {
                    char ch = x < row.Length ? row[x] : '.';
                    Cell c = new Cell();
                    cells[x, y] = c;
                    switch (ch)
                    {
                        case '#': c.hole = true; break;
                        case 'I': c.ice = 1; break;
                        case 'R': c.rock = 2; break;
                        case 'C': c.chain = true; break;
                        case 'L': c.leyline = true; break;
                        case 'B': bombFlag[x, y] = true; break;
                        case 'E':
                            Piece e = new Piece();
                            e.id = nextId++; e.kind = PieceKind.Element; e.color = -2;
                            e.elementType = ElementTypeIndex(elemCount);
                            c.piece = e; elemCount++;
                            break;
                    }
                }
            }
            elementsSpawned = elemCount;
            for (int attempt = 0; attempt < 60; attempt++)
            {
                FillColors();
                if (HasValidMove()) break;
            }
            bombFlag = null;
        }

        void FillColors()
        {
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    Cell c = cells[x, y];
                    if (c.Solid) continue;
                    if (c.piece != null && c.piece.kind == PieceKind.Element) continue;
                    List<int> allowed = new List<int>();
                    for (int k = 0; k < colorCount; k++) allowed.Add(k);
                    if (x >= 2 && GemColor(x - 1, y) >= 0 && GemColor(x - 1, y) == GemColor(x - 2, y)) allowed.Remove(GemColor(x - 1, y));
                    if (y >= 2 && GemColor(x, y - 1) >= 0 && GemColor(x, y - 1) == GemColor(x, y - 2)) allowed.Remove(GemColor(x, y - 1));
                    if (allowed.Count == 0) allowed.Add(rng.Next(colorCount));
                    int col = allowed[rng.Next(allowed.Count)];
                    if (c.piece == null)
                    {
                        Piece p = new Piece();
                        p.id = nextId++; p.kind = PieceKind.Gem; p.color = col;
                        if (bombFlag != null && bombFlag[x, y]) p.bomb = Math.Max(2, level.bombTimer);
                        c.piece = p;
                    }
                    else
                    {
                        c.piece.color = col;
                    }
                }
            }
        }

        int GemColor(int x, int y)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return -9;
            Piece p = cells[x, y].piece;
            if (p == null || p.kind != PieceKind.Gem) return -9;
            return p.color;
        }

        bool In(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H; }

        void Log(Ev e) { if (record) events.Add(e); }

        public void ClearEvents() { events.Clear(); }

        public int CountElementsOnBoard()
        {
            int n = 0;
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
                if (cells[x, y].piece != null && cells[x, y].piece.kind == PieceKind.Element) n++;
            return n;
        }

        /// <summary>Tổng độ sâu (hàng y) của các Element còn trên bàn - dùng cho heuristic của bot.</summary>
        public int ElementDepthSum()
        {
            int n = 0;
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
                if (cells[x, y].piece != null && cells[x, y].piece.kind == PieceKind.Element) n += y;
            return n;
        }

        public int MinBombTimer()
        {
            int m = 99;
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
            {
                Piece p = cells[x, y].piece;
                if (p != null && p.bomb > 0 && p.bomb < m) m = p.bomb;
            }
            return m;
        }

        // ------------------------------------------------------------ tìm match
        bool Matchable(int x, int y)
        {
            if (!In(x, y)) return false;
            Cell c = cells[x, y];
            if (c.Solid || c.piece == null) return false;
            return c.piece.kind == PieceKind.Gem && c.piece.color >= 0;
        }

        class Run { public bool horiz; public int color; public List<int> idx = new List<int>(); }
        class Group { public int color; public HashSet<int> cells = new HashSet<int>(); public List<Run> runs = new List<Run>(); }
        class Creation { public int idx; public Special special; public int color; }

        List<Group> FindGroups()
        {
            List<Run> runs = new List<Run>();
            for (int y = 0; y < H; y++)
            {
                int x = 0;
                while (x < W)
                {
                    if (Matchable(x, y))
                    {
                        int col = cells[x, y].piece.color; int len = 1;
                        while (x + len < W && Matchable(x + len, y) && cells[x + len, y].piece.color == col) len++;
                        if (len >= 3)
                        {
                            Run r = new Run(); r.horiz = true; r.color = col;
                            for (int k = 0; k < len; k++) r.idx.Add(y * W + x + k);
                            runs.Add(r);
                        }
                        x += len;
                    }
                    else x++;
                }
            }
            for (int x = 0; x < W; x++)
            {
                int y = 0;
                while (y < H)
                {
                    if (Matchable(x, y))
                    {
                        int col = cells[x, y].piece.color; int len = 1;
                        while (y + len < H && Matchable(x, y + len) && cells[x, y + len].piece.color == col) len++;
                        if (len >= 3)
                        {
                            Run r = new Run(); r.horiz = false; r.color = col;
                            for (int k = 0; k < len; k++) r.idx.Add((y + k) * W + x);
                            runs.Add(r);
                        }
                        y += len;
                    }
                    else y++;
                }
            }
            List<Group> groups = new List<Group>();
            foreach (Run r in runs)
            {
                List<Group> touch = new List<Group>();
                foreach (Group g in groups)
                {
                    if (g.color != r.color) continue;
                    bool hit = false;
                    foreach (int i in r.idx) { if (g.cells.Contains(i)) { hit = true; break; } }
                    if (hit) touch.Add(g);
                }
                Group target;
                if (touch.Count == 0) { target = new Group(); target.color = r.color; groups.Add(target); }
                else
                {
                    target = touch[0];
                    for (int t = 1; t < touch.Count; t++)
                    {
                        foreach (int i in touch[t].cells) target.cells.Add(i);
                        target.runs.AddRange(touch[t].runs);
                        groups.Remove(touch[t]);
                    }
                }
                target.runs.Add(r);
                foreach (int i in r.idx) target.cells.Add(i);
            }
            return groups;
        }

        bool CellInMatch(int x, int y)
        {
            if (!Matchable(x, y)) return false;
            int col = cells[x, y].piece.color;
            int l = 1, i = x - 1;
            while (i >= 0 && Matchable(i, y) && cells[i, y].piece.color == col) { l++; i--; }
            i = x + 1;
            while (i < W && Matchable(i, y) && cells[i, y].piece.color == col) { l++; i++; }
            if (l >= 3) return true;
            l = 1; i = y - 1;
            while (i >= 0 && Matchable(x, i) && cells[x, i].piece.color == col) { l++; i--; }
            i = y + 1;
            while (i < H && Matchable(x, i) && cells[x, i].piece.color == col) { l++; i++; }
            return l >= 3;
        }

        // ------------------------------------------------------------ nước đi hợp lệ
        public bool CanSwapCell(int x, int y)
        {
            if (!In(x, y)) return false;
            Cell c = cells[x, y];
            if (c.Solid || c.chain || c.piece == null) return false;
            return c.piece.kind == PieceKind.Gem;
        }

        bool PairMakesMove(int x1, int y1, int x2, int y2)
        {
            if (!CanSwapCell(x1, y1) || !CanSwapCell(x2, y2)) return false;
            Piece a = cells[x1, y1].piece, b = cells[x2, y2].piece;
            if (a.special != Special.None || b.special != Special.None) return true;
            cells[x1, y1].piece = b; cells[x2, y2].piece = a;
            bool ok = CellInMatch(x1, y1) || CellInMatch(x2, y2);
            cells[x1, y1].piece = a; cells[x2, y2].piece = b;
            return ok;
        }

        public List<Move> FindMoves()
        {
            List<Move> res = new List<Move>();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (x + 1 < W && PairMakesMove(x, y, x + 1, y)) res.Add(new Move(x, y, x + 1, y));
                    if (y + 1 < H && PairMakesMove(x, y, x, y + 1)) res.Add(new Move(x, y, x, y + 1));
                }
            return res;
        }

        public bool HasValidMove()
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (x + 1 < W && PairMakesMove(x, y, x + 1, y)) return true;
                    if (y + 1 < H && PairMakesMove(x, y, x, y + 1)) return true;
                }
            return false;
        }

        // ------------------------------------------------------------ thao tác của người chơi
        public bool TrySwap(int x1, int y1, int x2, int y2)
        {
            if (state != GameState.Playing) return false;
            if (Math.Abs(x1 - x2) + Math.Abs(y1 - y2) != 1) return false;
            if (!CanSwapCell(x1, y1) || !CanSwapCell(x2, y2)) return false;
            bool valid = PairMakesMove(x1, y1, x2, y2);
            Piece a = cells[x1, y1].piece, b = cells[x2, y2].piece;
            Ev sw = new Ev(EvType.Swap);
            sw.items.Add(MoveItem(a, x1, y1, x2, y2));
            sw.items.Add(MoveItem(b, x2, y2, x1, y1));
            Log(sw);
            if (!valid)
            {
                Ev back = new Ev(EvType.SwapBack);
                back.items.Add(MoveItem(a, x2, y2, x1, y1));
                back.items.Add(MoveItem(b, x1, y1, x2, y2));
                Log(back);
                return false;
            }
            cells[x1, y1].piece = b; cells[x2, y2].piece = a;
            movesLeft--; movesMade++; movesSinceElement++;

            HashSet<int> forced = new HashSet<int>();
            HashSet<int> direct = new HashSet<int>();
            int i1 = y1 * W + x1, i2 = y2 * W + x2;

            // Phản ứng cộng hưởng giữa 2 Ngọc Xúc Tác!
            if (a.special != Special.None && b.special != Special.None)
            {
                ActivateDualCatalyst(a, i2, b, i1, forced, direct);
            }
            else
            {
                ActivateSwapSpecial(a, i2, b, i1, forced);
                ActivateSwapSpecial(b, i1, a, i2, forced);
                if (a.special == Special.LineH || a.special == Special.LineV || a.special == Special.Flask) forced.Add(i2);
                if (b.special == Special.LineH || b.special == Special.LineV || b.special == Special.Flask) forced.Add(i1);
            }
            Resolve(forced, direct, new int[] { i1, i2 });
            FinishMove(true);
            return true;
        }

        void AddSafeClear(int x, int y, HashSet<int> forced, HashSet<int> direct)
        {
            if (!In(x, y)) return;
            Cell c = cells[x, y];
            if (c.hole) return;
            int idx = y * W + x;
            if (c.ice > 0 || c.rock > 0) { direct.Add(idx); return; }
            if (c.piece != null && c.piece.kind == PieceKind.Gem) forced.Add(idx);
        }

        void ActivateDualCatalyst(Piece a, int ia, Piece b, int ib, HashSet<int> forced, HashSet<int> direct)
        {
            int cx = ib % W, cy = ib / W;
            forced.Add(ia); forced.Add(ib);
            // Tránh kích hoạt lặp riêng lẻ nếu đã xử lý combo cộng hưởng
            Special sa = a.special, sb = b.special;
            a.special = Special.None; b.special = Special.None;
            score += 120;

            if (sa == Special.Stone && sb == Special.Stone)
            {
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) AddSafeClear(x, y, forced, direct);
                return;
            }
            if (sa == Special.Stone || sb == Special.Stone)
            {
                Piece other = (sa == Special.Stone) ? b : a;
                Special osp = (sa == Special.Stone) ? sb : sa;
                int col = other.color >= 0 ? other.color : rng.Next(colorCount);
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    Piece p = cells[x, y].piece;
                    if (p != null && p.kind == PieceKind.Gem && p.color == col && !cells[x, y].Solid)
                    {
                        p.special = (osp == Special.Flask) ? Special.Flask : (rng.Next(2) == 0 ? Special.LineH : Special.LineV);
                        forced.Add(y * W + x);
                    }
                }
                return;
            }
            bool anyFlask = (sa == Special.Flask || sb == Special.Flask);
            bool bothFlask = (sa == Special.Flask && sb == Special.Flask);
            if (bothFlask)
            {
                for (int dx = -2; dx <= 2; dx++) for (int dy = -2; dy <= 2; dy++) AddSafeClear(cx + dx, cy + dy, forced, direct);
            }
            else if (anyFlask)
            {
                // Tia + Bình Nổ = quét 3 hàng + 3 cột!
                for (int d = -1; d <= 1; d++)
                {
                    for (int x = 0; x < W; x++) AddSafeClear(x, cy + d, forced, direct);
                    for (int y = 0; y < H; y++) AddSafeClear(cx + d, y, forced, direct);
                }
            }
            else
            {
                // Tia + Tia = quét chữ thập hàng + cột!
                for (int x = 0; x < W; x++) AddSafeClear(x, cy, forced, direct);
                for (int y = 0; y < H; y++) AddSafeClear(cx, y, forced, direct);
            }
        }

        void ActivateSwapSpecial(Piece stone, int stoneIdx, Piece other, int otherIdx, HashSet<int> forced)
        {
            if (stone.special != Special.Stone) return;
            forced.Add(stoneIdx);
            int col = other.color >= 0 ? other.color : rng.Next(colorCount);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                Piece p = cells[x, y].piece;
                if (p != null && p.kind == PieceKind.Gem && p.color == col && !cells[x, y].Solid) forced.Add(y * W + x);
            }
            forced.Add(otherIdx);
        }

        /// <summary>Thuốc Tráo Đổi: đổi 2 ô kề nhau không cần tạo match, không tốn lượt.</summary>
        public bool UseSwapPotion(int x1, int y1, int x2, int y2)
        {
            if (state != GameState.Playing || swapLeft <= 0) return false;
            if (Math.Abs(x1 - x2) + Math.Abs(y1 - y2) != 1) return false;
            if (!CanSwapCell(x1, y1) || !CanSwapCell(x2, y2)) return false;
            swapLeft--;
            Piece a = cells[x1, y1].piece, b = cells[x2, y2].piece;
            Ev sw = new Ev(EvType.Swap);
            sw.items.Add(MoveItem(a, x1, y1, x2, y2));
            sw.items.Add(MoveItem(b, x2, y2, x1, y1));
            Log(sw);
            cells[x1, y1].piece = b; cells[x2, y2].piece = a;
            Resolve(null, null, new int[] { y1 * W + x1, y2 * W + x2 });
            FinishMove(false);
            return true;
        }

        /// <summary>Búa Giả Kim: phá 1 ô bất kỳ (ngọc / băng / đá / xích / bom). Không tốn lượt.</summary>
        public bool UseHammer(int x, int y)
        {
            if (state != GameState.Playing || hammerLeft <= 0) return false;
            if (!In(x, y)) return false;
            Cell c = cells[x, y];
            if (c.hole) return false;
            if (c.piece != null && c.piece.kind == PieceKind.Element) return false;
            hammerLeft--;
            if (c.ice > 0 || c.rock > 0)
            {
                Ev ev = new Ev(EvType.Block);
                EvItem it = new EvItem(); it.x0 = x; it.y0 = y; it.x1 = x; it.y1 = y;
                it.aux = c.ice > 0 ? 1 : 2; it.value = 0;
                ev.items.Add(it); Log(ev);
                c.ice = 0; c.rock = 0;
                statBlockHits++;
                Settle(0);
                Resolve(null, null, null);
            }
            else
            {
                HashSet<int> forced = new HashSet<int>();
                forced.Add(y * W + x);
                Resolve(forced, null, null);
            }
            FinishMove(false);
            return true;
        }

        /// <summary>Bình Chuyển Hóa (Transmute Vial): làm mới bàn cờ, +3 lượt cho mọi Bom Hẹn Giờ và nạp nửa Lò Luyện. Không tốn lượt.</summary>
        public bool UseTransmute()
        {
            if (state != GameState.Playing || transmuteLeft <= 0) return false;
            transmuteLeft--;
            Ev tr = new Ev(EvType.Transmute);
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
            {
                Piece p = cells[x, y].piece;
                if (p != null && p.bomb > 0)
                {
                    p.bomb += 3;
                    EvItem it = MoveItem(p, x, y, x, y); it.value = p.bomb;
                    tr.items.Add(it);
                }
            }
            Log(tr);
            if (level.cauldronCharge > 0) cauldron = Math.Min(level.cauldronCharge - 1, cauldron + level.cauldronCharge / 2);
            Shuffle();
            FinishMove(false);
            return true;
        }

        EvItem MoveItem(Piece p, int x0, int y0, int x1, int y1)
        {
            EvItem it = new EvItem();
            FillItem(it, p);
            it.x0 = x0; it.y0 = y0; it.x1 = x1; it.y1 = y1;
            return it;
        }

        void FillItem(EvItem it, Piece p)
        {
            it.id = p.id; it.kind = p.kind; it.color = p.color; it.special = p.special; it.bomb = p.bomb; it.elementType = p.elementType;
        }

        // ------------------------------------------------------------ xử lý chuỗi phản ứng
        void Resolve(HashSet<int> forced, HashSet<int> forcedDirect, int[] swapCells)
        {
            int cascade = 0;
            while (true)
            {
                List<Group> groups = FindGroups();
                HashSet<int> clearSet = new HashSet<int>();
                HashSet<int> direct = new HashSet<int>();
                List<Creation> creations = new List<Creation>();
                if (forced != null) { foreach (int i in forced) clearSet.Add(i); forced = null; }
                if (forcedDirect != null) { foreach (int i in forcedDirect) direct.Add(i); forcedDirect = null; }
                if (groups.Count == 0 && clearSet.Count == 0 && direct.Count == 0) break;
                cascade++; statCascadesTotal++;
                double mult = 1.0 + 0.5 * (cascade - 1);
                int matched = 0;
                foreach (Group g in groups)
                {
                    foreach (int i in g.cells) clearSet.Add(i);
                    matched += g.cells.Count;
                    int cnt = g.cells.Count;
                    score += (int)((5 * cnt + 10 * Math.Max(0, cnt - 3)) * mult);
                    Creation cr = PlanSpecial(g, swapCells);
                    if (cr != null) creations.Add(cr);
                }
                // Kiểm tra Ô Mạch Ma Lực (Leyline Tile): nếu có ô leyline được ghép nổ, bắn tia phá ô dưới chân Element!
                TriggerLeylines(clearSet, direct, cascade);

                ExpandSpecials(clearSet, direct);
                score += 5 * Math.Max(0, clearSet.Count - matched);
                int clearedNow = ApplyClear(clearSet, direct, creations, cascade);
                Settle(cascade);

                // Tích năng lượng Lò Luyện Giả Kim (Alchemy Cauldron)
                if (level.cauldronCharge > 0 && clearedNow > 0)
                {
                    cauldron += clearedNow;
                    if (cauldron >= level.cauldronCharge)
                    {
                        cauldron -= level.cauldronCharge;
                        TriggerCauldron(cascade);
                    }
                }
                swapCells = null;
            }
            lastCascade = cascade;
        }

        void TriggerLeylines(HashSet<int> clearSet, HashSet<int> direct, int cascade)
        {
            int leySrc = -1;
            foreach (int idx in clearSet)
            {
                int x = idx % W, y = idx / W;
                if (cells[x, y].leyline) { leySrc = idx; break; }
            }
            if (leySrc < 0) return;

            // Tìm 1 ô ngay dưới chân Element để phóng tia ma lực mở đường rơi
            int targetIdx = FindCellUnderElement(clearSet, direct);
            if (targetIdx < 0) return;

            statLeylines++;
            score += 40;
            int tx = targetIdx % W, ty = targetIdx / W;
            Cell tc = cells[tx, ty];
            if (tc.ice > 0 || tc.rock > 0) direct.Add(targetIdx);
            else if (tc.piece != null && tc.piece.kind == PieceKind.Gem) clearSet.Add(targetIdx);

            Ev ev = new Ev(EvType.Leyline); ev.cascade = cascade;
            EvItem it = new EvItem();
            it.x0 = leySrc % W; it.y0 = leySrc / W;
            it.x1 = tx; it.y1 = ty;
            ev.items.Add(it);
            Log(ev);
        }

        int FindCellUnderElement(HashSet<int> clearSet, HashSet<int> direct)
        {
            for (int y = H - 2; y >= 0; y--)
            {
                for (int x = 0; x < W; x++)
                {
                    Piece p = cells[x, y].piece;
                    if (p == null || p.kind != PieceKind.Element) continue;
                    for (int by = y + 1; by < H; by++)
                    {
                        int idx = by * W + x;
                        if (clearSet.Contains(idx) || direct.Contains(idx)) continue;
                        Cell bc = cells[x, by];
                        if (bc.hole) break;
                        if (bc.ice > 0 || bc.rock > 0) return idx;
                        if (bc.piece != null && bc.piece.kind == PieceKind.Gem) return idx;
                    }
                }
            }
            return -1;
        }

        void TriggerCauldron(int cascade)
        {
            statCauldrons++;
            score += 60;
            Ev ev = new Ev(EvType.Cauldron); ev.cascade = cascade;

            // 1) Nếu có bom nguy hiểm (<= 5 lượt), cộng thêm +2 lượt cứu nguy
            int minB = 99, bx = -1, by = -1;
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
            {
                Piece p = cells[x, y].piece;
                if (p != null && p.bomb > 0 && p.bomb < minB) { minB = p.bomb; bx = x; by = y; }
            }
            if (bx >= 0 && minB <= 5)
            {
                Piece bp = cells[bx, by].piece;
                bp.bomb += 2;
                EvItem bi = MoveItem(bp, bx, by, bx, by); bi.value = bp.bomb; bi.aux = 1;
                ev.items.Add(bi);
            }

            // 2) Chuyển hóa 1 viên ngọc thường thành Tia Nguyên Tố (ưu tiên cùng cột với Element!)
            List<int> pref = new List<int>(), any = new List<int>();
            bool[] elemCol = new bool[W];
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
                if (cells[x, y].piece != null && cells[x, y].piece.kind == PieceKind.Element) elemCol[x] = true;

            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
            {
                Cell c = cells[x, y];
                if (c.Solid || c.chain || c.piece == null || c.piece.kind != PieceKind.Gem || c.piece.special != Special.None) continue;
                int idx = y * W + x;
                any.Add(idx);
                if (elemCol[x]) pref.Add(idx);
            }
            List<int> pool = pref.Count > 0 ? pref : any;
            if (pool.Count > 0)
            {
                int pick = pool[rng.Next(pool.Count)];
                int px = pick % W, py = pick / W;
                Piece gp = cells[px, py].piece;
                gp.special = elemCol[px] ? Special.LineV : (rng.Next(2) == 0 ? Special.LineH : Special.LineV);
                statSpecialsMade++;
                EvItem gi = MoveItem(gp, px, py, px, py); gi.aux = 2;
                ev.items.Add(gi);
            }
            if (ev.items.Count > 0) Log(ev);
        }

        Creation PlanSpecial(Group g, int[] swapCells)
        {
            bool hasH = false, hasV = false; int maxLen = 0;
            foreach (Run r in g.runs)
            {
                if (r.horiz) hasH = true; else hasV = true;
                if (r.idx.Count > maxLen) maxLen = r.idx.Count;
            }
            Special sp = Special.None;
            bool horizOnly = hasH && !hasV;
            if (maxLen >= 5) sp = Special.Stone;
            else if (hasH && hasV) sp = Special.Flask;
            else if (maxLen == 4) sp = horizOnly ? Special.LineV : Special.LineH;

            if (sp == Special.Stone && level.id < StoneFrom) sp = (hasH && hasV) ? Special.Flask : (horizOnly ? Special.LineV : Special.LineH);
            if (sp == Special.Flask && level.id < FlaskFrom) sp = (maxLen >= 4) ? (horizOnly ? Special.LineV : Special.LineH) : Special.None;
            if ((sp == Special.LineH || sp == Special.LineV) && level.id < LineFrom) sp = Special.None;
            if (sp == Special.None) return null;

            int pivot = -1;
            if (swapCells != null)
                foreach (int s in swapCells) if (g.cells.Contains(s)) { pivot = s; break; }
            if (pivot < 0)
            {
                if (sp == Special.Flask)
                {
                    foreach (int i in g.cells)
                    {
                        int hc = 0;
                        foreach (Run r in g.runs) if (r.idx.Contains(i)) hc++;
                        if (hc >= 2) { pivot = i; break; }
                    }
                }
                if (pivot < 0)
                {
                    Run longest = g.runs[0];
                    foreach (Run r in g.runs) if (r.idx.Count > longest.idx.Count) longest = r;
                    pivot = longest.idx[longest.idx.Count / 2];
                }
            }
            Creation cr = new Creation();
            cr.idx = pivot; cr.special = sp; cr.color = (sp == Special.Stone) ? -1 : g.color;
            return cr;
        }

        void ExpandSpecials(HashSet<int> clearSet, HashSet<int> direct)
        {
            Queue<int> q = new Queue<int>(clearSet);
            HashSet<int> triggered = new HashSet<int>();
            while (q.Count > 0)
            {
                int idx = q.Dequeue();
                int x = idx % W, y = idx / W;
                Piece p = cells[x, y].piece;
                if (p == null || p.special == Special.None || p.special == Special.Stone) continue;
                if (!triggered.Add(idx)) continue;
                List<int> fx = new List<int>();
                if (p.special == Special.LineH) { for (int k = 0; k < W; k++) fx.Add(y * W + k); }
                else if (p.special == Special.LineV) { for (int k = 0; k < H; k++) fx.Add(k * W + x); }
                else if (p.special == Special.Flask)
                {
                    for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                        if (In(x + dx, y + dy)) fx.Add((y + dy) * W + x + dx);
                }
                foreach (int t in fx)
                {
                    int tx = t % W, ty = t / W;
                    Cell c = cells[tx, ty];
                    if (c.hole) continue;
                    if (c.ice > 0 || c.rock > 0) { direct.Add(t); continue; }
                    if (c.piece == null || c.piece.kind == PieceKind.Element) continue;
                    if (clearSet.Add(t)) q.Enqueue(t);
                }
            }
        }

        static readonly int[] DX = { 1, -1, 0, 0 };
        static readonly int[] DY = { 0, 0, 1, -1 };

        int ApplyClear(HashSet<int> clearSet, HashSet<int> direct, List<Creation> creations, int cascade)
        {
            HashSet<int> hits = new HashSet<int>(direct);
            foreach (int idx in clearSet)
            {
                int x = idx % W, y = idx / W;
                for (int d = 0; d < 4; d++)
                {
                    int nx = x + DX[d], ny = y + DY[d];
                    if (!In(nx, ny)) continue;
                    Cell n = cells[nx, ny];
                    if (n.ice > 0 || n.rock > 0) hits.Add(ny * W + nx);
                }
            }
            Ev blockEv = new Ev(EvType.Block); blockEv.cascade = cascade;
            foreach (int idx in hits)
            {
                int x = idx % W, y = idx / W;
                Cell c = cells[x, y];
                EvItem it = new EvItem(); it.x0 = x; it.y0 = y; it.x1 = x; it.y1 = y;
                if (c.ice > 0) { c.ice = 0; it.aux = 1; it.value = 0; }
                else if (c.rock > 0) { c.rock--; it.aux = 2; it.value = c.rock; }
                else continue;
                statBlockHits++;
                blockEv.items.Add(it);
            }
            Ev clearEv = new Ev(EvType.Clear); clearEv.cascade = cascade;
            int clearedCount = 0;
            foreach (int idx in clearSet)
            {
                int x = idx % W, y = idx / W;
                Cell c = cells[x, y];
                Piece p = c.piece;
                if (p == null || p.kind == PieceKind.Element) continue;
                EvItem it = MoveItem(p, x, y, x, y);
                if (c.chain)
                {
                    c.chain = false;
                    EvItem ci = new EvItem(); ci.x0 = x; ci.y0 = y; ci.x1 = x; ci.y1 = y; ci.aux = 3; ci.value = 0;
                    blockEv.items.Add(ci);
                    statBlockHits++;
                }
                if (p.bomb > 0) statBombsDefused++;
                statCleared++; clearedCount++;
                clearEv.items.Add(it);
                c.piece = null;
            }
            if (clearEv.items.Count > 0) Log(clearEv);
            if (blockEv.items.Count > 0) Log(blockEv);
            if (creations.Count > 0)
            {
                Ev createEv = new Ev(EvType.Create); createEv.cascade = cascade;
                foreach (Creation cr in creations)
                {
                    int x = cr.idx % W, y = cr.idx / W;
                    if (cells[x, y].Solid || cells[x, y].piece != null) continue;
                    Piece np = new Piece();
                    np.id = nextId++; np.kind = PieceKind.Gem; np.color = cr.color; np.special = cr.special;
                    cells[x, y].piece = np;
                    statSpecialsMade++;
                    createEv.items.Add(MoveItem(np, x, y, x, y));
                }
                if (createEv.items.Count > 0) Log(createEv);
            }
            return clearedCount;
        }

        bool IsBottomCell(int x, int y)
        {
            return y == H - 1 || cells[x, y + 1].hole;
        }

        void Settle(int cascade)
        {
            int guard = 0;
            while (guard++ < 300)
            {
                bool changed = false;

                // 1) rơi thẳng đứng
                Ev fall = new Ev(EvType.Fall); fall.cascade = cascade;
                for (int x = 0; x < W; x++)
                {
                    for (int y = H - 2; y >= 0; y--)
                    {
                        Cell c = cells[x, y];
                        if (c.piece == null || c.chain || c.Solid) continue;
                        int ty = y;
                        while (ty + 1 < H && !cells[x, ty + 1].Solid && cells[x, ty + 1].piece == null) ty++;
                        if (ty != y)
                        {
                            Piece p = c.piece; c.piece = null; cells[x, ty].piece = p;
                            fall.items.Add(MoveItem(p, x, y, x, ty));
                            changed = true;
                        }
                    }
                }
                if (fall.items.Count > 0) Log(fall);

                // 2) thu thập Element chạm đáy
                Ev col = new Ev(EvType.Collect); col.cascade = cascade;
                for (int x = 0; x < W; x++)
                    for (int y = 0; y < H; y++)
                    {
                        Cell c = cells[x, y];
                        if (c.piece != null && c.piece.kind == PieceKind.Element && !c.Solid && IsBottomCell(x, y))
                        {
                            col.items.Add(MoveItem(c.piece, x, y, x, y));
                            c.piece = null; collected++; score += 100; changed = true;
                        }
                    }
                if (col.items.Count > 0) Log(col);

                // 3) rơi chéo vào ô bị chặn phía trên
                Ev diag = new Ev(EvType.Fall); diag.cascade = cascade;
                for (int y = H - 1; y >= 1; y--)
                {
                    for (int x = 0; x < W; x++)
                    {
                        Cell c = cells[x, y];
                        if (c.Solid || c.piece != null) continue;
                        Cell above = cells[x, y - 1];
                        bool blocked = (above.Solid && !above.hole) || (above.piece != null && above.chain);
                        if (!blocked) continue;
                        int first = rng.Next(2) == 0 ? -1 : 1;
                        for (int k = 0; k < 2; k++)
                        {
                            int sx = x + (k == 0 ? first : -first);
                            if (sx < 0 || sx >= W) continue;
                            Cell s = cells[sx, y - 1];
                            if (s.Solid || s.piece == null || s.chain) continue;
                            Piece p = s.piece; s.piece = null; c.piece = p;
                            diag.items.Add(MoveItem(p, sx, y - 1, x, y));
                            changed = true;
                            break;
                        }
                    }
                }
                if (diag.items.Count > 0) Log(diag);

                // 4) sinh quân mới ở đỉnh cột (ưu tiên cột giữa 1..W-2 cho Element để tránh kẹt góc biên)
                List<int> spawners = new List<int>();
                List<int> innerSpawners = new List<int>();
                for (int x = 0; x < W; x++)
                    for (int y = 0; y < H; y++)
                    {
                        Cell c = cells[x, y];
                        if (c.Solid || c.piece != null) continue;
                        if (y == 0 || cells[x, y - 1].hole)
                        {
                            int idx = y * W + x;
                            spawners.Add(idx);
                            if (x >= 1 && x <= W - 2 && !ColumnHasBottomBlocker(x)) innerSpawners.Add(idx);
                        }
                    }
                if (spawners.Count > 0)
                {
                    Ev sp = new Ev(EvType.Spawn); sp.cascade = cascade;
                    int elemPick = -1;
                    if (elementsSpawned < level.targetElements && movesSinceElement >= Math.Max(1, level.elementSpawnEvery))
                    {
                        List<int> ep = innerSpawners.Count > 0 ? innerSpawners : spawners;
                        elemPick = ep[rng.Next(ep.Count)];
                    }
                    foreach (int idx in spawners)
                    {
                        int x = idx % W, y = idx / W;
                        Piece p = new Piece(); p.id = nextId++;
                        if (idx == elemPick)
                        {
                            p.kind = PieceKind.Element; p.color = -2; p.elementType = ElementTypeIndex(elementsSpawned);
                            elementsSpawned++; movesSinceElement = 0;
                        }
                        else
                        {
                            p.kind = PieceKind.Gem; p.color = rng.Next(colorCount);
                        }
                        cells[x, y].piece = p;
                        sp.items.Add(MoveItem(p, x, y, x, y));
                    }
                    Log(sp);
                    changed = true;
                }
                if (!changed) break;
            }
        }

        bool ColumnHasBottomBlocker(int x)
        {
            for (int y = H - 1; y >= 0; y--)
            {
                if (cells[x, y].hole) continue;
                return cells[x, y].ice > 0 || cells[x, y].rock > 0;
            }
            return false;
        }

        // ------------------------------------------------------------ kết thúc lượt
        void FinishMove(bool tickBombs)
        {
            if (state != GameState.Playing) return;
            if (collected >= level.targetElements) { state = GameState.Won; return; }

            if (tickBombs)
            {
                Ev tick = new Ev(EvType.BombTick);
                bool boom = false;
                for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
                {
                    Piece p = cells[x, y].piece;
                    if (p != null && p.bomb > 0)
                    {
                        p.bomb--;
                        EvItem it = MoveItem(p, x, y, x, y); it.value = p.bomb;
                        tick.items.Add(it);
                        if (p.bomb <= 0) boom = true;
                    }
                }
                if (tick.items.Count > 0) Log(tick);
                if (boom) { state = GameState.Lost; loseReason = "bomb"; return; }

                // Bom rơi thêm (mưa bom Lv48 / Boss Lv50)
                if (level.bombSpawnEvery > 0 && bombsSpawned < level.bombSpawnMax && movesMade % level.bombSpawnEvery == 0)
                {
                    List<int> cand = new List<int>();
                    for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
                    {
                        Cell c = cells[x, y];
                        if (!c.Solid && !c.chain && c.piece != null && c.piece.kind == PieceKind.Gem && c.piece.bomb == 0 && c.piece.special == Special.None)
                            cand.Add(y * W + x);
                    }
                    if (cand.Count > 0)
                    {
                        int idx = cand[rng.Next(cand.Count)];
                        Piece p = cells[idx % W, idx / W].piece;
                        p.bomb = Math.Max(3, level.bombTimer);
                        bombsSpawned++;
                        Ev nb = new Ev(EvType.BombNew);
                        EvItem it = MoveItem(p, idx % W, idx / W, idx % W, idx / W); it.value = p.bomb;
                        nb.items.Add(it); Log(nb);
                    }
                }

                // Cơ chế quấy rối của Boss (Lv20 tạo Băng, Lv30 tạo Đá, Lv40 trói Xích)
                SpawnBossHazardIfDue();
            }
            if (movesLeft <= 0) { state = GameState.Lost; loseReason = "moves"; return; }
            if (!HasValidMove()) Shuffle();
        }

        void SpawnBossHazardIfDue()
        {
            if (string.IsNullOrEmpty(level.bossHazard) || level.bossEvery <= 0 || bossHazardsSpawned >= level.bossMax) return;
            if (movesMade % level.bossEvery != 0) return;

            bool[] elemCol = new bool[W];
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
                if (cells[x, y].piece != null && cells[x, y].piece.kind == PieceKind.Element) elemCol[x] = true;

            string hz = level.bossHazard.ToLowerInvariant();
            List<int> cand = new List<int>();
            for (int y = 1; y < H - 1; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    Cell c = cells[x, y];
                    if (c.Solid || c.chain || c.piece == null || c.piece.kind != PieceKind.Gem) continue;
                    if (c.piece.special != Special.None || c.piece.bomb > 0) continue;
                    if ((hz == "ice" || hz == "rock") && elemCol[x]) continue; // tránh chặn cứng cột đang có Element
                    if (hz == "ice" && !(x == 0 || x == W - 1 || y == 1 || y == H - 2)) continue;
                    if (hz == "rock" && y < H / 2) continue;
                    cand.Add(y * W + x);
                }
            }
            if (cand.Count == 0) return;
            int idx = cand[rng.Next(cand.Count)];
            int tx = idx % W, ty = idx / W;
            Cell tc = cells[tx, ty];
            Ev ev = new Ev(EvType.BossHazard);
            EvItem it = new EvItem(); it.x0 = tx; it.y0 = ty; it.x1 = tx; it.y1 = ty;
            if (hz == "ice") { tc.piece = null; tc.ice = 1; it.aux = 1; it.value = 1; }
            else if (hz == "rock") { tc.piece = null; tc.rock = 2; it.aux = 2; it.value = 2; }
            else if (hz == "chain") { tc.chain = true; it.aux = 3; it.value = 1; }
            else return;
            bossHazardsSpawned++;
            ev.items.Add(it);
            Log(ev);
        }

        // ------------------------------------------------------------ xáo trộn khi hết nước đi
        public void Shuffle()
        {
            List<int> spots = new List<int>();
            List<Piece> pieces = new List<Piece>();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Cell c = cells[x, y];
                    if (c.Solid || c.chain || c.piece == null || c.piece.kind != PieceKind.Gem) continue;
                    spots.Add(y * W + x); pieces.Add(c.piece);
                }
            if (spots.Count < 4) return;
            statShuffles++;
            Dictionary<int, int> from = new Dictionary<int, int>();
            for (int i = 0; i < spots.Count; i++) from[pieces[i].id] = spots[i];
            for (int attempt = 0; attempt < 200; attempt++)
            {
                for (int i = pieces.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    Piece t = pieces[i]; pieces[i] = pieces[j]; pieces[j] = t;
                }
                for (int i = 0; i < spots.Count; i++) cells[spots[i] % W, spots[i] / W].piece = pieces[i];
                if (FindGroups().Count == 0 && HasValidMove()) break;
                if (attempt == 199)
                {
                    for (int t = 0; t < 40; t++)
                    {
                        foreach (int s in spots)
                        {
                            Piece p = cells[s % W, s / W].piece;
                            if (p.special == Special.None) p.color = rng.Next(colorCount);
                        }
                        if (FindGroups().Count == 0 && HasValidMove()) break;
                    }
                }
            }
            Ev sh = new Ev(EvType.Shuffle);
            for (int i = 0; i < spots.Count; i++)
            {
                Piece p = cells[spots[i] % W, spots[i] / W].piece;
                int f = from[p.id];
                sh.items.Add(MoveItem(p, f % W, f / W, spots[i] % W, spots[i] / W));
            }
            Log(sh);
        }

        // ------------------------------------------------------------ kiểm tra & tiện ích
        public int DebugGroupCount() { return FindGroups().Count; }
        public int DebugEmptyCount()
        {
            int n = 0;
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) if (!cells[x, y].Solid && cells[x, y].piece == null) n++;
            return n;
        }

        public int Stars()
        {
            if (state != GameState.Won) return 0;
            double r = (double)movesLeft / Math.Max(1, level.moves);
            if (r >= 0.35) return 3;
            if (r >= 0.15) return 2;
            return 1;
        }

        /// <summary>Gợi ý nước đi tốt nhất cho người chơi khi dừng thao tác vài giây.</summary>
        public Move? Hint()
        {
            List<Move> mv = FindMoves();
            if (mv.Count == 0) return null;
            Move best = mv[0]; double bestScore = double.MinValue;
            foreach (Move m in mv)
            {
                MatchEngine c = Clone(rng.Next());
                c.TrySwap(m.x1, m.y1, m.x2, m.y2);
                double sc = (c.state == GameState.Won ? 10000 : 0)
                    + 800 * (c.collected - collected)
                    + 80 * (c.statBlockHits - statBlockHits)
                    + 200 * (c.statBombsDefused - statBombsDefused)
                    + 50 * c.ElementDepthSum()
                    + 5 * (c.statCleared - statCleared);
                if (sc > bestScore) { bestScore = sc; best = m; }
            }
            return best;
        }
    }
}
