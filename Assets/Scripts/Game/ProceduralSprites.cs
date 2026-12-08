using System.Collections.Generic;
using UnityEngine;

namespace AlchemyMatch.Game
{
    /// <summary>
    /// Tạo và lưu đệm toàn bộ Sprite sắc nét cho ngọc nguyên tố, xúc tác giả kim, chướng ngại vật, mạch ma lực và UI.
    /// Kết hợp ảnh gốc trong AlchemyTheme (cắt khung medallion tròn đều) với họa tiết giả kim vẽ thủ tục chống răng cưa.
    /// </summary>
    public static class ProceduralSprites
    {
        public static readonly Color[] GemColors = new Color[]
        {
            new Color(0.18f, 0.78f, 0.36f), // 0 Earth - Lục Bảo Đất
            new Color(0.18f, 0.56f, 0.96f), // 1 Water - Lam Thủy
            new Color(0.95f, 0.27f, 0.22f), // 2 Fire  - Hồng Liên Hỏa
            new Color(0.42f, 0.88f, 0.92f), // 3 Wind  - Thanh Phong
            new Color(0.98f, 0.80f, 0.18f), // 4 Lightning - Hoàng Lôi
            new Color(0.68f, 0.32f, 0.95f)  // 5 Void  - Tử Hư Không
        };

        static Sprite[] gemSprites;
        static Sprite[] elementSprites;
        static Sprite tileDark, tileLight, leylineRing, portalBadge;
        static Sprite iceSprite, rock2Sprite, rock1Sprite, chainSprite, bombBadgeSprite;
        static Sprite lineHSprite, lineVSprite, flaskRingSprite, stoneSprite;
        static Sprite hammerSprite, swapSprite, transmuteSprite, pauseSprite;
        static Sprite roundedRect, softCircle, starFull, starEmpty, selectFrame;

        public static void EnsureInitialized(AlchemyTheme theme)
        {
            if (gemSprites != null && gemSprites.Length > 0 && gemSprites[0] != null && gemSprites[0].texture != null) return;
            gemSprites = new Sprite[6];
            elementSprites = new Sprite[6];
            for (int i = 0; i < 6; i++)
            {
                Texture2D src = (theme != null && theme.gemTextures != null && i < theme.gemTextures.Length) ? theme.gemTextures[i] : null;
                gemSprites[i] = MakeGemMedallion(src, GemColors[i], i, false);
                elementSprites[i] = MakeGemMedallion(src, GemColors[i], i, true);
            }
            tileDark = MakeBoardTile(new Color(0.11f, 0.10f, 0.18f, 0.94f), new Color(0.24f, 0.21f, 0.36f, 0.95f));
            tileLight = MakeBoardTile(new Color(0.15f, 0.13f, 0.23f, 0.94f), new Color(0.29f, 0.25f, 0.43f, 0.95f));
            leylineRing = MakeLeylineSprite();
            portalBadge = MakePortalSprite();

            iceSprite = MakeIceSprite();
            rock2Sprite = MakeRockSprite(false);
            rock1Sprite = MakeRockSprite(true);
            chainSprite = MakeChainSprite();
            bombBadgeSprite = MakeBombBadgeSprite();

            lineHSprite = MakeLineOverlay(true);
            lineVSprite = MakeLineOverlay(false);
            flaskRingSprite = MakeFlaskOverlay();
            stoneSprite = MakePhilosopherStone();

            hammerSprite = MakeIconMedallion(theme != null ? theme.hammerTexture : null, new Color(0.35f, 0.55f, 0.90f), 1);
            swapSprite = MakeIconMedallion(theme != null ? theme.swapTexture : null, new Color(0.92f, 0.28f, 0.42f), 2);
            transmuteSprite = MakeIconMedallion(null, new Color(0.62f, 0.32f, 0.95f), 3);
            pauseSprite = MakeIconMedallion(theme != null ? theme.pauseTexture : null, new Color(0.30f, 0.34f, 0.48f), 4);

            roundedRect = MakeRoundedRectSprite(64, 14);
            softCircle = MakeSoftCircle(64);
            starFull = MakeStarSprite(true);
            starEmpty = MakeStarSprite(false);
            selectFrame = MakeSelectionFrame();
        }

        public static Sprite Gem(int color) { return gemSprites[Mathf.Clamp(color, 0, 5)]; }
        public static Sprite Element(int type) { return elementSprites[Mathf.Clamp(type, 0, 5)]; }
        public static Sprite Tile(bool alt) { return alt ? tileLight : tileDark; }
        public static Sprite Leyline { get { return leylineRing; } }
        public static Sprite Portal { get { return portalBadge; } }
        public static Sprite Ice { get { return iceSprite; } }
        public static Sprite Rock(int hp) { return hp >= 2 ? rock2Sprite : rock1Sprite; }
        public static Sprite Chain { get { return chainSprite; } }
        public static Sprite BombBadge { get { return bombBadgeSprite; } }
        public static Sprite LineH { get { return lineHSprite; } }
        public static Sprite LineV { get { return lineVSprite; } }
        public static Sprite FlaskRing { get { return flaskRingSprite; } }
        public static Sprite Stone { get { return stoneSprite; } }
        public static Sprite Hammer { get { return hammerSprite; } }
        public static Sprite Swap { get { return swapSprite; } }
        public static Sprite Transmute { get { return transmuteSprite; } }
        public static Sprite Pause { get { return pauseSprite; } }
        public static Sprite RoundedRect { get { return roundedRect; } }
        public static Sprite SoftCircle { get { return softCircle; } }
        public static Sprite Star(bool full) { return full ? starFull : starEmpty; }
        public static Sprite SelectFrame { get { return selectFrame; } }

        static Sprite ToSprite(Texture2D tex, float ppu)
        {
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
        }

        static Color SampleBilinearSafe(Texture2D src, float u, float v)
        {
            return src.GetPixelBilinear(Mathf.Clamp01(u), Mathf.Clamp01(v));
        }

        static Sprite MakeGemMedallion(Texture2D src, Color accent, int idx, bool isElement)
        {
            int N = 128;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            bool readable = false;
            if (src != null)
            {
                try { src.GetPixel(0, 0); readable = true; } catch { readable = false; }
            }
            float cx = (N - 1) * 0.5f, cy = (N - 1) * 0.5f;
            float outerR = isElement ? 58f : 52f;
            float innerR = isElement ? 44f : 46f;
            Color gold = new Color(1.0f, 0.84f, 0.30f, 1f);
            Color deepGold = new Color(0.62f, 0.42f, 0.08f, 1f);

            // Nếu ảnh gốc cao hơn rộng (ví dụ ảnh chụp dọc), lấy vùng trung tâm hình vuông
            float uScale = 0.78f, vScale = 0.78f;
            if (readable && src.height > src.width * 1.1f) vScale = 0.78f * ((float)src.width / src.height);
            if (readable && src.width > src.height * 1.1f) uScale = 0.78f * ((float)src.height / src.width);

            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float dist = GetShapeDist(dx, dy, isElement ? -1 : idx);
                    if (dist > outerR + 1.5f) { tex.SetPixel(x, y, Color.clear); continue; }

                    float alpha = Mathf.Clamp01((outerR + 1.2f - dist) / 1.8f);
                    Color col;
                    if (dist > innerR)
                    {
                        float t = (dist - innerR) / Mathf.Max(1f, outerR - innerR);
                        if (isElement)
                        {
                            float shine = 0.5f + 0.5f * Mathf.Sin((dx + dy) * 0.14f);
                            col = Color.Lerp(deepGold, Color.Lerp(gold, Color.white, shine * 0.55f), 1f - Mathf.Abs(t - 0.45f) * 1.5f);
                        }
                        else
                        {
                            Color rim = Color.Lerp(accent * 0.55f, Color.Lerp(accent, Color.white, 0.55f), Mathf.Clamp01((-dy + dx) / 70f + 0.5f));
                            col = rim;
                            col.a = 1f;
                        }
                    }
                    else
                    {
                        if (readable)
                        {
                            float u = 0.5f + (dx / (innerR * 2f)) * uScale * 2f;
                            float v = 0.5f + (dy / (innerR * 2f)) * vScale * 2f;
                            col = SampleBilinearSafe(src, u, v);
                            // Tăng độ tươi nhẹ cho tâm ngọc
                            col = Color.Lerp(col, accent, 0.12f);
                        }
                        else
                        {
                            float g = Mathf.Clamp01(1f - dist / innerR);
                            col = Color.Lerp(accent * 0.45f, Color.Lerp(accent, Color.white, 0.45f), g);
                        }
                        // Highlight bóng kính góc trên trái
                        float hlDist = Vector2.Distance(new Vector2(dx, dy), new Vector2(-innerR * 0.32f, innerR * 0.34f));
                        if (hlDist < innerR * 0.35f)
                        {
                            float hl = Mathf.Pow(1f - hlDist / (innerR * 0.35f), 2f) * 0.42f;
                            col = Color.Lerp(col, Color.white, hl);
                        }
                    }

                    // Nếu là Element mục tiêu: vẽ thêm mũi tên vàng nhỏ ở cạnh dưới làm dấu hiệu "Đưa xuống đáy!"
                    if (isElement && dy < -innerR * 0.48f && dy > -outerR * 0.96f && Mathf.Abs(dx) < (dy + outerR * 0.98f) * 0.95f)
                    {
                        col = Color.Lerp(gold, Color.white, 0.45f);
                    }
                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }
            return ToSprite(tex, 128f);
        }

        // Mỗi nguyên tố có dáng cắt đá quý hơi khác nhau giúp cả người mù màu cũng phân biệt cực dễ!
        static float GetShapeDist(float dx, float dy, int shapeIdx)
        {
            float ax = Mathf.Abs(dx), ay = Mathf.Abs(dy);
            switch (shapeIdx)
            {
                case 0: // Earth: Lục bảo vuông bo góc (Emerald cut)
                    return Mathf.Max(Mathf.Max(ax, ay) * 1.04f, (ax + ay) * 0.78f);
                case 1: // Water: Tròn giọt nước mềm
                    return Mathf.Sqrt(dx * dx + dy * dy);
                case 2: // Fire: Bát giác vát sắc
                    return Mathf.Max(Mathf.Max(ax, ay) * 1.06f, (ax + ay) * 0.76f);
                case 3: // Wind: Thoi kim cương bo mềm
                    return Mathf.Lerp(Mathf.Sqrt(dx * dx + dy * dy), (ax + ay) * 0.82f, 0.55f);
                case 4: // Lightning: Lục giác năng lượng
                    return Mathf.Max(ax * 0.92f + ay * 0.52f, ay * 1.04f);
                default: // Void & Element: Cầu tròn hoàn hảo
                    return Mathf.Sqrt(dx * dx + dy * dy);
            }
        }

        static Sprite MakeBoardTile(Color fill, Color border)
        {
            int N = 96;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float d = SdRoundBox(x - 47.5f, y - 47.5f, 44f, 44f, 10f);
                    if (d > 1.2f) { tex.SetPixel(x, y, Color.clear); continue; }
                    float a = Mathf.Clamp01(1.2f - d);
                    Color c = d > -3.0f ? border : fill;
                    c.a *= a;
                    tex.SetPixel(x, y, c);
                }
            }
            return ToSprite(tex, 96f);
        }

        static Sprite MakeLeylineSprite()
        {
            int N = 128;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            Color gold = new Color(1f, 0.82f, 0.25f, 0.92f);
            Color cyan = new Color(0.4f, 0.95f, 1f, 0.85f);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float dx = x - 63.5f, dy = y - 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring1 = Mathf.Abs(r - 54f);
                    float ring2 = Mathf.Abs(r - 44f);
                    float dBox = Mathf.Abs(Mathf.Abs(dx) + Mathf.Abs(dy) - 56f) * 0.7f;
                    float m = Mathf.Min(ring1, Mathf.Min(ring2, dBox));
                    if (m > 3.2f)
                    {
                        float glow = Mathf.Clamp01(1f - r / 60f) * 0.16f;
                        tex.SetPixel(x, y, new Color(1f, 0.82f, 0.22f, glow));
                        continue;
                    }
                    float a = Mathf.Clamp01((3.2f - m) / 2.2f);
                    Color c = Color.Lerp(gold, cyan, ring2 < ring1 ? 0.35f : 0f);
                    c.a = a * 0.9f;
                    tex.SetPixel(x, y, c);
                }
            }
            return ToSprite(tex, 128f);
        }

        static Sprite MakePortalSprite()
        {
            int N = 64;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            Color gold = new Color(1f, 0.84f, 0.28f, 0.9f);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float dx = Mathf.Abs(x - 31.5f);
                    float ny = y / 63f;
                    // Vẽ hình chevron mũi tên xuống ▼
                    float lineY = 0.28f + dx * 0.014f;
                    float d = Mathf.Abs(ny - lineY);
                    float a = (dx < 20f && d < 0.09f) ? Mathf.Clamp01((0.09f - d) / 0.04f) : 0f;
                    tex.SetPixel(x, y, new Color(gold.r, gold.g, gold.b, a * 0.85f));
                }
            }
            return ToSprite(tex, 128f);
        }

        static Sprite MakeIceSprite()
        {
            int N = 128;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            Color c1 = new Color(0.55f, 0.90f, 1.0f, 0.92f);
            Color c2 = new Color(0.22f, 0.62f, 0.88f, 0.95f);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float dx = x - 63.5f, dy = y - 63.5f;
                    float d = SdRoundBox(dx, dy, 54f, 54f, 12f);
                    if (d > 1.2f) { tex.SetPixel(x, y, Color.clear); continue; }
                    float bevel = Mathf.Clamp01((-d) / 12f);
                    Color c = Color.Lerp(Color.white, Color.Lerp(c2, c1, (x + y) / 256f), bevel * 0.85f);
                    // Các đường vân tinh thể băng chéo
                    float facet = Mathf.Abs((dx * 0.7f + dy * 0.7f) % 26f);
                    if (facet < 2.2f || Mathf.Abs(dx - dy * 0.45f) < 2.0f) c = Color.Lerp(c, Color.white, 0.55f);
                    c.a = Mathf.Clamp01(1.2f - d) * 0.94f;
                    tex.SetPixel(x, y, c);
                }
            }
            return ToSprite(tex, 128f);
        }

        static Sprite MakeRockSprite(bool cracked)
        {
            int N = 128;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            Color dark = new Color(0.22f, 0.21f, 0.26f, 1f);
            Color light = new Color(0.46f, 0.44f, 0.52f, 1f);
            Color magma = new Color(1.0f, 0.52f, 0.14f, 1f);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float dx = x - 63.5f, dy = y - 63.5f;
                    float d = SdRoundBox(dx, dy, 54f, 54f, 14f);
                    if (d > 1.2f) { tex.SetPixel(x, y, Color.clear); continue; }
                    float n = Mathf.PerlinNoise(x * 0.08f + 3.1f, y * 0.08f + 7.4f);
                    Color c = Color.Lerp(dark, light, n * 0.75f + (-dx + dy) / 260f + 0.2f);
                    if (d > -5f) c = Color.Lerp(c, dark * 0.65f, 0.6f);
                    if (cracked)
                    {
                        float cr1 = Mathf.Abs(dy - Mathf.Sin(dx * 0.09f) * 10f - dx * 0.5f);
                        float cr2 = Mathf.Abs(dx + Mathf.Sin(dy * 0.11f) * 8f - dy * 0.35f);
                        float cr = Mathf.Min(cr1, cr2);
                        if (cr < 3.6f) c = Color.Lerp(magma, Color.yellow, Mathf.Clamp01(1f - cr / 3.6f));
                    }
                    c.a = Mathf.Clamp01(1.2f - d);
                    tex.SetPixel(x, y, c);
                }
            }
            return ToSprite(tex, 128f);
        }

        static Sprite MakeChainSprite()
        {
            int N = 128;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            Color iron = new Color(0.76f, 0.80f, 0.88f, 0.96f);
            Color shadow = new Color(0.16f, 0.18f, 0.24f, 0.96f);
            Color lockGold = new Color(0.95f, 0.76f, 0.24f, 1f);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float dx = x - 63.5f, dy = y - 63.5f;
                    if (Mathf.Abs(dx) > 56f || Mathf.Abs(dy) > 56f) { tex.SetPixel(x, y, Color.clear); continue; }

                    // Ổ khóa trung tâm
                    float lockD = SdRoundBox(dx, dy + 4f, 13f, 11f, 4f);
                    if (lockD < 1.2f)
                    {
                        Color lc = lockD > -2.5f ? shadow : lockGold;
                        if (Mathf.Abs(dx) < 2.5f && dy > -10f && dy < -1f) lc = shadow;
                        lc.a = Mathf.Clamp01(1.2f - lockD);
                        tex.SetPixel(x, y, lc);
                        continue;
                    }
                    // Hai dải xích chéo chữ X
                    float d1 = Mathf.Abs(dx - dy);
                    float d2 = Mathf.Abs(dx + dy);
                    float d = Mathf.Min(d1, d2);
                    if (d < 8.0f)
                    {
                        float link = Mathf.Abs(Mathf.Sin((dx + (d1 < d2 ? dy : -dy)) * 0.22f));
                        float w = 4.2f + link * 3.2f;
                        if (d < w)
                        {
                            Color cc = d > w - 2.2f ? shadow : Color.Lerp(shadow, iron, 0.45f + 0.55f * link);
                            cc.a = 0.95f;
                            tex.SetPixel(x, y, cc);
                            continue;
                        }
                    }
                    tex.SetPixel(x, y, Color.clear);
                }
            }
            return ToSprite(tex, 128f);
        }

        static Sprite MakeBombBadgeSprite()
        {
            int N = 96;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float dx = x - 47.5f, dy = y - 44f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < 34f)
                    {
                        Color c = r > 28f ? new Color(1f, 0.28f, 0.20f, 1f) : new Color(0.12f, 0.08f, 0.14f, 0.95f);
                        c.a = Mathf.Clamp01(34.5f - r);
                        tex.SetPixel(x, y, c);
                    }
                    else if (dy > 26f && dy < 44f && Mathf.Abs(dx - (dy - 26f) * 0.4f) < 4.5f)
                    {
                        tex.SetPixel(x, y, new Color(1f, 0.85f, 0.25f, 1f)); // Ngòi nổ lửa
                    }
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            return ToSprite(tex, 128f);
        }

        static Sprite MakeLineOverlay(bool horiz)
        {
            int N = 128;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float u = horiz ? (x - 63.5f) : (y - 63.5f);
                    float v = horiz ? (y - 63.5f) : (x - 63.5f);
                    float au = Mathf.Abs(u), av = Mathf.Abs(v);
                    if (au > 58f) { tex.SetPixel(x, y, Color.clear); continue; }
                    float beam = Mathf.Clamp01(1f - av / 11f);
                    // Đầu mũi tên 2 bên
                    float arrow = (au > 38f && av < (58f - au) * 1.15f) ? 1f : 0f;
                    float a = Mathf.Max(beam * 0.85f, arrow * 0.95f);
                    tex.SetPixel(x, y, new Color(1f, 0.97f, 0.78f, a));
                }
            }
            return ToSprite(tex, 128f);
        }

        static Sprite MakeFlaskOverlay()
        {
            int N = 128;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float dx = x - 63.5f, dy = y - 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float burst = 48f + 6f * Mathf.Sin(ang * 8f);
                    float d = Mathf.Abs(r - burst);
                    float a = d < 5.5f ? Mathf.Clamp01((5.5f - d) / 3f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 0.62f, 0.15f, a * 0.95f));
                }
            }
            return ToSprite(tex, 128f);
        }

        static Sprite MakePhilosopherStone()
        {
            int N = 128;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float dx = x - 63.5f, dy = y - 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 55f) { tex.SetPixel(x, y, Color.clear); continue; }
                    float ang = (Mathf.Atan2(dy, dx) + Mathf.PI) / (2f * Mathf.PI);
                    Color rainbow = Color.HSVToRGB(ang, 0.75f, 1.0f);
                    float center = Mathf.Clamp01(1f - r / 54f);
                    Color c = Color.Lerp(rainbow, Color.white, Mathf.Pow(center, 2.2f) * 0.75f);
                    if (r > 47f) c = Color.Lerp(c, new Color(1f, 0.88f, 0.35f), 0.7f);
                    c.a = Mathf.Clamp01(55.5f - r);
                    tex.SetPixel(x, y, c);
                }
            }
            return ToSprite(tex, 128f);
        }

        static Sprite MakeIconMedallion(Texture2D src, Color accent, int fallbackKind)
        {
            int N = 96;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            bool readable = false;
            if (src != null) { try { src.GetPixel(0, 0); readable = true; } catch { readable = false; } }
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float dx = x - 47.5f, dy = y - 47.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 45f) { tex.SetPixel(x, y, Color.clear); continue; }
                    Color c;
                    if (r > 39f) c = Color.Lerp(accent, Color.white, 0.45f);
                    else if (readable)
                    {
                        c = SampleBilinearSafe(src, 0.5f + dx / 84f, 0.5f + dy / 84f);
                    }
                    else
                    {
                        c = Color.Lerp(accent * 0.45f, accent, 1f - r / 42f);
                        // Biểu tượng Bình Chuyển Hóa (vòng xoáy giả kim)
                        if (fallbackKind == 3)
                        {
                            float sw = Mathf.Abs(r - 22f);
                            if (sw < 4.5f || (Mathf.Abs(dx) < 8f && dy > 6f && dy < 28f))
                                c = Color.Lerp(c, new Color(0.55f, 1f, 0.95f), 0.85f);
                        }
                        else if (fallbackKind == 4 && (Mathf.Abs(Mathf.Abs(dx) - 9f) < 4.5f && Mathf.Abs(dy) < 16f))
                        {
                            c = Color.white;
                        }
                    }
                    c.a = Mathf.Clamp01(45.5f - r);
                    tex.SetPixel(x, y, c);
                }
            }
            return ToSprite(tex, 96f);
        }

        static Sprite MakeRoundedRectSprite(int N, float radius)
        {
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            float half = (N - 1) * 0.5f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = SdRoundBox(x - half, y - half, half - 1.5f, half - 1.5f, radius);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1.2f - d)));
                }
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);
            int b = Mathf.RoundToInt(radius + 2f);
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static Sprite MakeSoftCircle(int N)
        {
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            float half = (N - 1) * 0.5f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - r), 1.6f)));
                }
            return ToSprite(tex, 64f);
        }

        static Sprite MakeStarSprite(bool full)
        {
            int N = 64;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            Color gold = full ? new Color(1f, 0.84f, 0.22f, 1f) : new Color(0.28f, 0.26f, 0.36f, 0.85f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x - 31.5f) / 28f, dy = (y - 31.5f) / 28f;
                    float ang = Mathf.Atan2(dy, dx) - Mathf.PI * 0.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a5 = Mathf.Repeat(ang, Mathf.PI * 2f / 5f) - Mathf.PI / 5f;
                    float starR = Mathf.Cos(Mathf.PI / 5f) / Mathf.Cos(a5 * 0.62f) * 0.62f + 0.22f * Mathf.Cos(ang * 5f);
                    float a = Mathf.Clamp01((starR - r) * 18f);
                    tex.SetPixel(x, y, new Color(gold.r, gold.g, gold.b, a * gold.a));
                }
            return ToSprite(tex, 64f);
        }

        static Sprite MakeSelectionFrame()
        {
            int N = 128;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = x - 63.5f, dy = y - 63.5f;
                    float d = Mathf.Abs(SdRoundBox(dx, dy, 56f, 56f, 14f));
                    bool corner = Mathf.Abs(dx) > 30f && Mathf.Abs(dy) > 30f;
                    float a = (corner && d < 3.8f) ? Mathf.Clamp01((3.8f - d) / 2f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 0.92f, 0.35f, a));
                }
            return ToSprite(tex, 128f);
        }

        static float SdRoundBox(float px, float py, float bx, float by, float r)
        {
            float qx = Mathf.Abs(px) - (bx - r);
            float qy = Mathf.Abs(py) - (by - r);
            return Vector2.Distance(new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)), Vector2.zero) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }
    }
}
