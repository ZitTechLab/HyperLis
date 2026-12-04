# Kế hoạch triển khai Hệ thống Kiểm tra Cập nhật qua GitHub

Kế hoạch này mô tả cách thức triển khai tính năng tự động kiểm tra phiên bản mới từ một branch trên GitHub và gợi ý người dùng tải về bản cập nhật.

## Giải thích kỹ thuật

Hệ thống hoạt động dựa trên cơ chế so sánh phiên bản giữa ứng dụng cục bộ và một tệp cấu hình được lưu trữ trên GitHub.

1.  **Lưu trữ dữ liệu (GitHub Side):**
    *   Sử dụng tệp `version.json` đặt tại một branch cố định (ví dụ: `main`).
    *   Ứng dụng sẽ truy cập tệp này qua **GitHub Raw URL** (ví dụ: `https://raw.githubusercontent.com/username/repo/main/version.json`). Cách này giúp tránh giới hạn Rate Limit của GitHub API.
    *   Cấu trúc tệp JSON:
        ```json
        {
          "version": "1.0.1",
          "url": "https://github.com/username/repo/releases/latest",
          "changelog": {
             "vn": "- Sửa lỗi giao diện\n- Thêm tính năng cập nhật",
             "en": "- Fix UI bugs\n- Add update feature"
          }
        }
        ```

2.  **Cơ chế kiểm tra (App Side):**
    *   **Asynchronous Check:** Quá trình kiểm tra phiên bản được thực hiện bất đồng bộ (`async/await`) ngay sau khi ứng dụng khởi chạy thành công. Việc này đảm bảo ứng dụng không bị treo (freeze) trong khi chờ phản hồi từ mạng.
    *   **Version Comparison:** Sử dụng lớp `System.Version` của .NET để so sánh hai chuỗi phiên bản theo quy tắc `Major.Minor.Build`. Ví dụ: `1.0.1` > `1.0.0`.

3.  **Luồng người dùng (User Flow):**
    *   Nếu phát hiện phiên bản mới, ứng dụng sẽ hiển thị một cửa sổ thông báo (Custom Popup) với phong cách thiết kế của HyperLis.
    *   Người dùng nhấn "Cập nhật ngay" sẽ được chuyển hướng tới trang tải về (hoặc tự động tải bộ cài).

## Các thay đổi đề xuất

### [NEW] Update Service
#### [NEW] [UpdateService.cs](file:///e:/GGAI/Design/Services/UpdateService.cs)
*   Thực hiện việc Fetch dữ liệu từ GitHub.
*   Log logic so sánh phiên bản.
*   Cung cấp Event để thông báo cho UI khi có bản cập nhật mới.

### [Backend] Version Metadata
#### [MODIFY] [HyperLisUI.csproj](file:///e:/GGAI/Design/HyperLisUI.csproj)
*   Quản lý phiên bản tập trung tại thẻ `<Version>`.

### [Main UI] Startup Check
#### [MODIFY] [MainWindow.xaml.cs](file:///e:/GGAI/Design/MainWindow.xaml.cs)
*   Gọi `UpdateService.CheckForUpdatesAsync()` trong sự kiện [MainWindow_Loaded](file:///e:/GGAI/Design/MainWindow.xaml.cs#103-131).
*   Hiển thị thông báo nếu phát hiện phiên bản mới.

## Kế hoạch kiểm chứng

### Kiểm tra tự động
*   Giả lập tệp `version.json` cục bộ hoặc trên branch thử nghiệm.
*   Thay đổi số phiên bản trong [csproj](file:///e:/GGAI/Design/HyperLisUI.csproj) để kiểm tra các trường hợp: Bằng nhau, nhỏ hơn, lớn hơn.

### Kiểm tra thủ công
*   Kiểm tra việc hiển thị đúng ngôn ngữ (VN/EN) trong thông báo cập nhật tùy theo cài đặt của người dùng.
*   Xác nhận nút "Cập nhật" mở đúng liên kết trình duyệt.
