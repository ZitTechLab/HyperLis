using System.Windows;
using System.Windows.Input;
using HyperLisUI.Helpers;

namespace HyperLisUI.Views.Components
{
    public partial class HyperLisUnattendInfoWindow : Window
    {
        public HyperLisUnattendInfoWindow()
        {
            InitializeComponent();
            ApplyTranslations();
        }

        public void ApplyTranslations()
        {
            // Title & Subtitle
            if (TxtTitle != null) TxtTitle.Text = LocalizationService.Get("wsapHyperLisDialogTitle") ?? "Thông tin HyperLis Autounattend";
            if (TxtSubtitle != null) TxtSubtitle.Text = LocalizationService.Get("wsapHyperLisDialogSubtitle") ?? "Tổng quan các tinh chỉnh, tối ưu hóa độc quyền và kịch bản tự động khi cài Windows";

            // Card 1: OOBE & Accounts
            if (TxtCard1Title != null) TxtCard1Title.Text = LocalizationService.Get("wsapHyperLisCard1Title") ?? "Trải nghiệm OOBE & Tài khoản";
            if (TxtCard1_1 != null) TxtCard1_1.Text = LocalizationService.Get("wsapHyperLisCard1_1") ?? "Tự động bỏ qua toàn bộ các bước OOBE rườm rà (điều khoản EULA, mạng Wi-Fi ban đầu, chẩn đoán người dùng).";
            if (TxtCard1_2 != null) TxtCard1_2.Text = LocalizationService.Get("wsapHyperLisCard1_2") ?? "Bỏ qua ép buộc đăng nhập tài khoản Microsoft trực tuyến (BypassNRO = 1).";
            if (TxtCard1_3 != null) TxtCard1_3.Text = LocalizationService.Get("wsapHyperLisCard1_3") ?? "Chỉ yêu cầu đặt tên: Không tạo sẵn tài khoản cứng, người dùng tự do nhập tên tài khoản và tên máy tính theo ý thích.";
            if (TxtCard1_4 != null) TxtCard1_4.Text = LocalizationService.Get("wsapHyperLisCard1_4") ?? "Bỏ qua toàn bộ yêu cầu phần cứng Windows 11 (Bypass TPM 2.0, SecureBoot, CPU, RAM, Storage).";

            // Card 2: Bloatware
            if (TxtCard2Title != null) TxtCard2Title.Text = LocalizationService.Get("wsapHyperLisCard2Title") ?? "Gỡ bỏ 45+ Bloatware & App rác";
            if (TxtCard2_1 != null) TxtCard2_1.Text = LocalizationService.Get("wsapHyperLisCard2_1") ?? "Gỡ sạch hơn 45+ ứng dụng UWP rác mặc định (Clipchamp, Cortana, Copilot, Tin tức, Thời tiết, Solitaire, Teams...).";
            if (TxtCard2_2 != null) TxtCard2_2.Text = LocalizationService.Get("wsapHyperLisCard2_2") ?? "Gỡ bỏ hoàn toàn ứng dụng và dịch vụ nền Xbox (Xbox App, Game Overlay, Identity Provider...).";
            if (TxtCard2_3 != null) TxtCard2_3.Text = LocalizationService.Get("wsapHyperLisCard2_3") ?? "Gỡ bỏ hoàn toàn Microsoft Edge và Edge WebView (tích hợp OpenWebSearch chuyển hướng link sang trình duyệt mặc định).";
            if (TxtCard2_4 != null) TxtCard2_4.Text = LocalizationService.Get("wsapHyperLisCard2_4") ?? "Gỡ bỏ hoàn toàn OneDrive khỏi hệ thống và menu khởi động.";

            // Card 3: Performance & Services
            if (TxtCard3Title != null) TxtCard3Title.Text = LocalizationService.Get("wsapHyperLisCard3Title") ?? "Tối ưu Hiệu năng & Hơn 100 Dịch vụ";
            if (TxtCard3_1 != null) TxtCard3_1.Text = LocalizationService.Get("wsapHyperLisCard3_1") ?? "Kích hoạt gói nguồn hiệu năng tối đa Ultimate Performance làm mặc định.";
            if (TxtCard3_2 != null) TxtCard3_2.Text = LocalizationService.Get("wsapHyperLisCard3_2") ?? "Kích hoạt sẵn .NET Framework 3.5 (2.0 & 3.0) trực tiếp từ bộ cài offline.";
            if (TxtCard3_3 != null) TxtCard3_3.Text = LocalizationService.Get("wsapHyperLisCard3_3") ?? "Tối ưu hóa phân tách tiến trình svchost.exe dựa theo tổng dung lượng RAM vật lý của máy.";
            if (TxtCard3_4 != null) TxtCard3_4.Text = LocalizationService.Get("wsapHyperLisCard3_4") ?? "Chuyển hơn 100 dịch vụ nền rườm rà sang Manual hoặc Disabled để giải phóng RAM & CPU.";
            if (TxtCard3_5 != null) TxtCard3_5.Text = LocalizationService.Get("wsapHyperLisCard3_5") ?? "Vô hiệu hóa và xóa sạch các tác vụ lịch trình Telemetry, CEIP theo dõi ngầm.";

            // Card 4: UI & Tweaks
            if (TxtCard4Title != null) TxtCard4Title.Text = LocalizationService.Get("wsapHyperLisCard4Title") ?? "Giao diện & Tiện ích Windows";
            if (TxtCard4_1 != null) TxtCard4_1.Text = LocalizationService.Get("wsapHyperLisCard4_1") ?? "Khôi phục menu chuột phải cổ điển Windows 10 style trên Windows 11.";
            if (TxtCard4_2 != null) TxtCard4_2.Text = LocalizationService.Get("wsapHyperLisCard4_2") ?? "Căn thanh Taskbar sang bên trái quen thuộc, dễ thao tác.";
            if (TxtCard4_3 != null) TxtCard4_3.Text = LocalizationService.Get("wsapHyperLisCard4_3") ?? "Bật tùy chọn 'End Task' trực tiếp khi chuột phải vào icon ứng dụng trên thanh Taskbar.";
            if (TxtCard4_4 != null) TxtCard4_4.Text = LocalizationService.Get("wsapHyperLisCard4_4") ?? "Mở File Explorer mặc định vào This PC thay vì Quick Access.";
            if (TxtCard4_5 != null) TxtCard4_5.Text = LocalizationService.Get("wsapHyperLisCard4_5") ?? "Luôn hiển thị phần mở rộng của file (.exe, .txt...) và tắt tính năng gộp file theo ngày.";
            if (TxtCard4_6 != null) TxtCard4_6.Text = LocalizationService.Get("wsapHyperLisCard4_6") ?? "Khôi phục trình xem ảnh huyền thoại Windows Photo Viewer làm ứng dụng mặc định siêu nhẹ.";
            if (TxtCard4_7 != null) TxtCard4_7.Text = LocalizationService.Get("wsapHyperLisCard4_7") ?? "Thêm tính năng 'Take Ownership' vào menu chuột phải để chiếm quyền quản trị file dễ dàng.";

            // Card 5: Gaming & Latency
            if (TxtCard5Title != null) TxtCard5Title.Text = LocalizationService.Get("wsapHyperLisCard5Title") ?? "Tối ưu Gaming & Độ trễ Thao tác";
            if (TxtCard5_1 != null) TxtCard5_1.Text = LocalizationService.Get("wsapHyperLisCard5_1") ?? "Ưu tiên tối đa tài nguyên GPU và CPU cho các tiến trình trò chơi (SystemProfile High Scheduling).";
            if (TxtCard5_2 != null) TxtCard5_2.Text = LocalizationService.Get("wsapHyperLisCard5_2") ?? "Tắt tính năng Xbox GameDVR ghi hình chạy ngầm gây tụt FPS.";
            if (TxtCard5_3 != null) TxtCard5_3.Text = LocalizationService.Get("wsapHyperLisCard5_3") ?? "Tối ưu hóa phản hồi chuột, hỗ trợ sấy ghìm tâm súng PUBG mượt mà, tắt gia tốc chuột.";
            if (TxtCard5_4 != null) TxtCard5_4.Text = LocalizationService.Get("wsapHyperLisCard5_4") ?? "Tắt giới hạn băng thông mạng Multimedia (Network Throttling Index = Max).";
            if (TxtCard5_5 != null) TxtCard5_5.Text = LocalizationService.Get("wsapHyperLisCard5_5") ?? "Tự động đóng ứng dụng bị treo khi tắt máy và tắt xóa pagefile giúp tắt máy siêu tốc.";

            // Card 6: Security & Cleanup
            if (TxtCard6Title != null) TxtCard6Title.Text = LocalizationService.Get("wsapHyperLisCard6Title") ?? "Bảo mật, Quyền riêng tư & Dọn dẹp";
            if (TxtCard6_1 != null) TxtCard6_1.Text = LocalizationService.Get("wsapHyperLisCard6_1") ?? "Vô hiệu hóa tự động mã hóa ổ đĩa BitLocker (tránh rủi ro mất dữ liệu).";
            if (TxtCard6_2 != null) TxtCard6_2.Text = LocalizationService.Get("wsapHyperLisCard6_2") ?? "Tắt hoàn toàn quảng cáo, gợi ý ứng dụng và mẹo vặt trên Start Menu, Settings, Màn hình khóa.";
            if (TxtCard6_3 != null) TxtCard6_3.Text = LocalizationService.Get("wsapHyperLisCard6_3") ?? "Tắt kết quả tìm kiếm web Bing trong thanh tìm kiếm Start Menu.";
            if (TxtCard6_4 != null) TxtCard6_4.Text = LocalizationService.Get("wsapHyperLisCard6_4") ?? "Tắt hoàn toàn tính năng chụp màn hình & AI Windows Recall trên Copilot+ PC.";
            if (TxtCard6_5 != null) TxtCard6_5.Text = LocalizationService.Get("wsapHyperLisCard6_5") ?? "Tự động xóa sạch thư mục sao lưu cũ C:\\Windows.old và các file cài đặt tạm Panther/Temp sau khi cài xong.";

            // Button
            if (BtnClose != null) BtnClose.Content = LocalizationService.Get("wsapHyperLisBtnClose") ?? "Close";
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = true; } catch { }
            Close();
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                try { DragMove(); } catch { }
            }
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            try { DragMove(); } catch { }
        }
    }
}

