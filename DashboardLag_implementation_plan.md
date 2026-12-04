# Sửa hiệu ứng cuộn không mượt trong tab Dashboard

## Mô tả vấn đề

Tab Dashboard có hiệu ứng cuộn bị giật/lag so với các tab khác (General, Windows, Network, Office). Sau khi phân tích kỹ code, tôi đã xác định được **nhiều nguyên nhân** gây ra vấn đề này.

## Phân tích nguyên nhân

### So sánh cấu trúc Dashboard vs các tab khác

| Đặc điểm | Dashboard | General/Windows | Office |
|-----------|-----------|-----------------|--------|
| DropShadowEffect trên card lớn | ✅ **3 cards** (BlurRadius=20) | ❌ Không có | ❌ Không có |
| DropShadowEffect trên buttons | ✅ **4+ shortcut buttons** (BlurRadius=10) | ❌ Không có | ❌ Không có |
| DispatcherTimer cập nhật UI | ✅ **Mỗi 2 giây** (CPU/RAM/GPU) | ❌ Không có | ❌ Không có |
| CircularProgressBar (Path + ArcSegment) | ✅ **3 vòng tròn** trong Viewbox | ❌ Không có | ❌ Không có |
| Viewbox (scaling) | ✅ Trong circular bars | ❌ Không có | ❌ Không có |
| `PanningMode` | `VerticalOnly` | Không set | Không set |

### Nguyên nhân chính (theo mức độ ảnh hưởng)

#### 🔴 1. DropShadowEffect gây lag rendering nặng
- `GlassCardStyle` dùng **2 Border layers** cho mỗi card, một layer riêng cho shadow (`BlurRadius="20"`)
- Khi cuộn, WPF phải **re-render shadow effect** cho toàn bộ card mỗi frame
- Dashboard có **3 glass cards lớn** + **4+ shortcut buttons** với shadow riêng
- **Đây là nguyên nhân #1** - DropShadowEffect trong WPF không được hardware-accelerated khi nằm trong ScrollViewer

#### 🟡 2. DispatcherTimer tick + GPU PerformanceCounter nặng
- `GetGpuUsage()` gọi `PerformanceCounterCategory.GetInstanceNames()` mỗi 2 giây → **I/O blocking** trước khi `Dispatcher.Invoke()`
- Khi timer tick đúng lúc đang scroll → **frame skip** vì Dispatcher bận

#### 🟡 3. CircularProgressBar trong Viewbox
- `Viewbox` scale nội dung bên trong → WPF phải **layout + render lại** toàn bộ PathGeometry mỗi khi value thay đổi
- 3 vòng tròn × 2 giây update = tần suất re-render cao

---

## Đề xuất thay đổi

### [MODIFY] [DashboardView.xaml](file:///e:/GGAI/Design/Views/DashboardView.xaml)

#### Thay đổi 1: Tối ưu DropShadowEffect trên GlassCardStyle
- **Bật `CacheMode="BitmapCache"`** trên Border chứa shadow → WPF cache shadow dưới dạng bitmap, không phải re-blur mỗi frame
- Hoặc bỏ shadow layer riêng biệt, chỉ giữ 1 Border với shadow nhẹ hơn

#### Thay đổi 2: Tối ưu Shortcut Button shadows
- Thêm `CacheMode="BitmapCache"` cho `ModernShortcutBtn` style
- Giảm `BlurRadius` từ 10 xuống 6

#### Thay đổi 3: Bật `CacheMode` cho CircularProgressBar containers
- Thêm `CacheMode="BitmapCache"` cho Grid chứa 3 vòng tròn

#### Thay đổi 4: Thêm `CanContentScroll="False"` (pixel-based scrolling)
- Đảm bảo ScrollViewer sử dụng pixel scrolling (mặc định là true) để cuộn mượt hơn

---

### [MODIFY] [DashboardView.xaml.cs](file:///e:/GGAI/Design/Views/DashboardView.xaml.cs)

#### Thay đổi 5: Tối ưu PerfTimer - tạm dừng khi đang cuộn
- Đăng ký event `ScrollChanged` trên ScrollViewer
- Khi user đang scroll → tạm pause `_perfTimer`
- Sau khi scroll dừng (debounce 500ms) → resume timer
- Điều này ngăn timer tick gây lag UI khi đang cuộn

#### Thay đổi 6: Di chuyển GPU counter refresh ra khỏi Dispatcher.Invoke
- `GetGpuUsage()` đang gọi `PerformanceCounterCategory.GetInstanceNames()` (I/O nặng) trước `Dispatcher.Invoke()`
- Đảm bảo tất cả logic nặng chạy hoàn toàn trong `Task.Run` trước khi gọi `Dispatcher.Invoke()` chỉ để cập nhật UI

---

## Kế hoạch thực hiện

1. **Thêm `CacheMode="BitmapCache"`** cho shadow layers trong GlassCardStyle và ModernShortcutBtn
2. **Thêm debounce scroll** - tạm dừng timer khi đang cuộn
3. **Đảm bảo GPU counter logic** không block Dispatcher thread
4. **Build và test** để verify hiệu ứng cuộn mượt hơn

## Kế hoạch xác minh

### Build tự động
- Chạy `dotnet build` để kiểm tra compile thành công

### Test thủ công
- Chạy ứng dụng, cuộn tab Dashboard, so sánh với trước khi sửa
- Kiểm tra không có lỗi visual (shadow vẫn đúng, circular bars vẫn update)

> [!IMPORTANT]
> Các thay đổi này đều là **tối ưu performance**, không thay đổi giao diện visible. Shadow effect, circular bars, và tất cả chức năng vẫn hoạt động bình thường.

> [!NOTE]
> `BitmapCache` sử dụng thêm GPU memory để cache bitmap, nhưng lượng memory rất nhỏ (vài MB) và đổi lại hiệu suất render tốt hơn đáng kể.
