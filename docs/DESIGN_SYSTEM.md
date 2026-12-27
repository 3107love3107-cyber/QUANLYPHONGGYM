# Design System — GymPro

Hệ thống giao diện được chọn từ công cụ `ui-ux-pro-max` với truy vấn:
`gym fitness member management admin dashboard desktop` → pattern **App Shell**, style **Vibrant & Block-based**, palette **Energy orange + success green**, typography **Barlow Condensed / Barlow** (thể thao, năng lượng).

Vì là ứng dụng desktop Windows, font được thay bằng cặp font cài sẵn tương đương về tinh thần: **Bahnschrift** (tiêu đề, số liệu — dạng condensed, thể thao) và **Segoe UI** (nội dung). Toàn bộ token nằm trong `src/GymPro.WinForms/Theme/AppTheme.cs`.

## 1. Pattern: App Shell

```
┌──────────────┬─────────────────────────────────────────────────────┐
│  Sidebar 252 │  Header 88px: tiêu đề trang + đồng hồ + hành động   │
│  Logo GYMPRO ├─────────────────────────────────────────────────────┤
│  9 mục nav   │  Vùng nội dung (Padding 28,4,28,22)                 │
│  (active:    │   • Tổng quan: KPI → biểu đồ → danh sách            │
│  thanh cam)  │   • Hội viên / Gói tập / HLV / PT / Lịch tập:       │
│  User card   │     KPI → toolbar → bảng dữ liệu                    │
│  Đăng xuất   │   • Điểm danh: quick action → 2 bảng trạng thái     │
│              │   • Cảnh báo: KPI → toolbar → 2 bảng (sắp hết hạn +  │
│              │     lịch sử email)                                  │
│              │   • Báo cáo: lọc kỳ → KPI → 3 biểu đồ → 3 bảng      │
└──────────────┴─────────────────────────────────────────────────────┘
```

- Điều hướng cố định bên trái, 9 mục (Tổng quan, Hội viên, Gói tập, Điểm danh, Huấn luyện viên, Hợp đồng PT, Lịch tập PT, Cảnh báo hết hạn, Báo cáo); mục đang chọn có nền sáng hơn, icon cam và thanh nhấn cam bên trái.
- Header luôn có tiêu đề + mô tả trang, đồng hồ thời gian thực, nút hành động nhanh **Điểm danh** / **Hội viên mới**.
- Mỗi trang dùng cùng nhịp: tiêu đề thẻ (Bahnschrift 12.5) + mô tả nhỏ (Segoe UI 8.8) + nội dung; bảng dữ liệu có trạng thái rỗng thân thiện.

## 2. Bảng màu (dark theme)

| Token | Hex | Dùng cho |
|---|---|---|
| `Bg` | `#0E121A` | Nền toàn ứng dụng |
| `Sidebar` | `#0A0E15` | Nền sidebar |
| `Card` | `#181F2C` | Thẻ, bảng, nền popup |
| `CardHover` | `#1F2939` | Hover dòng/mục, nút phụ |
| `CardAlt` | `#141B27` | Thẻ lồng, ô readonly, preview thẻ |
| `InputBg` | `#0E141E` | Nền ô nhập |
| `Border` | `#283446` | Viền thẻ/ô nhập |
| `Primary` | `#F97316` | Cam năng lượng: CTA chính, thanh active, nhấn mạnh |
| `PrimaryHover` / `Pressed` | `#FB923C` / `#EA580C` | Trạng thái nút chính |
| `OnPrimary` | `#0F172A` | Chữ trên nền cam (tương phản ≥ 4.5:1) |
| `Accent` | `#22C55E` | Thành công, xu hướng tăng, gói đang hiệu lực, tỷ lệ tái đăng ký |
| `Info` / `Warning` / `Danger` / `Purple` | `#38BDF8` / `#F59E0B` / `#EF4444` / `#A78BFA` | Trạng thái, biểu đồ, badge |
| `TextPrimary` | `#F8FAFC` | Chữ chính |
| `TextSecondary` | `#CBD5E1` | Chữ phụ, nhãn |
| `TextMuted` | `#94A3B8` | Mô tả, chú thích |
| `TextDim` | `#64748B` | Chữ mờ, disabled |

Nguyên tắc: **không dùng chữ trắng trên nền cam**; nút chính dùng chữ tối `#0F172A` trên cam. Badge trạng thái luôn có **nền tối + chữ sáng** (xanh lá `#143D2B`/`#4ADE80`; đỏ `#4A1D1D`/`#FCA5A5`; vàng `#4A3413`/`#FBBF24`; tím `#2B2A5E`/`#C4B5FD`; xanh dương `#14364D`/`#7DD3FC`; xám `#2A3445`/`#CBD5E1`).

## 3. Typography

| Vai trò | Font | Cỡ / kiểu |
|---|---|---|
| Tiêu đề trang | Bahnschrift Bold | 20 pt |
| Tiêu đề hộp thoại | Bahnschrift Bold | 16 pt |
| Tiêu đề thẻ | Bahnschrift Bold | 12.5 pt |
| Giá trị KPI | Bahnschrift Bold | 20–23 pt |
| Thương hiệu / headline | Bahnschrift Bold | 17–29 pt |
| Nhãn field, nút, header bảng | Segoe UI Bold | 8.8–10 pt |
| Nội dung, bảng | Segoe UI Regular | 9–10.5 pt |
| Chú thích | Segoe UI Regular | 8.2–8.8 pt |
| Icon | Segoe MDL2 Assets | 8–17 pt |

## 3.5 Logo & bộ nhận diện thương hiệu

![Logo GymPro](logo.png)

- **Ý tưởng:** huy hiệu phòng tập thể hình dạng vòng tròn: **nắm tay nâng tạ** ở tâm, chữ `PHÒNG TẬP` / `THỂ HÌNH` trong vòng trong, dòng `BẤT CỨ LÚC NÀO` / `BẤT CỨ NƠI ĐÂU` ở vành ngoài, hai ngôi sao hai bên — nét trắng trên nền tối, tinh thần mạnh mẽ, không màu mè.
- **Wordmark:** `GYM` trắng + `PRO` cam, font Bahnschrift Bold; tagline `FITNESS CLUB` giãn chữ (giữ nguyên như trước).
- **Triển khai:** `Theme/BrandLogo.cs` nhúng ảnh `Assets/gympro-badge.png` (nét trắng, nền trong suốt, 640px) và vẽ trong mọi ô logo: thu ảnh 2 bước (640 → 2× đích → đích) bằng `HighQualityBicubic` + `PixelOffsetMode.HighQuality` để chữ/nét mảnh sắc nét; dùng ở màn hình đăng nhập (60px), sidebar (44px), thẻ hội viên (64px). Icon ứng dụng là biến thể "huy hiệu trên squircle xanh than + viền cam" (`RenderIcon`).
- **Tài sản:** `Assets/gympro-badge.png` (ảnh huy hiệu nhúng resource, LogicalName `GymPro.gympro-badge.png`); `Assets/gympro.ico` (16, 20, 24, 32, 40, 48, 64, 128, 256 px; DIB 32-bit cho ≤64px, PNG cho ≥128px) đặt làm `ApplicationIcon` + nhúng resource; `Assets/gympro-mark.png` (512px, nền trong suốt); ảnh giới thiệu `docs/logo.png`. Sinh lại bằng `GymPro.Shots.exe logo .`.
- **Kiểm tra kích thước nhỏ:** 44–64px vẫn nhận diện được vòng tròn + nắm tay nâng tạ; 16–24px (icon) giữ khối tròn trắng trên nền squircle xanh than, chữ trong huy hiệu chỉ còn là họa tiết.

## 4. Thành phần & trạng thái

- **AppButton:** bo góc 10, 6 biến thể (Primary, Secondary, Ghost, Outline, Danger, Success), hover/pressed/disabled/focus, icon glyph + nhãn, cao 34–48.
- **InputBox:** bo góc 10, placeholder, focus viền cam, lỗi viền đỏ, mật khẩu, multiline.
- **DateInput + CalendarPopup:** lịch tháng nền tối tự vẽ (T2 → CN), hôm nay viền cam, ngày chọn nền cam, hỗ trợ chọn giờ/phút.
- **AppComboBox + ComboPopup:** ô bo góc + popup danh sách nền tối, hover `CardHover`, hỗ trợ bàn phím.
- **AppCheckBox:** ô 18 px bo góc, checked nền cam + dấu tích tối.
- **PillLabel / badge bảng:** hình viên thuốc, luôn đi kèm chữ (không chỉ dựa vào màu).
- **StatCard:** icon trong ô màu nhạt + tiêu đề (tối đa 2 dòng) + số lớn + mô tả/xu hướng.
- **BarChartControl:** cột xếp chồng (gói tập cam + PT xanh), lưới ngang, nhãn trục, tổng trên đầu cột, tooltip.
- **DonutChartControl:** vòng tiến độ kèm tỷ trọng, giá trị giữa vòng, chú giải bên phải.
- **LineChartControl (mới):** biểu đồ đường tỷ lệ 0–100% cho **tỷ lệ tái đăng ký theo tháng**: vùng tô gradient, điểm tròn, nhãn giá trị, đường dóng + tooltip khi hover (hiển thị cả số hội viên tái đăng ký/đến hạn).
- **GridSurface:** DataGridView nền tối, header 42 px, dòng 46 px, selection nâu cam `#35261B`, badge vẽ trong ô, lớp phủ thông báo khi rỗng. Bảng cảnh báo dùng `AutoSizeColumnsMode = Fill` + `FillWeight` để không phát sinh cuộn ngang.
- **TabButton + tab host (Hồ sơ hội viên):** 4 tab phẳng (Gói tập, Điểm danh, Hợp đồng PT, Thanh toán), gạch chân cam, không dùng TabControl native (tránh dải trắng).
- **AppDialog / AppWindow:** cửa sổ không viền, bo góc 16, bóng đổ, kéo thả tiêu đề, footer Hủy/Lưu, lỗi cạnh nút Lưu, focus trường lỗi.
- **Toast:** thông báo nổi đáy cửa sổ, tự đóng sau 2.4 giây.
- **ConfirmDialog:** xác nhận thao tác quan trọng (khóa hội viên, hủy hợp đồng, hủy lịch, gửi email hàng loạt, ngừng bán gói, đăng xuất).
- **Thẻ hội viên (MemberCardForm):** thẻ 85.6 × 54 mm tỉ lệ chuẩn, nền gradient xanh than + vệt cam, logo GYM PRO, pill trạng thái, tên lớn, mã HV + mã thẻ, gói + hạn, khối QR trắng bo góc, chân thẻ hotline; xem trước trong khung `CardAlt`, nút **Lưu ảnh PNG** / **In thẻ**.
- **EmailSettingsForm:** checkbox chế độ mô phỏng (khi bật sẽ làm mờ các trường SMTP), các cặp field 2 cột, nút **Tạo email thử / Gửi thử**; mục **GỬI TỰ ĐỘNG THEO LỊCH** (checkbox bật/tắt, combo *Nhắc trước (ngày)* 3/7/14/30, combo giờ `HH` + phút `00/15/30/45`, nhãn *Lần chạy gần nhất*); chỉ mở được với vai trò Admin.
- **ReceiptForm (mới):** xem trước biên nhận A5 dọc trên nền giấy trắng (tương phản với theme tối): header logo + số biên nhận + pill *ĐÃ THANH TOÁN* (xanh) / *ĐÃ HOÀN TIỀN* (đỏ), khối hội viên, bảng chi tiết kẻ dòng xen kẽ, khối số tiền nền cam nhạt, khối hoàn tiền đỏ nhạt khi có, chữ ký + hotline; nút *Lưu ảnh PNG* / *In biên nhận*.
- **RefundPaymentForm (mới):** thẻ thông tin giao dịch (mã, loại, hội viên, thời gian, người thu, số tiền), đoạn cảnh báo màu cam nhạt về hệ quả hoàn tiền, ô lý do, dòng người thực hiện; nút chính màu cam *Xác nhận hoàn tiền*.
- **QrScanForm (mới):** khung xem trước camera nền tối, dòng trạng thái *Đang quét…* (cam) hoặc *Camera chưa sẵn sàng* (đỏ nhạt) kèm hướng dẫn dùng đầu đọc USB HID, nút *Bật lại camera*.
- **ChangePasswordForm (mới):** 3 ô mật khẩu dạng ẩn ký tự + checkbox *Hiện mật khẩu*, ghi chú chính sách mật khẩu, lỗi gắn đúng ô (hiện tại / mới / xác nhận); mở từ nút *Đổi mật khẩu* ở sidebar.
- **Trạng thái phân quyền trên UI:** mục điều hướng không có quyền bị ẩn khỏi sidebar (lễ tân còn 8 mục); nút quản trị danh mục/hủy giao dịch/cấu hình ở trạng thái disabled kèm tooltip giải thích; nút nghiệp vụ quầy vẫn hoạt động bình thường.

## 5. Quy tắc UX đã áp dụng

| Nguyên tắc | Cách hiện thực trong GymPro |
|---|---|
| **Phản hồi rõ ràng** | Mọi thao tác lưu/khóa/hủy/check-in/nâng cấp/xếp lịch/gửi email đều có Toast hoặc ConfirmDialog; con trỏ chờ khi gọi CSDL. |
| **Giữ dữ liệu khi lỗi validate** | Form không xóa nội dung đã nhập; đánh dấu trường lỗi, hiện thông điệp tiếng Việt và focus đúng trường. |
| **Lỗi gần nơi xảy ra** | Lỗi ở footer cạnh nút Lưu; preview gói/nâng cấp/xếp lịch hiển thị cảnh báo ngay trong thẻ xem trước; thẻ điểm danh nêu rõ lý do không check-in được. |
| **Trạng thái rỗng hữu ích** | Mỗi bảng có thông điệp hướng dẫn hành động tiếp theo. |
| **Tìm kiếm & lọc** | Ô tìm kiếm debounce 250–280 ms; bộ lọc trạng thái/khoảng ngày luôn có "Tất cả". |
| **Bàn phím & focus** | `Tab` qua mọi control; viền focus rõ; `Ctrl+1…9` đổi trang, `F5` tải lại, `Esc` đóng, `Enter` tra cứu/lưu; popup hỗ trợ phím mũi tên/Enter/Esc. |
| **Kích thước mục tiêu** | Nút chính ≥ 40 px, hàng bảng 46 px, khoảng cách 8–16 px; nút icon cửa sổ có tooltip. |
| **Tương phản** | Chữ chính/phụ ≥ 4.5:1 trên nền thẻ; không chữ trắng trên cam; trạng thái luôn có nhãn chữ. |
| **Nhất quán** | Cùng hệ thống control, bo góc, font, màu trạng thái trên 9 trang và 18 form/hộp thoại. |
| **Không lạm dụng hiệu ứng** | Chỉ hover/pressed tức thời, không animation phức tạp; biểu đồ cập nhật ngay khi đổi bộ lọc. |

## 6. Đối chiếu checklist của skill

- [x] Không dùng emoji làm icon — glyph Segoe MDL2 Assets / icon vẽ GDI+.
- [x] Cursor bàn tay trên mọi phần tử bấm được.
- [x] Hover state rõ ràng (nút, nav, dòng bảng, mục popup, điểm trên biểu đồ đường).
- [x] Tương phản chữ ≥ 4.5:1 ở chế độ tối.
- [x] Focus state hiển thị (viền nút, viền ô nhập, viền nút bàn phím).
- [x] Form: nhãn rõ ràng, lỗi tại chỗ, không xóa dữ liệu khi lỗi.
- [x] Bảng dữ liệu: header cố định, badge, empty state, double-click mở chi tiết / hoàn thành nhanh.
- [x] Biểu đồ: chú giải, nhãn trục, tooltip, không phụ thuộc riêng màu sắc (có nhãn giá trị).
- [x] Thẻ QR: vùng trắng yên tĩnh bao quanh QR, mã thẻ in rõ dưới QR, kích thước thẻ chuẩn.
- [x] Bố cục responsive theo `Dock`/`TableLayoutPanel`/percent, hoạt động từ ~1280×720 trở lên.
