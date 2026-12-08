// Alchemy Match - Bot mô phỏng để ước lượng tỉ lệ thắng / độ khó thực tế của level. Viết theo C# 5.
using System;
using System.Collections.Generic;

namespace AlchemyMatch.Core
{
    public class SimResult
    {
        public bool won;
        public int movesMade, movesLeft, collected, stars;
        public string loseReason = "";
    }

    public class SimSummary
    {
        public int id, runs;
        public double winRate, avgMovesLeft, avgMovesUsed, avgCollected;
        public int bombLosses, moveLosses;
    }

    public static class Bot
    {
        /// <summary>epsilon = xác suất đi ngẫu nhiên (1 = bot ngẫu nhiên, 0 = bot thông minh, ~0.25 = người chơi thường).</summary>
        public static SimResult Play(LevelData lv, int seed, double epsilon)
        {
            MatchEngine e = new MatchEngine(lv, seed);
            e.record = false;
            Random r = new Random(seed * 7919 + 13);
            int guard = 0;
            while (e.state == GameState.Playing && guard++ < 400)
            {
                // Người chơi không đi ngẫu nhiên hoàn toàn sẽ biết dùng Booster miễn phí khi nguy cấp!
                if (epsilon < 0.9)
                {
                    if (e.transmuteLeft > 0 && e.MinBombTimer() <= 2) e.UseTransmute();
                    if (e.hammerLeft > 0 && (e.MinBombTimer() <= 2 || e.movesLeft <= 3))
                    {
                        int hx = -1, hy = -1;
                        if (e.MinBombTimer() <= 2)
                        {
                            for (int x = 0; x < e.W && hx < 0; x++) for (int y = 0; y < e.H && hx < 0; y++)
                                if (e.cells[x, y].piece != null && e.cells[x, y].piece.bomb > 0 && e.cells[x, y].piece.bomb <= 2) { hx = x; hy = y; }
                        }
                        if (hx < 0)
                        {
                            // Đập ngay ô dưới chân Element gần đáy nhất!
                            int bestY = -1;
                            for (int x = 0; x < e.W; x++)
                                for (int y = 0; y < e.H - 1; y++)
                                    if (e.cells[x, y].piece != null && e.cells[x, y].piece.kind == PieceKind.Element)
                                    {
                                        int by = y + 1;
                                        if (!e.cells[x, by].hole && (e.cells[x, by].piece == null || e.cells[x, by].piece.kind != PieceKind.Element) && y > bestY)
                                        { bestY = y; hx = x; hy = by; }
                                    }
                        }
                        if (hx >= 0) e.UseHammer(hx, hy);
                        if (e.state != GameState.Playing) break;
                    }
                }

                List<Move> mv = e.FindMoves();
                if (mv.Count == 0) { e.Shuffle(); mv = e.FindMoves(); if (mv.Count == 0) break; }
                Move pick;
                if (r.NextDouble() < epsilon) pick = mv[r.Next(mv.Count)];
                else pick = Best(e, mv, r);
                e.TrySwap(pick.x1, pick.y1, pick.x2, pick.y2);
            }
            SimResult res = new SimResult();
            res.won = e.state == GameState.Won;
            res.movesMade = e.movesMade; res.movesLeft = e.movesLeft; res.collected = e.collected;
            res.loseReason = e.loseReason; res.stars = e.Stars();
            return res;
        }

        static Move Best(MatchEngine e, List<Move> mv, Random r)
        {
            double bestV = double.MinValue; Move best = mv[0];
            foreach (Move m in mv)
            {
                MatchEngine c = e.Clone(r.Next());
                c.TrySwap(m.x1, m.y1, m.x2, m.y2);
                double v = Eval(e, c) + r.NextDouble();
                if (v > bestV) { bestV = v; best = m; }
            }
            return best;
        }

        static double Eval(MatchEngine b, MatchEngine c)
        {
            double v = 0;
            if (c.state == GameState.Won) v += 100000;
            if (c.state == GameState.Lost) v -= 100000;
            v += 1600.0 * (c.collected - b.collected);
            v += 150.0 * (c.statBlockHits - b.statBlockHits);
            v += 350.0 * (c.statBombsDefused - b.statBombsDefused);
            v += 120.0 * (c.statLeylines - b.statLeylines);
            v += 100.0 * (c.statCauldrons - b.statCauldrons);
            v += 4.0 * (c.statCleared - b.statCleared);
            v += 55.0 * (c.statSpecialsMade - b.statSpecialsMade);
            v += 75.0 * c.ElementDepthSum();
            int mb = c.MinBombTimer();
            if (mb <= 4) v -= 400.0 * (5 - mb);
            return v;
        }

        public static SimSummary Summarize(LevelData lv, int runs, double epsilon, int baseSeed)
        {
            SimSummary s = new SimSummary(); s.id = lv.id; s.runs = runs;
            int wins = 0; double left = 0, used = 0, col = 0;
            for (int i = 0; i < runs; i++)
            {
                SimResult r = Play(lv, baseSeed + i * 101 + lv.id * 7, epsilon);
                if (r.won) { wins++; left += r.movesLeft; }
                else if (r.loseReason == "bomb") s.bombLosses++;
                else s.moveLosses++;
                used += r.movesMade; col += r.collected;
            }
            s.winRate = (double)wins / runs;
            s.avgMovesLeft = wins > 0 ? left / wins : 0;
            s.avgMovesUsed = used / runs;
            s.avgCollected = col / runs;
            return s;
        }
    }
}
