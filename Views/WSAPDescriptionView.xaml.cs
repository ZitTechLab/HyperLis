using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace HyperLisUI.Views
{
    public partial class WSAPDescriptionView : UserControl
    {
        private string _lastEdition = "";
        private string _lastIsoPath = "";
        private string _lastDiskName = "";
        private bool _lastIsFormat = false;
        private string _lastAdvancedSummary = "";

        public WSAPDescriptionView()
        {
            InitializeComponent();
            ApplyTranslations();
            Helpers.LocalizationService.LanguageChanged += ApplyTranslations;
        }

        public void ApplyTranslations()
        {
            if (TxtSummaryHeader != null)
                TxtSummaryHeader.Text = Helpers.LocalizationService.Get("wsapSummaryTitle") ?? "Tóm tắt cấu hình";

            if (LblSummaryEdition != null)
                LblSummaryEdition.Text = Helpers.LocalizationService.Get("wsapSummaryEdition") ?? "Phiên bản Windows";

            if (LblSummaryIso != null)
                LblSummaryIso.Text = Helpers.LocalizationService.Get("wsapSummaryIso") ?? "Tệp ISO";

            if (LblSummaryDisk != null)
                LblSummaryDisk.Text = Helpers.LocalizationService.Get("wsapSummaryDisk") ?? "Ổ đĩa đích";

            if (LblSummaryAdv != null)
                LblSummaryAdv.Text = Helpers.LocalizationService.Get("wsapSummaryAdv") ?? "Tùy chỉnh nâng cao";

            if (TxtTipsHeader != null)
                TxtTipsHeader.Text = Helpers.LocalizationService.Get("wsapTipsTitle") ?? "Gợi ý nhanh";

            if (TxtTipRecommendTitle != null)
                TxtTipRecommendTitle.Text = Helpers.LocalizationService.Get("wsapTipRecommendTitle") ?? "Khuyến dùng";

            if (TxtTipRecommendBody != null)
                TxtTipRecommendBody.Text = Helpers.LocalizationService.Get("wsapTipRecommendBody") ?? "Giữ các giá trị mặc định nếu bạn không có yêu cầu đặc biệt.";

            if (TxtTipSafetyTitle != null)
                TxtTipSafetyTitle.Text = Helpers.LocalizationService.Get("wsapTipSafetyTitle") ?? "An toàn";

            if (TxtTipSafetyBody != null)
                TxtTipSafetyBody.Text = Helpers.LocalizationService.Get("wsapTipSafetyBody") ?? "Hãy kiểm tra phân vùng đích và sao lưu dữ liệu trước khi triển khai thật.";

            // Refresh summary values if we have cached data
            RefreshSummaryValues();
        }

        public void SetStep(int step)
        {
            if (step <= 1)
            {
                DescriptionPanel.Visibility = Visibility.Visible;
                SummaryPanel.Visibility = Visibility.Collapsed;
            }
            else
            {
                DescriptionPanel.Visibility = Visibility.Collapsed;
                SummaryPanel.Visibility = Visibility.Visible;
            }
        }

        public void UpdateSummary(string edition, string isoPath, string diskName, bool isFormat, string advancedSummary)
        {
            _lastEdition = edition;
            _lastIsoPath = isoPath;
            _lastDiskName = diskName;
            _lastIsFormat = isFormat;
            _lastAdvancedSummary = advancedSummary;

            RefreshSummaryValues();
        }

        private void RefreshSummaryValues()
        {
            if (TxtSummaryEdition != null)
            {
                TxtSummaryEdition.Text = string.IsNullOrWhiteSpace(_lastEdition) 
                    ? (Helpers.LocalizationService.Get("wsapSummaryNoEdition") ?? "Chưa chọn phiên bản") 
                    : _lastEdition;
            }

            if (TxtSummaryIso != null)
            {
                if (string.IsNullOrWhiteSpace(_lastIsoPath) || _lastIsoPath.Contains("Select directory") || _lastIsoPath.Contains("Chọn đường dẫn"))
                    TxtSummaryIso.Text = Helpers.LocalizationService.Get("wsapSummaryNoIso") ?? "Chưa chọn tệp ISO";
                else
                    TxtSummaryIso.Text = System.IO.Path.GetFileName(_lastIsoPath);
            }

            if (TxtSummaryDisk != null)
            {
                TxtSummaryDisk.Text = string.IsNullOrWhiteSpace(_lastDiskName) 
                    ? (Helpers.LocalizationService.Get("wsapSummaryNoDisk") ?? "Chưa chọn ổ đĩa") 
                    : _lastDiskName;
            }

            if (TxtSummaryAdvanced != null)
            {
                TxtSummaryAdvanced.Text = string.IsNullOrWhiteSpace(_lastAdvancedSummary) 
                    ? (Helpers.LocalizationService.Get("wsapSummaryKeepDefault") ?? "Giữ cài đặt mặc định") 
                    : _lastAdvancedSummary;
            }

            if (BorderTipRisk != null && TxtTipRiskTitle != null && TxtTipRiskBody != null && PathTipRiskIcon != null)
            {
                if (_lastIsFormat)
                {
                    BorderTipRisk.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF2F2"));
                    BorderTipRisk.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FECACA"));
                    PathTipRiskIcon.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"));
                    TxtTipRiskTitle.Text = Helpers.LocalizationService.Get("wsapTipFormatTitle") ?? "Cảnh báo xóa dữ liệu";
                    TxtTipRiskTitle.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#991B1B"));
                    TxtTipRiskBody.Text = Helpers.LocalizationService.Get("wsapTipFormatBody") ?? "Tự động định dạng được BẬT. Dữ liệu trên phân vùng Boot đã chọn sẽ bị xóa hoàn toàn!";
                    TxtTipRiskBody.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B91C1C"));
                }
                else
                {
                    BorderTipRisk.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF7DF"));
                    BorderTipRisk.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F3DE9A"));
                    PathTipRiskIcon.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CE8119"));
                    TxtTipRiskTitle.Text = Helpers.LocalizationService.Get("wsapTipNoticeTitle") ?? "Lưu ý";
                    TxtTipRiskTitle.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9A5709"));
                    TxtTipRiskBody.Text = Helpers.LocalizationService.Get("wsapTipNoticeBody") ?? "Nếu bật định dạng phân vùng đích, dữ liệu trên phân vùng đó có thể bị xóa.";
                    TxtTipRiskBody.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#5A4A28"));
                }
            }
        }
    }
}