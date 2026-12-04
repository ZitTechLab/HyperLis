using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using HyperLisUI.Helpers;
using HyperLisUI.Models;
using HyperLisUI.Services;
using HyperLisUI.Views.Components;
using Microsoft.Win32;

namespace HyperLisUI.Views
{
    public partial class UnattendStudioView : UserControl
    {
        private bool _isInitialized = false;
        private string _viewMode = "overview"; // "overview" | "workspace"
        private string _importedFileName = string.Empty;
        private int _lastImportGroupCount = 0;
        private int _lastImportSettingCount = 0;
        private string? _activePresetId = null;

        private readonly List<UnattendCategoryItem> _categories = new();
        private readonly List<UnattendFeatureItem> _features = new();
        private readonly UnattendStudioEngineService _engine = new();

        public UnattendStudioView()
        {
            InitializeComponent();
            InitializeData();
            UnattendStudioLocalization.ApplyLocaleToModels(_categories, _features);
            _isInitialized = true;
            LocalizationService.LanguageChanged += OnLanguageChanged;
            ApplyStaticTranslations();
            SetView("overview");
            UpdateUiState();
        }

        private void OnLanguageChanged()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(OnLanguageChanged);
                return;
            }

            UnattendStudioLocalization.ApplyLocaleToModels(_categories, _features);
            ApplyStaticTranslations();
            UpdateUiState();
            if (_viewMode == "workspace")
            {
                RenderWorkspace();
            }
        }

        private void ApplyStaticTranslations()
        {
            var L = UnattendStudioLocalization.T;
            TxtHeaderSubtitle.Text = L("HeaderSubtitle");
            TxtBtnOverviewTop.Text = L("BtnOverview");
            TxtBtnPreviewAllTop.Text = L("BtnPreviewXml");
            TxtBtnExportXmlTop.Text = L("BtnExportXml");

            TxtOverviewTitle.Text = L("OverviewTitle");
            TxtOverviewSubtitle.Text = L("OverviewSubtitle");
            TxtOverviewBadge.Text = L("OverviewBadge");
            TxtStep1.Text = L("Step1");
            TxtStep2.Text = L("Step2");
            TxtStep3.Text = L("Step3");

            UpdateImportStripText();
            TxtBtnImportXml.Text = L("ImportBtn");

            TxtPresetStripTitle.Text = L("PresetTitle");
            TxtActivePresetStatus.Text = GetPresetStatusText(_activePresetId);
            TxtPresetNone.Text = L("PresetNone");
            TxtPresetCleanWin11.Text = L("PresetCleanWin11");
            TxtPresetBypassOldPc.Text = L("PresetBypassOldPc");
            TxtPresetOffice.Text = L("PresetOffice");

            TxtSectionCategoriesLabel.Text = L("SectionCategories");

            var catCards = new (string Id, TextBlock Title, TextBlock Desc, CheckBox Chk, TextBlock Hint)[]
            {
                ("language", TxtCatTitle_language, TxtCatDesc_language, ChkCat_language, TxtCatHint_language),
                ("setup", TxtCatTitle_setup, TxtCatDesc_setup, ChkCat_setup, TxtCatHint_setup),
                ("accounts", TxtCatTitle_accounts, TxtCatDesc_accounts, ChkCat_accounts, TxtCatHint_accounts),
                ("appearance", TxtCatTitle_appearance, TxtCatDesc_appearance, ChkCat_appearance, TxtCatHint_appearance),
                ("security", TxtCatTitle_security, TxtCatDesc_security, ChkCat_security, TxtCatHint_security),
                ("network", TxtCatTitle_network, TxtCatDesc_network, ChkCat_network, TxtCatHint_network),
                ("apps", TxtCatTitle_apps, TxtCatDesc_apps, ChkCat_apps, TxtCatHint_apps),
                ("scripts", TxtCatTitle_scripts, TxtCatDesc_scripts, ChkCat_scripts, TxtCatHint_scripts),
            };
            foreach (var c in catCards)
            {
                var (name, desc) = UnattendStudioLocalization.GetCategoryText(c.Id);
                c.Title.Text = name;
                c.Desc.Text = desc;
                c.Chk.Content = L("CatEnableGroup");
                c.Hint.Text = L("CatDefaultHint");
            }

            TxtBtnBackToOverview.Text = L("BackToCategories");
            TxtWorkspaceTitle.Text = L("WorkspaceTitle");
            TxtWorkspaceSubtitle.Text = L("WorkspaceSubtitle");
            TxtBtnAddRemoveGroups.Text = L("BtnAddRemoveGroups");
            TxtEmptyWorkspaceTitle.Text = L("EmptyWorkspaceTitle");
            TxtEmptyWorkspaceDesc.Text = L("EmptyWorkspaceDesc");
            BtnEmptyChooseGroups.Content = L("EmptyWorkspaceBtn");

            TxtFooterActionLeft.Text = L("BackToCategories");
            TxtFooterActionRight.Text = L("OpenWorkspace");
        }

        private void UpdateImportStripText()
        {
            if (string.IsNullOrEmpty(_importedFileName))
            {
                TxtImportStripTitle.Text = UnattendStudioLocalization.T("ImportTitle");
                TxtImportStripDesc.Text = UnattendStudioLocalization.T("ImportDesc");
            }
            else
            {
                TxtImportStripTitle.Text = UnattendStudioLocalization.Pick(
                    $"Đã nhập: {_importedFileName}",
                    $"Imported: {_importedFileName}");
                TxtImportStripDesc.Text = UnattendStudioLocalization.Pick(
                    $"Đã nhận diện {_lastImportGroupCount} nhóm · khôi phục {_lastImportSettingCount} thiết lập chi tiết.",
                    $"Detected {_lastImportGroupCount} groups · restored {_lastImportSettingCount} detailed settings.");
            }
        }

        private void InitializeData()
        {
            // 1. Categories
            _categories.Add(new UnattendCategoryItem { Id = "language", Name = "Ngôn ngữ & khu vực", IconResourceKey = "LucideGlobe", Description = "Ngôn ngữ, bàn phím, định dạng vùng và múi giờ." });
            _categories.Add(new UnattendCategoryItem { Id = "setup", Name = "Windows Setup & ổ đĩa", IconResourceKey = "LucideHardDrive", Description = "Phân vùng, đích cài Windows và khóa sản phẩm." });
            _categories.Add(new UnattendCategoryItem { Id = "accounts", Name = "Tài khoản & OOBE", IconResourceKey = "LucideUser", Description = "Tài khoản cục bộ, màn hình khởi tạo và đăng nhập." });
            _categories.Add(new UnattendCategoryItem { Id = "appearance", Name = "Giao diện & Explorer", IconResourceKey = "LucideMonitor", Description = "Desktop, Taskbar, tên máy và File Explorer." });
            _categories.Add(new UnattendCategoryItem { Id = "security", Name = "Hệ thống & bảo mật", IconResourceKey = "LucideShield", Description = "Thiết lập chuyên sâu, yêu cầu phần cứng và quyền riêng tư." });
            _categories.Add(new UnattendCategoryItem { Id = "network", Name = "Wi-Fi & kết nối", IconResourceKey = "LucideWifi", Description = "Kết nối Wi-Fi, cấu hình mạng và tên miền." });
            _categories.Add(new UnattendCategoryItem { Id = "apps", Name = "Ứng dụng mặc định", IconResourceKey = "LucideLayoutGrid", Description = "Tùy chọn ứng dụng dựng sẵn và gỡ bloatware." });
            _categories.Add(new UnattendCategoryItem { Id = "scripts", Name = "Scripts & lệnh", IconResourceKey = "LucideCode", Description = "Các lệnh thiết lập theo từng giai đoạn Windows Setup." });

            // 2. Features (Nạp danh mục động từ Schneegans.UnattendGenerator)
            var gen = _engine.Generator;
            var imageLangOptions = gen.ImageLanguages.Values
                .OrderBy(x => x.Id)
                .Select(x => $"{x.Id} — {x.DisplayName}")
                .ToList();
            var userLocaleOptions = gen.UserLocales.Values
                .OrderBy(x => x.Id)
                .Select(x => $"{x.Id} — {x.DisplayName}")
                .ToList();
            var keyboardOptions = gen.KeyboardIdentifiers.Values
                .OrderBy(x => x.DisplayName)
                .Select(x => $"{x.Id} — {x.DisplayName}")
                .ToList();
            var geoOptions = gen.GeoLocations.Values
                .OrderBy(x => x.DisplayName)
                .Select(x => $"{x.Id} — {x.DisplayName}")
                .ToList();
            var timeZoneOptions = gen.TimeOffsets.Values
                .OrderBy(x => x.DisplayName)
                .Select(x => $"{x.Id} — {x.DisplayName}")
                .ToList();
            var editionOptions = gen.WindowsEditions.Values
                .Where(x => x.Visible)
                .OrderBy(x => x.DisplayName)
                .Select(x => $"{x.Id} — {x.DisplayName}")
                .ToList();

            string FindOption(List<string> opts, string prefix, string fallbackIndex0 = "")
            {
                return opts.FirstOrDefault(o => o.StartsWith(prefix + " —", StringComparison.OrdinalIgnoreCase))
                    ?? opts.FirstOrDefault(o => o.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    ?? (opts.Count > 0 ? opts[0] : fallbackIndex0);
            }

            string defaultEnLang = FindOption(imageLangOptions, "en-US", "en-US — English");
            string defaultViLocale = FindOption(userLocaleOptions, "vi-VN", "vi-VN — Vietnamese (Vietnam)");
            string defaultEnLocale = FindOption(userLocaleOptions, "en-US", "en-US — English (United States)");
            string defaultUsKeyboard = FindOption(keyboardOptions, "00000409", "00000409 — US");
            string defaultVnGeo = FindOption(geoOptions, "251", "251 — Vietnam");
            string defaultVnTz = FindOption(timeZoneOptions, "SE Asia Standard Time", "SE Asia Standard Time");
            string defaultProEdition = FindOption(editionOptions, "pro", "pro — Pro");

            int order = 1;

            // Language
            _features.Add(new UnattendFeatureItem {
                Id = "uiLang", CategoryId = "language", OrderIndex = order++,
                Name = "Ngôn ngữ hiển thị Windows", Description = "Định nghĩa ngôn ngữ giao diện Windows Setup & hệ điều hành.",
                Detail = "Chọn ngôn ngữ giao diện Windows (ISO cần chứa gói ngôn ngữ tương ứng). Bỏ tick mục này nếu muốn Windows Setup hỏi ngôn ngữ khi cài.",
                Pass = "windowsPE / oobeSystem", Type = "select",
                SelectOptions = imageLangOptions,
                CurrentValue = defaultEnLang, DefaultValue = defaultEnLang,
                PreviewXml = "<UILanguage>en-US</UILanguage>"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "region", CategoryId = "language", OrderIndex = order++,
                Name = "Khu vực, bàn phím & vị trí", Description = "Định dạng vùng, bố cục bàn phím chính/phụ và quốc gia.",
                Detail = "Ảnh hưởng định dạng ngày giờ, vị trí địa lý (GeoLocation) và cho phép cài sẵn tối đa 3 bố cục bàn phím (VD: US + Tiếng Việt).",
                Pass = "specialize / oobeSystem", Type = "select", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition
                    {
                        Key = "locale", Label = "Định dạng vùng (User Locale)", Hint = "Định dạng ngày, giờ, tiền tệ",
                        Type = "select", SelectOptions = userLocaleOptions, Value = defaultViLocale
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "keyboard", Label = "Bàn phím chính", Hint = "Bố cục bàn phím mặc định khi khởi động",
                        Type = "select", SelectOptions = keyboardOptions, Value = defaultUsKeyboard
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "geo", Label = "Vị trí quốc gia (GeoLocation)", Hint = "Quốc gia/khu vực cho Windows & Store",
                        Type = "select", SelectOptions = geoOptions, Value = defaultVnGeo
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "enableSecond", Label = "Thêm bàn phím / ngôn ngữ thứ 2", Hint = "Hữu ích khi dùng song song bàn phím US và ngôn ngữ khác",
                        Type = "toggle", BoolValue = false
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "locale2", Label = "Ngôn ngữ thứ 2", Hint = "Locale phụ",
                        Type = "select", SelectOptions = userLocaleOptions, Value = defaultEnLocale,
                        VisibleWhenKey = "enableSecond"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "keyboard2", Label = "Bàn phím thứ 2", Hint = "Bố cục bàn phím phụ",
                        Type = "select", SelectOptions = keyboardOptions, Value = defaultUsKeyboard,
                        VisibleWhenKey = "enableSecond"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "enableThird", Label = "Thêm bàn phím / ngôn ngữ thứ 3", Hint = "Tùy chọn bổ sung",
                        Type = "toggle", BoolValue = false,
                        VisibleWhenKey = "enableSecond"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "locale3", Label = "Ngôn ngữ thứ 3", Hint = "Locale thứ 3",
                        Type = "select", SelectOptions = userLocaleOptions, Value = defaultEnLocale,
                        VisibleWhenKey = "enableThird"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "keyboard3", Label = "Bàn phím thứ 3", Hint = "Bố cục bàn phím thứ 3",
                        Type = "select", SelectOptions = keyboardOptions, Value = defaultUsKeyboard,
                        VisibleWhenKey = "enableThird"
                    }
                },
                PreviewXml = "<UserLocale>vi-VN</UserLocale>\n<InputLocale>042a:00000409</InputLocale>"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "timezone", CategoryId = "language", OrderIndex = order++,
                Name = "Múi giờ (Time Zone)", Description = "Cài đặt múi giờ cho máy sau khi cài Windows.",
                Detail = "Danh mục múi giờ đầy đủ theo chuẩn Windows. Việt Nam sử dụng SE Asia Standard Time (UTC+07:00).",
                Pass = "specialize / oobeSystem", Type = "select",
                SelectOptions = timeZoneOptions,
                CurrentValue = defaultVnTz, DefaultValue = defaultVnTz,
                PreviewXml = "<TimeZone>SE Asia Standard Time</TimeZone>"
            });

            // Setup
            _features.Add(new UnattendFeatureItem {
                Id = "arch", CategoryId = "setup", OrderIndex = order++,
                Name = "Kiến trúc CPU (Processor Architecture)", Description = "Chọn 1 kiến trúc mục tiêu trong XML (amd64, x86 hoặc arm64).",
                Detail = "Windows 11 sử dụng amd64 (64-bit x64) hoặc arm64. Mặc định là amd64.",
                Pass = "Tất cả pass", Type = "select",
                SelectOptions = new()
                {
                    "amd64 — 64-bit x64 (Phổ biến)",
                    "x86 — 32-bit (Windows 10 cũ)",
                    "arm64 — ARM 64-bit (Snapdragon)"
                },
                CurrentValue = "amd64 — 64-bit x64 (Phổ biến)",
                DefaultValue = "amd64 — 64-bit x64 (Phổ biến)",
                PreviewXml = "processorArchitecture=\"amd64\""
            });
            _features.Add(new UnattendFeatureItem {
                Id = "disk", CategoryId = "setup", OrderIndex = order++,
                Name = "Phân vùng & Đích cài Windows", Description = "Chọn hỏi thủ công hoặc tự động xóa & chia phân vùng GPT/MBR.",
                Detail = "CẢNH BÁO: Chọn chế độ tự động chia đĩa hoặc Diskpart sẽ XÓA SẠCH dữ liệu trên ổ đĩa đích. Người mới nên giữ chế độ \"Hỏi thủ công khi cài (An toàn)\".",
                Pass = "windowsPE", Type = "select", Risk = "danger", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition
                    {
                        Key = "mode", Label = "Chế độ phân vùng", Hint = "Quyết định việc chọn ổ đĩa khi cài Windows",
                        Type = "select",
                        SelectOptions = new() { "Hỏi thủ công khi cài (An toàn)", "Tự động xóa đĩa & chia phân vùng (GPT/MBR)", "Script Diskpart tùy chỉnh" },
                        Value = "Hỏi thủ công khi cài (An toàn)"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "diskIndex", Label = "Số thứ tự ổ đĩa đích (Disk ID)", Hint = "Nhập 0 cho ổ đầu tiên, 'auto' để tự chọn đĩa >= 100GB, hoặc để trống để hỏi",
                        Type = "text", Value = "0", Placeholder = "0 / auto",
                        VisibleWhenKey = "mode", VisibleWhenValues = new() { "Tự động xóa đĩa & chia phân vùng (GPT/MBR)" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "layout", Label = "Chuẩn bảng phân vùng", Hint = "UEFI mới dùng GPT; Legacy BIOS cũ dùng MBR",
                        Type = "select",
                        SelectOptions = new() { "GPT (UEFI - Khuyên dùng)", "MBR (Legacy BIOS)", "Tự động theo firmware" },
                        Value = "GPT (UEFI - Khuyên dùng)",
                        VisibleWhenKey = "mode", VisibleWhenValues = new() { "Tự động xóa đĩa & chia phân vùng (GPT/MBR)" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "recovery", Label = "Phân vùng Windows Recovery", Hint = "Tạo phân vùng khôi phục hệ thống (WinRE)",
                        Type = "select",
                        SelectOptions = new() { "Tạo phân vùng Recovery (1000 MB)", "Không tạo Recovery" },
                        Value = "Tạo phân vùng Recovery (1000 MB)",
                        VisibleWhenKey = "mode", VisibleWhenValues = new() { "Tự động xóa đĩa & chia phân vùng (GPT/MBR)" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "efiSize", Label = "Dung lượng phân vùng EFI/System (MB)", Hint = "Mặc định 100 MB (khuyến nghị 100–300 MB)",
                        Type = "text", Value = "100", Placeholder = "100",
                        VisibleWhenKey = "mode", VisibleWhenValues = new() { "Tự động xóa đĩa & chia phân vùng (GPT/MBR)" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "compactOs", Label = "Nén hệ thống CompactOS", Hint = "Tiết kiệm dung lượng ổ C khi bung image Windows",
                        Type = "toggle", BoolValue = false,
                        VisibleWhenKey = "mode", VisibleWhenValues = new() { "Tự động xóa đĩa & chia phân vùng (GPT/MBR)", "Script Diskpart tùy chỉnh" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "pauseBeforeFormatting", Label = "Tạm dừng xác nhận trước khi format đĩa", Hint = "Hiển thị 'Press any key' trước khi Diskpart xóa dữ liệu",
                        Type = "toggle", BoolValue = false,
                        VisibleWhenKey = "mode", VisibleWhenValues = new() { "Tự động xóa đĩa & chia phân vùng (GPT/MBR)", "Script Diskpart tùy chỉnh" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "diskpartScript", Label = "Lệnh Diskpart tùy chỉnh", Hint = "Ghi chú: Cần gán ký tự S: (System/EFI) và W: (Windows)",
                        Type = "textarea",
                        Value = "SELECT DISK=0\nCLEAN\nCONVERT GPT\nCREATE PARTITION EFI SIZE=100\nFORMAT QUICK FS=FAT32 LABEL=\"System\"\nASSIGN LETTER=\"S\"\nCREATE PARTITION MSR SIZE=16\nCREATE PARTITION PRIMARY\nFORMAT QUICK FS=NTFS LABEL=\"Windows\"\nASSIGN LETTER=\"W\"",
                        VisibleWhenKey = "mode", VisibleWhenValues = new() { "Script Diskpart tùy chỉnh" }
                    }
                },
                PreviewXml = "<!-- Chế độ phân vùng an toàn hoặc pe.cmd diskpart -->"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "product", CategoryId = "setup", OrderIndex = order++,
                Name = "Edition, Product Key & WinPE", Description = "Chọn phiên bản Windows, nhập khóa sản phẩm và tối ưu WinPE.",
                Detail = "Có thể lấy bản quyền tự động từ BIOS/UEFI, chọn sẵn Edition (dùng Generic Key để chọn đúng phiên bản trong ISO) hoặc nhập Product Key thật.",
                Pass = "windowsPE / specialize", Type = "select", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition
                    {
                        Key = "editionMode", Label = "Chế độ chọn Edition / Key", Hint = "Xác định phiên bản Windows sẽ cài từ ISO",
                        Type = "select",
                        SelectOptions = new() { "Hỏi chọn Edition khi cài (Mặc định)", "Lấy key từ BIOS/Firmware (UEFI)", "Chọn sẵn Windows Edition (Generic Key)", "Chọn theo số Index trong WIM (install.wim)", "Nhập Product Key thủ công" },
                        Value = "Hỏi chọn Edition khi cài (Mặc định)"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "edition", Label = "Phiên bản Windows Edition", Hint = "Chọn đúng phiên bản có trong file ISO",
                        Type = "select", SelectOptions = editionOptions, Value = defaultProEdition,
                        VisibleWhenKey = "editionMode", VisibleWhenValues = new() { "Chọn sẵn Windows Edition (Generic Key)" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "imageIndex", Label = "Số thứ tự Image Index (WIM/ESD)", Hint = "Ví dụ: 1, 2, 6 (chạy qua pe.cmd DISM /Index)",
                        Type = "text", Value = "1", Placeholder = "1",
                        VisibleWhenKey = "editionMode", VisibleWhenValues = new() { "Chọn theo số Index trong WIM (install.wim)" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "productKey", Label = "Product Key (25 ký tự)", Hint = "Định dạng XXXXX-XXXXX-XXXXX-XXXXX-XXXXX",
                        Type = "text", Value = "", Placeholder = "XXXXX-XXXXX-XXXXX-XXXXX-XXXXX",
                        VisibleWhenKey = "editionMode", VisibleWhenValues = new() { "Nhập Product Key thủ công" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "disableDefenderPe", Label = "Tắt Defender trong quá trình cài đặt", Hint = "Áp dụng khi dùng chế độ phân vùng tự động (pe.cmd)",
                        Type = "toggle", BoolValue = false
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "disable8Dot3", Label = "Tắt tạo tên file ngắn 8.3 (NTFS)", Hint = "Tăng tốc độ đọc ghi ổ SSD (pe.cmd)",
                        Type = "toggle", BoolValue = false
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "skipIntegrityCheck", Label = "Bỏ qua /CheckIntegrity /Verify khi bung WIM", Hint = "Rút ngắn thời gian cài đặt từ ISO đáng tin cậy (pe.cmd)",
                        Type = "toggle", BoolValue = false
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "pagefileMode", Label = "Cấu hình Pagefile (RAM ảo)", Hint = "Áp dụng khi dùng chế độ PE Script (pe.cmd)",
                        Type = "select",
                        SelectOptions = new() { "Tự động (Windows quản lý)", "Tắt Pagefile", "Tùy chỉnh dung lượng (MB)" },
                        Value = "Tự động (Windows quản lý)"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "pagefileSize", Label = "Dung lượng Pagefile cố định (MB)", Hint = "Ví dụ 4096 MB = 4 GB",
                        Type = "text", Value = "4096", Placeholder = "4096",
                        VisibleWhenKey = "pagefileMode", VisibleWhenValues = new() { "Tùy chỉnh dung lượng (MB)" }
                    }
                },
                PreviewXml = "<UserData>\n  <ProductKey><WillShowUI>Always</WillShowUI></ProductKey>\n</UserData>"
            });

            // Accounts
            _features.Add(new UnattendFeatureItem {
                Id = "oobe", CategoryId = "accounts", OrderIndex = order++,
                Name = "Màn hình OOBE & Quyền riêng tư", Description = "Cấu hình bỏ qua EULA, tài khoản Microsoft và tùy chọn theo dõi.",
                Detail = "Giúp rút gọn tối đa các bước hỏi rườm rà sau khi cài xong Windows (chọn quyền riêng tư, đăng nhập Microsoft Account, thiết lập Wi-Fi).",
                Pass = "oobeSystem", Type = "select", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition
                    {
                        Key = "expressMode", Label = "Quyền riêng tư (Express Settings)", Hint = "Tương ứng mục ProtectYourPC trong OOBE",
                        Type = "select",
                        SelectOptions = new() { "Tắt toàn bộ theo dõi/quảng cáo (Khuyên dùng)", "Hỏi khi cài đặt (Interactive)", "Bật mặc định (EnableAll)" },
                        Value = "Tắt toàn bộ theo dõi/quảng cáo (Khuyên dùng)"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "hideOnline", Label = "Ẩn màn hình tài khoản Microsoft (BypassNRO)", Hint = "Cho phép tạo/dùng Local Account không cần mạng",
                        Type = "toggle", BoolValue = true
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "hideWireless", Label = "Bỏ qua màn hình kết nối Wi-Fi trong OOBE", Hint = "Ẩn bước hỏi Wi-Fi nếu không cần kết nối mạng lúc cài",
                        Type = "toggle", BoolValue = false
                    }
                },
                PreviewXml = "<OOBE>\n  <HideEULAPage>true</HideEULAPage>\n  <HideOnlineAccountScreens>true</HideOnlineAccountScreens>\n  <ProtectYourPC>3</ProtectYourPC>\n</OOBE>"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "local", CategoryId = "accounts", OrderIndex = order++,
                Name = "Danh sách Tài khoản cục bộ (Local Accounts)", Description = "Thêm 1 hoặc nhiều tài khoản Local, hoặc để trống để hỏi khi cài.",
                Detail = "Nếu danh sách trống (hoặc tắt mục này), Windows sẽ hỏi tạo tài khoản trong OOBE. Nếu có tài khoản, bắt buộc phải có ít nhất 1 tài khoản thuộc nhóm Administrators và không được trùng với tên máy tính.",
                Pass = "oobeSystem", Type = "text", EditorMode = "list",
                ListFieldSchemas = new()
                {
                    new UnattendFieldDefinition { Key = "username", Label = "Tên đăng nhập (Username)", Hint = "Không dấu, tối đa 20 ký tự, không trùng tên máy", Type = "text", Value = "HyperLis", Placeholder = "HyperLis" },
                    new UnattendFieldDefinition { Key = "displayName", Label = "Tên hiển thị (Display Name)", Hint = "Tên hiển thị trên màn hình đăng nhập", Type = "text", Value = "HyperLis", Placeholder = "HyperLis" },
                    new UnattendFieldDefinition { Key = "password", Label = "Mật khẩu", Hint = "Để trống nếu không đặt mật khẩu", Type = "password", Value = "", Placeholder = "" },
                    new UnattendFieldDefinition { Key = "group", Label = "Nhóm quyền", Hint = "Phải có ít nhất 1 tài khoản Administrators", Type = "select", SelectOptions = new() { "Administrators", "Users" }, Value = "Administrators" }
                },
                ListItems = new()
                {
                    new Dictionary<string, string>
                    {
                        ["username"] = "HyperLis",
                        ["displayName"] = "HyperLis",
                        ["password"] = "",
                        ["group"] = "Administrators"
                    }
                },
                PreviewXml = "<UserAccounts>\n  <LocalAccounts>\n    <LocalAccount wcm:action=\"add\"><Name>HyperLis</Name><Group>Administrators</Group></LocalAccount>\n  </LocalAccounts>\n</UserAccounts>"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "autologon", CategoryId = "accounts", OrderIndex = order++,
                Name = "Tự động đăng nhập & Chính sách mật khẩu", Description = "Cấu hình AutoLogon, ẩn mật khẩu XML, thời hạn mật khẩu & khóa sai.",
                Detail = "Tự đăng nhập giúp vào thẳng Desktop sau lần cài đầu tiên. Có thể bật mã hóa/ẩn mật khẩu trong XML và tắt chính sách hết hạn mật khẩu 42 ngày.",
                Pass = "specialize / oobeSystem", Type = "select", Risk = "warn", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition
                    {
                        Key = "autoLogonMode", Label = "Chế độ tự động đăng nhập", Hint = "Chỉ áp dụng khi đã cấu hình tài khoản cục bộ hoặc dùng Administrator ẩn",
                        Type = "select",
                        SelectOptions = new() { "Tự đăng nhập tài khoản Admin đầu tiên", "Không tự động đăng nhập", "Bật Administrator ẩn và tự đăng nhập" },
                        Value = "Tự đăng nhập tài khoản Admin đầu tiên"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "builtinPassword", Label = "Mật khẩu tài khoản Administrator ẩn", Hint = "Để trống nếu không đặt mật khẩu",
                        Type = "password", Value = "",
                        VisibleWhenKey = "autoLogonMode", VisibleWhenValues = new() { "Bật Administrator ẩn và tự đăng nhập" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "obscurePasswords", Label = "Mã hóa/ẩn mật khẩu trong XML (ObscurePasswords)", Hint = "Tránh lưu mật khẩu dạng văn bản thuần (PlainText=false)",
                        Type = "toggle", BoolValue = false
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "unlimitedPwAge", Label = "Mật khẩu không bao giờ hết hạn", Hint = "Chạy net.exe accounts /maxpwage:UNLIMITED",
                        Type = "toggle", BoolValue = true
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "disableLockout", Label = "Không khóa tài khoản khi nhập sai mật khẩu", Hint = "Chạy net.exe accounts /lockoutthreshold:0",
                        Type = "toggle", BoolValue = false
                    }
                },
                PreviewXml = "<AutoLogon>\n  <Enabled>true</Enabled>\n  <Username>HyperLis</Username>\n</AutoLogon>"
            });

            // Appearance
            _features.Add(new UnattendFeatureItem {
                Id = "computer", CategoryId = "appearance", OrderIndex = order++,
                Name = "Tên máy tính, Chủ đề & Hình nền", Description = "Đặt tên máy tính, chế độ Sáng/Tối, màu nhấn và hình nền.",
                Detail = "Thiết lập ComputerName (không trùng với tên tài khoản cục bộ), kèm tùy chọn giao diện Dark/Light Mode và hình nền màu đơn sắc.",
                Pass = "specialize / oobeSystem", Type = "text", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition
                    {
                        Key = "nameMode", Label = "Chế độ đặt tên máy tính", Hint = "Tự nhập tên cố định, để Windows sinh ngẫu nhiên (*), hay hỏi khi cài",
                        Type = "select",
                        SelectOptions = new() { "Nhập tên tùy chỉnh", "Ngẫu nhiên theo Windows (*)", "Hỏi khi cài đặt" },
                        Value = "Nhập tên tùy chỉnh"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "customName", Label = "Tên máy tính (ComputerName)", Hint = "Tối đa 15 ký tự chữ/số/gạch ngang, không trùng username",
                        Type = "text", Value = "HYPERLIS-PC", Placeholder = "HYPERLIS-PC",
                        VisibleWhenKey = "nameMode", VisibleWhenValues = new() { "Nhập tên tùy chỉnh" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "themeMode", Label = "Chủ đề hệ thống & ứng dụng", Hint = "Áp dụng màu Sáng hoặc Tối cho Windows 10/11",
                        Type = "select",
                        SelectOptions = new() { "Mặc định Windows", "Chế độ Tối (Dark Mode)", "Chế độ Sáng (Light Mode)" },
                        Value = "Mặc định Windows"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "accentColor", Label = "Màu nhấn Accent (Hex)", Hint = "Ví dụ: #0078D4 (Xanh Windows), #0EA5E9",
                        Type = "text", Value = "#0078D4", Placeholder = "#0078D4",
                        VisibleWhenKey = "themeMode", VisibleWhenValues = new() { "Chế độ Tối (Dark Mode)", "Chế độ Sáng (Light Mode)" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "enableTransparency", Label = "Bật hiệu ứng trong suốt (Transparency)", Hint = "Áp dụng cho Start, Taskbar và cửa sổ Fluent",
                        Type = "toggle", BoolValue = true,
                        VisibleWhenKey = "themeMode", VisibleWhenValues = new() { "Chế độ Tối (Dark Mode)", "Chế độ Sáng (Light Mode)" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "accentOnStart", Label = "Tô màu nhấn lên Start Menu & Taskbar", Hint = "AccentColorOnStart",
                        Type = "toggle", BoolValue = false,
                        VisibleWhenKey = "themeMode", VisibleWhenValues = new() { "Chế độ Tối (Dark Mode)", "Chế độ Sáng (Light Mode)" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "accentOnBorders", Label = "Tô màu nhấn lên viền cửa sổ & tiêu đề", Hint = "AccentColorOnBorders",
                        Type = "toggle", BoolValue = false,
                        VisibleWhenKey = "themeMode", VisibleWhenValues = new() { "Chế độ Tối (Dark Mode)", "Chế độ Sáng (Light Mode)" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "wallpaperMode", Label = "Hình nền Desktop", Hint = "Dùng hình nền mặc định hoặc tô màu đơn sắc",
                        Type = "select",
                        SelectOptions = new() { "Hình nền mặc định Windows", "Màu nền đơn sắc (Solid Color)" },
                        Value = "Hình nền mặc định Windows"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "wallpaperColor", Label = "Mã màu nền đơn sắc (Hex)", Hint = "Ví dụ: #0F2333 hoặc #1E293B",
                        Type = "text", Value = "#0F2333", Placeholder = "#0F2333",
                        VisibleWhenKey = "wallpaperMode", VisibleWhenValues = new() { "Màu nền đơn sắc (Solid Color)" }
                    }
                },
                PreviewXml = "<ComputerName>HYPERLIS-PC</ComputerName>"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "taskbar", CategoryId = "appearance", OrderIndex = order++,
                Name = "Taskbar, Start Menu & Hiệu ứng", Description = "Vị trí Taskbar, ô tìm kiếm, Widgets, Start Pins và hiệu năng đồ họa.",
                Detail = "Tinh chỉnh bố cục Taskbar Windows 11, ẩn các thành phần dư thừa (Widgets, Task View), làm sạch Start Pins và chọn mức hiệu ứng Windows.",
                Pass = "specialize / UserOnce", Type = "select", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition
                    {
                        Key = "alignment", Label = "Vị trí biểu tượng Taskbar", Hint = "Căn giữa (mặc định Win 11) hoặc căn trái giống Win 10",
                        Type = "select",
                        SelectOptions = new() { "Windows mặc định", "Căn trái", "Căn giữa" },
                        Value = "Windows mặc định"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "searchBox", Label = "Hiển thị ô tìm kiếm (Search)", Hint = "Điều chỉnh nút Search trên Taskbar Windows 11",
                        Type = "select",
                        SelectOptions = new() { "Hộp tìm kiếm (Search Box)", "Chỉ hiện Icon tìm kiếm", "Nhãn tìm kiếm (Search Label)", "Ẩn hoàn toàn (Hide)" },
                        Value = "Hộp tìm kiếm (Search Box)"
                    },
                    new UnattendFieldDefinition { Key = "hideTaskView", Label = "Ẩn nút Task View", Hint = "Gọn thanh Taskbar hơn", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "disableWidgets", Label = "Tắt Widgets / Tin tức", Hint = "Tắt bảng tin thời tiết & quảng cáo Widgets", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "showAllTray", Label = "Hiện tất cả icon khay hệ thống", Hint = "Không ẩn icon góc phải vào mũi tên ^", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "showEndTask", Label = "Hiện nút End Task khi chuột phải Taskbar", Hint = "Tính năng tắt nhanh ứng dụng trên Win 11", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "cleanStartPins", Label = "Dọn sạch app ghim sẵn trong Start Menu", Hint = "Áp dụng EmptyStartPinsSettings", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "cleanTaskbarIcons", Label = "Làm trống icon ghim mặc định trên Taskbar", Hint = "Áp dụng EmptyTaskbarIcons", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition
                    {
                        Key = "startFolders", Label = "Thư mục ghim cạnh nút nguồn Start Menu", Hint = "VisiblePlaces trên Start Menu Windows 11",
                        Type = "select",
                        SelectOptions = new() { "Mặc định Windows", "Settings & File Explorer", "Đầy đủ (Settings, Explorer, Downloads, Documents)" },
                        Value = "Mặc định Windows"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "effects", Label = "Hiệu ứng hình ảnh (Visual Effects)", Hint = "Cân bằng giữa độ mượt giao diện và hiệu năng",
                        Type = "select",
                        SelectOptions = new() { "Mặc định Windows", "Ưu tiên hiệu năng (Best Performance)", "Ưu tiên đẹp mắt (Best Appearance)" },
                        Value = "Mặc định Windows"
                    }
                },
                PreviewXml = "<!-- Tinh chỉnh Taskbar, Start Pins và Visual Effects -->"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "extensions", CategoryId = "appearance", OrderIndex = order++,
                Name = "File Explorer, Chuột & Icon Desktop", Description = "Hiện đuôi file, file ẩn, menu chuột phải Win 10 và icon ngoài Desktop.",
                Detail = "Cấu hình trải nghiệm Explorer quen thuộc (menu chuột phải cổ điển, mở thẳng This PC, hiện .exe/.txt) và bật các icon cần thiết trên Desktop.",
                Pass = "specialize / UserOnce", Type = "toggle", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition { Key = "showExt", Label = "Hiển thị phần mở rộng tệp (.exe, .txt, .zip)", Hint = "HideFileExt = 0", Type = "toggle", BoolValue = true },
                    new UnattendFieldDefinition { Key = "showHidden", Label = "Hiển thị tệp và thư mục ẩn", Hint = "Bật hiện Hidden files (vẫn ẩn file hệ thống được bảo vệ)", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "classicMenu", Label = "Menu chuột phải kiểu Windows 10 (Classic)", Hint = "Không cần bấm 'Show more options'", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "launchThisPc", Label = "Mở File Explorer thẳng vào This PC", Hint = "Thay vì mở vào Home/Quick Access", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "disablePointerPrecision", Label = "Tắt gia tốc chuột (Enhance Pointer Precision)", Hint = "Giúp di chuột chính xác 1:1 khi làm việc/chơi game", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "iconThisPc", Label = "Hiện biểu tượng This PC trên Desktop", Hint = "DesktopIcons: ThisPC", Type = "toggle", BoolValue = true },
                    new UnattendFieldDefinition { Key = "iconRecycleBin", Label = "Hiện biểu tượng Recycle Bin trên Desktop", Hint = "DesktopIcons: RecycleBin", Type = "toggle", BoolValue = true },
                    new UnattendFieldDefinition { Key = "iconUserFiles", Label = "Hiện thư mục User Files trên Desktop", Hint = "DesktopIcons: UserFiles", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "iconControlPanel", Label = "Hiện Control Panel trên Desktop", Hint = "DesktopIcons: ControlPanel", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "iconNetwork", Label = "Hiện Network trên Desktop", Hint = "DesktopIcons: Network", Type = "toggle", BoolValue = false }
                },
                PreviewXml = "<!-- Explorer, Classic Context Menu & Desktop Icons -->"
            });

            // Security
            _features.Add(new UnattendFeatureItem {
                Id = "bypass", CategoryId = "security", OrderIndex = order++,
                Name = "Bypass TPM, BitLocker & Phần cứng", Description = "Bỏ qua TPM/SecureBoot, chặn tự mã hóa BitLocker, Core Isolation.",
                Detail = "Phù hợp cho máy không đạt chuẩn TPM 2.0 hoặc người dùng muốn tránh việc Windows tự bật Device Encryption (BitLocker) ngoài ý muốn.",
                Pass = "windowsPE / specialize", Type = "toggle", Risk = "warn", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition { Key = "bypassTpm", Label = "Bỏ qua kiểm tra TPM 2.0 / Secure Boot / RAM", Hint = "Thêm khóa LabConfig trong Windows PE", Type = "toggle", BoolValue = true },
                    new UnattendFieldDefinition { Key = "preventBitLocker", Label = "Ngăn tự động mã hóa ổ đĩa (PreventDeviceEncryption)", Hint = "Tránh khóa dữ liệu BitLocker tự động sau cài Windows", Type = "toggle", BoolValue = true },
                    new UnattendFieldDefinition { Key = "disableCoreIsolation", Label = "Tắt Memory Integrity / Core Isolation (VBS)", Hint = "Giảm tải CPU trên máy cấu hình yếu hoặc chạy giả lập", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "disableStickyKeys", Label = "Tắt phím tắt Sticky Keys (nhấn Shift 5 lần)", Hint = "DisabledStickyKeysSettings", Type = "toggle", BoolValue = false }
                },
                PreviewXml = "reg.exe add \"HKLM\\SYSTEM\\Setup\\LabConfig\" /v BypassTPMCheck /t REG_DWORD /d 1 /f"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "privacy", CategoryId = "security", OrderIndex = order++,
                Name = "Quyền riêng tư, UAC & Quyền hệ thống", Description = "Telemetry, Bing Search, UAC, SmartScreen, PowerShell & RDP.",
                Detail = "Tinh chỉnh quyền riêng tư và quyền quản trị nâng cao. Cảnh báo: tắt UAC và SmartScreen làm giảm lớp bảo vệ mặc định của Windows.",
                Pass = "specialize / oobeSystem", Type = "select", Risk = "warn", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition
                    {
                        Key = "telemetry", Label = "Chế độ thu thập dữ liệu chẩn đoán", Hint = "Kiểm soát ExpressSettings / Telemetry",
                        Type = "select",
                        SelectOptions = new() { "Hạn chế chẩn đoán tùy chọn [Security]", "Windows mặc định" },
                        Value = "Hạn chế chẩn đoán tùy chọn [Security]"
                    },
                    new UnattendFieldDefinition { Key = "disableBing", Label = "Tắt kết quả tìm kiếm Bing trong Start Menu", Hint = "DisableBingResults", Type = "toggle", BoolValue = true },
                    new UnattendFieldDefinition { Key = "disableUac", Label = "Tắt cảnh báo UAC (User Account Control)", Hint = "Không hỏi hộp thoại xác nhận Admin", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "disableSmartScreen", Label = "Tắt Windows Defender SmartScreen", Hint = "Không chặn cảnh báo file tải về không rõ nguồn", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "allowPsScripts", Label = "Cho phép chạy PowerShell scripts (RemoteSigned)", Hint = "AllowPowerShellScripts", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "enableLongPaths", Label = "Hỗ trợ đường dẫn dài > 260 ký tự (Long Paths)", Hint = "LongPathsEnabled = 1", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "enableRdp", Label = "Bật Remote Desktop (RDP)", Hint = "Cho phép điều khiển máy từ xa qua RDP", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "disableWpbt", Label = "Chặn firmware OEM tự cài phần mềm (DisableWPBT)", Hint = "Ngăn Windows thực thi WPBT binary từ BIOS/UEFI", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "disableLastAccess", Label = "Tắt ghi mốc thời gian truy cập tệp (DisableLastAccess)", Hint = "Giảm ghi không cần thiết trên SSD", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "enableProcessAudit", Label = "Ghi nhật ký dòng lệnh tiến trình (Process Audit)", Hint = "EnabledProcessAuditSettings (IncludeCommandLine)", Type = "toggle", BoolValue = false }
                },
                PreviewXml = "<!-- Privacy, UAC, SmartScreen & System Policies -->"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "updates", CategoryId = "security", OrderIndex = order++,
                Name = "Windows Update & Tối ưu nguồn/đĩa", Description = "Kiểm soát Windows Update, Fast Startup, System Restore, Windows.old.",
                Detail = "Tùy biến hành vi cập nhật hệ thống, tắt Fast Startup để đảm bảo tắt máy sạch hoàn toàn hoặc tự dọn Windows.old.",
                Pass = "specialize / script", Type = "select", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition { Key = "disableUpdates", Label = "Tạm tắt / chặn Windows Update tự động", Hint = "DisableWindowsUpdate (chỉ dùng khi cần kiểm soát bản cập nhật)", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "preventAutoReboot", Label = "Ngăn tự khởi động lại khi đang đăng nhập", Hint = "PreventAutomaticReboot (NoAutoRebootWithLoggedOnUsers)", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "disableFastStartup", Label = "Tắt Fast Startup (Khởi động nhanh)", Hint = "Giúp Shutdown tắt hẳn phần cứng & tránh lỗi dual-boot", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "disableSystemRestore", Label = "Tắt System Restore", Hint = "Không tự tạo điểm khôi phục tốn dung lượng SSD", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "deleteWindowsOld", Label = "Tự động xóa thư mục Windows.old", Hint = "Giải phóng dung lượng sau khi cài đè Windows", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "turnOffSounds", Label = "Tắt âm thanh hệ thống Windows", Hint = "TurnOffSystemSounds", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "disableAutoRestartSignOn", Label = "Không tự đăng nhập lại sau khi khởi động lại", Hint = "DisableAutomaticRestartSignOn", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "enableNumLock", Label = "Bật sẵn phím NumLock khi vào Windows", Hint = "ConfigureLockKeySettings (NumLock On)", Type = "toggle", BoolValue = false }
                },
                PreviewXml = "<!-- Windows Update & System Optimization Settings -->"
            });

            // Network
            _features.Add(new UnattendFeatureItem {
                Id = "wifi", CategoryId = "network", OrderIndex = order++,
                Name = "Kết nối Wi-Fi tự động (WLAN Profile)", Description = "Chọn hỏi khi cài, bỏ qua Wi-Fi, hoặc nạp sẵn SSID & mật khẩu.",
                Detail = "Khi chọn \"Nạp sẵn cấu hình Wi-Fi\", hệ thống sẽ nhúng WLANProfile.xml vào autounattend.xml để tự kết nối mạng ngay khi cài đặt.",
                Pass = "specialize / oobeSystem", Type = "select", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition
                    {
                        Key = "mode", Label = "Chế độ thiết lập Wi-Fi", Hint = "Interactive (hỏi), Skip (bỏ qua) hoặc Nạp sẵn SSID",
                        Type = "select",
                        SelectOptions = new() { "Hỏi khi cài đặt (Interactive)", "Bỏ qua bước thiết lập Wi-Fi (Skip)", "Nạp sẵn cấu hình Wi-Fi (Auto Connect)" },
                        Value = "Hỏi khi cài đặt (Interactive)"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "ssid", Label = "Tên mạng Wi-Fi (SSID)", Hint = "Phân biệt chữ hoa/thường",
                        Type = "text", Value = "HyperLis-WiFi", Placeholder = "Tên Wi-Fi...",
                        VisibleWhenKey = "mode", VisibleWhenValues = new() { "Nạp sẵn cấu hình Wi-Fi (Auto Connect)" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "auth", Label = "Chuẩn bảo mật Wi-Fi", Hint = "Phổ biến nhất là WPA2-Personal",
                        Type = "select",
                        SelectOptions = new() { "WPA2-Personal", "WPA3-Personal", "Open" },
                        Value = "WPA2-Personal",
                        VisibleWhenKey = "mode", VisibleWhenValues = new() { "Nạp sẵn cấu hình Wi-Fi (Auto Connect)" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "password", Label = "Mật khẩu Wi-Fi", Hint = "Để trống nếu chọn Open",
                        Type = "password", Value = "",
                        VisibleWhenKey = "mode", VisibleWhenValues = new() { "Nạp sẵn cấu hình Wi-Fi (Auto Connect)" }
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "hidden", Label = "Mạng ẩn (Hidden / Non-Broadcast SSID)", Hint = "Bật nếu Wi-Fi ẩn tên SSID",
                        Type = "toggle", BoolValue = false,
                        VisibleWhenKey = "mode", VisibleWhenValues = new() { "Nạp sẵn cấu hình Wi-Fi (Auto Connect)" }
                    }
                },
                PreviewXml = "<!-- WLAN Profile Configuration -->"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "domain", CategoryId = "network", OrderIndex = order++,
                Name = "Tham gia Workgroup (UnattendedJoin)", Description = "Cấu hình tên Workgroup trong Microsoft-Windows-UnattendedJoin.",
                Detail = "Tự động gán tên Workgroup cho máy (tối đa 15 ký tự NetBIOS, mặc định Windows là WORKGROUP).",
                Pass = "specialize", Type = "text", Risk = "",
                CurrentValue = "WORKGROUP", DefaultValue = "WORKGROUP",
                PreviewXml = "<component name=\"Microsoft-Windows-UnattendedJoin\" ...>\n  <Identification>\n    <JoinWorkgroup>WORKGROUP</JoinWorkgroup>\n  </Identification>\n</component>"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "netother", CategoryId = "network", OrderIndex = order++,
                Name = "Bỏ qua yêu cầu mạng trong OOBE (BypassNRO)", Description = "Không bắt buộc kết nối Internet hay tạo tài khoản Microsoft.",
                Detail = "Bỏ qua màn hình bắt buộc kết nối mạng (BypassNRO) khi cài Windows 11.",
                Pass = "oobeSystem / specialize", Type = "toggle",
                BoolValue = true,
                PreviewXml = "reg.exe add \"HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\OOBE\" /v BypassNRO /t REG_DWORD /d 1 /f"
            });

            // Apps
            var recommendedBloatwareIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "RemoveClipchamp", "RemoveCopilot", "RemoveCortana", "RemoveBingNews",
                "RemoveBingWeather", "RemoveBingSearch", "RemoveSolitaire", "RemoveXboxApps",
                "RemoveFeedbackHub", "RemoveGetHelp", "RemoveTips", "RemoveTeams",
                "RemoveQuickAssist", "RemoveDevHome", "RemoveRecall", "RemovePeople",
                "RemoveNews", "RemoveWeather", "RemoveSkype", "RemoveMixedReality",
                "Remove3DViewer", "RemoveMaps", "RemoveZuneVideo", "RemoveFamily"
            };
            var bloatwareChecklist = gen.Bloatwares.Values
                .Where(b => !string.Equals(b.Id, "RemoveOneDrive", StringComparison.OrdinalIgnoreCase)
                         && !string.Equals(b.Id, "RemoveOffice365", StringComparison.OrdinalIgnoreCase))
                .OrderBy(b => b.DisplayName)
                .Select(b =>
                {
                    bool isRec = recommendedBloatwareIds.Contains(b.Id);
                    return new UnattendChecklistOption
                    {
                        Id = b.Id,
                        Label = b.DisplayName,
                        Description = $"ID: {b.Id}",
                        IsRecommended = isRec,
                        IsChecked = isRec
                    };
                })
                .ToList();

            _features.Add(new UnattendFeatureItem {
                Id = "removeapps", CategoryId = "apps", OrderIndex = order++,
                Name = "Gỡ Bloatware UWP mặc định", Description = $"Chọn chi tiết trong {bloatwareChecklist.Count} ứng dụng dựng sẵn cần gỡ bỏ.",
                Detail = "Chọn các ứng dụng UWP không cần sử dụng. Người mới có thể nhấn \"Chọn gợi ý\" để gỡ các ứng dụng rườm rà mà vẫn giữ Store, Calculator, Photos.",
                Pass = "specialize / FirstLogon", Type = "select", Risk = "warn", EditorMode = "checklist",
                ChecklistOptions = bloatwareChecklist,
                PreviewXml = "<!-- Gỡ danh sách ứng dụng UWP / Capabilities đã chọn -->"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "onedrive", CategoryId = "apps", OrderIndex = order++,
                Name = "OneDrive & Quảng cáo hệ thống", Description = "Gỡ OneDrive tích hợp, tắt gợi ý cài app và ứng dụng OEM.",
                Detail = "Ngăn Windows tự cài các ứng dụng quảng cáo (Candy Crush, TikTok...) trong Start Menu và gỡ OneDrive nếu không sử dụng.",
                Pass = "specialize / FirstLogon", Type = "toggle", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition { Key = "removeOneDrive", Label = "Gỡ bỏ OneDrive tích hợp khỏi Windows", Hint = "Gỡ gói cài đặt OneDrive tự động", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "disableAppSuggestions", Label = "Tắt gợi ý cài app & quảng cáo Start/Settings", Hint = "DisableAppSuggestions", Type = "toggle", BoolValue = true },
                    new UnattendFieldDefinition { Key = "preventDeviceApps", Label = "Ngăn tự động cài ứng dụng nhà sản xuất thiết bị", Hint = "PreventDeviceApps", Type = "toggle", BoolValue = false }
                },
                PreviewXml = "<!-- OneDrive & App Suggestions Settings -->"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "office", CategoryId = "apps", OrderIndex = order++,
                Name = "Microsoft Edge & Office Hub", Description = "Tùy chỉnh trang chào mừng Edge, gỡ Edge/shortcut và Office Hub.",
                Detail = "Kiểm soát hành vi khởi chạy nền của Microsoft Edge, ẩn First Run Experience và loại bỏ shortcut dùng thử Office 365.",
                Pass = "specialize / UserOnce", Type = "toggle", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition { Key = "removeOfficeHub", Label = "Gỡ bỏ gói/shortcut quảng cáo Office 365 Hub", Hint = "RemoveOffice365", Type = "toggle", BoolValue = true },
                    new UnattendFieldDefinition { Key = "hideEdgeFre", Label = "Tắt màn hình chào mừng lần đầu của Edge", Hint = "HideEdgeFre", Type = "toggle", BoolValue = true },
                    new UnattendFieldDefinition { Key = "disableEdgeBoost", Label = "Tắt Edge Startup Boost chạy nền", Hint = "DisableEdgeStartupBoost", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "makeEdgeUninstallable", Label = "Cho phép gỡ cài đặt Microsoft Edge", Hint = "MakeEdgeUninstallable", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "deleteEdgeShortcut", Label = "Xóa biểu tượng Microsoft Edge trên Desktop", Hint = "DeleteEdgeDesktopIcon", Type = "toggle", BoolValue = false }
                },
                PreviewXml = "<!-- Microsoft Edge & Office Hub Settings -->"
            });

            // Scripts
            _features.Add(new UnattendFeatureItem {
                Id = "firstlogon", CategoryId = "scripts", OrderIndex = order++,
                Name = "Danh sách Scripts đa giai đoạn", Description = "Thêm lệnh CMD, PowerShell, Registry (.reg) hoặc VBS theo từng phase.",
                Detail = "Hỗ trợ đầy đủ 4 giai đoạn: System (trước logon), DefaultUser (Registry user mặc định), UserOnce (1 lần mỗi user), FirstLogon (sau đăng nhập lần đầu).",
                Pass = "System / DefaultUser / UserOnce / FirstLogon", Type = "textarea", Risk = "warn", EditorMode = "list",
                ListFieldSchemas = new()
                {
                    new UnattendFieldDefinition
                    {
                        Key = "phase", Label = "Giai đoạn chạy (Phase)", Hint = "Thời điểm thực thi script trong quá trình cài đặt",
                        Type = "select",
                        SelectOptions = new() { "FirstLogon (Sau đăng nhập lần đầu)", "System (Quyền SYSTEM trước logon)", "DefaultUser (Registry cho User mặc định)", "UserOnce (Chạy 1 lần mỗi User)" },
                        Value = "FirstLogon (Sau đăng nhập lần đầu)"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "type", Label = "Loại script", Hint = "Lưu ý: DefaultUser không hỗ trợ VBScript",
                        Type = "select",
                        SelectOptions = new() { "Cmd (.cmd)", "PowerShell (.ps1)", "Registry (.reg)", "VBScript (.vbs)" },
                        Value = "Cmd (.cmd)"
                    },
                    new UnattendFieldDefinition
                    {
                        Key = "content", Label = "Nội dung lệnh", Hint = "Nhập lệnh thực thi hoặc nội dung file .reg/.ps1",
                        Type = "textarea",
                        Value = "powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61"
                    }
                },
                ListItems = new()
                {
                    new Dictionary<string, string>
                    {
                        ["phase"] = "FirstLogon (Sau đăng nhập lần đầu)",
                        ["type"] = "Cmd (.cmd)",
                        ["content"] = "powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61"
                    }
                },
                PreviewXml = "<FirstLogonCommands>\n  <SynchronousCommand wcm:action=\"add\">\n    <Order>1</Order>\n    <CommandLine>powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61</CommandLine>\n  </SynchronousCommand>\n</FirstLogonCommands>"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "runsync", CategoryId = "scripts", OrderIndex = order++,
                Name = "Tùy chọn thực thi Script & Máy ảo (VM)", Description = "Ẩn cửa sổ PowerShell, Restart Explorer và cài Guest Tools máy ảo.",
                Detail = "Giúp chạy script PowerShell ngầm không chớp cửa sổ console, hoặc tự cài driver cho VMware / VirtualBox / QEMU-KVM / Parallels khi test file ISO.",
                Pass = "specialize / oobeSystem", Type = "toggle", EditorMode = "multi",
                SubFields = new()
                {
                    new UnattendFieldDefinition { Key = "hidePsWindows", Label = "Ẩn cửa sổ PowerShell khi chạy script nền", Hint = "HidePowerShellWindows", Type = "toggle", BoolValue = true },
                    new UnattendFieldDefinition { Key = "restartExplorer", Label = "Khởi động lại Explorer sau khi chạy script", Hint = "ScriptSettings.RestartExplorer", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "vmware", Label = "Tự cài VMware Tools", Hint = "VMwareTools", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "vbox", Label = "Tự cài VirtualBox Guest Additions", Hint = "VBoxGuestAdditions", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "virtio", Label = "Tự cài VirtIO Guest Tools (QEMU/KVM)", Hint = "VirtIoGuestTools", Type = "toggle", BoolValue = false },
                    new UnattendFieldDefinition { Key = "parallels", Label = "Tự cài Parallels Tools", Hint = "ParallelsTools", Type = "toggle", BoolValue = false }
                },
                PreviewXml = "<!-- HidePowerShellWindows & VM Guest Tools -->"
            });
            _features.Add(new UnattendFeatureItem {
                Id = "extensionsxml", CategoryId = "scripts", OrderIndex = order++,
                Name = "PowerShell Script bổ sung nhanh", Description = "Dán nhanh 1 khối lệnh PowerShell chạy ở FirstLogon.",
                Detail = "Tiện lợi khi bạn muốn dán nhanh vài dòng PowerShell mà không cần thêm mục mới trong danh sách script.",
                Pass = "oobeSystem (FirstLogon)", Type = "textarea", Risk = "warn",
                CurrentValue = "", DefaultValue = "",
                PreviewXml = "<!-- Custom PowerShell Block -->"
            });
        }

        private void SetView(string mode)
        {
            _viewMode = mode;
            if (_viewMode == "overview")
            {
                ViewOverview.Visibility = Visibility.Visible;
                ViewWorkspace.Visibility = Visibility.Collapsed;
                BtnOverviewTop.IsEnabled = false;
                BtnFooterActionLeft.Visibility = Visibility.Collapsed;
                BtnFooterActionRight.Visibility = Visibility.Visible;
                TxtFooterActionRight.Text = UnattendStudioLocalization.T("OpenWorkspace");
            }
            else
            {
                ViewWorkspace.Visibility = Visibility.Visible;
                ViewOverview.Visibility = Visibility.Collapsed;
                BtnOverviewTop.IsEnabled = true;
                BtnFooterActionLeft.Visibility = Visibility.Visible;
                BtnFooterActionRight.Visibility = Visibility.Collapsed;
                TxtFooterActionLeft.Text = UnattendStudioLocalization.T("BackToCategories");
                IconFooterActionLeft.Data = (GeometryGroup)FindResource("LucideArrowLeft");

                RenderWorkspace();
            }
            UpdateUiState();
        }

        private void CategoryCheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox cb && cb.Tag is string catId)
            {
                var cat = _categories.FirstOrDefault(c => c.Id == catId);
                if (cat != null)
                {
                    cat.IsSelected = cb.IsChecked == true;
                    if (cat.IsSelected)
                    {
                        // Kích hoạt tất cả tính năng con của nhóm này
                        foreach (var feat in _features.Where(f => f.CategoryId == catId))
                        {
                            feat.IsEnabled = true;
                        }
                    }
                    _activePresetId = null;
                    UpdatePresetButtonVisuals(null);
                    if (TxtActivePresetStatus != null)
                    {
                        TxtActivePresetStatus.Text = GetPresetStatusText(null);
                    }
                    UpdateUiState();
                    if (_viewMode == "workspace")
                    {
                        RenderWorkspace();
                    }
                }
            }
        }

        private void ApplyPreset_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement el || el.Tag is not string presetId) return;

            ResetPresetSelections();

            switch (presetId)
            {
                case "clean_win11":
                    EnablePresetCategory("language");
                    EnablePresetCategory("accounts", disabledIds: new[] { "autologon" });
                    EnablePresetCategory("appearance");
                    EnablePresetCategory("security", disabledIds: new[] { "bypass" });
                    EnablePresetCategory("apps");
                    SetSubFeatureState("oobe", "expressMode", value: "Tắt toàn bộ theo dõi/quảng cáo (Khuyên dùng)");
                    SetSubFeatureState("oobe", "hideOnline", boolVal: true);
                    SetSubFeatureState("computer", "nameMode", value: "Nhập tên tùy chỉnh");
                    SetSubFeatureState("computer", "customName", value: "HYPERLIS-PC");
                    SetSubFeatureState("taskbar", "alignment", value: "Windows mặc định");
                    SetSubFeatureState("extensions", "showExt", boolVal: true);
                    SetSubFeatureState("privacy", "telemetry", value: "Hạn chế chẩn đoán tùy chọn [Security]");
                    SetSubFeatureState("privacy", "disableBing", boolVal: true);
                    ApplyRecommendedChecklist("removeapps");
                    break;

                case "bypass_old_pc":
                    EnablePresetCategory("language");
                    EnablePresetCategory("accounts");
                    EnablePresetCategory("appearance");
                    EnablePresetCategory("security");
                    EnablePresetCategory("network", disabledIds: new[] { "wifi", "domain" });
                    EnablePresetCategory("apps");
                    SetSubFeatureState("oobe", "hideOnline", boolVal: true);
                    SetSubFeatureState("autologon", "autoLogonMode", value: "Tự đăng nhập tài khoản Admin đầu tiên");
                    SetSubFeatureState("bypass", "bypassTpm", boolVal: true);
                    SetSubFeatureState("bypass", "preventBitLocker", boolVal: true);
                    SetSubFeatureState("taskbar", "disableWidgets", boolVal: true);
                    SetSubFeatureState("taskbar", "effects", value: "Ưu tiên hiệu năng (Best Performance)");
                    SetFeatureState("netother", boolVal: true);
                    SetSubFeatureState("privacy", "telemetry", value: "Hạn chế chẩn đoán tùy chọn [Security]");
                    ApplyRecommendedChecklist("removeapps");
                    break;

                case "office_ready":
                    EnablePresetCategory("language");
                    EnablePresetCategory("accounts");
                    EnablePresetCategory("appearance");
                    EnablePresetCategory("network", disabledIds: new[] { "domain" });
                    EnablePresetCategory("apps", disabledIds: new[] { "onedrive" });
                    SetSubFeatureState("computer", "nameMode", value: "Ngẫu nhiên theo Windows (*)");
                    SetSubFeatureState("autologon", "autoLogonMode", value: "Tự đăng nhập tài khoản Admin đầu tiên");
                    SetSubFeatureState("autologon", "unlimitedPwAge", boolVal: true);
                    SetSubFeatureState("extensions", "showExt", boolVal: true);
                    SetSubFeatureState("extensions", "classicMenu", boolVal: true);
                    SetSubFeatureState("updates", "disableUpdates", boolVal: false);
                    break;

                default:
                    presetId = "none";
                    break;
            }

            _activePresetId = presetId;
            if (TxtActivePresetStatus != null)
            {
                TxtActivePresetStatus.Text = GetPresetStatusText(presetId);
            }

            UpdatePresetButtonVisuals(presetId);
            UpdateUiState();
            if (_viewMode == "workspace")
            {
                RenderWorkspace();
            }
        }

        private string GetPresetStatusText(string? presetId) => presetId switch
        {
            "clean_win11" => UnattendStudioLocalization.Pick(
                "Đã áp dụng preset \"Windows 11 sạch chuẩn\" — nhấn Mở Workspace để tinh chỉnh chi tiết.",
                "Applied \"Clean Windows 11\" preset — click Open Workspace to customize details."),
            "bypass_old_pc" => UnattendStudioLocalization.Pick(
                "Đã áp dụng preset \"Máy yếu / Không TPM\" — đã bật Bypass TPM, tối ưu hiệu năng & bỏ qua mạng OOBE.",
                "Applied \"Low-end PC / Bypass TPM\" preset — enabled TPM bypass, performance tweaks & offline OOBE."),
            "office_ready" => UnattendStudioLocalization.Pick(
                "Đã áp dụng preset \"Văn phòng / Triển khai nhanh\" — phù hợp cài nhanh nhiều máy.",
                "Applied \"Office / Quick Deploy\" preset — ideal for fast multi-PC deployments."),
            "none" => UnattendStudioLocalization.Pick(
                "Đã chọn \"Không chọn\" — toàn bộ nhóm đã được bỏ chọn để bạn tự cấu hình thủ công.",
                "Selected \"None\" — all categories deselected for manual configuration."),
            _ => UnattendStudioLocalization.T("PresetDefaultStatus")
        };

        private void UpdatePresetButtonVisuals(string? activePresetId)
        {
            var activeStyle = (Style)FindResource("StudioLightBlueBtnStyle");
            var outlineStyle = (Style)FindResource("StudioOutlineBtnStyle");
            var activeStroke = new SolidColorBrush(Color.FromRgb(7, 106, 208));   // #076AD0
            var normalStroke = new SolidColorBrush(Color.FromRgb(61, 89, 115));   // #3D5973

            var items = new (Button? Btn, System.Windows.Shapes.Path? Icon, string Id)[]
            {
                (BtnPresetNone, IconPresetNone, "none"),
                (BtnPresetCleanWin11, IconPresetCleanWin11, "clean_win11"),
                (BtnPresetBypassOldPc, IconPresetBypassOldPc, "bypass_old_pc"),
                (BtnPresetOffice, IconPresetOffice, "office_ready")
            };

            foreach (var (btn, icon, id) in items)
            {
                bool isActive = string.Equals(activePresetId, id, StringComparison.OrdinalIgnoreCase);
                if (btn != null) btn.Style = isActive ? activeStyle : outlineStyle;
                if (icon != null) icon.Stroke = isActive ? activeStroke : normalStroke;
            }
        }

        private void ResetPresetSelections()
        {
            foreach (var cat in _categories)
            {
                cat.IsSelected = false;
            }

            foreach (var feat in _features)
            {
                feat.IsEnabled = false;
                if (!string.IsNullOrEmpty(feat.DefaultValue))
                {
                    feat.CurrentValue = feat.DefaultValue;
                }
            }
        }

        private void EnablePresetCategory(string catId, string[]? disabledIds = null)
        {
            var cat = _categories.FirstOrDefault(c => c.Id == catId);
            if (cat == null) return;

            cat.IsSelected = true;
            foreach (var feat in _features.Where(f => f.CategoryId == catId))
            {
                bool skip = disabledIds != null && disabledIds.Contains(feat.Id, StringComparer.OrdinalIgnoreCase);
                feat.IsEnabled = !skip;
            }
        }

        private void SetFeatureState(string featureId, string? value = null, bool? boolVal = null)
        {
            var feat = _features.FirstOrDefault(f => f.Id == featureId);
            if (feat == null) return;

            if (value != null) feat.CurrentValue = value;
            if (boolVal.HasValue) feat.BoolValue = boolVal.Value;
        }

        private void SetSubFeatureState(string featureId, string subKey, string? value = null, bool? boolVal = null)
        {
            var feat = _features.FirstOrDefault(f => f.Id == featureId);
            if (feat == null) return;

            if (value != null) feat.SetSubValue(subKey, value);
            if (boolVal.HasValue) feat.SetSubBool(subKey, boolVal.Value);
        }

        private void ApplyRecommendedChecklist(string featureId)
        {
            var feat = _features.FirstOrDefault(f => f.Id == featureId);
            if (feat == null) return;

            foreach (var opt in feat.ChecklistOptions)
            {
                opt.IsChecked = opt.IsRecommended;
            }
        }

        private void UpdateUiState()
        {
            if (!_isInitialized) return;

            int selectedGroups = _categories.Count(c => c.IsSelected);
            int activeFeatures = _features.Count(f => _categories.Any(c => c.Id == f.CategoryId && c.IsSelected) && f.IsEnabled);
            int totalFeatures = _features.Count;

            // 1. Cập nhật từng Card nhóm trên Overview
            UpdateCategoryCardVisual("language", CatCardLanguage, ChkCat_language, TxtCatCount_language);
            UpdateCategoryCardVisual("setup", CatCardSetup, ChkCat_setup, TxtCatCount_setup);
            UpdateCategoryCardVisual("accounts", CatCardAccounts, ChkCat_accounts, TxtCatCount_accounts);
            UpdateCategoryCardVisual("appearance", CatCardAppearance, ChkCat_appearance, TxtCatCount_appearance);
            UpdateCategoryCardVisual("security", CatCardSecurity, ChkCat_security, TxtCatCount_security);
            UpdateCategoryCardVisual("network", CatCardNetwork, ChkCat_network, TxtCatCount_network);
            UpdateCategoryCardVisual("apps", CatCardApps, ChkCat_apps, TxtCatCount_apps);
            UpdateCategoryCardVisual("scripts", CatCardScripts, ChkCat_scripts, TxtCatCount_scripts);

            // 2. Cập nhật Header đếm & Thanh tóm tắt ở Footer
            TxtCategoryCountHeader.Text = UnattendStudioLocalization.Pick(
                $"{selectedGroups} / {_categories.Count} nhóm đã bật · {totalFeatures} tính năng trong thư viện",
                $"{selectedGroups} / {_categories.Count} groups enabled · {totalFeatures} features available");
            TxtSummaryGroupCount.Text = selectedGroups.ToString();
            TxtSummaryTitle.Text = UnattendStudioLocalization.Pick(
                $"{selectedGroups} nhóm đã chọn · {activeFeatures} tính năng đang bật",
                $"{selectedGroups} groups selected · {activeFeatures} features enabled");
            BtnFooterActionRight.IsEnabled = selectedGroups > 0;

            // 3. Cập nhật Workspace Subline
            string importNoteSub = !string.IsNullOrEmpty(_importedFileName)
                ? UnattendStudioLocalization.Pick($" · Đã nhận diện từ {_importedFileName}", $" · Imported from {_importedFileName}")
                : "";
            TxtWorkspaceSubline.Text = UnattendStudioLocalization.Pick(
                $"{selectedGroups} nhóm chủ đề · {activeFeatures} / {totalFeatures} tính năng đang bật{importNoteSub}",
                $"{selectedGroups} categories · {activeFeatures} / {totalFeatures} features enabled{importNoteSub}");

            // 4. Cập nhật Footer Status
            string importSuffix = !string.IsNullOrEmpty(_importedFileName)
                ? UnattendStudioLocalization.T("FooterImportedSuffix")
                : ".";
            if (selectedGroups == 0)
            {
                TxtFooterStatus.Text = UnattendStudioLocalization.T("FooterEmpty");
            }
            else if (_viewMode == "overview")
            {
                TxtFooterStatus.Text = UnattendStudioLocalization.T("FooterOverviewActive") + importSuffix;
            }
            else
            {
                TxtFooterStatus.Text = UnattendStudioLocalization.Pick(
                    $"Đang cấu hình {selectedGroups}/{_categories.Count} nhóm chủ đề",
                    $"Configuring {selectedGroups}/{_categories.Count} categories") + importSuffix;
            }
        }

        private void UpdateCategoryCardVisual(string catId, Border cardBorder, CheckBox chk, TextBlock txtCount)
        {
            var cat = _categories.FirstOrDefault(c => c.Id == catId);
            if (cat == null) return;

            chk.IsChecked = cat.IsSelected;
            int activeInCat = _features.Count(f => f.CategoryId == catId && f.IsEnabled);
            int totalInCat = _features.Count(f => f.CategoryId == catId);

            if (cat.IsSelected)
            {
                cardBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(151, 200, 238)); // #97C8EE
                cardBorder.Background = new SolidColorBrush(Color.FromRgb(252, 254, 255)); // #FCFEFF
                txtCount.Text = UnattendStudioLocalization.Pick(
                    $"{activeInCat} / {totalInCat} tính năng đang bật",
                    $"{activeInCat} / {totalInCat} features enabled");
                txtCount.Foreground = new SolidColorBrush(Color.FromRgb(54, 123, 187)); // Blue
            }
            else
            {
                cardBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(224, 234, 242)); // #E0EAF2
                cardBorder.Background = Brushes.White;
                txtCount.Text = UnattendStudioLocalization.T("CatNotAdded");
                txtCount.Foreground = new SolidColorBrush(Color.FromRgb(153, 166, 182)); // Muted
            }
        }

        private void RenderWorkspace()
        {
            ContainerActiveGroups.Children.Clear();

            var activeCats = _categories.Where(c => c.IsSelected).ToList();
            if (!activeCats.Any())
            {
                PanelEmptyWorkspace.Visibility = Visibility.Visible;
                return;
            }

            PanelEmptyWorkspace.Visibility = Visibility.Collapsed;

            foreach (var cat in activeCats)
            {
                var groupSection = CreateGroupSection(cat);
                ContainerActiveGroups.Children.Add(groupSection);
            }
        }

        private FrameworkElement CreateGroupSection(UnattendCategoryItem cat)
        {
            var sectionStack = new StackPanel { Margin = new Thickness(0, 0, 0, 24) };

            // Group Head
            var headGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            var headLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            var groupChk = new CheckBox
            {
                Style = (Style)FindResource("RoundedCheckBoxStyle"),
                IsChecked = true,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0),
                Tag = cat.Id
            };
            groupChk.Click += (s, e) =>
            {
                cat.IsSelected = groupChk.IsChecked == true;
                UpdateUiState();
                RenderWorkspace();
            };
            headLeft.Children.Add(groupChk);

            // Group Icon
            var iconBorder = new Border
            {
                Width = 28, Height = 28, CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(Color.FromRgb(238, 245, 252)),
                Margin = new Thickness(0, 0, 8, 0)
            };
            var path = new System.Windows.Shapes.Path
            {
                Data = (GeometryGroup)FindResource(cat.IconResourceKey),
                Stroke = new SolidColorBrush(Color.FromRgb(8, 120, 218)),
                StrokeThickness = 2, Width = 15, Height = 15, Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            };
            iconBorder.Child = path;
            headLeft.Children.Add(iconBorder);

            // Group Title
            var titleBlock = new TextBlock
            {
                Text = cat.Name,
                FontSize = 16, FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(48, 75, 100)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            headLeft.Children.Add(titleBlock);

            // Pill Count
            var catFeatures = _features.Where(f => f.CategoryId == cat.Id).ToList();
            int activeCount = catFeatures.Count(f => f.IsEnabled);
            var pillBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(244, 248, 252)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(217, 230, 241)),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5),
                Padding = new Thickness(8, 3, 8, 3), VerticalAlignment = VerticalAlignment.Center
            };
            var pillText = new TextBlock
            {
                Text = UnattendStudioLocalization.Pick(
                    $"{activeCount} / {catFeatures.Count} tính năng đang bật",
                    $"{activeCount} / {catFeatures.Count} features enabled"),
                FontSize = 12.5, Foreground = new SolidColorBrush(Color.FromRgb(110, 133, 154))
            };
            pillBorder.Child = pillText;
            headLeft.Children.Add(pillBorder);

            headGrid.Children.Add(headLeft);
            sectionStack.Children.Add(headGrid);

            // Features List
            int idx = 1;
            foreach (var feat in catFeatures)
            {
                var card = CreateFeatureCard(feat, idx++);
                sectionStack.Children.Add(card);
            }

            return sectionStack;
        }

        private FrameworkElement CreateFeatureCard(UnattendFeatureItem feat, int order)
        {
            var cardBorder = new Border
            {
                Background = feat.IsEnabled ? new SolidColorBrush(Color.FromRgb(255, 255, 255)) : new SolidColorBrush(Color.FromRgb(249, 251, 253)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(223, 235, 244)),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9),
                Margin = new Thickness(0, 0, 0, 9)
            };

            var mainStack = new StackPanel();

            // FeatBar
            var barGrid = new Grid { MinHeight = 72, Margin = new Thickness(16, 12, 16, 12) };
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // 0: Check
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // 1: Order
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // 2: Info
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // 3: Buttons

            // Checkbox bật/tắt tính năng
            var chk = new CheckBox
            {
                Style = (Style)FindResource("RoundedCheckBoxStyle"),
                IsChecked = feat.IsEnabled,
                ToolTip = feat.IsEnabled ? UnattendStudioLocalization.T("TipEnabled") : UnattendStudioLocalization.T("TipDisabled"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 4, 0)
            };
            chk.Click += (s, e) =>
            {
                feat.IsEnabled = chk.IsChecked == true;
                UpdateUiState();
                RenderWorkspace();
            };
            Grid.SetColumn(chk, 0);
            barGrid.Children.Add(chk);

            // Order Number Box
            var numBorder = new Border
            {
                Width = 32, Height = 32, CornerRadius = new CornerRadius(7),
                Background = new SolidColorBrush(Color.FromRgb(240, 246, 252)),
                Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center
            };
            var numText = new TextBlock
            {
                Text = order.ToString("D2"),
                FontSize = 12, FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(27, 120, 203)),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            };
            numBorder.Child = numText;
            Grid.SetColumn(numBorder, 1);
            barGrid.Children.Add(numBorder);

            // Info Stack
            var infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var nameLine = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            var nameBlock = new TextBlock
            {
                Text = feat.Name,
                FontSize = 15, FontWeight = FontWeights.Bold,
                Foreground = feat.IsEnabled ? new SolidColorBrush(Color.FromRgb(43, 65, 89)) : new SolidColorBrush(Color.FromRgb(140, 155, 170)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            nameLine.Children.Add(nameBlock);

            // Risk Pill
            if (feat.Risk == "danger")
            {
                nameLine.Children.Add(CreatePill(UnattendStudioLocalization.T("PillDanger"), Color.FromRgb(179, 86, 66), Color.FromRgb(255, 245, 242), Color.FromRgb(235, 209, 201)));
            }
            else if (feat.Risk == "warn")
            {
                nameLine.Children.Add(CreatePill(UnattendStudioLocalization.T("PillWarn"), Color.FromRgb(166, 107, 43), Color.FromRgb(255, 248, 237), Color.FromRgb(241, 223, 200)));
            }

            if (!feat.IsEnabled)
            {
                nameLine.Children.Add(CreatePill(UnattendStudioLocalization.T("PillOff"), Color.FromRgb(130, 150, 170), Color.FromRgb(245, 248, 250), Color.FromRgb(220, 230, 240)));
            }

            infoStack.Children.Add(nameLine);

            var descBlock = new TextBlock
            {
                Text = feat.Description,
                FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(129, 151, 170)),
                Margin = new Thickness(0, 2, 0, 0)
            };
            infoStack.Children.Add(descBlock);

            Grid.SetColumn(infoStack, 2);
            barGrid.Children.Add(infoStack);

            // Buttons: Preview & Expand
            var btnStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            var btnPreview = new Button
            {
                Style = (Style)FindResource("StudioLightBlueBtnStyle"),
                Height = 33, Margin = new Thickness(0, 0, 8, 0),
                Padding = new Thickness(11, 0, 11, 0)
            };
            var prevStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            prevStack.Children.Add(new System.Windows.Shapes.Path
            {
                Data = (GeometryGroup)FindResource("LucideEye"),
                Stroke = new SolidColorBrush(Color.FromRgb(7, 106, 208)),
                StrokeThickness = 1.8, Width = 14, Height = 14, Stretch = Stretch.Uniform,
                Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center
            });
            prevStack.Children.Add(new TextBlock { Text = UnattendStudioLocalization.T("BtnPreview"), VerticalAlignment = VerticalAlignment.Center, FontSize = 13 });
            btnPreview.Content = prevStack;
            btnPreview.Click += (s, e) => ShowFeaturePreview(feat);
            btnStack.Children.Add(btnPreview);

            var btnExpand = new Button
            {
                Style = (Style)FindResource("StudioOutlineBtnStyle"),
                Height = 33,
                Cursor = Cursors.Hand,
                Padding = new Thickness(11, 0, 11, 0)
            };
            var expStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var expIcon = new System.Windows.Shapes.Path
            {
                Data = (GeometryGroup)FindResource(feat.IsExpanded ? "LucideChevronDown" : "LucideEdit"),
                Stroke = new SolidColorBrush(Color.FromRgb(61, 89, 115)), // #3D5973
                StrokeThickness = 1.8, Width = 13, Height = 13, Stretch = Stretch.Uniform,
                Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center
            };
            var expText = new TextBlock
            {
                Text = feat.IsExpanded ? UnattendStudioLocalization.T("BtnCollapse") : UnattendStudioLocalization.T("BtnConfigure"),
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 13
            };
            expStack.Children.Add(expIcon);
            expStack.Children.Add(expText);
            btnExpand.Content = expStack;
            btnStack.Children.Add(btnExpand);

            Grid.SetColumn(btnStack, 3);
            barGrid.Children.Add(btnStack);

            mainStack.Children.Add(barGrid);

            // FeatPanel (Expanded Panel)
            var panelBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(250, 252, 255)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(227, 237, 244)),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(18, 16, 18, 16),
                Visibility = feat.IsExpanded ? Visibility.Visible : Visibility.Collapsed
            };

            btnExpand.Click += (s, e) =>
            {
                feat.IsExpanded = !feat.IsExpanded;
                panelBorder.Visibility = feat.IsExpanded ? Visibility.Visible : Visibility.Collapsed;
                expIcon.Data = (GeometryGroup)FindResource(feat.IsExpanded ? "LucideChevronDown" : "LucideEdit");
                expText.Text = feat.IsExpanded ? UnattendStudioLocalization.T("BtnCollapse") : UnattendStudioLocalization.T("BtnConfigure");
            };

            var panelStack = new StackPanel();

            if (!feat.IsEnabled)
            {
                var noteOff = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(247, 249, 251)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(228, 234, 240)),
                    BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 0, 12)
                };
                var noteOffText = new TextBlock
                {
                    Text = UnattendStudioLocalization.T("NoteFeatureOff"),
                    FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(115, 137, 157)), TextWrapping = TextWrapping.Wrap
                };
                noteOff.Child = noteOffText;
                panelStack.Children.Add(noteOff);
            }

            // Editor Area (Single / Multi-field / Checklist / Dynamic List)
            panelStack.Children.Add(BuildFeatureEditor(feat));

            // Notice Box
            var noticeBox = new Border
            {
                Background = feat.Risk == "danger" ? new SolidColorBrush(Color.FromRgb(255, 247, 244)) :
                             feat.Risk == "warn" ? new SolidColorBrush(Color.FromRgb(255, 250, 240)) :
                             new SolidColorBrush(Color.FromRgb(244, 250, 255)),
                BorderBrush = feat.Risk == "danger" ? new SolidColorBrush(Color.FromRgb(238, 210, 201)) :
                              feat.Risk == "warn" ? new SolidColorBrush(Color.FromRgb(240, 223, 191)) :
                              new SolidColorBrush(Color.FromRgb(220, 236, 247)),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(7),
                Padding = new Thickness(12, 10, 12, 10)
            };
            var noticeText = new TextBlock
            {
                Text = $"ℹ {feat.Detail}",
                FontSize = 13, LineHeight = 20,
                Foreground = feat.Risk == "danger" ? new SolidColorBrush(Color.FromRgb(164, 90, 69)) :
                             feat.Risk == "warn" ? new SolidColorBrush(Color.FromRgb(153, 107, 44)) :
                             new SolidColorBrush(Color.FromRgb(87, 115, 139)),
                TextWrapping = TextWrapping.Wrap
            };
            noticeBox.Child = noticeText;
            panelStack.Children.Add(noticeBox);

            panelBorder.Child = panelStack;
            mainStack.Children.Add(panelBorder);

            cardBorder.Child = mainStack;
            return cardBorder;
        }

        private FrameworkElement BuildFeatureEditor(UnattendFeatureItem feat)
        {
            if (feat.EditorMode == "multi" || feat.SubFields.Count > 0)
            {
                return BuildMultiFieldEditor(feat);
            }
            if (feat.EditorMode == "checklist")
            {
                return BuildChecklistEditor(feat);
            }
            if (feat.EditorMode == "list")
            {
                return BuildListEditor(feat);
            }

            var singleControl = CreateFieldControl(
                feat.Type,
                feat.SelectOptions,
                feat.CurrentValue,
                feat.BoolValue,
                UnattendStudioLocalization.T("EnterValuePlaceholder"),
                v => feat.CurrentValue = v,
                b => feat.BoolValue = b);

            double controlWidth = feat.Id == "timezone" ? 480 : 320;
            return BuildFieldRow(feat.Name, $"Pass: {feat.Pass}", singleControl, controlWidth);
        }

        private FrameworkElement BuildMultiFieldEditor(UnattendFeatureItem feat)
        {
            var stack = new StackPanel();
            var rows = new List<(UnattendFieldDefinition Field, Grid Row)>();

            void RefreshConditionalVisibility()
            {
                foreach (var (field, row) in rows)
                {
                    if (string.IsNullOrEmpty(field.VisibleWhenKey))
                    {
                        row.Visibility = Visibility.Visible;
                        continue;
                    }

                    string controllerVal = feat.GetSubValue(field.VisibleWhenKey);
                    bool controllerBool = feat.GetSubBool(field.VisibleWhenKey);
                    bool match = field.VisibleWhenValues.Count == 0
                        ? controllerBool
                        : field.VisibleWhenValues.Contains(controllerVal, StringComparer.OrdinalIgnoreCase)
                          || (controllerBool && field.VisibleWhenValues.Contains("true", StringComparer.OrdinalIgnoreCase));

                    row.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
                }
            }

            foreach (var field in feat.SubFields)
            {
                string subtitle = string.IsNullOrWhiteSpace(field.Hint) ? $"Pass: {feat.Pass}" : field.Hint;
                var ctrl = CreateFieldControl(
                    field.Type,
                    field.SelectOptions,
                    field.Value,
                    field.BoolValue,
                    field.Placeholder,
                    v =>
                    {
                        field.Value = v;
                        RefreshConditionalVisibility();
                    },
                    b =>
                    {
                        field.BoolValue = b;
                        RefreshConditionalVisibility();
                    });

                var row = BuildFieldRow(field.Label, subtitle, ctrl);
                rows.Add((field, row));
                stack.Children.Add(row);
            }

            RefreshConditionalVisibility();
            return stack;
        }

        private FrameworkElement BuildChecklistEditor(UnattendFeatureItem feat)
        {
            var container = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };

            var toolbar = new Grid { Margin = new Thickness(0, 0, 0, 10) };

            var quickBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left };
            var btnRecommended = new Button { Style = (Style)FindResource("StudioLightBlueBtnStyle"), Content = UnattendStudioLocalization.T("ChecklistRecommended"), Height = 34, Margin = new Thickness(0, 0, 6, 0) };
            var btnAll = new Button { Style = (Style)FindResource("StudioOutlineBtnStyle"), Content = UnattendStudioLocalization.T("ChecklistAll"), Height = 34, Margin = new Thickness(0, 0, 6, 0) };
            var btnNone = new Button { Style = (Style)FindResource("StudioOutlineBtnStyle"), Content = UnattendStudioLocalization.T("ChecklistNone"), Height = 34 };
            quickBtns.Children.Add(btnRecommended);
            quickBtns.Children.Add(btnAll);
            quickBtns.Children.Add(btnNone);
            toolbar.Children.Add(quickBtns);

            var countBadge = new TextBlock
            {
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(87, 115, 139)),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            toolbar.Children.Add(countBadge);
            container.Children.Add(toolbar);

            var listGrid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 };
            var checkBoxes = new List<(UnattendChecklistOption Option, CheckBox Box)>();

            void UpdateCountBadge()
            {
                int selected = feat.ChecklistOptions.Count(o => o.IsChecked);
                countBadge.Text = UnattendStudioLocalization.Pick(
                    $"Đã chọn {selected} / {feat.ChecklistOptions.Count} ứng dụng",
                    $"Selected {selected} / {feat.ChecklistOptions.Count} apps");
            }

            foreach (var opt in feat.ChecklistOptions)
            {
                var labelText = new TextBlock
                {
                    Text = opt.Label,
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 260,
                    FontSize = 13.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(46, 69, 91)),
                    VerticalAlignment = VerticalAlignment.Center
                };

                var cb = new CheckBox
                {
                    Style = (Style)FindResource("RoundedCheckBoxStyle"),
                    Content = labelText,
                    IsChecked = opt.IsChecked,
                    Margin = new Thickness(0, 2, 10, 2),
                    VerticalAlignment = VerticalAlignment.Center,
                    ToolTip = string.IsNullOrWhiteSpace(opt.Description) ? null : opt.Description
                };
                cb.Click += (s, e) =>
                {
                    opt.IsChecked = cb.IsChecked == true;
                    UpdateCountBadge();
                };
                checkBoxes.Add((opt, cb));
                listGrid.Children.Add(cb);
            }

            UpdateCountBadge();

            btnRecommended.Click += (s, e) =>
            {
                foreach (var (opt, cb) in checkBoxes)
                {
                    opt.IsChecked = opt.IsRecommended;
                    cb.IsChecked = opt.IsRecommended;
                }
                UpdateCountBadge();
            };
            btnAll.Click += (s, e) =>
            {
                foreach (var (opt, cb) in checkBoxes)
                {
                    opt.IsChecked = true;
                    cb.IsChecked = true;
                }
                UpdateCountBadge();
            };
            btnNone.Click += (s, e) =>
            {
                foreach (var (opt, cb) in checkBoxes)
                {
                    opt.IsChecked = false;
                    cb.IsChecked = false;
                }
                UpdateCountBadge();
            };

            var fullListBox = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(213, 226, 237)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(14, 10, 14, 10),
                Child = listGrid
            };
            container.Children.Add(fullListBox);
            return container;
        }

        private FrameworkElement BuildListEditor(UnattendFeatureItem feat)
        {
            var container = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var rowsStack = new StackPanel();

            void RenderListRows()
            {
                rowsStack.Children.Clear();
                if (feat.ListItems.Count == 0)
                {
                    rowsStack.Children.Add(new TextBlock
                    {
                        Text = UnattendStudioLocalization.T("ListEmpty"),
                        FontSize = 13.5,
                        Foreground = new SolidColorBrush(Color.FromRgb(130, 152, 173)),
                        Margin = new Thickness(0, 0, 0, 8)
                    });
                    return;
                }

                for (int i = 0; i < feat.ListItems.Count; i++)
                {
                    var itemDict = feat.ListItems[i];
                    var rowCard = new Border
                    {
                        Background = Brushes.White,
                        BorderBrush = new SolidColorBrush(Color.FromRgb(218, 230, 240)),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(7),
                        Padding = new Thickness(12, 10, 12, 6),
                        Margin = new Thickness(0, 0, 0, 8)
                    };

                    var rowContent = new StackPanel();
                    var rowHeader = new Grid { Margin = new Thickness(0, 0, 0, 8) };
                    string itemTitle;
                    if (itemDict.TryGetValue("username", out var uname) && !string.IsNullOrWhiteSpace(uname))
                    {
                        itemTitle = UnattendStudioLocalization.Pick($"Tài khoản #{i + 1}: {uname}", $"Account #{i + 1}: {uname}");
                    }
                    else if (itemDict.TryGetValue("phase", out var phaseVal))
                    {
                        itemDict.TryGetValue("type", out var typeVal);
                        itemTitle = $"Script #{i + 1}: {phaseVal.Split(' ')[0]} · {typeVal ?? "Cmd"}";
                    }
                    else
                    {
                        itemTitle = UnattendStudioLocalization.Pick($"Mục #{i + 1}", $"Item #{i + 1}");
                    }
                    rowHeader.Children.Add(new TextBlock
                    {
                        Text = itemTitle,
                        FontSize = 13.5,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(Color.FromRgb(43, 65, 89)),
                        VerticalAlignment = VerticalAlignment.Center
                    });

                    int removeIndex = i;
                    var btnRemove = new Button
                    {
                        Style = (Style)FindResource("StudioOutlineBtnStyle"),
                        Content = UnattendStudioLocalization.T("ListRemove"),
                        Height = 28,
                        Padding = new Thickness(9, 0, 9, 0),
                        FontSize = 12.5,
                        HorizontalAlignment = HorizontalAlignment.Right
                    };
                    btnRemove.Click += (s, e) =>
                    {
                        if (removeIndex >= 0 && removeIndex < feat.ListItems.Count)
                        {
                            feat.ListItems.RemoveAt(removeIndex);
                            RenderListRows();
                        }
                    };
                    rowHeader.Children.Add(btnRemove);
                    rowContent.Children.Add(rowHeader);

                    foreach (var schema in feat.ListFieldSchemas)
                    {
                        itemDict.TryGetValue(schema.Key, out string? existingVal);
                        string val = existingVal ?? schema.Value;
                        bool boolVal = string.Equals(val, "true", StringComparison.OrdinalIgnoreCase);

                        var ctrl = CreateFieldControl(
                            schema.Type,
                            schema.SelectOptions,
                            val,
                            boolVal,
                            schema.Placeholder,
                            v => itemDict[schema.Key] = v,
                            b => itemDict[schema.Key] = b ? "true" : "false");

                        rowContent.Children.Add(BuildFieldRow(schema.Label, schema.Hint, ctrl));
                    }

                    rowCard.Child = rowContent;
                    rowsStack.Children.Add(rowCard);
                }
            }

            RenderListRows();
            container.Children.Add(rowsStack);

            var btnAdd = new Button
            {
                Style = (Style)FindResource("StudioLightBlueBtnStyle"),
                Content = UnattendStudioLocalization.T("ListAdd"),
                Height = 31,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            btnAdd.Click += (s, e) =>
            {
                var newItem = new Dictionary<string, string>();
                foreach (var schema in feat.ListFieldSchemas)
                {
                    newItem[schema.Key] = schema.Type == "toggle"
                        ? (schema.BoolValue ? "true" : "false")
                        : schema.Value;
                }
                feat.ListItems.Add(newItem);
                RenderListRows();
            };
            container.Children.Add(btnAdd);
            return container;
        }

        private Grid BuildFieldRow(string label, string subtitle, FrameworkElement control, double controlWidth = 320)
        {
            var optGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            optGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            optGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(controlWidth) });

            var optLabel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            optLabel.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(70, 96, 120))
            });
            if (!string.IsNullOrWhiteSpace(subtitle))
            {
                optLabel.Children.Add(new TextBlock
                {
                    Text = subtitle,
                    FontSize = 12.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(130, 152, 173)),
                    Margin = new Thickness(0, 2, 0, 0),
                    TextWrapping = TextWrapping.Wrap
                });
            }
            Grid.SetColumn(optLabel, 0);
            optGrid.Children.Add(optLabel);

            Grid.SetColumn(control, 1);
            optGrid.Children.Add(control);
            return optGrid;
        }

        private FrameworkElement CreateFieldControl(
            string type,
            List<string> selectOptions,
            string currentValue,
            bool boolValue,
            string placeholder,
            Action<string> onStringChanged,
            Action<bool> onBoolChanged)
        {
            if (type == "select")
            {
                var choices = selectOptions
                    .Select(opt => new UnattendSelectChoice(opt, UnattendStudioLocalization.OptionLabel(opt)))
                    .ToList();

                var cmb = new ComboBox
                {
                    Style = (Style)FindResource("StudioSelectStyle"),
                    ItemsSource = choices,
                    DisplayMemberPath = nameof(UnattendSelectChoice.Label),
                    SelectedValuePath = nameof(UnattendSelectChoice.Value),
                    SelectedValue = currentValue,
                    VerticalAlignment = VerticalAlignment.Center
                };
                if (cmb.SelectedIndex < 0 && choices.Count > 0)
                {
                    cmb.SelectedIndex = 0;
                }
                cmb.SelectionChanged += (s, e) =>
                {
                    if (cmb.SelectedValue is string val) onStringChanged(val);
                };
                return cmb;
            }

            if (type == "textarea")
            {
                var txt = new TextBox
                {
                    Text = currentValue,
                    Height = 70,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    AcceptsReturn = true,
                    FontFamily = new FontFamily("Consolas, monospace"),
                    FontSize = 13.5,
                    Padding = new Thickness(8, 6, 8, 6),
                    TextWrapping = TextWrapping.Wrap,
                    Background = Brushes.White,
                    BorderBrush = new SolidColorBrush(Color.FromRgb(213, 226, 237))
                };
                txt.TextChanged += (s, e) => onStringChanged(txt.Text);
                return txt;
            }

            if (type == "toggle")
            {
                var cb = new CheckBox
                {
                    Style = (Style)FindResource("RoundedCheckBoxStyle"),
                    Content = UnattendStudioLocalization.T("ToggleEnableLabel"),
                    IsChecked = boolValue,
                    FontSize = 13.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(75, 97, 119)),
                    VerticalAlignment = VerticalAlignment.Center
                };
                cb.Click += (s, e) => onBoolChanged(cb.IsChecked == true);
                return cb;
            }

            if (type == "password")
            {
                var pwd = new PasswordBox
                {
                    Password = currentValue,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Foreground = new SolidColorBrush(Color.FromRgb(46, 69, 91)),
                    FontSize = 14,
                    Padding = new Thickness(9, 0, 9, 0),
                    VerticalContentAlignment = VerticalAlignment.Center
                };
                pwd.PasswordChanged += (s, e) => onStringChanged(pwd.Password);

                return new Border
                {
                    Height = 36,
                    Background = Brushes.White,
                    BorderBrush = new SolidColorBrush(Color.FromRgb(213, 226, 237)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(7),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = pwd
                };
            }

            var input = new TextBox
            {
                Style = (Style)FindResource("StudioInputStyle"),
                Text = currentValue,
                ToolTip = string.IsNullOrWhiteSpace(placeholder) ? null : placeholder,
                VerticalAlignment = VerticalAlignment.Center
            };
            input.TextChanged += (s, e) => onStringChanged(input.Text);
            return input;
        }

        private Border CreatePill(string text, Color textColor, Color bgColor, Color borderColor)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(bgColor),
                BorderBrush = new SolidColorBrush(borderColor),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5),
                Padding = new Thickness(6, 2, 6, 2), Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            border.Child = new TextBlock
            {
                Text = text, FontSize = 11.5, FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(textColor)
            };
            return border;
        }

        private void ShowFeaturePreview(UnattendFeatureItem feature)
        {
            var cat = _categories.FirstOrDefault(c => c.Id == feature.CategoryId);
            string catName = cat != null ? cat.Name : UnattendStudioLocalization.Pick("Chung", "General");
            string dynamicXml = _engine.BuildFeatureSnippetXml(feature);

            var dialog = new Components.UnattendFeaturePreviewDialog(feature, catName, dynamicXml);
            dialog.Owner = Window.GetWindow(this);
            dialog.ShowDialog();
        }

        private void PreviewAllTop_Click(object sender, RoutedEventArgs e)
        {
            var result = _engine.Build(_categories, _features);
            var preview = new Components.UnattendPreviewWindow(result);
            preview.Owner = Window.GetWindow(this);
            preview.ShowDialog();
        }

        private void ExportXmlTop_Click(object sender, RoutedEventArgs e)
        {
            var result = _engine.Build(_categories, _features);
            Components.UnattendPreviewWindow.ExportXmlResult(result);
        }

        // ==========================================
        // TOP & FOOTER ACTIONS
        // ==========================================

        private void OverviewTop_Click(object sender, RoutedEventArgs e)
        {
            SetView("overview");
        }

        private void FooterActionLeft_Click(object sender, RoutedEventArgs e)
        {
            SetView("overview");
        }

        private void FooterActionRight_Click(object sender, RoutedEventArgs e)
        {
            SetView("workspace");
        }

        private void ImportTop_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "AutoUnattend XML Files (*.xml)|*.xml|All Files (*.*)|*.*",
                Title = UnattendStudioLocalization.T("ImportDialogTitle")
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    string content = File.ReadAllText(openFileDialog.FileName);
                    _importedFileName = System.IO.Path.GetFileName(openFileDialog.FileName);

                    var importResult = _engine.ImportXml(content, _categories, _features);
                    _lastImportGroupCount = importResult.IdentifiedGroupCount;
                    _lastImportSettingCount = importResult.RestoredSettingCount;

                    UpdateImportStripText();
                    UpdateUiState();
                    SetView("workspace");

                    string highlights = importResult.Highlights.Count > 0
                        ? UnattendStudioLocalization.Pick("\n\nThiết lập đã khôi phục:\n• ", "\n\nRestored settings:\n• ") + string.Join("\n• ", importResult.Highlights)
                        : string.Empty;

                    CustomMessageBoxWindow.Show(
                        UnattendStudioLocalization.Pick(
                            $"Đã phân tích thành công tệp {_importedFileName} ({importResult.IdentifiedGroupCount} nhóm, {importResult.RestoredSettingCount} mục) và mở Workspace tinh chỉnh!{highlights}",
                            $"Successfully parsed {_importedFileName} ({importResult.IdentifiedGroupCount} groups, {importResult.RestoredSettingCount} settings) and opened Workspace!{highlights}"),
                        "Unattend Studio");
                }
                catch (Exception ex)
                {
                    CustomMessageBoxWindow.Show(
                        UnattendStudioLocalization.Pick($"Không thể đọc tệp XML: {ex.Message}", $"Could not read XML file: {ex.Message}"),
                        UnattendStudioLocalization.T("ImportErrorTitle"));
                }
            }
        }
    }
}
