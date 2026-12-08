# ⚗️ Alchemy Match

![Unity](https://img.shields.io/badge/Unity-6000.4.3f1%20(URP%202D)-black?logo=unity)
![Language](https://img.shields.io/badge/Language-C%23-239120?logo=csharp)
![Genre](https://img.shields.io/badge/Genre-Puzzle%20Match--3-8A2BE2)
![Levels](https://img.shields.io/badge/Campaign-50%20Levels%20(Sawtooth%20API)-F5B041)
![Platform](https://img.shields.io/badge/Platform-Windows%2064--bit-0078D6?logo=windows)

**Alchemy Match** là tựa game giải đố **Puzzle Match-3** chủ đề **Giả Kim Thuật** được phát triển trên **Unity 6 (Universal Render Pipeline 2D)**. Người chơi vào vai một Nhà Giả Kim điều khiển 6 nguyên tố tự nhiên, kích hoạt các phản ứng xúc tác dây chuyền, vượt qua các tầng phong ấn để thu thập đủ **Nguyên Tố Mục Tiêu** qua chiến dịch **50 màn chơi** được cân bằng độ khó bằng mô hình toán học **Alchemy Pressure Index (API)** và kiểm chứng tự động bằng Bot mô phỏng Monte-Carlo.

---

## 🚀 Tải & Chơi Ngay (Windows 64-bit)

Kho mã nguồn đã đính kèm sẵn **2 phiên bản chạy trực tiếp trên Windows** trong thư mục [`Builds/`](Builds/):

1. **Bản đóng gói 1 file duy nhất (Khuyên dùng):**
   - Tải file [`Builds/AlchemyMatch_run.exe`](Builds/AlchemyMatch_run.exe) về bất kỳ đâu trên máy tính và nhấp đúp để chơi ngay (tự động trích xuất thư viện runtime lần đầu khởi động, không cần cài đặt).
2. **Bản thư mục đầy đủ:**
   - Tải toàn bộ thư mục [`Builds/Windows/`](Builds/Windows/) và khởi chạy `AlchemyMatch.exe` *(lưu ý giữ `AlchemyMatch.exe` nằm cùng thư mục với `UnityPlayer.dll` và `AlchemyMatch_Data`)*.
3. **Chạy trực tiếp từ mã nguồn trong Unity Editor:**
   - Mở dự án bằng **Unity Hub** với phiên bản **Unity `6000.4.3f1`**.
   - Mở scene [`Assets/Scenes/SampleScene.unity`](Assets/Scenes/SampleScene.unity) và nhấn **Play (▶)** — hệ thống `AlchemyBootstrap` sẽ tự động khởi tạo toàn bộ bàn cờ, giao diện, âm thanh và dữ liệu 50 màn chơi.

---

## ✨ Điểm Nổi Bật & Cơ Chế Gameplay

### 1. Lối chơi Thu thập Nguyên Tố (Element Drop Match-3)
- Bàn cờ gồm **6 loại Ngọc Nguyên Tố**: **Đất** (*Earth*), **Nước** (*Water*), **Lửa** (*Fire*), **Gió** (*Wind*), **Sét** (*Lightning*) và **Hư Không** (*Void*).
- Khác với Match-3 tính điểm đơn thuần, mục tiêu cốt lõi của mỗi màn là mở đường rơi theo trọng lực để đưa các **Nguyên Tố Mục Tiêu (viền vàng `▼`)** chạm xuống **Cổng Thu Thập** ở đáy bàn cờ trong giới hạn lượt đi cho phép.
- Hệ thống tự động phát hiện bế tắc (*Deadlock Detection*) để xáo trộn bàn cờ và tự động gợi ý nước đi thông minh (*Smart Hint*) sau 4.2 giây chờ.

### 2. Ngọc Xúc Tác (Catalysts) & Đại Phản Ứng Kết Hợp Kép
Ghép từ 4 viên ngọc cùng màu trở lên để tổng hợp các **Ngọc Xúc Tác** mang sức công phá diện rộng:

| Tổ hợp ghép | Ngọc Xúc Tác tạo thành | Hiệu ứng kích hoạt |
| :--- | :--- | :--- |
| **4 viên thẳng hàng** | **Tia Xúc Tác Ngang / Dọc** (`LineH` / `LineV`) | Phóng chùm tia quét sạch toàn bộ 1 hàng ngang hoặc 1 cột dọc. |
| **Hình chữ `T` hoặc `L`** | **Bình Xúc Tác** (`Flask`) | Phát nổ ma lực phá hủy vùng `3×3` xung quanh tâm nổ. |
| **5 viên thẳng hàng** | **Đá Hiền Giả** (`Philosopher's Stone`) | Thanh tẩy toàn bộ các viên ngọc cùng màu được chọn trên toàn bàn cờ. |

> **Phản ứng Kết Hợp Kép (Dual Catalyst Combos):** Hoán đổi trực tiếp **2 viên Ngọc Xúc Tác bất kỳ** nằm cạnh nhau sẽ kích hoạt đại phản ứng giả kim:
> - `Tia + Tia`: Càn quét chữ thập (`+`) toàn hàng và cột tại tâm giao nhau.
> - `Tia + Bình`: Đại càn quét **3 hàng ngang × 3 cột dọc** cùng lúc.
> - `Bình + Bình`: Vụ nổ siêu rộng vùng **`5×5`**.
> - `Đá Hiền Giả + Tia / Bình`: Biến toàn bộ các viên ngọc của màu nhiều nhất trên bàn thành Tia Xúc Tác hoặc Bình Xúc Tác rồi kích nổ đồng loạt.
> - `Đá Hiền Giả + Đá Hiền Giả`: **Đại Thanh Tẩy** — quét sạch mọi viên ngọc màu và bào mòn đồng loạt 1 lớp máu của toàn bộ chướng ngại vật trên bàn cờ.

### 3. Cơ chế Giả Kim Đặc Trưng: Lò Luyện & Mạch Ma Lực
- **⚗️ Lò Luyện Giả Kim (`Alchemy Cauldron`):** Mỗi viên ngọc bị phá hủy sẽ tích lũy năng lượng vào Lò Luyện trên thanh HUD. Khi đạt ngưỡng đầy, Lò Luyện tự động phóng tia ma lực biến một viên ngọc thường trên bàn thành Ngọc Xúc Tác (hoặc ưu tiên giải trừ/kéo dài thời gian khi có Bom nguy cấp).
- **✨ Ô Mạch Ma Lực (`Leyline Tiles — L`):** Những ô cổ ngữ phát sáng xoay tròn trên mặt bàn cờ. Khi người chơi ghép nổ ngọc đè lên ô Mạch Ma Lực, cổ ngữ sẽ phóng tia sét cộng hưởng phá vỡ ngẫu nhiên một chướng ngại vật hoặc ô ngọc khác từ xa.

### 4. Hệ thống Chướng Ngại Vật, Hiệu ứng Boss & Vật phẩm Hỗ trợ (Boosters)

| Thành phần | Ký hiệu | Đặc tính kỹ thuật trong màn chơi |
| :--- | :---: | :--- |
| **Băng Giá** (*Ice*) | `I` | Phủ băng lên ô bàn cờ (`1 HP`), vỡ khi ghép ngọc ngay tại ô đó hoặc trúng tia xúc tác. |
| **Đá Cứng** (*Hard Rock*) | `R` | Khối đá đặc chặn đứng đường rơi nguyên tố (`2 HP`), chỉ vỡ khi có nước ghép nổ ở 4 ô kề cạnh hoặc trúng xúc tác. |
| **Khóa Xích** (*Chain Lock*) | `C` | Trói chặt viên ngọc bên trong không thể di chuyển (`1 HP`), mở khóa khi ghép cùng màu với viên bị xích hoặc nổ xúc tác. |
| **Bom Hẹn Giờ** (*Time Bomb*) | `B` | Đếm ngược sau mỗi lượt đi; nếu bộ đếm về `0` quả bom sẽ phát nổ và xử thua ngay lập tức. |
| **Hiệu ứng Boss** (*Boss Hazards*) | `★` | Ở các màn Boss cuối chương (`Màn 20, 30, 40, 48, 50`), sau mỗi chu kỳ lượt đi Boss chủ động đóng băng, hóa đá hoặc trói xích thêm ô trên bàn. |

**3 Vật phẩm Hỗ trợ (Boosters) không tốn lượt đi:**
- 🔨 **Búa Giả Kim (`Hammer`):** Đập vỡ tức thì 1 viên ngọc hoặc bóc 1 lớp giáp của chướng ngại vật bất kỳ.
- 🧪 **Thuốc Tráo (`Swap Potion`):** Hoán đổi cưỡng bức 2 viên ngọc kề nhau mà không cần tạo thành bộ 3 hợp lệ.
- 🔮 **Bình Chuyển Hóa (`Transmute Vial`):** Xáo trộn lại toàn bộ ngọc trên bàn cờ và cộng thêm **`+3` lượt đếm ngược** cho tất cả Bom Hẹn Giờ đang hiện diện.

---

## 📈 Thiết Kế 50 Màn Chơi & Công Thức Độ Khó API

Chiến dịch gồm **50 màn chơi** chia thành **5 Chương** theo cấu trúc **Đường cong độ khó Răng Cưa (*Sawtooth Difficulty Curve*)**: độ khó tăng dần qua từng cụm màn, xen kẽ các màn hạ nhiệt (*Breather Levels*) ngay sau màn đỉnh/Boss hoặc khi vừa giới thiệu cơ chế mới.

| Chương | Màn chơi | Chủ đề & Cơ chế mở khóa chính | Dải độ khó API |
| :---: | :---: | :--- | :---: |
| **Chương 1** | `Màn 1 – 10` | **Khởi Nguyên Giả Kim:** Làm quen thu thập Nguyên Tố, Ngọc Xúc Tác, Lò Luyện, Mạch Ma Lực & Búa Giả Kim. | `18 – 42` |
| **Chương 2** | `Màn 11 – 20` | **Tầng Băng Vĩnh Cửu:** Mở khóa chướng ngại **Băng (`I`)**, Thuốc Tráo & Boss Băng Giá (Màn 20). | `34 – 60` |
| **Chương 3** | `Màn 21 – 30` | **Pháo Đài Đá Cứng:** Mở khóa **Đá Cứng 2 HP (`R`)**, Bình Chuyển Hóa & Boss Hóa Đá (Màn 30). | `45 – 72` |
| **Chương 4** | `Màn 31 – 40` | **Mê Cung Xiềng Xích:** Mở khóa **Khóa Xích (`C`)** kết hợp Băng/Đá nhiều lớp & Boss Xiềng Xích (Màn 40). | `54 – 84` |
| **Chương 5** | `Màn 41 – 50` | **Lò Luyện Hư Không:** Mở khóa **Bom Hẹn Giờ (`B`)**, bàn cờ 6 màu nguyên tố & Đại Boss Giả Kim (Màn 50). | `62 – 93` |

### Công thức định lượng Alchemy Pressure Index (API)
Mỗi màn chơi được định lượng áp lực bằng chỉ số **API** tính trực tiếp trong `AlchemyMatch.Core.Calc`:

$$\text{API} = \frac{(C^2 + 3E) \times \left(1 + \dfrac{N_{\text{ice}} + 2N_{\text{rock}} + N_{\text{chain}}}{W \times H}\right) \times (1 + 0.5 N_{\text{bomb}})}{M} \times 12$$

*Trong đó:* $C$ là số màu ngọc (`4–6`), $E$ là số Nguyên Tố mục tiêu cần thu thập, $W \times H$ là kích thước lưới bàn cờ, $N_{\text{ice}}, N_{\text{rock}}, N_{\text{chain}}, N_{\text{bomb}}$ là mật độ chướng ngại vật & bom, và $M$ là số lượt đi giới hạn.
- **Phân hạng độ khó:** `Tutorial` ($\le 35$) • `Normal` ($35 - 55$) • `Hard` ($55 - 75$) • `Very Hard` ($75 - 90$) • `Nightmare` ($> 90$).

---

## 🔊 Kỹ Thuật Lập Trình Âm Thanh

Hệ thống âm thanh trong [`SoundController.cs`](Assets/Scripts/Game/SoundController.cs) được thiết kế tách biệt đa kênh để phản hồi tức thời theo trạng thái vật lý của bàn cờ:
- **Kiến trúc 3 kênh `AudioSource` độc lập:** Tách riêng kênh Nhạc nền vòng lặp (`bgmSource`), kênh Hiệu ứng giao diện chuẩn (`sfxSource` dùng `PlayOneShot` chống cắt tiếng) và kênh Biến thiên tần số (`pitchSource`), tránh hoàn toàn hiện tượng thay đổi cao độ SFX làm méo tiếng nhạc nền hoặc tiếng click UI.
- **Dynamic Pitch Escalation theo chuỗi Combo (`Cascade`):** Khi người chơi tạo chuỗi nổ dây chuyền liên tiếp, cao độ âm thanh tự động leo thang tuyến tính theo bậc combo:
  `pitch = Mathf.Clamp(0.96f + 0.08f * (cascade - 1), 0.90f, 1.55f)` — tạo hiệu ứng âm học tăng dần độ phấn khích theo từng nhịp rơi liên hoàn.
- **Phân tách sắc thái sự kiện bằng Pitch Shifting & Gain Staging:** Điều biến cao độ chuyên biệt cho phản ứng kích nổ Ngọc Xúc Tác / Mạch Ma Lực (`1.32x`) và khoảnh khắc thu thập Nguyên Tố chạm cổng (`1.35x`), kết hợp lưu trữ độc lập âm lượng BGM & SFX qua `PlayerPrefs`.

---

## 🛠️ Công Cụ Level Designer Tích Hợp Trong Unity Editor

Dự án tích hợp sẵn bộ công cụ thiết kế, cân bằng và kiểm thử màn chơi trực quan ngay bên trong Unity Editor ([`AlchemyLevelDesignerWindow.cs`](Assets/Editor/AlchemyLevelDesignerWindow.cs) & [`AlchemyLevelToolkit.cs`](Assets/Editor/AlchemyLevelToolkit.cs)):

- **Cách mở công cụ:** Trên thanh menu Unity Editor, chọn **`Alchemy Match → 🧪 Công cụ Xếp Level (Level Designer)`** *(phím tắt `Ctrl + Shift + L`)*.
- **Tính năng chính:**
  - **Vẽ lưới bàn cờ trực quan:** Click/kéo cọ để vẽ ô thường, Lỗ trống (`.`), Băng (`I`), Đá cứng (`R`), Khóa xích (`C`), Bom hẹn giờ (`B`) và Ô Mạch Ma Lực (`L`) với kích thước tùy chỉnh (`5×5` đến `9×9`).
  - **Tính toán API & Gợi ý lượt đi tự động:** Cập nhật tức thời chỉ số độ khó **API**, biểu đồ đường cong Sawtooth 50 màn và tự động giải ngược số lượt đi tối ưu (`SolveMoves`) theo mức API mục tiêu.
  - **Giả lập Bot Monte-Carlo (`Bot.cs`):** Chạy hàng trăm ván đấu tự động bằng AI chiến thuật ngay trong Editor để đo tỷ lệ thắng (*Win Rate %*) và số lượt dư trung bình trước khi xuất bản.
  - **Playtest 1-Click & Xuất JSON đồng bộ:** Nhấn nút chơi thử trực tiếp màn đang sửa trong Unity Play Mode và lưu đồng bộ vào `Assets/Resources/levels.json` cùng `Assets/StreamingAssets/levels.json`.

---

## 📂 Cấu Trúc Thư Mục Mã Nguồn

```text
Alchemy-Match/
├── Assets/
│   ├── Audio/                  # Nhạc nền (BGM) và các tệp hiệu ứng âm thanh (WAV/MP3)
│   ├── Editor/                 # Công cụ Unity Editor
│   │   ├── AlchemyBuild.cs                 # Tự động cấu hình Theme & pipeline xuất bản Build
│   │   ├── AlchemyLevelDesignerWindow.cs   # Cửa sổ thiết kế & giả lập 50 màn chơi trong Unity
│   │   └── AlchemyLevelToolkit.cs          # Bộ công cụ kiểm định & hiệu chuẩn dữ liệu Level
│   ├── Resources/              # Dữ liệu nạp tĩnh (AlchemyTheme.asset, levels.json, font tiếng Việt)
│   ├── Scenes/                 # SampleScene.unity (Scene khởi chạy chính)
│   ├── Scripts/
│   │   ├── Core/               # Lõi logic độc lập (thuần C#, không phụ thuộc MonoBehaviour)
│   │   │   ├── LevelData.cs        # Mô hình dữ liệu màn chơi & công thức độ khó Calc.Api
│   │   │   ├── MatchEngine.cs      # Máy trạng thái Match-3, trọng lực, xúc tác, lò luyện, boss
│   │   │   └── Bot.cs              # AI tự động đánh giá nước đi & mô phỏng kiểm thử màn chơi
│   │   └── Game/               # Tầng hiển thị, tương tác & âm thanh trên Unity
│   │       ├── AlchemyBootstrap.cs # Tự động khởi tạo toàn bộ hệ thống khi nạp Scene
│   │       ├── BoardView.cs        # Hiển thị bàn cờ 2D, diễn hoạt mượt mà & xử lý chuột/cảm ứng
│   │       ├── AlchemyGameUI.cs    # Giao diện Canvas: Màn hình chính, Bản đồ 50 màn, HUD & Popup
│   │       ├── ProceduralSprites.cs# Sinh sprite vector/texture động sắc nét cho UI & hiệu ứng
│   │       ├── LevelDatabase.cs    # Quản lý nạp JSON 50 màn chơi & lưu tiến trình sao PlayerPrefs
│   │       ├── SoundController.cs  # Điều khiển âm thanh đa kênh & biến thiên cao độ theo Combo
│   │       └── AlchemyTheme.cs     # ScriptableObject liên kết sprite nguyên tố và AudioClip
│   ├── Sprites/                # Hình ảnh icon 6 nguyên tố và vật phẩm hỗ trợ
│   └── StreamingAssets/        # Tệp levels.json hỗ trợ nạp nóng dữ liệu màn chơi khi chạy
├── Builds/
│   ├── AlchemyMatch_run.exe    # Bản Windows đóng gói 1 file duy nhất (tải về chạy ngay)
│   └── Windows/                # Bản Windows thư mục đầy đủ (AlchemyMatch.exe + Data)
├── Packages/                   # Cấu hình các gói Unity Package Manager (URP, Input System, 2D)
└── ProjectSettings/            # Thiết lập dự án Unity 6 (6000.4.3f1)
```

---

## 🎮 Điều Khiển Khi Chơi

- **Chuột trái / Chạm màn hình:** Nhấp chọn 2 ô ngọc kề nhau hoặc **nhấn giữ và vuốt** theo 4 hướng để hoán đổi nguyên tố.
- **Thanh Booster cuối màn hình:** Nhấp chọn **Búa Giả Kim** (sau đó chạm vào ô cần phá), **Thuốc Tráo** (chọn 2 ô kề nhau bất kỳ) hoặc **Bình Chuyển Hóa** (kích hoạt xáo bàn & cộng thêm 3 lượt cho Bom).
- **Phím `Esc`:** Tạm dừng màn chơi / Đóng hộp thoại / Quay lại màn hình trước.
