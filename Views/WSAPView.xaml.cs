using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
using HyperLisUI.Helpers;
using HyperLisUI.Models;
using HyperLisUI.Services;
using System.IO;

namespace HyperLisUI.Views
{
    public partial class WSAPView : UserControl, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public ObservableCollection<DiskInfo> Disks { get; set; } = new();
        public ObservableCollection<PartitionInfo> Partitions { get; set; } = new();
        public ObservableCollection<PartitionInfo> EfiPartitions { get; set; } = new();
        public ObservableCollection<PartitionInfo> BootPartitions { get; set; } = new();
        public ObservableCollection<string> WindowsEditions { get; set; } = new ObservableCollection<string> { Helpers.LocalizationService.Get("wsapPlaceholderIso") };

        // Bloatware Apps 3-column collections
        public ObservableCollection<BloatwareAppItem> BloatwareCol1 { get; } = new();
        public ObservableCollection<BloatwareAppItem> BloatwareCol2 { get; } = new();
        public ObservableCollection<BloatwareAppItem> BloatwareCol3 { get; } = new();
        private readonly List<BloatwareAppItem> _allBloatwareApps = new();
        private readonly UnattendBuilderService _unattendBuilderService = new();

        // Schneegans Dynamic Data Collections
        public ObservableCollection<ComboBoxItemModel> DisplayLanguages { get; } = new();
        public ObservableCollection<ComboBoxItemModel> UserLocales { get; } = new();
        public ObservableCollection<ComboBoxItemModel> KeyboardLayouts { get; } = new();
        public ObservableCollection<ComboBoxItemModel> GeoLocations { get; } = new();
        public ObservableCollection<ComboBoxItemModel> TimeZones { get; } = new();

        private WSAPDescriptionView? _descriptionView;
        public int CurrentStep { get; private set; } = 1;
        private readonly Dictionary<string, bool> _customVisualEffects = new();
        private bool _hasCustomVisualEdits = false;
        private bool _isSyncingVisualEffects = false;

        public void AttachDescriptionView(WSAPDescriptionView descView)
        {
            _descriptionView = descView;
            _descriptionView?.SetStep(CurrentStep);
            UpdateDescriptionSummary();
        }

        public WSAPView()
        {
            InitializeComponent();
            DataContext = this;
            Loaded += WSAPView_Loaded;
            Helpers.LocalizationService.LanguageChanged += ApplyTranslations;

            // Initialize Schneegans dynamic data
            InitializeDynamicUnattendData();

            // Initialize 59 bloatware apps
            InitializeBloatwareApps();
            UpdateBloatwareCount();

            // Initialize 17 Windows Visual Effects & preset state
            InitializeVisualEffects();

            // Wire listeners for summary updates
            if (ChkAutoFormat != null) ChkAutoFormat.Click += (s, e) => UpdateDescriptionSummary();
            if (ChkAutoRestart != null) ChkAutoRestart.Click += (s, e) => UpdateDescriptionSummary();
            if (ChkAddBootMenu != null) ChkAddBootMenu.Click += (s, e) => UpdateDescriptionSummary();
            if (EditionBox != null) EditionBox.SelectionChanged += (s, e) => UpdateDescriptionSummary();

            // Ngăn WPF ScrollViewer tự động phát sinh RequestBringIntoView làm giật/nhảy cuộn khi các control con nhận Focus
            WsapContentStackPanel?.AddHandler(FrameworkElement.RequestBringIntoViewEvent, new RequestBringIntoViewEventHandler((s, e) =>
            {
                e.Handled = true;
            }), true);

            WsapScrollViewer?.AddHandler(FrameworkElement.RequestBringIntoViewEvent, new RequestBringIntoViewEventHandler((s, e) =>
            {
                e.Handled = true;
            }), true);
            
            // Default selection to placeholder, ensure UI is updated
            EditionBox.SelectedIndex = 0;
            EditionBox.IsEnabled = false; // Disable until ISO selected
        }

        private void InitializeDynamicUnattendData()
        {
            try
            {
                var gen = _unattendBuilderService.Generator;

                // 1. Display Languages
                DisplayLanguages.Clear();
                foreach (var lang in gen.ImageLanguages.Values.OrderBy(x => x.DisplayName))
                {
                    DisplayLanguages.Add(new ComboBoxItemModel { Id = lang.Id, DisplayName = $"{lang.DisplayName} ({lang.Id})" });
                }

                // 2. User Locales
                UserLocales.Clear();
                foreach (var loc in gen.UserLocales.Values.OrderBy(x => x.DisplayName))
                {
                    UserLocales.Add(new ComboBoxItemModel { Id = loc.Id, DisplayName = $"{loc.DisplayName} [{loc.Id}]" });
                }

                // 3. Keyboards
                KeyboardLayouts.Clear();
                foreach (var kbd in gen.KeyboardIdentifiers.Values.OrderBy(x => x.DisplayName))
                {
                    KeyboardLayouts.Add(new ComboBoxItemModel { Id = kbd.Id, DisplayName = kbd.DisplayName });
                }

                // 4. GeoLocations
                GeoLocations.Clear();
                foreach (var geo in gen.GeoLocations.Values.OrderBy(x => x.DisplayName))
                {
                    GeoLocations.Add(new ComboBoxItemModel { Id = geo.Id, DisplayName = geo.DisplayName });
                }

                // 5. Time Zones
                TimeZones.Clear();
                foreach (var tz in gen.TimeOffsets.Values.OrderBy(x => x.DisplayName))
                {
                    TimeZones.Add(new ComboBoxItemModel { Id = tz.Id, DisplayName = tz.DisplayName });
                }

                // Set initial default selections
                if (CmbDisplayLanguage != null) CmbDisplayLanguage.SelectedValue = "en-US";
                if (CmbHomeRegion != null) CmbHomeRegion.SelectedValue = "vi-VN";
                if (CmbFirstKeyboard != null) CmbFirstKeyboard.SelectedValue = "00000409";
                if (CmbHomeGeoLocation != null) CmbHomeGeoLocation.SelectedValue = "251";
                if (CmbExplicitTimeZone != null) CmbExplicitTimeZone.SelectedValue = "SE Asia Standard Time";

                // Wire DisplayLanguage selection changed to update badge
                if (CmbDisplayLanguage != null)
                {
                    CmbDisplayLanguage.SelectionChanged += (s, e) =>
                    {
                        if (TxtLanguageBadge != null && CmbDisplayLanguage.SelectedItem is ComboBoxItemModel item)
                        {
                            TxtLanguageBadge.Text = item.DisplayName.Split(' ')[0];
                        }
                    };
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error initializing unattend dynamic data: {ex.Message}");
            }
        }

        public void ApplyTranslations()
        {
            // Headers & Cards
            WsapHeaderDestination.Text = Helpers.LocalizationService.Get("wsapHeaderDestination");
            WsapCardDiskTitle.Text = Helpers.LocalizationService.Get("wsapCardDiskTitle");
            WsapCardDiskDesc.Text = Helpers.LocalizationService.Get("wsapCardDiskDesc");
            
            WsapHeaderPartition.Text = Helpers.LocalizationService.Get("wsapHeaderPartition");
            WsapTablePartId.Text = Helpers.LocalizationService.Get("wsapTablePartId");
            WsapTableType.Text = Helpers.LocalizationService.Get("wsapTableType");
            WsapTableSize.Text = Helpers.LocalizationService.Get("wsapTableSize");
            WsapTableStyle.Text = Helpers.LocalizationService.Get("wsapTableStyle");
            WsapTableFileSystem.Text = Helpers.LocalizationService.Get("wsapTableFileSystem");
            WsapTableDrive.Text = Helpers.LocalizationService.Get("wsapTableDrive");
            WsapTableInfo.Text = Helpers.LocalizationService.Get("wsapTableInfo");
            
            WsapWarningDynamic.Text = Helpers.LocalizationService.Get("wsapWarningDynamic");
            
            WsapCardEfiTitle.Text = Helpers.LocalizationService.Get("wsapCardEfiTitle");
            WsapCardEfiDesc.Text = Helpers.LocalizationService.Get("wsapCardEfiDesc");
            WsapCardBootTitle.Text = Helpers.LocalizationService.Get("wsapCardBootTitle");
            WsapCardBootDesc.Text = Helpers.LocalizationService.Get("wsapCardBootDesc");
            
            BtnReclaimX.Content = Helpers.LocalizationService.Get("btnReclaimX") ?? "Reclaim Drive X";
            if (WsapQuestionReclaimX != null)
            {
                WsapQuestionReclaimX.Text = Helpers.LocalizationService.Get("wsapQuestionReclaimX") ?? "Bạn cần thu hồi lại dung lượng ổ cứng sau khi cài lại Windows bằng WSAP?";
            }
            
            WsapHeaderVersion.Text = Helpers.LocalizationService.Get("wsapHeaderVersion");
            WsapCardVersionTitle.Text = Helpers.LocalizationService.Get("wsapCardVersionTitle");
            WsapCardVersionDesc.Text = Helpers.LocalizationService.Get("wsapCardVersionDesc");
            
            WsapHeaderDriver.Text = Helpers.LocalizationService.Get("wsapHeaderDriver");
            WsapHeaderUnattend.Text = Helpers.LocalizationService.Get("wsapHeaderUnattend");
            
            WsapCardAdvancedTitle.Text = Helpers.LocalizationService.Get("wsapCardAdvancedTitle");
            WsapCardAdvancedDesc.Text = Helpers.LocalizationService.Get("wsapCardAdvancedDesc");
            WsapCardAdditionalTitle.Text = Helpers.LocalizationService.Get("wsapCardAdditionalTitle");
            bool isAdditionalOn = ToggleAdditionalOptions?.IsChecked == true;
            WsapCardAdditionalDesc.Text = Helpers.LocalizationService.Get(isAdditionalOn ? "wsapCardAdditionalDescOn" : "wsapCardAdditionalDescOff");
            string expandAllText = Helpers.LocalizationService.Get("wsapBtnExpandAll");
            if (string.IsNullOrEmpty(expandAllText) || expandAllText == "wsapBtnExpandAll") expandAllText = "Mở tất cả";
            if (BtnExpandAll != null) BtnExpandAll.Content = expandAllText;

            string collapseAllText = Helpers.LocalizationService.Get("wsapBtnCollapseAll");
            if (string.IsNullOrEmpty(collapseAllText) || collapseAllText == "wsapBtnCollapseAll") collapseAllText = "Thu gọn";
            if (BtnCollapseAll != null) BtnCollapseAll.Content = collapseAllText;
            WsapNoteAdditional.Text = Helpers.LocalizationService.Get("wsapNoteAdditional");
            
            // Language Warning Box
            if (WsapLangWarningTitle != null) WsapLangWarningTitle.Text = Helpers.LocalizationService.Get("wsapLangWarningTitle") ?? "Lưu ý quan trọng:";
            if (WsapLangWarningDesc1 != null) WsapLangWarningDesc1.Text = Helpers.LocalizationService.Get("wsapLangWarningDesc1") ?? "• Người dùng nên sử dụng định dạng ngôn ngữ và bố cục bàn phím là tiếng Anh để tránh sự cố không đăng nhập được do đặt mật khẩu có dấu.";
            if (WsapLangWarningDesc2 != null) WsapLangWarningDesc2.Text = Helpers.LocalizationService.Get("wsapLangWarningDesc2") ?? "• Windows Home Single Language sẽ không hỗ trợ nhiều hơn 1 ngôn ngữ hiển thị.";
            
            // Buttons
            WindowsISOBrowseBtn.Content = Helpers.LocalizationService.Get("wsapBtnBrowse");
            DriverLocationBrowseBtn.Content = Helpers.LocalizationService.Get("wsapBtnBrowse");
            UnattendFileBrowseBtn.Content = Helpers.LocalizationService.Get("wsapBtnBrowse");
            BtnStart.Content = Helpers.LocalizationService.Get("wsapBtnStart");
            
            // Checkboxes
            ChkAutoFormat.Content = Helpers.LocalizationService.Get("wsapChkAutoFormat");
            WsapBadgeDataLoss.Text = (Helpers.LocalizationService.Get("wsapBadgeDataLoss") ?? "Có thể xóa dữ liệu")
                .Replace("⚠️", string.Empty)
                .Trim();
            ChkAutoRestart.Content = Helpers.LocalizationService.Get("wsapChkAutoRestart");
            ChkAddBootMenu.Content = Helpers.LocalizationService.Get("wsapChkAddBootMenu");
            ChkBypassWin11.Content = Helpers.LocalizationService.Get("wsapChkBypassWin11");
            ChkBypassNRO.Content = Helpers.LocalizationService.Get("wsapChkBypassNRO");
            
            // Placeholders
            WindowsISOTextBox.Text = Helpers.LocalizationService.Get("wsapPlaceholderIso");
            WindowsISOTextBox.Tag = Helpers.LocalizationService.Get("wsapPlaceholderIso");
            DriverLocationTextBox.Text = Helpers.LocalizationService.Get("wsapPlaceholderDriver");
            UnattendFileTextBox.Text = Helpers.LocalizationService.Get("wsapPlaceholderUnattend");
            
            // Update Edition Placeholder if it is currently set to placeholder
            if (WindowsEditions.Count == 1)
            {
                 WindowsEditions[0] = Helpers.LocalizationService.Get("wsapPlaceholderIso");
            }

            // Stepper
            if (Step1Title != null) Step1Title.Text = Helpers.LocalizationService.Get("wsapStep1Title") ?? "Chuẩn bị";
            if (Step1Subtitle != null) Step1Subtitle.Text = Helpers.LocalizationService.Get("wsapStep1Sub") ?? "ISO · Ổ đĩa · Phiên bản";
            if (Step2Title != null) Step2Title.Text = Helpers.LocalizationService.Get("wsapStep2Title") ?? "Tùy chỉnh";
            if (Step2Subtitle != null) Step2Subtitle.Text = Helpers.LocalizationService.Get("wsapStep2Sub") ?? "Ngôn ngữ · Tài khoản · Hệ thống";
            if (Step3Title != null) Step3Title.Text = Helpers.LocalizationService.Get("wsapStep3Title") ?? "Xác nhận & Cài đặt";
            if (Step3Subtitle != null) Step3Subtitle.Text = Helpers.LocalizationService.Get("wsapStep3Sub") ?? "Kiểm tra · Áp dụng";

            // Step 1: HyperLis Unattend
            if (ChkUseHyperLisUnattend != null) ChkUseHyperLisUnattend.Content = Helpers.LocalizationService.Get("wsapChkUseHyperLisUnattend") ?? "Sử dụng HyperLis Autounattend";

            // Step 2: Recommended Card & Accordion headers
            if (TxtRecCardTitle != null) TxtRecCardTitle.Text = Helpers.LocalizationService.Get("wsapRecCardTitle") ?? "Khuyên dùng khi sử dụng WSAP";
            if (TxtNoteAutoFormat != null) TxtNoteAutoFormat.Text = Helpers.LocalizationService.Get("wsapNoteAutoFormatOff") ?? "Định dạng phân vùng được tắt mặc định để tránh chọn nhầm. Kiểm tra kỹ trước khi bật.";
            if (TxtAccLangTitle != null) TxtAccLangTitle.Text = Helpers.LocalizationService.Get("wsapAccLangTitle") ?? "Ngôn ngữ & khu vực";
            if (TxtAccLangDesc != null) TxtAccLangDesc.Text = Helpers.LocalizationService.Get("wsapAccLangDesc") ?? "Ngôn ngữ hiển thị, bàn phím, múi giờ và quốc gia.";
            if (TxtAccSetupTitle != null) TxtAccSetupTitle.Text = Helpers.LocalizationService.Get("wsapAccSetupTitle") ?? "Thiết lập cài đặt Windows";
            if (TxtAccSetupDesc != null) TxtAccSetupDesc.Text = Helpers.LocalizationService.Get("wsapAccSetupDesc") ?? "Cấu hình trải nghiệm OOBE, chính sách và các bước thiết lập.";
            if (TxtSetupBadge != null) TxtSetupBadge.Text = Helpers.LocalizationService.Get("wsapBadgeOptional") ?? "Tùy chọn";
            if (TxtAccAccountsTitle != null) TxtAccAccountsTitle.Text = Helpers.LocalizationService.Get("wsapAccAccountsTitle") ?? "Tên máy & tài khoản";
            if (TxtAccAccountsDesc != null) TxtAccAccountsDesc.Text = Helpers.LocalizationService.Get("wsapAccAccountsDesc") ?? "Đặt tên thiết bị và tạo tài khoản cục bộ sau khi cài đặt.";
            if (TxtAccountBadge != null) TxtAccountBadge.Text = Helpers.LocalizationService.Get("wsapBadgeWinDefault") ?? "Windows tự đặt";
            if (TxtAccTweaksTitle != null) TxtAccTweaksTitle.Text = Helpers.LocalizationService.Get("wsapAccTweaksTitle") ?? "Tinh chỉnh hệ thống & Giao diện";
            if (TxtAccTweaksDesc != null) TxtAccTweaksDesc.Text = Helpers.LocalizationService.Get("wsapAccTweaksDesc") ?? "Các tinh chỉnh Windows 11, hiệu ứng giao diện và biểu tượng Desktop.";
            if (TxtDesktopBadge != null) TxtDesktopBadge.Text = Helpers.LocalizationService.Get("wsapBadgeCustom") ?? "Tùy chỉnh";

            // Step 2: Accordion 1 (Language & Region) internal controls
            if (TxtAccLangCardDefault != null) TxtAccLangCardDefault.Text = Helpers.LocalizationService.Get("wsapAccLangCardDefault") ?? "Ngôn ngữ mặc định khi cài Windows";
            if (TxtAccLangLblDisplay != null) TxtAccLangLblDisplay.Text = Helpers.LocalizationService.Get("wsapAccLangLblDisplay") ?? "Ngôn ngữ hiển thị (Display Language)";
            if (TxtAccLangLblRegion != null) TxtAccLangLblRegion.Text = Helpers.LocalizationService.Get("wsapAccLangLblRegion") ?? "Định dạng khu vực (Regional Format / Locale)";
            if (TxtAccLangLblKeyboard != null) TxtAccLangLblKeyboard.Text = Helpers.LocalizationService.Get("wsapAccLangLblKeyboard") ?? "Bố cục bàn phím (Keyboard Layout)";
            if (TxtAccLangLblGeo != null) TxtAccLangLblGeo.Text = Helpers.LocalizationService.Get("wsapAccLangLblGeo") ?? "Vị trí quốc gia (Home Location / GeoID)";
            if (TxtAccLangLblTimezone != null) TxtAccLangLblTimezone.Text = Helpers.LocalizationService.Get("wsapAccLangLblTimezone") ?? "Múi giờ (Time Zone)";
            if (ChkChooseLangAtSetup != null) ChkChooseLangAtSetup.Content = Helpers.LocalizationService.Get("wsapAccLangChkManual") ?? "Chọn ngôn ngữ thủ công khi cài Windows";
            if (TxtAccLangCardAdditional != null) TxtAccLangCardAdditional.Text = Helpers.LocalizationService.Get("wsapAccLangCardAdditional") ?? "Bố cục ngôn ngữ bổ sung (Tùy chọn)";
            if (ChkSecondLang != null) ChkSecondLang.Content = Helpers.LocalizationService.Get("wsapAccLangChkSecond") ?? "Thêm ngôn ngữ & bàn phím thứ hai";
            if (TxtAccLangLblSecondLang != null) TxtAccLangLblSecondLang.Text = Helpers.LocalizationService.Get("wsapAccLangLblSecondLang") ?? "Ngôn ngữ thứ 2";
            if (TxtAccLangLblSecondKb != null) TxtAccLangLblSecondKb.Text = Helpers.LocalizationService.Get("wsapAccLangLblSecondKb") ?? "Bàn phím thứ 2";
            if (ChkThirdLang != null) ChkThirdLang.Content = Helpers.LocalizationService.Get("wsapAccLangChkThird") ?? "Thêm ngôn ngữ & bàn phím thứ ba";
            if (TxtAccLangLblThirdLang != null) TxtAccLangLblThirdLang.Text = Helpers.LocalizationService.Get("wsapAccLangLblThirdLang") ?? "Ngôn ngữ thứ 3";
            if (TxtAccLangLblThirdKb != null) TxtAccLangLblThirdKb.Text = Helpers.LocalizationService.Get("wsapAccLangLblThirdKb") ?? "Bàn phím thứ 3";

            // Step 2: Accordion 2 (Windows Setup Options) internal controls
            if (TxtAccSetupCardTitle != null) TxtAccSetupCardTitle.Text = Helpers.LocalizationService.Get("wsapAccSetupCardTitle") ?? "Trải nghiệm cài đặt ban đầu (OOBE) & Bảo mật";
            if (ChkSkipPrivacy != null) ChkSkipPrivacy.Content = Helpers.LocalizationService.Get("wsapAccSetupChkPrivacy") ?? "Bỏ qua câu hỏi quyền riêng tư OOBE";
            if (ChkSkipOnline != null) ChkSkipOnline.Content = Helpers.LocalizationService.Get("wsapAccSetupChkOnline") ?? "Bỏ qua tài khoản Microsoft (Cài đặt ngoại tuyến)";
            if (ChkBypassWin11 != null) ChkBypassWin11.Content = Helpers.LocalizationService.Get("wsapAccSetupChkBypassWin11") ?? "Bypass Windows 11 Requirements (TPM, Secure Boot)";
            if (ChkPreventBitLocker != null) ChkPreventBitLocker.Content = Helpers.LocalizationService.Get("wsapAccSetupChkBitlocker") ?? "Tắt mã hóa BitLocker tự động";
            if (ChkDisableReserved != null) ChkDisableReserved.Content = Helpers.LocalizationService.Get("wsapAccSetupChkReservedStorage") ?? "Tắt Reserved Storage (Giải phóng 7GB phân vùng)";
            if (ChkDisableWindowsUpdate != null) ChkDisableWindowsUpdate.Content = Helpers.LocalizationService.Get("wsapAccSetupChkPauseUpdate") ?? "Tạm dừng cập nhật tự động Windows Update";
            if (TxtAccSetupNoteBypass != null) TxtAccSetupNoteBypass.Text = Helpers.LocalizationService.Get("wsapAccSetupNoteBypass") ?? "Bypass phần cứng và NRO giúp quá trình cài đặt tự động diễn ra mượt mà, không bị nghẽn mạng.";

            // Step 2: Accordion 3 (Computer Name & Accounts) internal controls
            if (TxtAccCompCardName != null) TxtAccCompCardName.Text = Helpers.LocalizationService.Get("wsapAccCompCardName") ?? "Tên máy tính";
            if (RadioCompRandom != null) RadioCompRandom.Content = Helpers.LocalizationService.Get("wsapAccCompTabAuto") ?? "Tự động";
            if (RadioCompManual != null) RadioCompManual.Content = Helpers.LocalizationService.Get("wsapAccCompTabCustom") ?? "Tự đặt";
            if (RadioCompSetup != null) RadioCompSetup.Content = Helpers.LocalizationService.Get("wsapAccCompTabPrompt") ?? "Nhập khi cài đặt";
            if (TxtAccCompNote != null) TxtAccCompNote.Text = Helpers.LocalizationService.Get("wsapAccCompNote") ?? "Tối đa 15 ký tự; nên dùng chữ, số và dấu gạch ngang.";
            if (TxtAccCompCardAccounts != null) TxtAccCompCardAccounts.Text = Helpers.LocalizationService.Get("wsapAccCompCardAccounts") ?? "Tài khoản cục bộ ";
            if (TxtAccCompOptional != null) TxtAccCompOptional.Text = Helpers.LocalizationService.Get("wsapAccCompOptional") ?? "(không bắt buộc)";
            if (BtnAddAccount != null) BtnAddAccount.Content = Helpers.LocalizationService.Get("wsapAccCompBtnAdd") ?? "+ Thêm tài khoản";
            if (ChkAutoLogonUi != null) ChkAutoLogonUi.Content = Helpers.LocalizationService.Get("wsapAccCompChkAutoLogon") ?? "Tự động đăng nhập vào tài khoản này sau khi cài đặt";
            if (ChkObscurePasswordsUi != null) ChkObscurePasswordsUi.Content = Helpers.LocalizationService.Get("wsapAccCompChkObscurePass") ?? "Mã hóa mật khẩu trong tệp autounattend.xml";
            if (TxtAccCompWarningPass != null) TxtAccCompWarningPass.Text = Helpers.LocalizationService.Get("wsapAccCompWarningPass") ?? "Mật khẩu trong tệp answer có thể bị truy xuất; Demo không lưu hoặc xuất mật khẩu nhập vào.";
            if (TxtAccountUsername != null) TxtAccountUsername.Tag = Helpers.LocalizationService.Get("wsapPlaceholderAccountUser") ?? "Tên người dùng";
            if (TxtAccountDisplayName != null) TxtAccountDisplayName.Tag = Helpers.LocalizationService.Get("wsapPlaceholderAccountDisplay") ?? "Tên hiển thị";

            // Step 2: Accordion 4 (System Tweaks & Interface) internal controls
            if (TxtAccTweaksCardTweaks != null) TxtAccTweaksCardTweaks.Text = Helpers.LocalizationService.Get("wsapAccTweaksCardTweaks") ?? "Tinh chỉnh hệ thống Windows 11";
            if (ChkClassicContextMenu != null) ChkClassicContextMenu.Content = Helpers.LocalizationService.Get("wsapTweakClassicMenu") ?? "Menu chuột phải cổ điển (Windows 10 style)";
            if (ChkLeftTaskbar != null) ChkLeftTaskbar.Content = Helpers.LocalizationService.Get("wsapTweakTaskbarLeft") ?? "Căn thanh Taskbar sang bên trái";
            if (ChkShowFileExt != null) ChkShowFileExt.Content = Helpers.LocalizationService.Get("wsapTweakFileExt") ?? "Luôn hiển thị đuôi mở rộng file (.txt, .exe, ...)";
            if (ChkShowHiddenFiles != null) ChkShowHiddenFiles.Content = Helpers.LocalizationService.Get("wsapTweakHiddenFiles") ?? "Hiển thị tệp tin và thư mục ẩn";
            if (ChkDisableBing != null) ChkDisableBing.Content = Helpers.LocalizationService.Get("wsapTweakBingSearch") ?? "Tắt kết quả tìm kiếm web Bing trong Start Menu";
            if (ChkShowEndTask != null) ChkShowEndTask.Content = Helpers.LocalizationService.Get("wsapTweakEndTask") ?? "Hiện nút 'End Task' khi chuột phải Taskbar";
            if (ChkEnableLongPaths != null) ChkEnableLongPaths.Content = Helpers.LocalizationService.Get("wsapTweakLongPaths") ?? "Bật hỗ trợ đường dẫn dài (> 260 ký tự)";
            if (ChkEnableRdp != null) ChkEnableRdp.Content = Helpers.LocalizationService.Get("wsapTweakRDP") ?? "Bật Remote Desktop (RDP)";
            if (ChkDisableUac != null) ChkDisableUac.Content = Helpers.LocalizationService.Get("wsapTweakUAC") ?? "Tắt thông báo xác nhận tài khoản UAC";
            if (ChkDisableSmartScreen != null) ChkDisableSmartScreen.Content = Helpers.LocalizationService.Get("wsapTweakSmartScreen") ?? "Tắt Windows SmartScreen";
            if (ChkDisableWidgets != null) ChkDisableWidgets.Content = Helpers.LocalizationService.Get("wsapTweakWidgets") ?? "Tắt bảng Widgets trên Taskbar";
            if (ChkDisableFastStartup != null) ChkDisableFastStartup.Content = Helpers.LocalizationService.Get("wsapTweakFastStartup") ?? "Tắt Khởi động nhanh (Fast Startup)";
            if (ChkTurnOffSounds != null) ChkTurnOffSounds.Content = Helpers.LocalizationService.Get("wsapTweakNotificationSounds") ?? "Tắt âm thanh thông báo hệ thống";
            if (TxtTweakSearchStyle != null) TxtTweakSearchStyle.Text = Helpers.LocalizationService.Get("wsapTweakSearchStyle") ?? "Kiểu tìm kiếm trên thanh Taskbar:";
            if (CmbItemSearchBox != null) CmbItemSearchBox.Content = Helpers.LocalizationService.Get("wsapSearchStyleBox") ?? "Hộp tìm kiếm (Search Box)";
            if (CmbItemSearchIcon != null) CmbItemSearchIcon.Content = Helpers.LocalizationService.Get("wsapSearchStyleIcon") ?? "Biểu tượng tìm kiếm (Search Icon)";
            if (CmbItemSearchIconLabel != null) CmbItemSearchIconLabel.Content = Helpers.LocalizationService.Get("wsapSearchStyleIconLabel") ?? "Nhãn tìm kiếm (Search Label)";
            if (CmbItemSearchHide != null) CmbItemSearchHide.Content = Helpers.LocalizationService.Get("wsapSearchStyleHide") ?? "Ẩn hoàn toàn (Hide)";
            if (TxtAccTweaksCardVisual != null) TxtAccTweaksCardVisual.Text = Helpers.LocalizationService.Get("wsapAccTweaksCardVisual") ?? "Hiệu ứng hình ảnh";
            if (RadioVisualDefault != null) RadioVisualDefault.Content = Helpers.LocalizationService.Get("wsapVisualTabDefault") ?? "Mặc định";
            if (RadioVisualAppearance != null) RadioVisualAppearance.Content = Helpers.LocalizationService.Get("wsapVisualTabAppearance") ?? "Đẹp nhất";
            if (RadioVisualPerformance != null) RadioVisualPerformance.Content = Helpers.LocalizationService.Get("wsapVisualTabPerformance") ?? "Hiệu năng";
            if (RadioVisualCustom != null) RadioVisualCustom.Content = Helpers.LocalizationService.Get("wsapVisualTabCustom") ?? "Tùy chỉnh";
            foreach (var fx in GetVisualEffectMappings())
            {
                if (fx.Box != null)
                    fx.Box.Content = Helpers.LocalizationService.Get(fx.LocKey) ?? fx.FallbackText;
            }
            if (TxtAccTweaksCardDesktop != null) TxtAccTweaksCardDesktop.Text = Helpers.LocalizationService.Get("wsapAccTweaksCardDesktop") ?? "Biểu tượng Desktop";
            if (ChkIconDeleteEdge != null) ChkIconDeleteEdge.Content = Helpers.LocalizationService.Get("wsapDesktopRemoveEdge") ?? "Xóa shortcut Edge";

            // Step 2: Accordion 5 (Wi-Fi & Network)
            if (TxtAccWifiTitle != null) TxtAccWifiTitle.Text = Helpers.LocalizationService.Get("wsapAccWifiTitle") ?? "Wi-Fi & kết nối mạng";
            if (TxtAccWifiDesc != null) TxtAccWifiDesc.Text = Helpers.LocalizationService.Get("wsapAccWifiDesc") ?? "Chọn cách kết nối mạng trong quá trình cài đặt.";
            if (TxtWifiBadge != null) TxtWifiBadge.Text = Helpers.LocalizationService.Get("wsapAccWifiBadge") ?? "Thiết lập thủ công";
            if (TxtAccWifiCardTitle != null) TxtAccWifiCardTitle.Text = Helpers.LocalizationService.Get("wsapAccWifiCardTitle") ?? "Kết nối Wi-Fi khi cài Windows";
            if (RadioWifiInteractive != null) RadioWifiInteractive.Content = Helpers.LocalizationService.Get("wsapWifiRadioInSetup") ?? "Cấu hình Wi-Fi trong Windows Setup";
            if (RadioWifiSkip != null) RadioWifiSkip.Content = Helpers.LocalizationService.Get("wsapWifiRadioSkip") ?? "Bỏ qua cấu hình Wi-Fi";
            if (RadioWifiPreset != null) RadioWifiPreset.Content = Helpers.LocalizationService.Get("wsapWifiRadioSpecified") ?? "Sử dụng mạng Wi-Fi được chỉ định";
            if (TxtWifiLblSsid != null) TxtWifiLblSsid.Text = Helpers.LocalizationService.Get("wsapWifiLblSsid") ?? "Tên mạng (SSID)";
            if (TxtWifiLblSecurity != null) TxtWifiLblSecurity.Text = Helpers.LocalizationService.Get("wsapWifiLblSecurity") ?? "Bảo mật";
            if (TxtWifiLblPassword != null) TxtWifiLblPassword.Text = Helpers.LocalizationService.Get("wsapWifiLblPassword") ?? "Mật khẩu Wi-Fi";
            if (TxtWifiLblAdvanced != null) TxtWifiLblAdvanced.Text = Helpers.LocalizationService.Get("wsapWifiLblAdvanced") ?? "Thiết lập nâng cao";
            if (ChkHiddenSSID != null) ChkHiddenSSID.Content = Helpers.LocalizationService.Get("wsapWifiChkHiddenSsid") ?? "Kết nối dù SSID bị ẩn";

            // Step 2: Accordion 6 (Debloat Apps)
            if (TxtAccDebloatTitle != null) TxtAccDebloatTitle.Text = Helpers.LocalizationService.Get("wsapAccDebloatTitle") ?? "Gỡ ứng dụng cài sẵn (Bloatware)";
            if (TxtAccDebloatDesc != null) TxtAccDebloatDesc.Text = Helpers.LocalizationService.Get("wsapAccDebloatDesc") ?? "Chọn những ứng dụng muốn loại bỏ sau khi cài Windows.";
            if (BtnBloatwareSafe != null) BtnBloatwareSafe.Content = Helpers.LocalizationService.Get("wsapDebloatBtnSafe") ?? "An toàn";
            if (BtnBloatwareRecommend != null) BtnBloatwareRecommend.Content = Helpers.LocalizationService.Get("wsapDebloatBtnRec") ?? "Khuyến dùng";
            if (BtnBloatwareSelectAll != null) BtnBloatwareSelectAll.Content = Helpers.LocalizationService.Get("wsapDebloatBtnAll") ?? "Chọn tất cả";
            if (BtnBloatwareDeselectAll != null) BtnBloatwareDeselectAll.Content = Helpers.LocalizationService.Get("wsapDebloatBtnNone") ?? "Bỏ chọn";
            if (TxtDebloatWarning != null) TxtDebloatWarning.Text = Helpers.LocalizationService.Get("wsapDebloatWarning") ?? "Chỉ là danh sách mô phỏng. Một số ứng dụng hệ thống có thể khó cài đặt lại sau khi gỡ.";
            UpdateBloatwareCount();

            // Step 3 Review Headers & Labels
            if (TxtReviewHeader != null) TxtReviewHeader.Text = Helpers.LocalizationService.Get("wsapReviewHeader") ?? "Xác nhận cấu hình cài đặt";
            if (TxtReviewSubheader != null) TxtReviewSubheader.Text = Helpers.LocalizationService.Get("wsapReviewSubheader") ?? "Kiểm tra lại các lựa chọn bên dưới trước khi thực hiện cài đặt Windows.";
            if (TxtReviewCardMedia != null) TxtReviewCardMedia.Text = Helpers.LocalizationService.Get("wsapReviewCardMedia") ?? "Bộ cài Windows";
            if (TxtReviewCardTarget != null) TxtReviewCardTarget.Text = Helpers.LocalizationService.Get("wsapReviewCardTarget") ?? "Đích cài đặt";
            if (TxtReviewCardCustom != null) TxtReviewCardCustom.Text = Helpers.LocalizationService.Get("wsapReviewCardCustom") ?? "Tùy chỉnh thiết lập";
            if (TxtReviewCardOptions != null) TxtReviewCardOptions.Text = Helpers.LocalizationService.Get("wsapReviewCardOptions") ?? "Tùy chọn WSAP";
            if (LblReviewIso != null) LblReviewIso.Text = Helpers.LocalizationService.Get("wsapReviewLblIso") ?? "Tệp ISO:";
            if (LblReviewEdition != null) LblReviewEdition.Text = Helpers.LocalizationService.Get("wsapReviewLblEdition") ?? "Phiên bản:";
            if (LblReviewDriver != null) LblReviewDriver.Text = Helpers.LocalizationService.Get("wsapReviewLblDriver") ?? "Driver:";
            if (LblReviewUnattend != null) LblReviewUnattend.Text = Helpers.LocalizationService.Get("wsapReviewLblUnattend") ?? "Unattend:";
            if (LblReviewDisk != null) LblReviewDisk.Text = Helpers.LocalizationService.Get("wsapReviewLblDisk") ?? "Ổ đĩa:";
            if (LblReviewEfi != null) LblReviewEfi.Text = Helpers.LocalizationService.Get("wsapReviewLblEfi") ?? "Phân vùng EFI:";
            if (LblReviewBoot != null) LblReviewBoot.Text = Helpers.LocalizationService.Get("wsapReviewLblBoot") ?? "Phân vùng Boot:";
            if (LblReviewFormat != null) LblReviewFormat.Text = Helpers.LocalizationService.Get("wsapReviewLblFormat") ?? "Định dạng:";
            if (LblReviewLang != null) LblReviewLang.Text = Helpers.LocalizationService.Get("wsapReviewLblLang") ?? "Ngôn ngữ:";
            if (LblReviewRegion != null) LblReviewRegion.Text = Helpers.LocalizationService.Get("wsapReviewLblRegion") ?? "Khu vực:";
            if (LblReviewCompName != null) LblReviewCompName.Text = Helpers.LocalizationService.Get("wsapReviewLblCompName") ?? "Tên máy:";
            if (LblReviewWifi != null) LblReviewWifi.Text = Helpers.LocalizationService.Get("wsapReviewLblWifi") ?? "Wi-Fi:";
            if (LblReviewRestart != null) LblReviewRestart.Text = Helpers.LocalizationService.Get("wsapReviewLblRestart") ?? "Khởi động lại:";
            if (LblReviewBootMenu != null) LblReviewBootMenu.Text = Helpers.LocalizationService.Get("wsapReviewLblBootMenu") ?? "Boot Menu:";
            if (LblReviewBloatware != null) LblReviewBloatware.Text = Helpers.LocalizationService.Get("wsapReviewLblBloatware") ?? "Gỡ bloatware:";
            if (LblReviewOther != null) LblReviewOther.Text = Helpers.LocalizationService.Get("wsapReviewLblOther") ?? "Tùy chọn khác:";
            if (TxtReviewRiskTitle != null) TxtReviewRiskTitle.Text = Helpers.LocalizationService.Get("wsapReviewRiskTitle") ?? "Lưu ý quan trọng trước khi cài đặt Windows";
            if (TxtConfirmDeploy != null) TxtConfirmDeploy.Text = Helpers.LocalizationService.Get("wsapReviewConfirmCheck") ?? "Tôi đã kiểm tra kỹ phiên bản Windows, ổ đĩa và phân vùng đích; hiểu rằng việc cài đặt thật có thể thay đổi dữ liệu trên thiết bị.";

            // Footer Navigation Buttons
            if (BtnStepBack != null) BtnStepBack.Content = Helpers.LocalizationService.Get("wsapFooterBack") ?? "← Quay lại";
            if (BtnStepNext != null) BtnStepNext.Content = Helpers.LocalizationService.Get("wsapFooterNext") ?? "Tiếp tục →";

            if (TxtFooterTitle != null && TxtFooterSubtitle != null)
            {
                if (CurrentStep == 1)
                {
                    TxtFooterTitle.Text = Helpers.LocalizationService.Get("wsapFooterStep1Title") ?? "Bước tiếp theo: Tùy chỉnh cài đặt";
                    TxtFooterSubtitle.Text = Helpers.LocalizationService.Get("wsapFooterStep1Desc") ?? "Thiết lập ngôn ngữ, tài khoản, giao diện và các tùy chọn khác.";
                }
                else if (CurrentStep == 2)
                {
                    TxtFooterTitle.Text = Helpers.LocalizationService.Get("wsapFooterStep2Title") ?? "Bước tiếp theo: Kiểm tra cấu hình";
                    TxtFooterSubtitle.Text = Helpers.LocalizationService.Get("wsapFooterStep2Desc") ?? "Xem lại các lựa chọn và các cảnh báo trước khi bắt đầu.";
                }
                else
                {
                    TxtFooterTitle.Text = Helpers.LocalizationService.Get("wsapFooterStep3Title") ?? "Sẵn sàng kiểm tra và triển khai";
                    TxtFooterSubtitle.Text = Helpers.LocalizationService.Get("wsapFooterStep3Desc") ?? "Kiểm tra kỹ lưỡng các thông số trước khi bắt đầu cài đặt.";
                }
            }

            if (CurrentStep == 3)
            {
                UpdateReviewData();
            }
            UpdateDescriptionSummary();
        }

        public void ResetScrollPosition()
        {
            if (_activeScrollHandler != null)
            {
                CompositionTarget.Rendering -= _activeScrollHandler;
                _activeScrollHandler = null;
            }
            _lastScrollOffsetBeforeExpand = 0;
            WsapScrollViewer?.ScrollToTop();
            Dispatcher.BeginInvoke(new Action(() =>
            {
                WsapScrollViewer?.ScrollToTop();
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private async void WSAPView_Loaded(object sender, RoutedEventArgs e)
        {
            ApplyTranslations();

            // Chặn RequestBringIntoView ngay tại StackPanel nội dung
            WsapContentStackPanel?.AddHandler(FrameworkElement.RequestBringIntoViewEvent, new RequestBringIntoViewEventHandler((s, args) =>
            {
                args.Handled = true;
            }), true);

            // Đảm bảo vị trí cuộn ban đầu luôn ở trên cùng ổn định, không bị lệch
            ResetScrollPosition();
            
            // Xóa focus mặc định để không control nào tự động kéo cuộn
            System.Windows.Input.Keyboard.ClearFocus();

            if (Disks.Count == 0 || (Disks.Count == 1 && Disks[0].Index == -1))
            {
                 await ReloadDisks();
            }

            // Đảm bảo sau khi load đĩa xong vẫn giữ vững vị trí cuộn ở đỉnh
            ResetScrollPosition();
            
            // Ensure placeholder is selected if list is empty or just placeholder
            if (WindowsEditions.Count == 1 && WindowsEditions[0] == Helpers.LocalizationService.Get("wsapPlaceholderIso"))
            {
                EditionBox.SelectedIndex = 0;
            }
        }

        // ... existing ReloadDisks ...

        private async void WindowsISOBrowseBtn_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select Windows ISO",
                Filter = "ISO Files (*.iso)|*.iso|All files (*.*)|*.*",
                Multiselect = false
            };
            if (dialog.ShowDialog() == true)
            {
                WindowsISOTextBox.Text = dialog.FileName;
                WindowsISOTextBox.Foreground = System.Windows.Media.Brushes.Black;
                
                // Load Editions
                EditionBox.IsEnabled = false;
                WindowsEditions.Clear();
                WindowsEditions.Add(Helpers.LocalizationService.Get("msgWsapLoadingEditions"));
                EditionBox.SelectedIndex = 0;

                string isoPath = dialog.FileName;
                var editions = await Helpers.IsoHelper.GetWindowsEditionsAsync(isoPath);

                WindowsEditions.Clear();
                if (editions != null && editions.Count > 0)
                {
                    foreach (var ed in editions) WindowsEditions.Add(ed);
                    EditionBox.SelectedIndex = 0;
                    EditionBox.IsEnabled = true;
                }
                else
                {
                    WindowsEditions.Add("No editions found or failed to read ISO");
                    EditionBox.SelectedIndex = 0;
                    EditionBox.IsEnabled = false;
                }
            }
            else
            {
                // If user cancels and box is empty/placeholder, revert editions
                if (string.IsNullOrWhiteSpace(WindowsISOTextBox.Text) || WindowsISOTextBox.Text == Helpers.LocalizationService.Get("wsapPlaceholderIso"))
                {
                     WindowsEditions.Clear();
                     WindowsEditions.Add(Helpers.LocalizationService.Get("wsapPlaceholderIso"));
                     EditionBox.SelectedIndex = 0;
                     EditionBox.IsEnabled = false;
                }
            }
        }

        public async Task ReloadDisks(bool forceRefresh = false)
        {
            bool hadDisks = Disks.Any(d => d.Index >= 0);
            if (forceRefresh || !hadDisks)
            {
                Disks.Clear();
                Disks.Add(new DiskInfo { Model = Helpers.LocalizationService.Get("msgWsapLoadingDrives"), Index = -1 });
                DiskBox.SelectedIndex = 0;
                DiskBox.IsEnabled = false;
            }

            var disks = await DiskHelper.GetPhysicalDisksAsync();
            
            // Fetch all partitions and styles globally to improve reliability and speed
            var allPartitions = await DiskHelper.GetAllPartitionsAsync();
            var allStyles = await DiskHelper.GetAllDiskStylesAsync();

            foreach (var d in disks)
            {
                if (d.Index >= 0)
                {
                    // Map partitions to this disk
                    d.Partitions = allPartitions.Where(p => p.DiskIndex == d.Index).ToList();
                    
                    // Fallback for Dynamic Disks or failures (DiskPart)
                    if (d.Partitions.Count == 0)
                    {
                         // Try DiskPart fallback
                         var manualParts = await DiskHelper.GetPartitionsUsingDiskPartAsync(d.Index);
                         if (manualParts.Count > 0)
                         {
                             d.Partitions = manualParts;
                             d.Style = "Dynamic"; // Assume dynamic if regular scan failed but diskpart worked
                         }
                    }

                    // Map style to this disk
                    if (d.Style != "Dynamic") // Only map if not already set by fallback
                    {
                        if (allStyles.TryGetValue(d.Index, out string style))
                        {
                            d.Style = style;
                        }
                        else
                        {
                            d.Style = "Unknown";
                        }
                    }
                }
            }

            // Sort disks by Index (natural order)
            var sortedDisks = disks
                .Where(d => d.Index >= 0)
                .OrderBy(d => d.Index)
                .ToList();

            Disks.Clear();
            foreach (var d in sortedDisks) Disks.Add(d);
            
            if (Disks.Count > 0)
            {
                DiskBox.IsEnabled = true;
                
                string sysDrive = Path.GetPathRoot(Environment.SystemDirectory)?.TrimEnd('\\', ':') ?? "C";

                // Priority 1: Non-dynamic disk that contains the active Windows OS drive (C: or partition marked as Boot)
                var preferredDisk = Disks.FirstOrDefault(d => d.Style != "Dynamic" && d.Partitions != null && 
                    d.Partitions.Any(p => (!string.IsNullOrEmpty(p.DriveLetter) && string.Equals(p.DriveLetter.TrimEnd(':'), sysDrive, StringComparison.OrdinalIgnoreCase)) ||
                                          (!string.IsNullOrEmpty(p.Info) && p.Info.IndexOf("Boot", StringComparison.OrdinalIgnoreCase) >= 0)));

                // Priority 2: Non-dynamic disk that contains a System / EFI partition
                if (preferredDisk == null)
                {
                    preferredDisk = Disks.FirstOrDefault(d => d.Style != "Dynamic" && d.Partitions != null &&
                        d.Partitions.Any(p => p.Type == "System" || (!string.IsNullOrEmpty(p.Info) && p.Info.IndexOf("System", StringComparison.OrdinalIgnoreCase) >= 0)));
                }

                // Priority 3: First compatible (non-Dynamic) disk
                if (preferredDisk == null)
                {
                    preferredDisk = Disks.FirstOrDefault(d => d.Style != "Dynamic");
                }

                if (preferredDisk != null)
                {
                    DiskBox.SelectedItem = preferredDisk;
                }
                else
                {
                    DiskBox.SelectedIndex = 0; 
                }
            }
            else
            {
                Disks.Add(new DiskInfo { Model = "No disks found", Index = -1 });
                DiskBox.SelectedIndex = 0;
                DiskBox.IsEnabled = false;
            }
        }

        private Visibility _dynamicWarningVisibility = Visibility.Collapsed;
        public Visibility DynamicWarningVisibility
        {
            get => _dynamicWarningVisibility;
            set { _dynamicWarningVisibility = value; OnPropertyChanged(); }
        }

        private Visibility _selectionVisibility = Visibility.Visible;
        public Visibility SelectionVisibility
        {
            get => _selectionVisibility;
            set { _selectionVisibility = value; OnPropertyChanged(); }
        }

        private void DiskBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DiskBox.SelectedItem is DiskInfo selectedDisk && selectedDisk.Index >= 0)
            {
                // Check for dynamic disk
                bool isDynamic = selectedDisk.Style == "Dynamic";
                DynamicWarningVisibility = isDynamic ? Visibility.Visible : Visibility.Collapsed;
                SelectionVisibility = isDynamic ? Visibility.Collapsed : Visibility.Visible;

                // Use cached partitions
                Partitions.Clear();
                EfiPartitions.Clear();
                BootPartitions.Clear();

                if (selectedDisk.Partitions != null)
                {
                    foreach (var p in selectedDisk.Partitions)
                    {
                        p.Style = selectedDisk.Style; // Inherit style
                        Partitions.Add(p);
                        
                        // Add to EFI/Boot selection logic...
                        // Simple filtering here or you can allow all
                        EfiPartitions.Add(p);
                        BootPartitions.Add(p);
                    }
                }
                
                // Auto-select EFI and Boot if possible
                var efi = Partitions.FirstOrDefault(p => p.Type == "System")
                       ?? Partitions.FirstOrDefault(p => !string.IsNullOrEmpty(p.Info) && p.Info.IndexOf("System", System.StringComparison.OrdinalIgnoreCase) >= 0)
                       ?? Partitions.FirstOrDefault(p => string.Equals(p.FileSystem, "FAT32", System.StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(p.DriveLetter))
                       ?? Partitions.FirstOrDefault(p => string.Equals(p.FileSystem, "FAT32", System.StringComparison.OrdinalIgnoreCase));
                EfiBox.SelectedItem = efi;

                string sysDrive = Path.GetPathRoot(Environment.SystemDirectory)?.TrimEnd('\\', ':') ?? "C";

                var boot = Partitions.FirstOrDefault(p => !string.IsNullOrEmpty(p.DriveLetter) && string.Equals(p.DriveLetter.TrimEnd(':'), sysDrive, System.StringComparison.OrdinalIgnoreCase))
                        ?? Partitions.FirstOrDefault(p => !string.IsNullOrEmpty(p.Info) && p.Info.IndexOf("Boot", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        ?? Partitions.FirstOrDefault(p => p.Type == "Primary" && !string.IsNullOrEmpty(p.DriveLetter))
                        ?? Partitions.FirstOrDefault(p => p.Type == "Primary");
                BootBox.SelectedItem = boot;
            }
        }



        private void DriverLocationBrowseBtn_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog
            {
                Title = "Select Driver Directory",
                Multiselect = false
            };
            if (dialog.ShowDialog() == true)
            {
                DriverLocationTextBox.Text = dialog.FolderName;
            }
        }

        private void UnattendFileBrowseBtn_Click(object sender, RoutedEventArgs e)
        {
             var dialog = new OpenFileDialog
            {
                Title = "Select Unattend File",
                Filter = "XML Files (*.xml)|*.xml|JSON Files (*.json)|*.json|All files (*.*)|*.*",
                Multiselect = false
            };
            if (dialog.ShowDialog() == true)
            {
                UnattendFileTextBox.Text = dialog.FileName;
            }
        }

        private void ChkUseHyperLisUnattend_Click(object sender, RoutedEventArgs e)
        {
            bool isChecked = ChkUseHyperLisUnattend?.IsChecked == true;
            if (isChecked)
            {
                var infoWin = new Components.HyperLisUnattendInfoWindow();
                var parentWindow = Window.GetWindow(this) ?? Application.Current.MainWindow;
                if (parentWindow != null)
                {
                    infoWin.Owner = parentWindow;
                }

                infoWin.ShowDialog();

                if (ToggleAdditionalOptions?.IsChecked == true)
                {
                    ToggleAdditionalOptions.IsChecked = false;
                }

                string configDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config");
                string configPath = Path.Combine(configDir, "autounattend.xml");

                if (!File.Exists(configPath))
                {
                    string altPath = Path.Combine(Directory.GetCurrentDirectory(), "Config", "autounattend.xml");
                    if (File.Exists(altPath))
                    {
                        configPath = altPath;
                    }
                    else
                    {
                        string warehousePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\Warehouse\autounattend.xml");
                        if (File.Exists(warehousePath))
                        {
                            configPath = Path.GetFullPath(warehousePath);
                        }
                    }
                }

                if (UnattendFileTextBox != null)
                {
                    UnattendFileTextBox.Text = configPath;
                    UnattendFileTextBox.IsEnabled = false;
                }
                if (BorderUnattendInput != null)
                {
                    BorderUnattendInput.Opacity = 0.55;
                }
                if (UnattendFileBrowseBtn != null)
                {
                    UnattendFileBrowseBtn.IsEnabled = false;
                    UnattendFileBrowseBtn.Opacity = 0.55;
                }
            }
            else
            {
                if (UnattendFileTextBox != null)
                {
                    UnattendFileTextBox.Text = Helpers.LocalizationService.Get("wsapPlaceholderUnattend") ?? "Leave it blank if you want to configure by yourself";
                    UnattendFileTextBox.IsEnabled = true;
                }
                if (BorderUnattendInput != null)
                {
                    BorderUnattendInput.Opacity = 1.0;
                }
                if (UnattendFileBrowseBtn != null)
                {
                    UnattendFileBrowseBtn.IsEnabled = true;
                    UnattendFileBrowseBtn.Opacity = 1.0;
                }
            }
            UpdateDescriptionSummary();
        }

        private void WindowsISOTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox tb && tb.Tag is string placeholder && tb.Text == placeholder)
            {
                tb.Text = string.Empty;
                tb.Foreground = System.Windows.Media.Brushes.Black;
            }
        }

        private void WindowsISOTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox tb && tb.Tag is string placeholder && string.IsNullOrWhiteSpace(tb.Text))
            {
                tb.Text = placeholder;
                tb.Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#555"));
            }
        }

        private async void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            // 0. Check confirmation checkbox
            if (ChkConfirmDeploy != null && ChkConfirmDeploy.IsChecked != true)
            {
                ShowMessage(Helpers.LocalizationService.Get("msgConfirmDeployRequired") ?? "Vui lòng đánh dấu xác nhận đã kiểm tra cấu hình trước khi bắt đầu cài đặt.", Helpers.LocalizationService.Get("msgError") ?? "Thông báo");
                return;
            }

            // 1. Validate Inputs
            if (DiskBox.SelectedItem is not DiskInfo selectedDisk || selectedDisk.Index < 0)
            {
                ShowMessage(Helpers.LocalizationService.Get("msgWsapNoDisk"), Helpers.LocalizationService.Get("msgError"));
                return;
            }

            if (selectedDisk.Style == "Dynamic")
            {
                ShowMessage(Helpers.LocalizationService.Get("msgWsapDynamicCheck"), Helpers.LocalizationService.Get("msgError"));
                return;
            }

            string isoPath = WindowsISOTextBox.Text;
            if (string.IsNullOrWhiteSpace(isoPath) || !File.Exists(isoPath) || isoPath == (string)WindowsISOTextBox.Tag)
            {
                ShowMessage(Helpers.LocalizationService.Get("msgWsapNoIso"), Helpers.LocalizationService.Get("msgError"));
                return; // Fixed ISO typo logic to use Get
            }

            if (EditionBox.Items.Count == 0 || EditionBox.SelectedItem == null || EditionBox.SelectedItem.ToString() == Helpers.LocalizationService.Get("wsapPlaceholderIso") || EditionBox.SelectedItem.ToString() == Helpers.LocalizationService.Get("msgWsapLoadingEditions"))
            {
                ShowMessage(Helpers.LocalizationService.Get("msgWsapNoEdition"), Helpers.LocalizationService.Get("msgError"));
                return;
            }

            // Target Partition Validation
            var targetPart = BootBox.SelectedItem as PartitionInfo;
            if (targetPart == null)
            {
                ShowMessage(Helpers.LocalizationService.Get("msgWsapNoBoot"), Helpers.LocalizationService.Get("msgError"));
                return;
            }

            // Pre-flight Security Preconditions Check (BitLocker & Secure Boot)
            var secResult = await DiskHelper.CheckSecurityPreconditionsAsync();
            if (!secResult.IsPassed)
            {
                var errors = new List<string>();
                if (!secResult.IsBitLockerDisabled)
                {
                    string drives = secResult.BitLockerActiveDrives.Count > 0 
                        ? string.Join(", ", secResult.BitLockerActiveDrives) 
                        : Helpers.LocalizationService.Get("msgWsapBitlockerActiveSystem");
                    errors.Add(string.Format(Helpers.LocalizationService.Get("msgWsapBitlockerActive"), drives));
                }
                if (!secResult.IsSecureBootDisabled)
                {
                    errors.Add(Helpers.LocalizationService.Get("msgWsapSecureBootActive"));
                }

                string errorMsg = Helpers.LocalizationService.Get("msgWsapSecurityHeader") + "\n\n" +
                    string.Join("\n\n", errors) +
                    "\n\n" + Helpers.LocalizationService.Get("msgWsapSecurityCheckCancelled");

                ShowMessage(errorMsg, Helpers.LocalizationService.Get("msgWsapSecurityCheckFailedTitle"));
                return;
            }

            // Confirm
            string securityStatus = Helpers.LocalizationService.Get("msgWsapSecurityPassedHeader");
            var confirmMsg = securityStatus + string.Format(Helpers.LocalizationService.Get("msgWsapConfirmShrinkBody"), $"{selectedDisk.Index} ({selectedDisk.Model})");
            var confirmTitle = Helpers.LocalizationService.Get("msgWsapConfirmShrinkTitle");
            var btnYes = Helpers.LocalizationService.Get("btnYes");
            var btnNo = Helpers.LocalizationService.Get("btnNo");
            
            var confirmWindow = new ModernConfirmationWindow(confirmMsg, confirmTitle, btnYes, btnNo);
            confirmWindow.Owner = Window.GetWindow(this);
            
            if (confirmWindow.ShowDialog() != true) return;

            var warnMsg = Helpers.LocalizationService.Get("msgWsapWarningsBody");
            var warnTitle = Helpers.LocalizationService.Get("msgWsapWarningsTitle");
            var warnYes = Helpers.LocalizationService.Get("btnWsapYesUnderstand");
            var warnNo = Helpers.LocalizationService.Get("btnCancel");

            var warningWindow = new ModernConfirmationWindow(warnMsg, warnTitle, warnYes, warnNo);
            warningWindow.Owner = Window.GetWindow(this);
            
            if (warningWindow.ShowDialog() != true) return;

            // 2. Prepare Options
            var options = new InstallationOptions
            {
                // Source
                WinSource = "ISO", 
                WimIndex = EditionBox.SelectedIndex + 1,
                WimName = EditionBox.SelectedItem.ToString(),
                
                // Target
                RecommendedDisk = selectedDisk.Index,
                RecommendedOSPart = targetPart.PartitionIndex,
                RecommendedEFIPart = (EfiBox.SelectedItem as PartitionInfo)?.PartitionIndex ?? 0,
                
                // Advanced
                AutoFormat = ChkAutoFormat.IsChecked == true,
                AutoRestart = ChkAutoRestart.IsChecked == true,
                AutoBypassWindows11 = ChkBypassWin11.IsChecked == true,
                AutoBypassNRO = ChkBypassNRO.IsChecked == true,
                AutoOtherWindowsBootMenu = ChkAddBootMenu.IsChecked == true,
                
                // Firmware
                FirmwareType = await GetFirmwareTypeAsync(selectedDisk.Style)
            };

            // Resolve Drivers
            if (Directory.Exists(DriverLocationTextBox.Text))
            {
                string path = DriverLocationTextBox.Text;
                string root = Path.GetPathRoot(path);
                if (!string.IsNullOrEmpty(root))
                {
                    string driveLetter = root.TrimEnd('\\', ':');
                    var partInfo = await DiskHelper.GetPartitionInfoByDriveLetterAsync(driveLetter);
                    if (partInfo != null)
                    {
                        options.DriversDisk = partInfo.DiskIndex;
                        options.DriversPartition = partInfo.PartitionIndex;
                        options.DriversPathNoDrive = path.Substring(root.Length - 1);
                    }
                }
            }

            // Resolve Unattend
            if (ToggleAdditionalOptions?.IsChecked == true)
            {
                try
                {
                    var unattendOpts = BuildUnattendOptions();
                    string generatedXml = await _unattendBuilderService.GenerateXmlFileAsync(unattendOpts);
                    options.SourceUnattendPath = generatedXml;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error generating unattend XML: {ex.Message}");
                }
            }
            else
            {
                string unattendFile = UnattendFileTextBox.Text;
                if (File.Exists(unattendFile) && unattendFile != "Leave it blank if you want to configure by yourself" && !unattendFile.Contains("Để trống"))
                {
                    options.SourceUnattendPath = unattendFile;
                }
            }

            // 3. Start Process
            var mainWindow = Window.GetWindow(this) as MainWindow;
            if (mainWindow != null) mainWindow.ShowLoading("Starting...", 0, 0);
            
            BtnStart.IsEnabled = false;
            
            try
            {
                var service = new InstallerService();
                var progress = new Progress<InstallProgressReport>(p => 
                {
                    Dispatcher.Invoke(() => {
                        if (mainWindow != null)
                        {
                            if (p.IsDetailed)
                            {
                                mainWindow.UpdateDetailedProgress(0, p.OverallPercentage, p.FilePercentage, p.Message, p.CurrentFileName, p.TransferredSize, p.Speed);
                            }
                            else
                            {
                                mainWindow.UpdateLoadingProgress(0, p.OverallPercentage, p.Message);
                            }
                        }
                    });
                });

                await service.StartInstallationAsync(options, isoPath, progress);
                
                if (options.AutoRestart)
                {
                    if (mainWindow != null) mainWindow.UpdateLoadingProgress(0, 100, "Restarting...");
                    await Task.Delay(2000);
                    Process.Start("shutdown", "/r /t 0");
                }
                else
                {
                    if (mainWindow != null) mainWindow.HideLoading();
                    ShowMessage(Helpers.LocalizationService.Get("msgWsapSuccessBody"), Helpers.LocalizationService.Get("msgWsapSuccessTitle"));
                    BtnStart.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                if (mainWindow != null) mainWindow.HideLoading();
                ShowMessage($"Installation Failed: {ex.Message}", Helpers.LocalizationService.Get("lblError"));
                BtnStart.IsEnabled = true;
            }
        }

        private async void BtnReclaimX_Click(object sender, RoutedEventArgs e)
        {
            var confirmMsg = "Are you sure you want to reclaim Drive X? This will delete the X drive and extend the preceding partition.";
            var confirmTitle = "Confirm Reclaim Drive X";
            var btnYes = "Yes, Reclaim";
            var btnNo = "Cancel";

            var confirmWindow = new ModernConfirmationWindow(confirmMsg, confirmTitle, btnYes, btnNo);
            confirmWindow.Owner = Window.GetWindow(this);
            
            if (confirmWindow.ShowDialog() != true) return;

            var mainWindow = Window.GetWindow(this) as MainWindow;
            if (mainWindow != null) mainWindow.ShowLoading("Reclaiming Drive X...", 1, 0);
            
            BtnReclaimX.IsEnabled = false;

            try
            {
                await ReclaimDriveXAsync();
                ShowMessage("Drive X successfully reclaimed!", "Success");
            }
            catch (Exception ex)
            {
                ShowMessage($"Failed to reclaim Drive X: {ex.Message}", "Error");
            }
            finally
            {
                if (mainWindow != null) mainWindow.HideLoading();
                BtnReclaimX.IsEnabled = true;
            }
        }

        private async Task ReclaimDriveXAsync()
        {
            // 1. Remove Boot Entries for X:
            string bcdCommand = @"$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue';
            $bcd = bcdedit /enum all
            $entriesToDelete = @()
            $currentId = ''
            foreach ($line in $bcd) {
                if ($line -match 'identifier\s+(.+)') {
                    $currentId = $matches[1].Trim()
                }
                if ($line -match 'partition=X:') {
                    if ($currentId) { $entriesToDelete += $currentId }
                }
            }
            foreach ($id in $entriesToDelete) {
                bcdedit /delete $id /f
            }
            ";
            string bcdCommandBase64 = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(bcdCommand));
            var bcdResult = await Task.Run(() => Utilities.RunCommandWithOutput($"powershell -NoProfile -ExecutionPolicy Bypass -EncodedCommand {bcdCommandBase64}"));
            if (bcdResult.ExitCode != 0)
            {
                System.Diagnostics.Debug.WriteLine($"Error removing BCD entries: {bcdResult.Error}");
            }

            // 2. Identify Disks and Partitions, Delete X, and Extend previous partition
            string script = @"$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue';
            $xVol = Get-Partition -DriveLetter X -ErrorAction SilentlyContinue
            if (!$xVol) { throw 'Drive X not found. Already reclaimed or not created yet.' }
            
            $diskNum = $xVol.DiskNumber
            $xOffset = $xVol.Offset
            
            # Get all partitions on this disk sorted by offset
            $allParts = Get-Partition -DiskNumber $diskNum | Sort-Object Offset
            
            # Find the partition immediately before X
            $prevPart = $null
            for ($i = 1; $i -lt $allParts.Count; $i++) {
                if ($allParts[$i].Offset -eq $xOffset) {
                    $prevPart = $allParts[$i-1]
                    break
                }
            }
            
            if (!$prevPart) { throw 'Could not find a preceding partition on this disk to extend into the vacated space.' }
            
            $prevPartNum = $prevPart.PartitionNumber
            
            # Remove Drive X
            Remove-Partition -DriveLetter X -Confirm:$false
            
            # Give Windows a moment to update partition table state
            Start-Sleep -Seconds 1
            
            # Extend preceding partition to max
            $maxSize = (Get-PartitionSupportedSize -DiskNumber $diskNum -PartitionNumber $prevPartNum).SizeMax
            Resize-Partition -DiskNumber $diskNum -PartitionNumber $prevPartNum -Size $maxSize
            ";
            string scriptBase64 = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script));
            var result = await Task.Run(() => Utilities.RunCommandWithOutput($"powershell -NoProfile -ExecutionPolicy Bypass -EncodedCommand {scriptBase64}"));
            
            if (result.ExitCode != 0)
            {
                // Clean up XML-like progress records if they still appear
                string cleanError = System.Text.RegularExpressions.Regex.Replace(result.Error ?? result.Output, "<[^>]+>", "").Trim();
                throw new Exception(string.IsNullOrWhiteSpace(cleanError) ? "An unknown error occurred during partition resize." : cleanError);
            }
        }

        private void ShowMessage(string message, string title)
        {
            Components.CustomMessageBoxWindow.Show(message, title);
        }

        private async Task<string> GetFirmwareTypeAsync(string diskStyle)
        {
            // Prefer detection
            try 
            {
                 var psi = new ProcessStartInfo("bcdedit", "/enum {current}")
                 {
                     RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true
                 };
                 using (var p = Process.Start(psi))
                 {
                     string outT = await p.StandardOutput.ReadToEndAsync();
                     await p.WaitForExitAsync();
                     if (outT.Contains("winload.efi", StringComparison.OrdinalIgnoreCase)) return "UEFI";
                     if (outT.Contains("winload.exe", StringComparison.OrdinalIgnoreCase)) return "BIOS";
                 }
            } catch {}

            // Fallback to Disk Style
            if (diskStyle == "GPT") return "UEFI";
            if (diskStyle == "MBR") return "BIOS";
            
            return "UEFI"; // Default
        }

        private void ResolvePathToOption(string fullPath, out string disk, out string part, out string pathNoDrive)
        {
            disk = ""; part = ""; pathNoDrive = "";
            try
            {
                string root = Path.GetPathRoot(fullPath); // "D:\"
                if (string.IsNullOrEmpty(root)) return;
                
                string driveLetter = root.TrimEnd('\\').TrimEnd(':'); // "D"
                
                pathNoDrive = fullPath.Substring(root.Length - 1); // "\Folder"
            }
            catch {}
        }

        private EventHandler? _activeScrollHandler = null;
        private double _lastScrollOffsetBeforeExpand = 0;

        private void BtnExpandAll_Click(object sender, RoutedEventArgs e)
        {
            if (ExpanderLanguage != null) ExpanderLanguage.IsExpanded = true;
            if (ExpanderSetup != null) ExpanderSetup.IsExpanded = true;
            if (ExpanderAccounts != null) ExpanderAccounts.IsExpanded = true;
            if (ExpanderDesktop != null) ExpanderDesktop.IsExpanded = true;
            if (ExpanderWifi != null) ExpanderWifi.IsExpanded = true;
            if (ExpanderBloatware != null) ExpanderBloatware.IsExpanded = true;
        }

        private void BtnCollapseAll_Click(object sender, RoutedEventArgs e)
        {
            if (ExpanderLanguage != null) ExpanderLanguage.IsExpanded = false;
            if (ExpanderSetup != null) ExpanderSetup.IsExpanded = false;
            if (ExpanderAccounts != null) ExpanderAccounts.IsExpanded = false;
            if (ExpanderDesktop != null) ExpanderDesktop.IsExpanded = false;
            if (ExpanderWifi != null) ExpanderWifi.IsExpanded = false;
            if (ExpanderBloatware != null) ExpanderBloatware.IsExpanded = false;
        }

        private void ToggleAdditionalOptions_Checked(object sender, RoutedEventArgs e)
        {
            if (ChkUseHyperLisUnattend?.IsChecked == true)
            {
                var conflictWin = new Components.UnattendConflictWindow();
                var parentWindow = Window.GetWindow(this) ?? Application.Current.MainWindow;
                if (parentWindow != null)
                {
                    conflictWin.Owner = parentWindow;
                }

                conflictWin.ShowDialog();
                if (conflictWin.ChoseUseAdvanced)
                {
                    // User selected: Sử dụng tuỳ chỉnh nâng cao (Tắt HyperLis Autounattend)
                    ChkUseHyperLisUnattend.IsChecked = false;
                    ChkUseHyperLisUnattend_Click(ChkUseHyperLisUnattend, new RoutedEventArgs());
                }
                else
                {
                    // User selected: Sử dụng HyperLis Autounattend (hoặc đóng cửa sổ)
                    ToggleAdditionalOptions.IsChecked = false;
                    return;
                }
            }

            if (PanelAdditionalAccordions != null) PanelAdditionalAccordions.Visibility = Visibility.Visible;
            if (PanelAccordionActionButtons != null) PanelAccordionActionButtons.Visibility = Visibility.Visible;
            if (WsapCardAdditionalDesc != null) WsapCardAdditionalDesc.Text = Helpers.LocalizationService.Get("wsapCardAdditionalDescOn");
            UpdateDescriptionSummary();
        }

        private void ToggleAdditionalOptions_Unchecked(object sender, RoutedEventArgs e)
        {
            if (PanelAdditionalAccordions != null) PanelAdditionalAccordions.Visibility = Visibility.Collapsed;
            if (PanelAccordionActionButtons != null) PanelAccordionActionButtons.Visibility = Visibility.Collapsed;
            if (WsapCardAdditionalDesc != null) WsapCardAdditionalDesc.Text = Helpers.LocalizationService.Get("wsapCardAdditionalDescOff");
            UpdateDescriptionSummary();
        }

        private void SmoothScrollTo(double targetOffset, double durationMs = 400)
        {
            if (WsapScrollViewer == null) return;

            if (_activeScrollHandler != null)
            {
                CompositionTarget.Rendering -= _activeScrollHandler;
                _activeScrollHandler = null;
            }

            double startOffset = WsapScrollViewer.VerticalOffset;
            double totalDistance = targetOffset - startOffset;
            if (Math.Abs(totalDistance) < 2) return;

            DateTime startTime = DateTime.Now;
            EventHandler? renderingHandler = null;
            renderingHandler = (s, args) =>
            {
                double elapsed = (DateTime.Now - startTime).TotalMilliseconds;
                double progress = Math.Clamp(elapsed / durationMs, 0, 1);

                double easeProgress = 1 - Math.Pow(1 - progress, 3);
                double current = startOffset + totalDistance * easeProgress;

                WsapScrollViewer.ScrollToVerticalOffset(current);

                if (progress >= 1)
                {
                    CompositionTarget.Rendering -= renderingHandler;
                    if (_activeScrollHandler == renderingHandler)
                    {
                        _activeScrollHandler = null;
                    }
                }
            };

            _activeScrollHandler = renderingHandler;
            CompositionTarget.Rendering += renderingHandler;
        }

        #region Bloatware Logic
        private void InitializeBloatwareApps()
        {
            if (_allBloatwareApps.Count > 0) return;

            // 59 apps sorted alphabetically (A-Z) and divided across 3 columns: 20 + 20 + 19
            var col1 = new List<BloatwareAppItem>
            {
                new() { Name = "3D Viewer", AppId = "Microsoft.Microsoft3DViewer", Tier = 1 },
                new() { Name = "Bing Search", AppId = "Microsoft.BingSearch", Tier = 1 },
                new() { Name = "Calculator", AppId = "Microsoft.WindowsCalculator", Tier = 3 },
                new() { Name = "Camera", AppId = "Microsoft.WindowsCamera", Tier = 3 },
                new() { Name = "Clipchamp", AppId = "Clipchamp.Clipchamp", Tier = 1 },
                new() { Name = "Clock", AppId = "Microsoft.WindowsAlarms", Tier = 1 },
                new() { Name = "Copilot", AppId = "Microsoft.Windows.Ai.Copilot.Provider", Tier = 2 },
                new() { Name = "Cortana", AppId = "Microsoft.549981C3F5F10", Tier = 1 },
                new() { Name = "Dev Home", AppId = "Microsoft.Windows.DevHome", Tier = 1 },
                new() { Name = "Facial recognition (Windows Hello)", AppId = "Hello.Face", Tier = 3 },
                new() { Name = "Family", AppId = "MicrosoftCorporationII.MicrosoftFamily", Tier = 1 },
                new() { Name = "Feedback Hub", AppId = "Microsoft.WindowsFeedbackHub", Tier = 1 },
                new() { Name = "Game Assist", AppId = "GameAssist", Tier = 2, IsBeta = true },
                new() { Name = "Get Help", AppId = "Microsoft.GetHelp", Tier = 1 },
                new() { Name = "Handwriting (all languages)", AppId = "Handwriting", Tier = 3, IsBeta = true },
                new() { Name = "Internet Explorer", AppId = "Browser.InternetExplorer", Tier = 1 },
                new() { Name = "Mail and Calendar", AppId = "microsoft.windowscommunicationsapps", Tier = 1 },
                new() { Name = "Maps", AppId = "Microsoft.WindowsMaps", Tier = 2 },
                new() { Name = "Math Input Panel", AppId = "MathRecognizer", Tier = 2 },
                new() { Name = "Media Features", AppId = "MediaFeatures", Tier = 3 }
            };

            var col2 = new List<BloatwareAppItem>
            {
                new() { Name = "Microsoft Store", AppId = "Microsoft.WindowsStore", Tier = 3 },
                new() { Name = "Mixed Reality", AppId = "Microsoft.MixedReality.Portal", Tier = 1 },
                new() { Name = "Movies & TV", AppId = "Microsoft.ZuneVideo", Tier = 2 },
                new() { Name = "News", AppId = "Microsoft.BingNews", Tier = 1 },
                new() { Name = "Notepad (modern)", AppId = "Microsoft.WindowsNotepad", Tier = 3 },
                new() { Name = "Office 365", AppId = "Microsoft.MicrosoftOfficeHub", Tier = 1 },
                new() { Name = "OneDrive", AppId = "Microsoft.OneDrive", Tier = 2 },
                new() { Name = "OneNote", AppId = "Microsoft.Office.OneNote", Tier = 1 },
                new() { Name = "OneSync", AppId = "OneSync", Tier = 3 },
                new() { Name = "OpenSSH Client", AppId = "OpenSSH.Client", Tier = 3 },
                new() { Name = "Outlook for Windows", AppId = "Microsoft.OutlookForWindows", Tier = 1 },
                new() { Name = "Paint", AppId = "Microsoft.Paint", Tier = 3 },
                new() { Name = "Paint 3D", AppId = "Microsoft.MSPaint", Tier = 3 },
                new() { Name = "People", AppId = "Microsoft.People", Tier = 1 },
                new() { Name = "Photos", AppId = "Microsoft.WindowsPhotos", Tier = 3 },
                new() { Name = "Power Automate", AppId = "Microsoft.PowerAutomateDesktop", Tier = 1 },
                new() { Name = "PowerShell 2.0", AppId = "Microsoft.Windows.PowerShell.V2", Tier = 3 },
                new() { Name = "PowerShell ISE", AppId = "Microsoft.Windows.PowerShell.ISE", Tier = 1 },
                new() { Name = "Quick Assist", AppId = "MicrosoftCorporationII.QuickAssist", Tier = 1 },
                new() { Name = "Recall", AppId = "Recall", Tier = 2 }
            };

            var col3 = new List<BloatwareAppItem>
            {
                new() { Name = "Remote Desktop Client", AppId = "RemoteDesktopClient", Tier = 3 },
                new() { Name = "Skype", AppId = "Microsoft.SkypeApp", Tier = 1 },
                new() { Name = "Snipping Tool", AppId = "Microsoft.ScreenSketch", Tier = 2 },
                new() { Name = "Solitaire Collection", AppId = "Microsoft.MicrosoftSolitaireCollection", Tier = 1 },
                new() { Name = "Speech (all languages)", AppId = "SpeechRecognition", Tier = 3, IsBeta = true },
                new() { Name = "Steps Recorder", AppId = "App.StepsRecorder", Tier = 1 },
                new() { Name = "Sticky Notes", AppId = "Microsoft.MicrosoftStickyNotes", Tier = 2 },
                new() { Name = "Teams", AppId = "MSTeams", Tier = 2 },
                new() { Name = "Tips", AppId = "Microsoft.Getstarted", Tier = 1 },
                new() { Name = "To Do", AppId = "Microsoft.Todos", Tier = 1 },
                new() { Name = "Voice Recorder", AppId = "Microsoft.WindowsSoundRecorder", Tier = 2 },
                new() { Name = "Wallet", AppId = "Microsoft.Wallet", Tier = 2 },
                new() { Name = "Weather", AppId = "Microsoft.BingWeather", Tier = 1 },
                new() { Name = "Windows Media Player (classic)", AppId = "WindowsMediaPlayerClassic", Tier = 2 },
                new() { Name = "Windows Media Player (modern)", AppId = "Microsoft.ZuneMusic", Tier = 2 },
                new() { Name = "Windows Terminal", AppId = "Microsoft.WindowsTerminal", Tier = 3 },
                new() { Name = "WordPad", AppId = "Microsoft.Windows.WordPad", Tier = 3 },
                new() { Name = "Xbox Apps", AppId = "Microsoft.XboxApp", Tier = 2 },
                new() { Name = "Your Phone / Phone Link", AppId = "Microsoft.YourPhone", Tier = 1 }
            };

            void RegisterGroup(List<BloatwareAppItem> list, ObservableCollection<BloatwareAppItem> target)
            {
                foreach (var item in list)
                {
                    item.OnCheckChanged += (s, e) => UpdateBloatwareCount();
                    _allBloatwareApps.Add(item);
                    target.Add(item);
                }
            }

            RegisterGroup(col1, BloatwareCol1);
            RegisterGroup(col2, BloatwareCol2);
            RegisterGroup(col3, BloatwareCol3);
        }

        private void UpdateBloatwareCount()
        {
            if (TxtBloatwareCount == null) return;
            int count = _allBloatwareApps.Count(a => a.IsChecked);
            string fmt = Helpers.LocalizationService.Get("wsapBloatwareCountSelected");
            TxtBloatwareCount.Text = string.Format(fmt, count);
        }

        private void BtnBloatwareSafe_Click(object sender, RoutedEventArgs e)
        {
            foreach (var app in _allBloatwareApps)
            {
                app.IsChecked = (app.Tier <= 1);
            }
            UpdateBloatwareCount();
        }

        private void BtnBloatwareRecommend_Click(object sender, RoutedEventArgs e)
        {
            foreach (var app in _allBloatwareApps)
            {
                app.IsChecked = (app.Tier <= 2);
            }
            UpdateBloatwareCount();
        }

        private void BtnBloatwareSelectAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var app in _allBloatwareApps)
            {
                app.IsChecked = true;
            }
            UpdateBloatwareCount();
        }

        private void BtnBloatwareDeselectAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var app in _allBloatwareApps)
            {
                app.IsChecked = false;
            }
            UpdateBloatwareCount();
        }

        #region 3-Step Navigation & Review Logic
        private void Step1Btn_Click(object sender, RoutedEventArgs e) => GoStep(1);
        private void Step2Btn_Click(object sender, RoutedEventArgs e) => GoStep(2);
        private void Step3Btn_Click(object sender, RoutedEventArgs e) => GoStep(3);

        private void BtnStepBack_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentStep > 1)
                GoStep(CurrentStep - 1);
        }

        private void BtnStepNext_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentStep == 1)
            {
                // Validate ISO
                string isoPath = WindowsISOTextBox?.Text ?? "";
                if (string.IsNullOrWhiteSpace(isoPath) || isoPath == (string)(WindowsISOTextBox?.Tag ?? ""))
                {
                    ShowMessage(Helpers.LocalizationService.Get("msgWsapNoIso") ?? "Vui lòng chọn một tệp Windows ISO hợp lệ.", Helpers.LocalizationService.Get("msgError") ?? "Lỗi");
                    return;
                }

                if (DiskBox?.SelectedItem is not DiskInfo selectedDisk || selectedDisk.Index < 0)
                {
                    ShowMessage(Helpers.LocalizationService.Get("msgWsapNoDisk") ?? "Vui lòng chọn ổ đĩa đích.", Helpers.LocalizationService.Get("msgError") ?? "Lỗi");
                    return;
                }

                GoStep(2);
            }
            else if (CurrentStep == 2)
            {
                GoStep(3);
            }
        }

        public void GoStep(int step)
        {
            if (step == 3)
            {
                string isoPath = WindowsISOTextBox?.Text ?? "";
                if (string.IsNullOrWhiteSpace(isoPath) || isoPath == (string)(WindowsISOTextBox?.Tag ?? ""))
                {
                    ShowMessage(Helpers.LocalizationService.Get("msgWsapNoIso") ?? "Vui lòng chọn một tệp Windows ISO hợp lệ.", Helpers.LocalizationService.Get("msgError") ?? "Lỗi");
                    GoStep(1);
                    return;
                }
            }

            CurrentStep = step;

            // Toggle panels
            if (PanelStep1 != null) PanelStep1.Visibility = (step == 1) ? Visibility.Visible : Visibility.Collapsed;
            if (PanelStep2 != null) PanelStep2.Visibility = (step == 2) ? Visibility.Visible : Visibility.Collapsed;
            if (PanelStep3 != null) PanelStep3.Visibility = (step == 3) ? Visibility.Visible : Visibility.Collapsed;

            // Update stepper visual indicators
            UpdateStepperVisuals(step);

            // Toggle footer controls
            if (BtnStepBack != null)
                BtnStepBack.Visibility = (step == 1) ? Visibility.Collapsed : Visibility.Visible;

            if (BtnStepNext != null)
                BtnStepNext.Visibility = (step == 3) ? Visibility.Collapsed : Visibility.Visible;

            if (BtnStart != null)
                BtnStart.Visibility = (step == 3) ? Visibility.Visible : Visibility.Collapsed;

            if (TxtFooterTitle != null && TxtFooterSubtitle != null)
            {
                if (step == 1)
                {
                    TxtFooterTitle.Text = Helpers.LocalizationService.Get("wsapFooterStep1Title") ?? "Bước tiếp theo: Tùy chỉnh cài đặt";
                    TxtFooterSubtitle.Text = Helpers.LocalizationService.Get("wsapFooterStep1Desc") ?? "Thiết lập ngôn ngữ, tài khoản, giao diện và các tùy chọn khác.";
                }
                else if (step == 2)
                {
                    TxtFooterTitle.Text = Helpers.LocalizationService.Get("wsapFooterStep2Title") ?? "Bước tiếp theo: Kiểm tra cấu hình";
                    TxtFooterSubtitle.Text = Helpers.LocalizationService.Get("wsapFooterStep2Desc") ?? "Xem lại các lựa chọn và các cảnh báo trước khi bắt đầu.";
                }
                else
                {
                    TxtFooterTitle.Text = Helpers.LocalizationService.Get("wsapFooterStep3Title") ?? "Sẵn sàng kiểm tra và triển khai";
                    TxtFooterSubtitle.Text = Helpers.LocalizationService.Get("wsapFooterStep3Desc") ?? "Kiểm tra kỹ lưỡng các thông số trước khi bắt đầu cài đặt.";
                }
            }

            // Scroll to top
            WsapScrollViewer?.ScrollToTop();

            // Populate review data if step 3
            if (step == 3)
            {
                UpdateReviewData();
            }

            // Notify side description view
            _descriptionView?.SetStep(step);
            UpdateDescriptionSummary();
        }

        private void UpdateStepperVisuals(int step)
        {
            var activeBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#176BC7"));
            var inactiveBg = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F4F9FD"));
            var inactiveBorder = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B5CBE2"));
            var activeText = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#135BA8"));
            var inactiveText = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#556E88"));
            var activeNum = Brushes.White;
            var inactiveNum = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6F8BA8"));

            // Step 1
            if (Step1Badge != null)
            {
                Step1Badge.Background = (step == 1) ? activeBrush : inactiveBg;
                Step1Badge.BorderBrush = (step == 1) ? activeBrush : inactiveBorder;
                Step1Number.Foreground = (step == 1) ? activeNum : inactiveNum;
                Step1Title.Foreground = (step == 1) ? activeText : inactiveText;
                Step1Title.FontWeight = (step == 1) ? FontWeights.Bold : FontWeights.SemiBold;
            }

            // Step 2
            if (Step2Badge != null)
            {
                Step2Badge.Background = (step == 2) ? activeBrush : inactiveBg;
                Step2Badge.BorderBrush = (step == 2) ? activeBrush : inactiveBorder;
                Step2Number.Foreground = (step == 2) ? activeNum : inactiveNum;
                Step2Title.Foreground = (step == 2) ? activeText : inactiveText;
                Step2Title.FontWeight = (step == 2) ? FontWeights.Bold : FontWeights.SemiBold;
            }

            // Step 3
            if (Step3Badge != null)
            {
                Step3Badge.Background = (step == 3) ? activeBrush : inactiveBg;
                Step3Badge.BorderBrush = (step == 3) ? activeBrush : inactiveBorder;
                Step3Number.Foreground = (step == 3) ? activeNum : inactiveNum;
                Step3Title.Foreground = (step == 3) ? activeText : inactiveText;
                Step3Title.FontWeight = (step == 3) ? FontWeights.Bold : FontWeights.SemiBold;
            }
        }

        private void UpdateReviewData()
        {
            string valNone = Helpers.LocalizationService.Get("wsapReviewValNone") ?? "Không chọn";
            string valNotSelected = Helpers.LocalizationService.Get("wsapReviewValNotSelected") ?? "Chưa chọn";

            // ISO
            string iso = WindowsISOTextBox?.Text ?? "";
            if (TxtReviewIso != null)
                TxtReviewIso.Text = (!string.IsNullOrWhiteSpace(iso) && !iso.Contains("Select directory") && !iso.Contains("Chọn đường dẫn")) ? System.IO.Path.GetFileName(iso) : valNotSelected;

            // Edition
            if (TxtReviewEdition != null)
                TxtReviewEdition.Text = EditionBox?.SelectedItem?.ToString() ?? valNotSelected;

            // Driver
            string driver = DriverLocationTextBox?.Text ?? "";
            if (TxtReviewDriver != null)
                TxtReviewDriver.Text = (!string.IsNullOrWhiteSpace(driver) && !driver.Contains("Leave it blank") && !driver.Contains("Để trống")) ? System.IO.Path.GetFileName(driver) : valNone;

            // Unattend
            if (ToggleAdditionalOptions?.IsChecked == true)
            {
                if (TxtReviewUnattend != null)
                    TxtReviewUnattend.Text = Helpers.LocalizationService.Get("wsapReviewValAutoUnattend") ?? "Tự động tạo (WSAP)";
            }
            else if (ChkUseHyperLisUnattend?.IsChecked == true)
            {
                if (TxtReviewUnattend != null)
                    TxtReviewUnattend.Text = Helpers.LocalizationService.Get("wsapReviewValHyperLisUnattend") ?? "HyperLis Autounattend (Config)";
            }
            else
            {
                string unattend = UnattendFileTextBox?.Text ?? "";
                if (TxtReviewUnattend != null)
                    TxtReviewUnattend.Text = (!string.IsNullOrWhiteSpace(unattend) && !unattend.Contains("Leave it blank") && !unattend.Contains("Để trống")) ? System.IO.Path.GetFileName(unattend) : valNone;
            }

            // Disk
            if (DiskBox?.SelectedItem is DiskInfo d && d.Index >= 0)
            {
                if (TxtReviewDisk != null) TxtReviewDisk.Text = $"{d.DisplayName}";
            }
            else
            {
                if (TxtReviewDisk != null) TxtReviewDisk.Text = valNotSelected;
            }

            // EFI & Boot
            if (TxtReviewEfi != null)
                TxtReviewEfi.Text = (EfiBox?.SelectedItem is PartitionInfo pe) ? pe.ComboBoxDisplay : valNotSelected;

            if (TxtReviewBoot != null)
                TxtReviewBoot.Text = (BootBox?.SelectedItem is PartitionInfo pb) ? pb.ComboBoxDisplay : valNotSelected;

            // Format
            bool isFormat = ChkAutoFormat?.IsChecked == true;
            if (TxtReviewFormat != null)
            {
                TxtReviewFormat.Text = isFormat 
                    ? (Helpers.LocalizationService.Get("wsapReviewValFormatYes") ?? "Có — có thể xóa dữ liệu") 
                    : (Helpers.LocalizationService.Get("wsapReviewValFormatNo") ?? "Không định dạng");
                TxtReviewFormat.Foreground = isFormat 
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#16A34A"));
            }

            // Risk Box Styling
            if (BorderReviewRisk != null)
            {
                BorderReviewRisk.Background = isFormat 
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF2F2"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFBEB"));
                BorderReviewRisk.BorderBrush = isFormat 
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FCA5A5"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FDE68A"));
            }
            if (TxtReviewRiskText != null)
            {
                TxtReviewRiskText.Text = isFormat
                    ? (Helpers.LocalizationService.Get("wsapReviewRiskFormat") ?? "CẢNH BÁO: Bạn đã bật định dạng phân vùng đích. Việc thực hiện sẽ XÓA TOÀN BỘ dữ liệu trên phân vùng Boot đã chọn. Hãy sao lưu kỹ trước khi tiến hành.")
                    : (Helpers.LocalizationService.Get("wsapReviewRiskNoFormat") ?? "Hãy đảm bảo bạn đã sao lưu dữ liệu quan trọng và xác minh đúng phân vùng đích. Việc cài đặt sẽ triển khai hệ điều hành lên phân vùng Boot đã chọn.");
            }

            // Language
            if (TxtReviewLanguage != null)
            {
                string lang = (CmbDisplayLanguage?.SelectedItem as ComboBoxItemModel)?.DisplayName
                              ?? (CmbDisplayLanguage?.SelectedItem as ComboBoxItem)?.Content?.ToString() 
                              ?? "English (United States)";
                TxtReviewLanguage.Text = lang;
            }

            // Region
            if (TxtReviewRegion != null)
            {
                string reg = (CmbHomeRegion?.SelectedItem as ComboBoxItemModel)?.DisplayName
                             ?? (CmbHomeRegion?.SelectedItem as ComboBoxItem)?.Content?.ToString()
                             ?? (CmbFirstLangFormat?.SelectedItem as ComboBoxItem)?.Content?.ToString() 
                             ?? "Việt Nam";
                TxtReviewRegion.Text = reg;
            }

            // Computer Name
            if (TxtReviewComputerName != null)
            {
                if (RadioCompManual?.IsChecked == true && !string.IsNullOrWhiteSpace(TxtCustomComputerName?.Text))
                    TxtReviewComputerName.Text = TxtCustomComputerName.Text;
                else if (RadioCompSetup?.IsChecked == true)
                    TxtReviewComputerName.Text = Helpers.LocalizationService.Get("wsapReviewValPromptSetup") ?? "Nhập khi cài đặt";
                else
                    TxtReviewComputerName.Text = Helpers.LocalizationService.Get("wsapReviewValWinDefault") ?? "Windows tự đặt";
            }

            // Wifi
            if (TxtReviewWifi != null)
            {
                if (RadioWifiPreset?.IsChecked == true || RadioWifiCustom?.IsChecked == true)
                    TxtReviewWifi.Text = $"SSID: {TxtWifiSsid?.Text ?? valNotSelected}";
                else if (RadioWifiSkip?.IsChecked == true)
                    TxtReviewWifi.Text = Helpers.LocalizationService.Get("wsapReviewValSkipWifi") ?? "Bỏ qua Wi-Fi";
                else
                    TxtReviewWifi.Text = Helpers.LocalizationService.Get("wsapReviewValManualSetup") ?? "Thiết lập thủ công";
            }

            // Reboot & BootMenu
            string valOn = Helpers.LocalizationService.Get("wsapReviewValOn") ?? "Bật";
            string valOff = Helpers.LocalizationService.Get("wsapReviewValOff") ?? "Tắt";

            if (TxtReviewReboot != null)
                TxtReviewReboot.Text = (ChkAutoRestart?.IsChecked == true) ? valOn : valOff;

            if (TxtReviewBootMenu != null)
                TxtReviewBootMenu.Text = (ChkAddBootMenu?.IsChecked == true) ? valOn : valOff;

            // Bloatware count
            int bloatCount = _allBloatwareApps.Count(a => a.IsChecked);
            if (TxtReviewBloatCount != null)
                TxtReviewBloatCount.Text = string.Format(Helpers.LocalizationService.Get("wsapReviewValApps") ?? "{0} apps", bloatCount);

            if (TxtReviewOther != null)
                TxtReviewOther.Text = Helpers.LocalizationService.Get("wsapReviewValAutoConfig") ?? "Tự động cấu hình";
        }

        private UnattendOptions BuildUnattendOptions()
        {
            var options = new UnattendOptions();

            // 1. Language & Region (Dynamic values)
            options.DisplayLanguage = (CmbDisplayLanguage?.SelectedValue as string) 
                                      ?? (CmbDisplayLanguage?.SelectedItem as ComboBoxItemModel)?.Id 
                                      ?? "en-US";

            options.RegionLocale = (CmbHomeRegion?.SelectedValue as string) 
                                   ?? (CmbHomeRegion?.SelectedItem as ComboBoxItemModel)?.Id 
                                   ?? "vi-VN";

            options.KeyboardId = (CmbFirstKeyboard?.SelectedValue as string) 
                                 ?? (CmbFirstKeyboard?.SelectedItem as ComboBoxItemModel)?.Id 
                                 ?? "00000409";

            options.GeoLocationId = (CmbHomeGeoLocation?.SelectedValue as string) 
                                    ?? (CmbHomeGeoLocation?.SelectedItem as ComboBoxItemModel)?.Id 
                                    ?? "251";

            options.TimeZoneId = (CmbExplicitTimeZone?.SelectedValue as string) 
                                 ?? (CmbExplicitTimeZone?.SelectedItem as ComboBoxItemModel)?.Id 
                                 ?? "SE Asia Standard Time";

            options.ChooseLanguageAtSetup = ChkChooseLangAtSetup?.IsChecked == true;

            // Second & Third Language (optional)
            options.EnableSecondLanguage = ChkSecondLang?.IsChecked == true;
            options.SecondRegionLocale = (CmbSecondLang?.SelectedValue as string) ?? (CmbSecondLang?.SelectedItem as ComboBoxItemModel)?.Id;
            options.SecondKeyboardId = (CmbSecondKeyboard?.SelectedValue as string) ?? (CmbSecondKeyboard?.SelectedItem as ComboBoxItemModel)?.Id;

            options.EnableThirdLanguage = ChkThirdLang?.IsChecked == true;
            options.ThirdRegionLocale = (CmbThirdLang?.SelectedValue as string) ?? (CmbThirdLang?.SelectedItem as ComboBoxItemModel)?.Id;
            options.ThirdKeyboardId = (CmbThirdKeyboard?.SelectedValue as string) ?? (CmbThirdKeyboard?.SelectedItem as ComboBoxItemModel)?.Id;

            // 2. Setup / OOBE & Bypass
            options.SkipPrivacy = ChkSkipPrivacy?.IsChecked == true;
            options.SkipEula = ChkSkipEula?.IsChecked == true;
            options.SkipOnline = ChkSkipOnline?.IsChecked == true;
            options.DisableReservedStorage = ChkDisableReserved?.IsChecked == true;
            options.BypassRequirementsCheck = ChkBypassWin11?.IsChecked ?? true;
            options.PreventDeviceEncryption = ChkPreventBitLocker?.IsChecked ?? true;
            options.DisableWindowsUpdate = ChkDisableWindowsUpdate?.IsChecked == true;

            // 3. Windows 11 Tweaks
            options.ClassicContextMenu = ChkClassicContextMenu?.IsChecked == true;
            options.LeftTaskbar = ChkLeftTaskbar?.IsChecked == true;
            options.ShowFileExtensions = ChkShowFileExt?.IsChecked ?? true;
            options.ShowHiddenFiles = ChkShowHiddenFiles?.IsChecked == true;
            options.DisableBingResults = ChkDisableBing?.IsChecked == true;
            options.ShowEndTask = ChkShowEndTask?.IsChecked == true;
            options.EnableLongPaths = ChkEnableLongPaths?.IsChecked == true;
            options.EnableRemoteDesktop = ChkEnableRdp?.IsChecked == true;
            options.DisableUac = ChkDisableUac?.IsChecked == true;
            options.DisableSmartScreen = ChkDisableSmartScreen?.IsChecked == true;
            options.DisableWidgets = ChkDisableWidgets?.IsChecked == true;
            options.DisableFastStartup = ChkDisableFastStartup?.IsChecked == true;
            options.TurnOffSystemSounds = ChkTurnOffSounds?.IsChecked == true;

            int taskbarSearchIdx = CmbTaskbarSearch?.SelectedIndex ?? 2;
            options.TaskbarSearch = taskbarSearchIdx switch
            {
                0 => Schneegans.Unattend.TaskbarSearchMode.Hide,
                1 => Schneegans.Unattend.TaskbarSearchMode.Icon,
                2 => Schneegans.Unattend.TaskbarSearchMode.Box,
                3 => Schneegans.Unattend.TaskbarSearchMode.Label,
                _ => Schneegans.Unattend.TaskbarSearchMode.Box
            };

            // 4. Computer Name & Accounts
            if (RadioCompManual?.IsChecked == true && !string.IsNullOrWhiteSpace(TxtCustomComputerName?.Text))
            {
                options.ComputerNameMode = "Custom";
                options.CustomComputerName = TxtCustomComputerName.Text.Trim();
            }
            else if (RadioCompSetup?.IsChecked == true)
            {
                options.ComputerNameMode = "Setup";
            }
            else
            {
                options.ComputerNameMode = "Random";
            }

            if (ToggleCreateLocalAccounts?.IsChecked == true)
            {
                options.AutoLogon = ChkAutoLogon?.IsChecked ?? true;
                options.ObscurePasswords = ChkObscurePasswords?.IsChecked == true;

                string user = TxtAccountUsername?.Text?.Trim() ?? "";
                if (!string.IsNullOrWhiteSpace(user))
                {
                    string disp = TxtAccountDisplayName?.Text?.Trim() ?? "";
                    string pass = PbAccountPassword?.Password ?? "";
                    string grp = (CmbAccountGroup?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Administrators";
                    options.LocalAccounts.Add(new UnattendAccountModel
                    {
                        Username = user,
                        DisplayName = string.IsNullOrWhiteSpace(disp) ? user : disp,
                        Password = pass,
                        Group = grp
                    });
                }
            }

            // 5. Desktop & Visual Effects
            if (RadioVisualAppearance?.IsChecked == true)
                options.VisualMode = "Appearance";
            else if (RadioVisualPerformance?.IsChecked == true)
                options.VisualMode = "Performance";
            else if (RadioVisualCustom?.IsChecked == true)
            {
                options.VisualMode = "Custom";
                foreach (var fx in GetVisualEffectMappings())
                    options.CustomVisualEffects[fx.EffectKey] = fx.Box?.IsChecked == true;
            }
            else
                options.VisualMode = "Default";

            options.ShowThisPC = ChkIconThisPC?.IsChecked == true;
            options.ShowRecycleBin = ChkIconBin?.IsChecked == true;
            options.ShowNetwork = ChkIconNetwork?.IsChecked == true;
            options.ShowControlPanel = ChkIconControl?.IsChecked == true;
            options.ShowUserFiles = ChkIconUserFiles?.IsChecked == true;
            options.DeleteEdgeShortcut = ChkIconDeleteEdge?.IsChecked == true;

            // 6. Wi-Fi
            if (RadioWifiPreset?.IsChecked == true)
            {
                options.WifiMode = "Preset";
                options.WifiSsid = TxtWifiSsid?.Text?.Trim() ?? "";
                options.WifiPassword = TxtWifiPassword?.Text ?? "";
                options.WifiAuth = (CmbWifiAuth?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "WPA2-Personal";
                options.WifiHidden = ChkHiddenSSID?.IsChecked == true;
            }
            else if (RadioWifiSkip?.IsChecked == true)
            {
                options.WifiMode = "Skip";
            }
            else
            {
                options.WifiMode = "Interactive";
            }

            // 7. Bloatware
            options.SelectedBloatwareAppNames = _allBloatwareApps
                .Where(a => a.IsChecked)
                .Select(a => a.Name)
                .ToList();

            return options;
        }

        private void UpdateDescriptionSummary()
        {
            if (_descriptionView == null) return;

            string edition = EditionBox?.SelectedItem?.ToString() ?? "";
            string iso = WindowsISOTextBox?.Text ?? "";
            string disk = (DiskBox?.SelectedItem is DiskInfo d && d.Index >= 0) ? d.DisplayName : "";
            bool isFormat = ChkAutoFormat?.IsChecked == true;

            string advSummary = Helpers.LocalizationService.Get("wsapSummaryKeepDefault") ?? "Giữ cài đặt mặc định";
            if (ChkUseHyperLisUnattend?.IsChecked == true)
            {
                advSummary = Helpers.LocalizationService.Get("wsapSummaryHyperLisUnattend") ?? "Sử dụng HyperLis Autounattend";
            }
            else if (ToggleAdditionalOptions?.IsChecked == true)
            {
                int bloatCount = _allBloatwareApps.Count(a => a.IsChecked);
                advSummary = bloatCount > 0 
                    ? string.Format(Helpers.LocalizationService.Get("wsapSummaryAppsToRemove") ?? "{0} app chọn gỡ", bloatCount)
                    : (Helpers.LocalizationService.Get("wsapSummaryCustomized") ?? "Đã tùy chỉnh");
            }

            _descriptionView.UpdateSummary(edition, iso, disk, isFormat, advSummary);
        }

        private void RadioVisualPreset_Checked(object sender, RoutedEventArgs e)
        {
            if (ChkVisualAnimControls == null || sender is not RadioButton rb) return;

            if (rb == RadioVisualAppearance) ApplyVisualPreset("Appearance");
            else if (rb == RadioVisualPerformance) ApplyVisualPreset("Performance");
            else if (rb == RadioVisualCustom) ApplyVisualPreset("Custom");
            else ApplyVisualPreset("Default");
        }

        private void InitializeVisualEffects()
        {
            foreach (var fx in GetVisualEffectMappings())
            {
                if (fx.Box == null) continue;
                string key = fx.EffectKey;
                fx.Box.Click += (_, _) =>
                {
                    if (_isSyncingVisualEffects || RadioVisualCustom?.IsChecked != true) return;
                    _hasCustomVisualEdits = true;
                    _customVisualEffects[key] = fx.Box.IsChecked == true;
                };
            }
            ApplyVisualPreset("Default");
        }

        private void ApplyVisualPreset(string mode)
        {
            _isSyncingVisualEffects = true;
            try
            {
                foreach (var fx in GetVisualEffectMappings())
                {
                    if (fx.Box == null) continue;
                    bool targetState = mode switch
                    {
                        "Appearance" => true,
                        "Performance" => false,
                        "Custom" => _hasCustomVisualEdits
                            ? (_customVisualEffects.TryGetValue(fx.EffectKey, out bool saved) ? saved : fx.DefaultValue)
                            : (fx.Box.IsChecked ?? fx.DefaultValue),
                        _ => fx.DefaultValue
                    };
                    fx.Box.IsChecked = targetState;
                }
            }
            finally
            {
                _isSyncingVisualEffects = false;
            }
        }

        private (CheckBox Box, string EffectKey, bool DefaultValue, string LocKey, string FallbackText)[] GetVisualEffectMappings() => new (CheckBox, string, bool, string, string)[]
        {
            (ChkVisualAnimControls, "ControlAnimations", true, "wsapVisualFxAnimControls", "Hoạt ảnh điều khiển & thành phần trong cửa sổ"),
            (ChkVisualAnimTaskbar, "TaskbarAnimations", true, "wsapVisualFxAnimateTaskbar", "Hoạt ảnh trên thanh Taskbar"),
            (ChkVisualFadeMenus, "MenuAnimation", true, "wsapVisualFxFadeMenus", "Làm mờ hoặc trượt menu khi mở"),
            (ChkVisualFadeOutMenu, "SelectionFade", true, "wsapVisualFxFadeOutMenu", "Làm mờ mục menu sau khi nhấp"),
            (ChkVisualShadowPointer, "CursorShadow", false, "wsapVisualFxShadowPointer", "Hiển thị bóng dưới con trỏ chuột"),
            (ChkVisualThumbnails, "ThumbnailsOrIcon", true, "wsapVisualFxThumbnails", "Hiển thị hình thu nhỏ thay vì biểu tượng"),
            (ChkVisualWindowDragging, "DragFullWindows", true, "wsapVisualFxWindowDragging", "Hiển thị nội dung cửa sổ khi kéo"),
            (ChkVisualSmoothFonts, "FontSmoothing", true, "wsapVisualFxSmoothFonts", "Làm mịn cạnh phông chữ màn hình"),
            (ChkVisualShadowWindows, "DropShadow", true, "wsapVisualFxShadowWindows", "Hiển thị bóng đổ dưới cửa sổ"),
            (ChkVisualAnimMinMax, "AnimateMinMax", true, "wsapVisualFxAnimateWindow", "Hoạt ảnh cửa sổ khi thu nhỏ và phóng to"),
            (ChkVisualPeek, "DWMAeroPeekEnabled", true, "wsapVisualFxPeek", "Bật tính năng Peek xem nhanh màn hình"),
            (ChkVisualFadeTooltips, "TooltipAnimation", true, "wsapVisualFxFadeTooltips", "Làm mờ hoặc trượt chú thích công cụ (ToolTips)"),
            (ChkVisualTaskbarPreviews, "DWMSaveThumbnailEnabled", false, "wsapVisualFxTaskbarPreviews", "Lưu bản xem trước hình thu nhỏ trên Taskbar"),
            (ChkVisualDropShadows, "ListviewShadow", true, "wsapVisualFxDropShadows", "Đổ bóng cho nhãn biểu tượng trên màn hình"),
            (ChkVisualTranslucentRect, "ListviewAlphaSelect", true, "wsapVisualFxTranslucentRect", "Hiển thị khung chọn vùng kéo chuột trong suốt"),
            (ChkVisualSlideCombos, "ComboBoxAnimation", true, "wsapVisualFxSlideCombos", "Hiệu ứng trượt mở hộp danh sách (Combo Box)"),
            (ChkVisualSmoothScroll, "ListBoxSmoothScrolling", true, "wsapVisualFxSmoothScroll", "Cuộn mượt các hộp danh sách")
        };
        #endregion
        #endregion
    }

    public class BloatwareAppItem : INotifyPropertyChanged
    {
        public string Name { get; set; } = string.Empty;
        public string AppId { get; set; } = string.Empty;
        public bool IsBeta { get; set; }
        public int Tier { get; set; } // 1: Safe, 2: Recommend, 3: Extreme
        private bool _isChecked;
        public bool IsChecked
        {
            get => _isChecked;
            set
            {
                if (_isChecked != value)
                {
                    _isChecked = value;
                    OnPropertyChanged();
                    OnCheckChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public EventHandler? OnCheckChanged;

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
