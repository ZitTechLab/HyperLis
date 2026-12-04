using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Drawing;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using HyperLisUI.Models;
using Schneegans.Unattend;

namespace HyperLisUI.Services
{
    public class UnattendValidationItem
    {
        public string Level { get; set; } = "info"; // "success", "info", "warn", "error"
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public class UnattendChangeItem
    {
        public string Category { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }

    public class UnattendImportResult
    {
        public int IdentifiedGroupCount { get; set; }
        public int RestoredSettingCount { get; set; }
        public List<string> Highlights { get; set; } = new();
    }

    public class UnattendStudioBuildResult
    {
        public bool IsSuccess { get; set; }
        public string XmlContent { get; set; } = string.Empty;
        public byte[] XmlBytes { get; set; } = Array.Empty<byte>();
        public Configuration? Config { get; set; }
        public List<UnattendValidationItem> ValidationItems { get; set; } = new();
        public List<UnattendChangeItem> Changes { get; set; } = new();
        public string ErrorMessage { get; set; } = string.Empty;

        public string SummaryEdition { get; set; } = UnattendStudioLocalization.Pick("Chọn thủ công khi cài (amd64)", "Ask during setup (amd64)");
        public string SummaryRegion { get; set; } = UnattendStudioLocalization.Pick("Hỏi khi cài đặt", "Prompt during setup");
        public string SummaryAccount { get; set; } = UnattendStudioLocalization.Pick("Tạo tài khoản khi cài (OOBE)", "Create account during setup (OOBE)");
        public string SummaryUi { get; set; } = UnattendStudioLocalization.Pick("Mặc định Windows", "Windows default");
        public string SummaryApps { get; set; } = UnattendStudioLocalization.Pick("Giữ nguyên ứng dụng mặc định", "Keep default built-in apps");
        public string SummaryScripts { get; set; } = UnattendStudioLocalization.Pick("Không có script tùy biến", "No custom scripts");
        public bool IsLeftTaskbar { get; set; }
    }

    /// <summary>
    /// Ánh xạ cấu hình từ Unattend Studio sang Schneegans.Unattend.Configuration và sinh autounattend.xml thật.
    /// </summary>
    public class UnattendStudioEngineService
    {
        private readonly UnattendGenerator _generator = new();

        public UnattendGenerator Generator => _generator;

        private static string L(string vi, string en) => UnattendStudioLocalization.Pick(vi, en);

        public UnattendStudioBuildResult Build(
            IEnumerable<UnattendCategoryItem> categories,
            IEnumerable<UnattendFeatureItem> features)
        {
            var result = new UnattendStudioBuildResult();
            var catList = categories.ToList();
            var featList = features.ToList();
            var selectedCatIds = catList.Where(c => c.IsSelected).Select(c => c.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

            UnattendFeatureItem? GetActive(string id) =>
                featList.FirstOrDefault(f => f.Id == id && selectedCatIds.Contains(f.CategoryId) && f.IsEnabled);

            try
            {
                // 0. Processor Architecture (chọn 1 trong 3, mặc định amd64)
                var archFeat = GetActive("arch");
                ProcessorArchitecture selectedArch = ProcessorArchitecture.amd64;
                if (archFeat != null)
                {
                    string archCode = ExtractCodeBeforeDash(archFeat.CurrentValue, "amd64").ToLowerInvariant();
                    selectedArch = archCode switch
                    {
                        "x86" => ProcessorArchitecture.x86,
                        "arm64" => ProcessorArchitecture.arm64,
                        _ => ProcessorArchitecture.amd64
                    };

                    result.Changes.Add(new UnattendChangeItem
                    {
                        Category = "Setup",
                        Label = L("Kiến trúc CPU", "CPU Architecture"),
                        Value = selectedArch.ToString()
                    });
                }

                var archSet = new HashSet<ProcessorArchitecture> { selectedArch };
                string archSummary = selectedArch.ToString();

                // 1. Language & TimeZone
                ILanguageSettings langSettings = new InteractiveLanguageSettings();
                ITimeZoneSettings timeZoneSettings = new ImplicitTimeZoneSettings();

                var uiLangFeat = GetActive("uiLang");
                var regionFeat = GetActive("region");
                var tzFeat = GetActive("timezone");

                string uiLangDisplay = L("Hỏi khi cài", "Prompt at setup");
                string tzDisplay = L("Tự động theo khu vực", "Auto by region");

                if (uiLangFeat != null || regionFeat != null)
                {
                    string uiCode = ExtractCodeBeforeDash(uiLangFeat?.CurrentValue, "en-US");
                    string regionCode = ExtractCodeBeforeDash(regionFeat?.GetSubValue("locale"), "vi-VN");
                    string keyboardId = ExtractCodeBeforeDash(regionFeat?.GetSubValue("keyboard"), "00000409");
                    string geoId = ExtractCodeBeforeDash(regionFeat?.GetSubValue("geo"), "251");

                    var imageLang = LookupSafe<ImageLanguage>(uiCode, "en-US");
                    var userLocale = LookupSafe<UserLocale>(regionCode, "vi-VN");
                    var keyboard = LookupSafe<KeyboardIdentifier>(keyboardId, "00000409");
                    var geoLocation = LookupSafe<GeoLocation>(geoId, "251");

                    LocaleAndKeyboard? pair2 = null;
                    LocaleAndKeyboard? pair3 = null;
                    if (regionFeat != null && regionFeat.GetSubBool("enableSecond"))
                    {
                        var loc2 = LookupSafe<UserLocale>(ExtractCodeBeforeDash(regionFeat.GetSubValue("locale2"), "en-US"), "en-US");
                        var kbd2 = LookupSafe<KeyboardIdentifier>(ExtractCodeBeforeDash(regionFeat.GetSubValue("keyboard2"), "00000409"), "00000409");
                        pair2 = new LocaleAndKeyboard(loc2, kbd2);

                        if (regionFeat.GetSubBool("enableThird"))
                        {
                            var loc3 = LookupSafe<UserLocale>(ExtractCodeBeforeDash(regionFeat.GetSubValue("locale3"), "en-US"), "en-US");
                            var kbd3 = LookupSafe<KeyboardIdentifier>(ExtractCodeBeforeDash(regionFeat.GetSubValue("keyboard3"), "00000409"), "00000409");
                            pair3 = new LocaleAndKeyboard(loc3, kbd3);
                        }
                    }

                    langSettings = new UnattendedLanguageSettings(
                        ImageLanguage: imageLang,
                        LocaleAndKeyboard: new LocaleAndKeyboard(userLocale, keyboard),
                        LocaleAndKeyboard2: pair2,
                        LocaleAndKeyboard3: pair3,
                        GeoLocation: geoLocation
                    );

                    int kbdCount = 1 + (pair2 != null ? 1 : 0) + (pair3 != null ? 1 : 0);
                    uiLangDisplay = kbdCount > 1
                        ? L($"{imageLang.Id} / {userLocale.Id} ({kbdCount} bàn phím)", $"{imageLang.Id} / {userLocale.Id} ({kbdCount} keyboards)")
                        : $"{imageLang.Id} / {userLocale.Id}";

                    result.Changes.Add(new UnattendChangeItem { Category = L("Ngôn ngữ", "Language"), Label = L("Ngôn ngữ & bàn phím", "Language & Keyboards"), Value = uiLangDisplay });
                }

                if (tzFeat != null)
                {
                    string tzId = ExtractCodeBeforeDash(tzFeat.CurrentValue, "SE Asia Standard Time");
                    var tzObj = LookupSafe<TimeOffset>(tzId, "SE Asia Standard Time");
                    timeZoneSettings = new ExplicitTimeZoneSettings(tzObj);
                    tzDisplay = tzObj.Id;
                    result.Changes.Add(new UnattendChangeItem { Category = L("Ngôn ngữ", "Language"), Label = L("Múi giờ", "Time Zone"), Value = tzDisplay });
                }

                result.SummaryRegion = $"{uiLangDisplay} · {tzDisplay}";

                // 2. Setup: Edition / Product Key / Disk / WinPE
                var diskFeat = GetActive("disk");
                var productFeat = GetActive("product");
                var bypassFeat = GetActive("bypass");
                bool bypassReq = bypassFeat?.GetSubBool("bypassTpm", true) ?? false;

                IEditionSettings editionSettings = new InteractiveEditionSettings();
                IInstallFromSettings installFromSettings = new InteractiveInstallFromSettings();
                ProductKey? activationKey = null;
                string editionDisplay = L("Chọn khi cài", "Prompt at setup");

                if (productFeat != null)
                {
                    string edMode = productFeat.GetSubValue("editionMode", "Hỏi chọn Edition khi cài (Mặc định)");
                    if (edMode.Contains("BIOS", StringComparison.OrdinalIgnoreCase))
                    {
                        editionSettings = new FirmwareEditionSettings();
                        editionDisplay = L("Key từ BIOS/Firmware", "BIOS/Firmware Key");
                    }
                    else if (edMode.Contains("Chọn sẵn", StringComparison.OrdinalIgnoreCase))
                    {
                        string edId = ExtractCodeBeforeDash(productFeat.GetSubValue("edition"), "pro");
                        var winEdition = LookupSafe<WindowsEdition>(edId, "pro");
                        editionSettings = new UnattendedEditionSettings(winEdition);
                        installFromSettings = new EditionInstallFromSettings(winEdition);
                        editionDisplay = $"Windows {winEdition.DisplayName}";
                    }
                    else if (edMode.Contains("Index", StringComparison.OrdinalIgnoreCase))
                    {
                        string rawIdx = productFeat.GetSubValue("imageIndex", "1").Trim();
                        if (!int.TryParse(rawIdx, out int wimIdx) || wimIdx < 1)
                        {
                            return FailValidation(result, L("Image Index không hợp lệ", "Invalid WIM Image Index"), L("Image Index trong install.wim/esd phải là số nguyên >= 1.", "WIM Image Index must be an integer >= 1."));
                        }
                        installFromSettings = new IndexInstallFromSettings(wimIdx);
                        editionDisplay = $"WIM Index #{wimIdx}";
                    }
                    else if (edMode.Contains("Nhập Product Key", StringComparison.OrdinalIgnoreCase))
                    {
                        string rawKey = productFeat.GetSubValue("productKey").Trim();
                        if (!Regex.IsMatch(rawKey, "^([A-Z0-9]{5}-){4}[A-Z0-9]{5}$", RegexOptions.IgnoreCase))
                        {
                            return FailValidation(result, L("Product Key không hợp lệ", "Invalid Product Key"), L("Product Key phải đúng định dạng 25 ký tự: XXXXX-XXXXX-XXXXX-XXXXX-XXXXX.", "Product Key must match 25-character format: XXXXX-XXXXX-XXXXX-XXXXX-XXXXX."));
                        }

                        var pk = new ProductKey(rawKey);
                        editionSettings = new CustomEditionSettings(pk);
                        activationKey = pk;
                        editionDisplay = L("Product Key tùy chỉnh", "Custom Product Key");
                    }

                    result.Changes.Add(new UnattendChangeItem { Category = "Setup", Label = "Edition / Key", Value = editionDisplay });
                }

                result.SummaryEdition = $"{editionDisplay} ({archSummary})";

                string diskMode = diskFeat?.GetSubValue("mode", "Hỏi thủ công khi cài (An toàn)") ?? "Hỏi thủ công khi cài (An toàn)";
                bool disableDefenderPe = productFeat?.GetSubBool("disableDefenderPe", false) ?? false;
                bool disable8Dot3Pe = productFeat?.GetSubBool("disable8Dot3", false) ?? false;
                bool skipIntegrityPe = productFeat?.GetSubBool("skipIntegrityCheck", false) ?? false;
                bool pauseBeforeFormatPe = diskFeat?.GetSubBool("pauseBeforeFormatting", false) ?? false;
                string pagefileMode = productFeat?.GetSubValue("pagefileMode", "Tự động (Windows quản lý)") ?? "Tự động (Windows quản lý)";
                bool isWimIndexMode = productFeat != null && productFeat.GetSubValue("editionMode").Contains("Index", StringComparison.OrdinalIgnoreCase);

                bool needsGeneratePe = !diskMode.Contains("Hỏi thủ công", StringComparison.OrdinalIgnoreCase)
                    || disableDefenderPe
                    || disable8Dot3Pe
                    || skipIntegrityPe
                    || pauseBeforeFormatPe
                    || isWimIndexMode
                    || !pagefileMode.Contains("Tự động", StringComparison.OrdinalIgnoreCase);

                IPESettings peSettings;
                if (!needsGeneratePe)
                {
                    peSettings = new DefaultPESettings(
                        EditionSettings: editionSettings,
                        BypassRequirementsCheck: bypassReq,
                        UseConfigurationSet: false
                    );

                    result.ValidationItems.Add(new UnattendValidationItem
                    {
                        Level = "success",
                        Title = L("Phân vùng an toàn: Chọn thủ công khi cài", "Safe Partitioning: Manual selection during setup"),
                        Message = L("Windows Setup sẽ dừng ở bước chọn ổ đĩa để bạn kiểm tra phân vùng trước khi cài, tránh mất dữ liệu nhầm.", "Windows Setup will stop at the disk selection step so you can review partitions safely without data loss.")
                    });
                }
                else
                {
                    IPartitionSettings partitionSettings = new InteractivePartitionSettings();
                    bool compactOs = diskFeat?.GetSubBool("compactOs", false) ?? false;

                    if (diskMode.Contains("Tự động xóa đĩa", StringComparison.OrdinalIgnoreCase))
                    {
                        string rawDiskIdx = diskFeat?.GetSubValue("diskIndex", "0").Trim() ?? "";
                        ITargetDiskSettings targetDisk;
                        string diskLabel;
                        if (rawDiskIdx.Equals("auto", StringComparison.OrdinalIgnoreCase) || rawDiskIdx == "*")
                        {
                            targetDisk = new GeneratedTargetDiskSettings();
                            diskLabel = L("Tự động chọn đĩa phù hợp (>= 100GB)", "Auto-select disk (>= 100GB)");
                        }
                        else if (string.IsNullOrEmpty(rawDiskIdx))
                        {
                            targetDisk = new InteractiveTargetDiskSettings();
                            diskLabel = L("Hỏi ổ đĩa", "Prompt disk");
                        }
                        else if (int.TryParse(rawDiskIdx, out int diskIdx) && diskIdx >= 0)
                        {
                            targetDisk = new FixedTargetDiskSettings(diskIdx);
                            diskLabel = $"Disk {diskIdx}";
                        }
                        else
                        {
                            return FailValidation(result, L("Disk ID không hợp lệ", "Invalid Disk ID"), L("Số thứ tự ổ đĩa đích phải là số nguyên >= 0, 'auto' hoặc để trống.", "Target Disk ID must be an integer >= 0, 'auto', or blank."));
                        }

                        string layoutVal = diskFeat?.GetSubValue("layout", "GPT (UEFI - Khuyên dùng)") ?? "GPT";
                        PartitionLayout layout = layoutVal.Contains("MBR", StringComparison.OrdinalIgnoreCase)
                            ? PartitionLayout.MBR
                            : layoutVal.Contains("Tự động", StringComparison.OrdinalIgnoreCase)
                                ? PartitionLayout.Automatic
                                : PartitionLayout.GPT;

                        string recVal = diskFeat?.GetSubValue("recovery", "") ?? "";
                        RecoveryMode recMode = recVal.Contains("Không", StringComparison.OrdinalIgnoreCase)
                            ? RecoveryMode.None
                            : RecoveryMode.Partition;

                        string rawEfi = diskFeat?.GetSubValue("efiSize", "100").Trim() ?? "100";
                        if (!int.TryParse(rawEfi, out int efiSize) || efiSize < 50 || efiSize > 2000)
                        {
                            return FailValidation(result, L("Dung lượng phân vùng EFI không hợp lệ", "Invalid EFI partition size"), L("Phân vùng EFI/System phải nằm trong khoảng 50 đến 2000 MB.", "EFI/System partition size must be between 50 and 2000 MB."));
                        }

                        partitionSettings = new UnattendedPartitionSettings(
                            TargetDiskSettings: targetDisk,
                            PartitionLayout: layout,
                            RecoveryMode: recMode,
                            SystemSize: efiSize,
                            RecoverySize: Constants.RecoveryPartitionSize
                        );

                        result.Changes.Add(new UnattendChangeItem { Category = "Setup", Label = L("Phân vùng tự động", "Auto Partitioning"), Value = $"{diskLabel} · {layout} · EFI {efiSize}MB" });
                        result.ValidationItems.Add(new UnattendValidationItem
                        {
                            Level = "warn",
                            Title = L("Cảnh báo mất dữ liệu: Tự động chia phân vùng", "Data Loss Warning: Automatic Disk Partitioning"),
                            Message = L(
                                $"Cấu hình sẽ tự động xóa sạch dữ liệu trên {diskLabel} và tạo mới bảng phân vùng {layout}. Hãy kiểm tra kỹ trước khi dùng!",
                                $"This configuration will wipe all data on {diskLabel} and create a fresh {layout} partition layout. Double-check before deploying!")
                        });
                    }
                    else if (diskMode.Contains("Diskpart", StringComparison.OrdinalIgnoreCase))
                    {
                        string dpScript = diskFeat?.GetSubValue("diskpartScript", "").Trim() ?? "";
                        if (string.IsNullOrWhiteSpace(dpScript))
                        {
                            return FailValidation(result, L("Script Diskpart đang trống", "Empty Diskpart Script"), L("Hãy nhập các lệnh Diskpart hoặc chuyển về chế độ phân vùng thủ công.", "Enter Diskpart commands or switch back to manual partitioning."));
                        }

                        partitionSettings = new CustomPartitionSettings(dpScript);
                        result.Changes.Add(new UnattendChangeItem { Category = "Setup", Label = L("Phân vùng Diskpart", "Diskpart Partitioning"), Value = L("Dùng script tùy chỉnh", "Custom script") });
                        result.ValidationItems.Add(new UnattendValidationItem
                        {
                            Level = "warn",
                            Title = L("Cảnh báo Script Diskpart tùy chỉnh", "Custom Diskpart Script Warning"),
                            Message = L("Đảm bảo script Diskpart gán đúng ký tự S: (System/EFI) và W: (Windows) và sao lưu dữ liệu trước khi chạy.", "Ensure your Diskpart script assigns letters S: (System/EFI) and W: (Windows) and back up important data first.")
                        });
                    }
                    else
                    {
                        result.ValidationItems.Add(new UnattendValidationItem
                        {
                            Level = "warn",
                            Title = L("Chế độ pe.cmd đang bật cùng phân vùng thủ công", "pe.cmd Active with Manual Partitioning"),
                            Message = L(
                                "Vì bạn bật tùy chọn WinPE (Disable Defender / Pagefile / WIM Index / 8.3), trình cài đặt sẽ dùng pe.cmd (nhắc gõ Diskpart bằng Shift+F10) thay cho giao diện chọn đĩa Windows Setup GUI.",
                                "Because a WinPE option is enabled (Defender / Pagefile / WIM Index / 8.3), setup uses pe.cmd (manual Diskpart prompt via Shift+F10) instead of the Windows Setup GUI disk picker.")
                        });
                    }

                    if (bypassReq)
                    {
                        result.ValidationItems.Add(new UnattendValidationItem
                        {
                            Level = "info",
                            Title = L("Bypass phần cứng khi dùng pe.cmd", "Hardware Check Bypass with pe.cmd"),
                            Message = L(
                                "Chế độ pe.cmd bung image trực tiếp bằng DISM nên tự bỏ qua bước kiểm tra TPM 2.0 / Secure Boot / RAM của Setup.exe mà không cần khóa LabConfig.",
                                "pe.cmd applies the image directly via DISM, inherently bypassing Setup.exe TPM 2.0 / Secure Boot / RAM checks without needing LabConfig keys.")
                        });
                    }

                    IPagingFileSettings pagingSettings = new AutomaticPagingFileSettings();
                    if (pagefileMode.Contains("Tắt", StringComparison.OrdinalIgnoreCase))
                    {
                        pagingSettings = new NoPagingFileSettings();
                    }
                    else if (pagefileMode.Contains("Tùy chỉnh", StringComparison.OrdinalIgnoreCase))
                    {
                        if (!int.TryParse(productFeat?.GetSubValue("pagefileSize", "4096"), out int pfSize) || pfSize < 16)
                        {
                            return FailValidation(result, L("Dung lượng Pagefile không hợp lệ", "Invalid Pagefile size"), L("Dung lượng Pagefile phải là số nguyên >= 16 MB.", "Pagefile size must be an integer >= 16 MB."));
                        }
                        pagingSettings = new CustomPagingFileSettings(pfSize, pfSize);
                    }

                    if (activationKey == null && editionSettings is UnattendedEditionSettings ues)
                    {
                        activationKey = new ProductKey(ues.Edition.ProductKey);
                    }

                    peSettings = new GeneratePESettings(
                        PartitionSettings: partitionSettings,
                        InstallFromSettings: installFromSettings,
                        PagingFileSettings: pagingSettings,
                        DisableDefender: disableDefenderPe,
                        Disable8Dot3Names: disable8Dot3Pe,
                        PauseBeforeFormatting: pauseBeforeFormatPe,
                        PauseBeforeReboot: false,
                        CompactOs: compactOs,
                        SkipIntegrityCheck: skipIntegrityPe
                    );
                }

                // 3. Appearance: Computer Name, Color/Wallpaper, Taskbar, Explorer, Desktop Icons
                var compFeat = GetActive("computer");
                var taskbarFeat = GetActive("taskbar");
                var extFeat = GetActive("extensions");

                IComputerNameSettings compSettings = new RandomComputerNameSettings();
                string? customComputerName = null;
                IColorSettings colorSettings = new DefaultColorSettings();
                IWallpaperSettings wallpaperSettings = new DefaultWallpaperSettings();

                if (compFeat != null)
                {
                    string nameMode = compFeat.GetSubValue("nameMode", "Nhập tên tùy chỉnh");
                    if (nameMode.Contains("Hỏi", StringComparison.OrdinalIgnoreCase))
                    {
                        compSettings = new PromptComputerNameSettings();
                        result.Changes.Add(new UnattendChangeItem { Category = L("Giao diện", "Appearance"), Label = L("Tên máy tính", "Computer Name"), Value = L("Hỏi khi cài đặt", "Prompt at setup") });
                    }
                    else if (nameMode.Contains("Nhập tên", StringComparison.OrdinalIgnoreCase))
                    {
                        string rawName = compFeat.GetSubValue("customName", "HYPERLIS-PC");
                        if (!string.IsNullOrWhiteSpace(rawName) && rawName.Trim() != "*")
                        {
                            customComputerName = SanitizeComputerName(rawName);
                            compSettings = new CustomComputerNameSettings(customComputerName);
                            result.Changes.Add(new UnattendChangeItem { Category = L("Giao diện", "Appearance"), Label = L("Tên máy tính", "Computer Name"), Value = customComputerName });
                        }
                    }

                    string themeMode = compFeat.GetSubValue("themeMode", "Mặc định Windows");
                    if (!themeMode.Contains("Mặc định", StringComparison.OrdinalIgnoreCase))
                    {
                        ColorTheme theme = themeMode.Contains("Tối", StringComparison.OrdinalIgnoreCase)
                            ? ColorTheme.Dark
                            : ColorTheme.Light;
                        Color accent = ParseDrawingColor(compFeat.GetSubValue("accentColor", "#0078D4"), Color.FromArgb(0, 120, 212));
                        bool transparency = compFeat.GetSubBool("enableTransparency", true);
                        bool accentOnStart = compFeat.GetSubBool("accentOnStart", false);
                        bool accentOnBorders = compFeat.GetSubBool("accentOnBorders", false);
                        colorSettings = new CustomColorSettings(theme, theme, transparency, AccentColorOnStart: accentOnStart, AccentColorOnBorders: accentOnBorders, AccentColor: accent);
                        result.Changes.Add(new UnattendChangeItem { Category = L("Giao diện", "Appearance"), Label = L("Chủ đề Windows", "Windows Theme"), Value = $"{theme} ({ColorTranslator.ToHtml(accent)})" });
                    }

                    string wpMode = compFeat.GetSubValue("wallpaperMode", "Hình nền mặc định Windows");
                    if (wpMode.Contains("đơn sắc", StringComparison.OrdinalIgnoreCase))
                    {
                        Color wpColor = ParseDrawingColor(compFeat.GetSubValue("wallpaperColor", "#0F2333"), Color.FromArgb(15, 35, 51));
                        wallpaperSettings = new SolidWallpaperSettings(wpColor);
                        result.Changes.Add(new UnattendChangeItem { Category = L("Giao diện", "Appearance"), Label = L("Hình nền", "Wallpaper"), Value = L($"Màu đơn sắc {ColorTranslator.ToHtml(wpColor)}", $"Solid color {ColorTranslator.ToHtml(wpColor)}") });
                    }
                }

                bool leftTaskbar = false;
                TaskbarSearchMode searchMode = TaskbarSearchMode.Box;
                bool hideTaskView = false;
                bool disableWidgets = false;
                bool showAllTray = false;
                bool showEndTask = false;
                IStartPinsSettings startPins = new DefaultStartPinsSettings();
                ITaskbarIcons taskbarIcons = new DefaultTaskbarIcons();
                IStartFolderSettings startFolders = new DefaultStartFolderSettings();
                IEffects visualEffects = new DefaultEffects();

                if (taskbarFeat != null)
                {
                    string align = taskbarFeat.GetSubValue("alignment", "Windows mặc định");
                    leftTaskbar = align.Contains("Căn trái", StringComparison.OrdinalIgnoreCase);
                    result.IsLeftTaskbar = leftTaskbar;

                    string searchVal = taskbarFeat.GetSubValue("searchBox", "Hộp tìm kiếm (Search Box)");
                    searchMode = searchVal switch
                    {
                        var s when s.Contains("Icon", StringComparison.OrdinalIgnoreCase) => TaskbarSearchMode.Icon,
                        var s when s.Contains("Label", StringComparison.OrdinalIgnoreCase) => TaskbarSearchMode.Label,
                        var s when s.Contains("Ẩn", StringComparison.OrdinalIgnoreCase) => TaskbarSearchMode.Hide,
                        _ => TaskbarSearchMode.Box
                    };

                    hideTaskView = taskbarFeat.GetSubBool("hideTaskView", false);
                    disableWidgets = taskbarFeat.GetSubBool("disableWidgets", false);
                    showAllTray = taskbarFeat.GetSubBool("showAllTray", false);
                    showEndTask = taskbarFeat.GetSubBool("showEndTask", false);

                    if (taskbarFeat.GetSubBool("cleanStartPins", false))
                        startPins = new EmptyStartPinsSettings();
                    if (taskbarFeat.GetSubBool("cleanTaskbarIcons", false))
                        taskbarIcons = new EmptyTaskbarIcons();

                    string startFolderMode = taskbarFeat.GetSubValue("startFolders", "Mặc định Windows");
                    if (!startFolderMode.Contains("Mặc định", StringComparison.OrdinalIgnoreCase))
                    {
                        var sfMap = new Dictionary<StartFolder, bool>();
                        bool fullFolders = startFolderMode.Contains("Đầy đủ", StringComparison.OrdinalIgnoreCase);
                        foreach (var sf in _generator.StartFolders.Values)
                        {
                            bool pin = sf.Id == "Settings" || sf.Id == "FileExplorer"
                                || (fullFolders && (sf.Id == "Downloads" || sf.Id == "Documents" || sf.Id == "PersonalFolder"));
                            sfMap[sf] = pin;
                        }
                        startFolders = new CustomStartFolderSettings(sfMap);
                    }

                    string fxVal = taskbarFeat.GetSubValue("effects", "Mặc định Windows");
                    visualEffects = fxVal switch
                    {
                        var s when s.Contains("hiệu năng", StringComparison.OrdinalIgnoreCase) => new BestPerformanceEffects(),
                        var s when s.Contains("đẹp mắt", StringComparison.OrdinalIgnoreCase) => new BestAppearanceEffects(),
                        _ => new DefaultEffects()
                    };

                    result.Changes.Add(new UnattendChangeItem { Category = L("Giao diện", "Appearance"), Label = L("Taskbar & Hiệu ứng", "Taskbar & Effects"), Value = $"{UnattendStudioLocalization.OptionLabel(align)} · Search: {searchMode}" });
                }

                bool showExt = extFeat?.GetSubBool("showExt", true) ?? false;
                bool showHidden = extFeat?.GetSubBool("showHidden", false) ?? false;
                bool classicMenu = extFeat?.GetSubBool("classicMenu", false) ?? false;
                bool launchThisPc = extFeat?.GetSubBool("launchThisPc", false) ?? false;
                bool disablePointerPrecision = extFeat?.GetSubBool("disablePointerPrecision", false) ?? false;
                HideModes hideFilesMode = showHidden ? HideModes.HiddenSystem : HideModes.Hidden;

                IDesktopIconSettings desktopIcons = new DefaultDesktopIconSettings();
                if (extFeat != null)
                {
                    var iconMap = new Dictionary<DesktopIcon, bool>();
                    if (_generator.DesktopIcons.TryGetValue("ThisPC", out var icThisPc)) iconMap[icThisPc] = extFeat.GetSubBool("iconThisPc", true);
                    if (_generator.DesktopIcons.TryGetValue("RecycleBin", out var icRecycle)) iconMap[icRecycle] = extFeat.GetSubBool("iconRecycleBin", true);
                    if (_generator.DesktopIcons.TryGetValue("UserFiles", out var icUser)) iconMap[icUser] = extFeat.GetSubBool("iconUserFiles", false);
                    if (_generator.DesktopIcons.TryGetValue("ControlPanel", out var icControl)) iconMap[icControl] = extFeat.GetSubBool("iconControlPanel", false);
                    if (_generator.DesktopIcons.TryGetValue("Network", out var icNetwork)) iconMap[icNetwork] = extFeat.GetSubBool("iconNetwork", false);
                    desktopIcons = new CustomDesktopIconSettings(iconMap);

                    result.Changes.Add(new UnattendChangeItem
                    {
                        Category = L("Giao diện", "Appearance"),
                        Label = "File Explorer",
                        Value = $"{(showExt ? L("Hiện đuôi file", "Show extensions") : L("Ẩn đuôi file", "Hide extensions"))}{(classicMenu ? L(" · Menu Win 10", " · Win 10 Menu") : "")}{(launchThisPc ? L(" · Mở This PC", " · Open This PC") : "")}"
                    });
                }

                result.SummaryUi = $"Taskbar {(leftTaskbar ? L("Căn trái", "Left") : L("Căn giữa", "Center"))} · {(showExt ? L("Hiện đuôi file", "Show extensions") : L("Ẩn đuôi file", "Hide extensions"))}{(classicMenu ? " · Classic Menu" : "")}";

                // 4. Accounts, AutoLogon, Password Expiration, Lockout & OOBE
                var oobeFeat = GetActive("oobe");
                var localFeat = GetActive("local");
                var autoLogonFeat = GetActive("autologon");

                bool hideOnline = oobeFeat?.GetSubBool("hideOnline", true) ?? true;
                bool hideWireless = oobeFeat?.GetSubBool("hideWireless", false) ?? false;

                string autoLogonMode = autoLogonFeat?.GetSubValue("autoLogonMode", "Tự đăng nhập tài khoản Admin đầu tiên")
                    ?? "Không tự động đăng nhập";
                bool obscurePasswords = autoLogonFeat?.GetSubBool("obscurePasswords", false) ?? false;
                bool unlimitedPwAge = autoLogonFeat?.GetSubBool("unlimitedPwAge", true) ?? false;
                bool disableLockout = autoLogonFeat?.GetSubBool("disableLockout", false) ?? false;

                var accounts = new List<Account>();
                if (localFeat != null && localFeat.ListItems.Count > 0)
                {
                    var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var row in localFeat.ListItems)
                    {
                        row.TryGetValue("username", out string? rawUser);
                        if (string.IsNullOrWhiteSpace(rawUser)) continue;

                        string safeUser = SanitizeUsername(rawUser);
                        if (!seenNames.Add(safeUser))
                        {
                            return FailValidation(result, L("Trùng tên tài khoản", "Duplicate Username"), L($"Tài khoản '{safeUser}' bị lặp lại nhiều hơn 1 lần.", $"Username '{safeUser}' is duplicated."));
                        }
                        if (!string.IsNullOrEmpty(customComputerName) &&
                            string.Equals(safeUser, customComputerName, StringComparison.OrdinalIgnoreCase))
                        {
                            return FailValidation(result, L("Trùng tên máy tính", "Username Matches ComputerName"), L($"Tên tài khoản '{safeUser}' không được trùng với tên máy tính '{customComputerName}'.", $"Username '{safeUser}' cannot match ComputerName '{customComputerName}'."));
                        }

                        row.TryGetValue("displayName", out string? disp);
                        row.TryGetValue("password", out string? pwd);
                        row.TryGetValue("group", out string? grp);
                        string groupConst = string.Equals(grp, "Users", StringComparison.OrdinalIgnoreCase)
                            ? Constants.UsersGroup
                            : Constants.AdministratorsGroup;

                        accounts.Add(new Account(
                            name: safeUser,
                            displayName: string.IsNullOrWhiteSpace(disp) ? safeUser : disp.Trim(),
                            password: pwd ?? string.Empty,
                            group: groupConst
                        ));
                    }
                }

                IAccountSettings accountSettings;
                bool useBuiltinAutoLogon = autoLogonFeat != null &&
                    autoLogonMode.Contains("Administrator ẩn", StringComparison.OrdinalIgnoreCase);

                if (useBuiltinAutoLogon)
                {
                    string builtinPwd = autoLogonFeat!.GetSubValue("builtinPassword", string.Empty);
                    accountSettings = new UnattendedAccountSettings(
                        accounts: accounts.ToImmutableList(),
                        autoLogonSettings: new BuiltinAutoLogonSettings(builtinPwd),
                        obscurePasswords: obscurePasswords
                    );
                    result.SummaryAccount = accounts.Count > 0
                        ? L($"Administrator ẩn + {accounts.Count} Local User", $"Built-in Admin + {accounts.Count} Local User")
                        : L("Administrator ẩn (AutoLogon)", "Built-in Admin (AutoLogon)");
                    result.Changes.Add(new UnattendChangeItem { Category = L("Tài khoản", "Accounts"), Label = "AutoLogon & Users", Value = result.SummaryAccount });
                }
                else if (accounts.Count > 0)
                {
                    if (!accounts.Any(a => a.Group == Constants.AdministratorsGroup))
                    {
                        return FailValidation(result, L("Thiếu tài khoản Administrators", "Missing Administrator Account"), L("Danh sách Local Accounts bắt buộc phải có ít nhất 1 tài khoản thuộc nhóm Administrators.", "Local Accounts must contain at least one account in the Administrators group."));
                    }

                    IAutoLogonSettings autoLogon = autoLogonFeat != null && autoLogonMode.Contains("Admin đầu tiên", StringComparison.OrdinalIgnoreCase)
                        ? new OwnAutoLogonSettings()
                        : new NoneAutoLogonSettings();

                    accountSettings = new UnattendedAccountSettings(
                        accounts: accounts.ToImmutableList(),
                        autoLogonSettings: autoLogon,
                        obscurePasswords: obscurePasswords
                    );

                    string adminNames = string.Join(", ", accounts.Select(a => a.Name));
                    result.SummaryAccount = L($"{accounts.Count} tài khoản ({adminNames})", $"{accounts.Count} account(s) ({adminNames})");
                    result.Changes.Add(new UnattendChangeItem { Category = L("Tài khoản", "Accounts"), Label = "Local Accounts", Value = result.SummaryAccount });
                }
                else
                {
                    accountSettings = hideOnline
                        ? new InteractiveLocalAccountSettings()
                        : new InteractiveMicrosoftAccountSettings();

                    result.SummaryAccount = hideOnline
                        ? L("Tạo tài khoản Local khi cài (OOBE)", "Create Local Account at setup (OOBE)")
                        : L("Đăng nhập Microsoft/Local khi cài", "Microsoft / Local sign-in at setup");
                    result.ValidationItems.Add(new UnattendValidationItem
                    {
                        Level = "info",
                        Title = L("Tài khoản cục bộ: Nhập khi cài đặt (OOBE)", "Local Account: Prompt during OOBE"),
                        Message = L("Windows sẽ dừng ở OOBE để bạn tự nhập tên tài khoản và mật khẩu.", "Windows will stop during OOBE so you can create a user account manually.")
                    });
                }

                IPasswordExpirationSettings pwExpSettings = unlimitedPwAge
                    ? new UnlimitedPasswordExpirationSettings()
                    : new DefaultPasswordExpirationSettings();

                ILockoutSettings lockoutSettings = disableLockout
                    ? new DisableLockoutSettings()
                    : new DefaultLockoutSettings();

                // 5. Security Flags
                var privacyFeat = GetActive("privacy");
                var updatesFeat = GetActive("updates");

                bool preventBitLocker = bypassFeat?.GetSubBool("preventBitLocker", false) ?? false;
                bool disableCoreIsolation = bypassFeat?.GetSubBool("disableCoreIsolation", false) ?? false;
                bool disableStickyKeys = bypassFeat?.GetSubBool("disableStickyKeys", false) ?? false;
                IStickyKeysSettings stickyKeys = disableStickyKeys ? new DisabledStickyKeysSettings() : new DefaultStickyKeysSettings();

                ExpressSettingsMode expressMode = ExpressSettingsMode.Interactive;
                if (oobeFeat != null)
                {
                    string expVal = oobeFeat.GetSubValue("expressMode", "Tắt toàn bộ theo dõi/quảng cáo (Khuyên dùng)");
                    expressMode = expVal switch
                    {
                        var s when s.Contains("Interactive", StringComparison.OrdinalIgnoreCase) => ExpressSettingsMode.Interactive,
                        var s when s.Contains("EnableAll", StringComparison.OrdinalIgnoreCase) => ExpressSettingsMode.EnableAll,
                        _ => ExpressSettingsMode.DisableAll
                    };
                }
                if (privacyFeat != null && privacyFeat.GetSubValue("telemetry").Contains("Hạn chế chẩn đoán", StringComparison.OrdinalIgnoreCase))
                {
                    expressMode = ExpressSettingsMode.DisableAll;
                }

                bool disableBing = privacyFeat?.GetSubBool("disableBing", false) ?? false;
                bool disableUac = privacyFeat?.GetSubBool("disableUac", false) ?? false;
                bool disableSmartScreen = privacyFeat?.GetSubBool("disableSmartScreen", false) ?? false;
                bool allowPsScripts = privacyFeat?.GetSubBool("allowPsScripts", false) ?? false;
                bool enableLongPaths = privacyFeat?.GetSubBool("enableLongPaths", false) ?? false;
                bool enableRdp = privacyFeat?.GetSubBool("enableRdp", false) ?? false;
                bool disableWpbt = privacyFeat?.GetSubBool("disableWpbt", false) ?? false;
                bool disableLastAccess = privacyFeat?.GetSubBool("disableLastAccess", false) ?? false;
                bool enableProcessAudit = privacyFeat?.GetSubBool("enableProcessAudit", false) ?? false;
                IProcessAuditSettings processAuditSettings = enableProcessAudit
                    ? new EnabledProcessAuditSettings(IncludeCommandLine: true)
                    : new DisabledProcessAuditSettings();

                bool disableUpdates = updatesFeat?.GetSubBool("disableUpdates", false) ?? false;
                bool preventAutoReboot = updatesFeat?.GetSubBool("preventAutoReboot", false) ?? false;
                bool disableFastStartup = updatesFeat?.GetSubBool("disableFastStartup", false) ?? false;
                bool disableSystemRestore = updatesFeat?.GetSubBool("disableSystemRestore", false) ?? false;
                bool deleteWindowsOld = updatesFeat?.GetSubBool("deleteWindowsOld", false) ?? false;
                bool turnOffSounds = updatesFeat?.GetSubBool("turnOffSounds", false) ?? false;
                bool disableAutoRestartSignOn = updatesFeat?.GetSubBool("disableAutoRestartSignOn", false) ?? false;
                bool enableNumLock = updatesFeat?.GetSubBool("enableNumLock", false) ?? false;
                ILockKeySettings lockKeySettings = enableNumLock
                    ? new ConfigureLockKeySettings(
                        CapsLock: new LockKeySetting(LockKeyInitial.Off, LockKeyBehavior.Toggle),
                        NumLock: new LockKeySetting(LockKeyInitial.On, LockKeyBehavior.Toggle),
                        ScrollLock: new LockKeySetting(LockKeyInitial.Off, LockKeyBehavior.Toggle))
                    : new SkipLockKeySettings();

                string onText = L("Bật", "On");
                string offText = L("Tắt", "Off");
                string yesText = L("Có", "Yes");
                string noText = L("Không", "No");

                if (bypassFeat != null)
                    result.Changes.Add(new UnattendChangeItem { Category = L("Bảo mật", "Security"), Label = "Bypass & BitLocker", Value = $"TPM Bypass: {(bypassReq ? onText : offText)} · BitLocker Block: {(preventBitLocker ? onText : offText)}" });
                if (privacyFeat != null)
                    result.Changes.Add(new UnattendChangeItem { Category = L("Bảo mật", "Security"), Label = L("Quyền riêng tư & Hệ thống", "Privacy & System"), Value = $"Express: {expressMode} · UAC: {(disableUac ? offText : onText)} · RDP: {(enableRdp ? onText : offText)}{(disableWpbt ? " · NoWPBT" : "")}" });
                if (updatesFeat != null && (disableUpdates || preventAutoReboot || disableFastStartup || disableSystemRestore || deleteWindowsOld || turnOffSounds || enableNumLock || disableAutoRestartSignOn))
                    result.Changes.Add(new UnattendChangeItem { Category = L("Bảo mật", "Security"), Label = L("Update & Nguồn/Đĩa", "Updates & Power/Disk"), Value = $"{L("Tắt Update", "Disable Updates")}: {(disableUpdates ? yesText : noText)} · {L("Tắt FastStartup", "Disable FastStartup")}: {(disableFastStartup ? yesText : noText)}{(enableNumLock ? " · NumLock On" : "")}" });

                if (disableUac || disableSmartScreen)
                {
                    result.ValidationItems.Add(new UnattendValidationItem
                    {
                        Level = "warn",
                        Title = L("Lưu ý bảo mật (UAC / SmartScreen)", "Security Notice (UAC / SmartScreen)"),
                        Message = L("Bạn đang tắt UAC hoặc SmartScreen. Chỉ nên dùng cho máy thử nghiệm hoặc người dùng có kinh nghiệm.", "UAC or SmartScreen is disabled. Recommended only for test environments or experienced users.")
                    });
                }

                // 6. Network / Wi-Fi
                var wifiFeat = GetActive("wifi");
                var domainFeat = GetActive("domain");
                var netOtherFeat = GetActive("netother");

                bool bypassNetwork = (netOtherFeat?.BoolValue ?? false) || (oobeFeat != null && hideOnline);
                if (bypassNetwork)
                {
                    result.Changes.Add(new UnattendChangeItem { Category = L("Mạng & OOBE", "Network & OOBE"), Label = L("BypassNRO (Không ép mạng)", "BypassNRO (Skip network check)"), Value = L("Đã bật", "Enabled") });
                }

                IWifiSettings wifiSettings = hideWireless ? new SkipWifiSettings() : new InteractiveWifiSettings();
                if (wifiFeat != null)
                {
                    string wifiMode = wifiFeat.GetSubValue("mode", "Hỏi khi cài đặt (Interactive)");
                    if (wifiMode.Contains("Skip", StringComparison.OrdinalIgnoreCase))
                    {
                        wifiSettings = new SkipWifiSettings();
                        result.Changes.Add(new UnattendChangeItem { Category = L("Mạng & OOBE", "Network & OOBE"), Label = "Wi-Fi", Value = L("Bỏ qua thiết lập Wi-Fi", "Skip Wi-Fi setup") });
                    }
                    else if (wifiMode.Contains("Nạp sẵn", StringComparison.OrdinalIgnoreCase))
                    {
                        string ssid = wifiFeat.GetSubValue("ssid", "").Trim();
                        if (string.IsNullOrWhiteSpace(ssid))
                        {
                            return FailValidation(result, L("Thiếu tên mạng Wi-Fi (SSID)", "Missing Wi-Fi SSID"), L("Bạn đã chọn nạp sẵn Wi-Fi nhưng chưa nhập tên SSID.", "Preload Wi-Fi profile is selected, but SSID is empty."));
                        }

                        string authStr = wifiFeat.GetSubValue("auth", "WPA2-Personal");
                        WifiAuthentications auth = authStr switch
                        {
                            "WPA3-Personal" => WifiAuthentications.WPA3SAE,
                            "Open" => WifiAuthentications.Open,
                            _ => WifiAuthentications.WPA2PSK
                        };
                        string wifiPwd = auth == WifiAuthentications.Open ? string.Empty : wifiFeat.GetSubValue("password", string.Empty);
                        if (auth != WifiAuthentications.Open && wifiPwd.Length < 8)
                        {
                            return FailValidation(result, L("Mật khẩu Wi-Fi quá ngắn", "Wi-Fi Password Too Short"), L("Mật khẩu WPA2/WPA3-Personal phải có ít nhất 8 ký tự (hoặc chọn Open).", "WPA2/WPA3-Personal password must be at least 8 characters (or select Open)."));
                        }

                        bool wifiHidden = wifiFeat.GetSubBool("hidden", false);
                        wifiSettings = new ParameterizedWifiSettings(ssid, wifiPwd, ConnectAutomatically: true, Authentication: auth, NonBroadcast: wifiHidden);
                        result.Changes.Add(new UnattendChangeItem { Category = L("Mạng & OOBE", "Network & OOBE"), Label = L("Wi-Fi nạp sẵn", "Preloaded Wi-Fi"), Value = $"{ssid} ({authStr})" });
                    }
                }
                else if (hideWireless)
                {
                    result.Changes.Add(new UnattendChangeItem { Category = L("Mạng & OOBE", "Network & OOBE"), Label = L("Màn hình Wi-Fi OOBE", "OOBE Wi-Fi Screen"), Value = L("Bỏ qua (Skip)", "Skip") });
                }

                var componentsBuilder = ImmutableDictionary.CreateBuilder<ComponentAndPass, string>();
                if (domainFeat != null && !string.IsNullOrWhiteSpace(domainFeat.CurrentValue))
                {
                    string workgroup = SanitizeComputerName(domainFeat.CurrentValue);
                    componentsBuilder.Add(
                        new ComponentAndPass("Microsoft-Windows-UnattendedJoin", Pass.specialize),
                        $"<Identification><JoinWorkgroup>{SecurityElement.Escape(workgroup)}</JoinWorkgroup></Identification>");
                    result.Changes.Add(new UnattendChangeItem
                    {
                        Category = L("Mạng & OOBE", "Network & OOBE"),
                        Label = "Workgroup",
                        Value = workgroup
                    });
                }

                // 7. Apps: Bloatware Checklist, OneDrive, App Suggestions, Edge Tweaks
                var removeAppsFeat = GetActive("removeapps");
                var oneDriveFeat = GetActive("onedrive");
                var officeFeat = GetActive("office");

                var bloatwares = new List<Bloatware>();
                if (removeAppsFeat != null)
                {
                    foreach (var opt in removeAppsFeat.ChecklistOptions.Where(o => o.IsChecked))
                    {
                        if (_generator.Bloatwares.TryGetValue(opt.Id, out var bw))
                        {
                            bloatwares.Add(bw);
                        }
                    }
                }

                if (oneDriveFeat != null && oneDriveFeat.GetSubBool("removeOneDrive", false))
                {
                    if (_generator.Bloatwares.TryGetValue("RemoveOneDrive", out var oneDriveBw))
                    {
                        bloatwares.Add(oneDriveBw);
                    }
                }

                if (officeFeat != null && officeFeat.GetSubBool("removeOfficeHub", false))
                {
                    if (_generator.Bloatwares.TryGetValue("RemoveOffice365", out var officeBw))
                    {
                        bloatwares.Add(officeBw);
                    }
                }

                bool disableAppSuggestions = oneDriveFeat?.GetSubBool("disableAppSuggestions", false) ?? false;
                bool preventDeviceApps = oneDriveFeat?.GetSubBool("preventDeviceApps", false) ?? false;

                bool hideEdgeFre = officeFeat?.GetSubBool("hideEdgeFre", false) ?? false;
                bool disableEdgeBoost = officeFeat?.GetSubBool("disableEdgeBoost", false) ?? false;
                bool makeEdgeUninstallable = officeFeat?.GetSubBool("makeEdgeUninstallable", false) ?? false;
                bool deleteEdgeShortcut = officeFeat?.GetSubBool("deleteEdgeShortcut", false) ?? false;

                if (bloatwares.Count > 0)
                {
                    result.SummaryApps = L($"Gỡ {bloatwares.Count} ứng dụng / gói tích hợp", $"Remove {bloatwares.Count} built-in apps / packages");
                    result.Changes.Add(new UnattendChangeItem { Category = L("Ứng dụng", "Apps"), Label = L("Gỡ Bloatware", "Remove Bloatware"), Value = L($"{bloatwares.Count} ứng dụng", $"{bloatwares.Count} app(s)") });
                }
                if (hideEdgeFre || disableEdgeBoost || makeEdgeUninstallable || deleteEdgeShortcut)
                {
                    result.Changes.Add(new UnattendChangeItem
                    {
                        Category = L("Ứng dụng", "Apps"),
                        Label = "Microsoft Edge",
                        Value = $"HideFRE: {(hideEdgeFre ? onText : offText)} · Uninstallable: {(makeEdgeUninstallable ? onText : offText)}"
                    });
                }

                // 8. Scripts & VM Tools
                var firstLogonFeat = GetActive("firstlogon");
                var runSyncFeat = GetActive("runsync");
                var extXmlFeat = GetActive("extensionsxml");

                var scripts = new List<Script>();
                if (firstLogonFeat != null)
                {
                    foreach (var row in firstLogonFeat.ListItems)
                    {
                        row.TryGetValue("content", out string? content);
                        if (string.IsNullOrWhiteSpace(content)) continue;

                        row.TryGetValue("phase", out string? phaseStr);
                        row.TryGetValue("type", out string? typeStr);

                        ScriptPhase phase = (phaseStr ?? "") switch
                        {
                            var p when p.StartsWith("System", StringComparison.OrdinalIgnoreCase) => ScriptPhase.System,
                            var p when p.StartsWith("DefaultUser", StringComparison.OrdinalIgnoreCase) => ScriptPhase.DefaultUser,
                            var p when p.StartsWith("UserOnce", StringComparison.OrdinalIgnoreCase) => ScriptPhase.UserOnce,
                            _ => ScriptPhase.FirstLogon
                        };

                        ScriptType sType = (typeStr ?? "") switch
                        {
                            var t when t.Contains("PowerShell", StringComparison.OrdinalIgnoreCase) => ScriptType.Ps1,
                            var t when t.Contains("Registry", StringComparison.OrdinalIgnoreCase) => ScriptType.Reg,
                            var t when t.Contains("VBScript", StringComparison.OrdinalIgnoreCase) => ScriptType.Vbs,
                            _ => ScriptType.Cmd
                        };

                        if (phase == ScriptPhase.DefaultUser && sType == ScriptType.Vbs)
                        {
                            return FailValidation(result, L("Loại script không hợp lệ ở DefaultUser", "Invalid Script Type in DefaultUser"), L("Giai đoạn DefaultUser không hỗ trợ VBScript (.vbs). Hãy đổi sang Cmd, PowerShell hoặc Registry.", "DefaultUser phase does not support VBScript (.vbs). Switch to Cmd, PowerShell or Registry."));
                        }

                        scripts.Add(new Script(content.Trim(), phase, sType));
                    }
                }

                if (extXmlFeat != null && !string.IsNullOrWhiteSpace(extXmlFeat.CurrentValue))
                {
                    scripts.Add(new Script(extXmlFeat.CurrentValue.Trim(), ScriptPhase.FirstLogon, ScriptType.Ps1));
                }

                bool hidePsWindows = runSyncFeat?.GetSubBool("hidePsWindows", true) ?? true;
                bool restartExplorer = runSyncFeat?.GetSubBool("restartExplorer", false) ?? false;
                bool vmwareTools = runSyncFeat?.GetSubBool("vmware", false) ?? false;
                bool vboxTools = runSyncFeat?.GetSubBool("vbox", false) ?? false;
                bool virtioTools = runSyncFeat?.GetSubBool("virtio", false) ?? false;
                bool parallelsTools = runSyncFeat?.GetSubBool("parallels", false) ?? false;

                if (scripts.Count > 0)
                {
                    result.SummaryScripts = L($"{scripts.Count} script tự động", $"{scripts.Count} automated script(s)");
                    result.Changes.Add(new UnattendChangeItem { Category = "Scripts", Label = L("Danh sách Script", "Script List"), Value = L($"{scripts.Count} khối lệnh", $"{scripts.Count} block(s)") });
                }
                if (vmwareTools || vboxTools || virtioTools || parallelsTools)
                {
                    result.Changes.Add(new UnattendChangeItem { Category = "Scripts", Label = "VM Guest Tools", Value = L("Đã chọn tự cài driver máy ảo", "Auto-install VM guest drivers") });
                }

                // When UnattendedAccountSettings uses NoneAutoLogonSettings, FirstLogonScript cannot run to delete Panther files,
                // so Schneegans requires KeepSensitiveFiles = true.
                bool keepSensitiveFiles = accountSettings is UnattendedAccountSettings uasCheck
                    && uasCheck.AutoLogonSettings is NoneAutoLogonSettings;
                if (keepSensitiveFiles)
                {
                    result.ValidationItems.Add(new UnattendValidationItem
                    {
                        Level = "info",
                        Title = L("Lưu ý tự động đăng nhập (AutoLogon)", "AutoLogon Note"),
                        Message = L("Vì bạn tạo tài khoản cục bộ nhưng không bật AutoLogon, các tệp unattend tạm trong C:\\Windows\\Panther sẽ được giữ lại (KeepSensitiveFiles = true).", "Because local accounts are created without AutoLogon, temporary unattend files in C:\\Windows\\Panther are preserved (KeepSensitiveFiles = true).")
                    });
                }

                // Assemble Configuration
                var config = Configuration.Default with
                {
                    ProcessorArchitectures = archSet.ToImmutableHashSet(),
                    Components = componentsBuilder.ToImmutable(),
                    LanguageSettings = langSettings,
                    AccountSettings = accountSettings,
                    KeepSensitiveFiles = keepSensitiveFiles,
                    PasswordExpirationSettings = pwExpSettings,
                    LockoutSettings = lockoutSettings,
                    ProcessAuditSettings = processAuditSettings,
                    LockKeySettings = lockKeySettings,
                    ComputerNameSettings = compSettings,
                    TimeZoneSettings = timeZoneSettings,
                    WifiSettings = wifiSettings,
                    ColorSettings = colorSettings,
                    WallpaperSettings = wallpaperSettings,
                    Effects = visualEffects,
                    DesktopIcons = desktopIcons,
                    StartPinsSettings = startPins,
                    StartFolderSettings = startFolders,
                    TaskbarIcons = taskbarIcons,
                    StickyKeysSettings = stickyKeys,
                    Bloatwares = bloatwares.ToImmutableList(),
                    ExpressSettings = expressMode,
                    BypassNetworkCheck = bypassNetwork,
                    PreventDeviceEncryption = preventBitLocker,
                    DisableCoreIsolation = disableCoreIsolation,
                    ClassicContextMenu = classicMenu,
                    LeftTaskbar = leftTaskbar,
                    TaskbarSearch = searchMode,
                    HideTaskViewButton = hideTaskView,
                    DisableWidgets = disableWidgets,
                    ShowAllTrayIcons = showAllTray,
                    ShowEndTask = showEndTask,
                    ShowFileExtensions = showExt,
                    HideFiles = hideFilesMode,
                    LaunchToThisPC = launchThisPc,
                    DisablePointerPrecision = disablePointerPrecision,
                    DisableBingResults = disableBing,
                    DisableUac = disableUac,
                    DisableSmartScreen = disableSmartScreen,
                    AllowPowerShellScripts = allowPsScripts,
                    EnableLongPaths = enableLongPaths,
                    EnableRemoteDesktop = enableRdp,
                    DisableWpbt = disableWpbt,
                    DisableLastAccess = disableLastAccess,
                    DisableWindowsUpdate = disableUpdates,
                    PreventAutomaticReboot = preventAutoReboot,
                    DisableAutomaticRestartSignOn = disableAutoRestartSignOn,
                    DisableFastStartup = disableFastStartup,
                    DisableSystemRestore = disableSystemRestore,
                    DeleteWindowsOld = deleteWindowsOld,
                    TurnOffSystemSounds = turnOffSounds,
                    DisableAppSuggestions = disableAppSuggestions,
                    PreventDeviceApps = preventDeviceApps,
                    HideEdgeFre = hideEdgeFre,
                    DisableEdgeStartupBoost = disableEdgeBoost,
                    MakeEdgeUninstallable = makeEdgeUninstallable,
                    DeleteEdgeDesktopIcon = deleteEdgeShortcut,
                    HidePowerShellWindows = hidePsWindows,
                    VMwareTools = vmwareTools,
                    VBoxGuestAdditions = vboxTools,
                    VirtIoGuestTools = virtioTools,
                    ParallelsTools = parallelsTools,
                    ActivationKey = activationKey,
                    PESettings = peSettings,
                    ScriptSettings = new ScriptSettings(Scripts: scripts, RestartExplorer: restartExplorer)
                };

                XmlDocument xmlDoc = _generator.GenerateXml(config);
                byte[] xmlBytes = UnattendGenerator.Serialize(xmlDoc);
                string xmlContent = Encoding.ASCII.GetString(xmlBytes);

                result.Config = config;
                result.XmlBytes = xmlBytes;
                result.XmlContent = xmlContent;
                result.IsSuccess = true;

                result.ValidationItems.Insert(0, new UnattendValidationItem
                {
                    Level = "success",
                    Title = L("Kiểm tra Schema autounattend.xsd thành công", "Schema autounattend.xsd Validation Passed"),
                    Message = L($"Đã sinh tệp XML hợp lệ từ lõi Schneegans.Unattend ({result.Changes.Count} thiết lập tùy chỉnh).", $"Generated valid XML via Schneegans.Unattend engine ({result.Changes.Count} custom setting(s)).")
                });
            }
            catch (ConfigurationException cex)
            {
                return FailValidation(result, L("Cấu hình chưa hợp lệ", "Invalid Configuration"), cex.Message);
            }
            catch (Exception ex)
            {
                return FailValidation(result, L("Lỗi khi sinh XML", "XML Generation Error"), ex.Message);
            }

            return result;
        }

        public UnattendImportResult ImportXml(
            string xmlContent,
            IList<UnattendCategoryItem> categories,
            IList<UnattendFeatureItem> features)
        {
            var doc = XDocument.Parse(xmlContent);
            if (doc.Root == null || !doc.Root.Name.LocalName.Equals("unattend", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(L("Tệp XML không có thẻ gốc <unattend> hợp lệ.", "XML file does not contain a valid <unattend> root element."));
            }

            var importResult = new UnattendImportResult();
            var identifiedCats = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            UnattendFeatureItem? GetFeat(string id) => features.FirstOrDefault(f => f.Id == id);
            void MarkCat(string catId) => identifiedCats.Add(catId);
            void EnableFeat(string featId)
            {
                var f = GetFeat(featId);
                if (f != null)
                {
                    f.IsEnabled = true;
                    MarkCat(f.CategoryId);
                    importResult.RestoredSettingCount++;
                }
            }

            string MatchOption(List<string> options, string codeOrText)
            {
                if (string.IsNullOrWhiteSpace(codeOrText)) return options.FirstOrDefault() ?? "";
                string trimmed = codeOrText.Trim();
                return options.FirstOrDefault(o => o.StartsWith(trimmed + " —", StringComparison.OrdinalIgnoreCase))
                    ?? options.FirstOrDefault(o => o.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
                    ?? options.FirstOrDefault(o => o.Contains(trimmed, StringComparison.OrdinalIgnoreCase))
                    ?? options.FirstOrDefault()
                    ?? "";
            }

            IEnumerable<XElement> ElementsNamed(string localName, XContainer? scope = null) =>
                (scope ?? doc).Descendants().Where(e => e.Name.LocalName.Equals(localName, StringComparison.OrdinalIgnoreCase));

            XElement? PassNode(string pass) =>
                doc.Root.Elements().FirstOrDefault(e =>
                    e.Name.LocalName.Equals("settings", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals((string?)e.Attribute("pass"), pass, StringComparison.OrdinalIgnoreCase));

            // Collect embedded File blocks (<File path="...">content</File>) if generated by Schneegans
            var embeddedFiles = ElementsNamed("File")
                .Select(f => new { Path = (string?)f.Attribute("path") ?? "", Content = f.Value ?? "" })
                .Where(f => !string.IsNullOrEmpty(f.Path))
                .ToList();
            string allScriptsText = xmlContent + "\n" + string.Join("\n", embeddedFiles.Select(f => f.Content));

            // Reset categories & features cleanly before applying imported values
            foreach (var c in categories) c.IsSelected = false;
            foreach (var f in features) f.IsEnabled = false;

            // 1. CPU Architectures
            var archAttrValues = ElementsNamed("component")
                .Select(c => (string?)c.Attribute("processorArchitecture"))
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Select(v => v!.Trim().ToLowerInvariant())
                .ToHashSet();
            if (archAttrValues.Count > 0)
            {
                var archFeat = GetFeat("arch");
                if (archFeat != null)
                {
                    string chosenArch = archAttrValues.Contains("amd64")
                        ? "amd64"
                        : archAttrValues.Contains("arm64") ? "arm64" : "x86";
                    archFeat.CurrentValue = MatchOption(archFeat.SelectOptions, chosenArch);
                    EnableFeat("arch");
                    importResult.Highlights.Add(L($"Kiến trúc CPU: {chosenArch}", $"CPU Architecture: {chosenArch}"));
                }
            }

            // 2. Language, Locales & TimeZone (ưu tiên pass oobeSystem trước nếu có vì windowsPE thường dùng en-US/0409)
            var oobePassNode = PassNode("oobeSystem");
            var uiLangElem = ElementsNamed("UILanguage", oobePassNode).FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Value))
                          ?? ElementsNamed("UILanguage").FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Value));
            if (uiLangElem != null)
            {
                var uiFeat = GetFeat("uiLang");
                if (uiFeat != null)
                {
                    uiFeat.CurrentValue = MatchOption(uiFeat.SelectOptions, uiLangElem.Value);
                    EnableFeat("uiLang");
                    importResult.Highlights.Add(L($"Ngôn ngữ: {uiLangElem.Value.Trim()}", $"UI Language: {uiLangElem.Value.Trim()}"));
                }
            }

            var userLocaleElem = ElementsNamed("UserLocale", oobePassNode).FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Value))
                              ?? ElementsNamed("UserLocale").FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Value));
            var inputLocaleElem = ElementsNamed("InputLocale", oobePassNode).FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Value))
                               ?? ElementsNamed("InputLocale").FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Value));
            if (userLocaleElem != null || inputLocaleElem != null)
            {
                var regFeat = GetFeat("region");
                if (regFeat != null)
                {
                    if (userLocaleElem != null)
                    {
                        var opts = regFeat.SubFields.First(s => s.Key == "locale").SelectOptions;
                        regFeat.SetSubValue("locale", MatchOption(opts, userLocaleElem.Value));
                    }

                    if (inputLocaleElem != null)
                    {
                        var pairs = inputLocaleElem.Value.Split(';', StringSplitOptions.RemoveEmptyEntries);
                        if (pairs.Length > 0)
                        {
                            string kbd1 = pairs[0].Contains(':') ? pairs[0].Split(':')[1] : pairs[0];
                            var kbdOpts = regFeat.SubFields.First(s => s.Key == "keyboard").SelectOptions;
                            regFeat.SetSubValue("keyboard", MatchOption(kbdOpts, kbd1));
                        }
                        if (pairs.Length > 1)
                        {
                            regFeat.SetSubBool("enableSecond", true);
                            string[] p2 = pairs[1].Split(':');
                            if (p2.Length == 2)
                            {
                                var loc2Opts = regFeat.SubFields.First(s => s.Key == "locale2").SelectOptions;
                                var kbdOpts = regFeat.SubFields.First(s => s.Key == "keyboard2").SelectOptions;
                                regFeat.SetSubValue("locale2", MatchOption(loc2Opts, p2[0]));
                                regFeat.SetSubValue("keyboard2", MatchOption(kbdOpts, p2[1]));
                            }
                        }
                        if (pairs.Length > 2)
                        {
                            regFeat.SetSubBool("enableThird", true);
                            string[] p3 = pairs[2].Split(':');
                            if (p3.Length == 2)
                            {
                                var loc3Opts = regFeat.SubFields.First(s => s.Key == "locale3").SelectOptions;
                                var kbdOpts = regFeat.SubFields.First(s => s.Key == "keyboard3").SelectOptions;
                                regFeat.SetSubValue("locale3", MatchOption(loc3Opts, p3[0]));
                                regFeat.SetSubValue("keyboard3", MatchOption(kbdOpts, p3[1]));
                            }
                        }
                    }

                    var geoMatch = Regex.Match(allScriptsText, @"Set-WinHomeLocation\s+-GeoId\s+(\d+)", RegexOptions.IgnoreCase);
                    if (geoMatch.Success)
                    {
                        var geoOpts = regFeat.SubFields.First(s => s.Key == "geo").SelectOptions;
                        regFeat.SetSubValue("geo", MatchOption(geoOpts, geoMatch.Groups[1].Value));
                    }

                    EnableFeat("region");
                }
            }

            var tzElem = ElementsNamed("TimeZone").FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Value));
            if (tzElem != null)
            {
                var tzFeat = GetFeat("timezone");
                if (tzFeat != null)
                {
                    tzFeat.CurrentValue = MatchOption(tzFeat.SelectOptions, tzElem.Value);
                    EnableFeat("timezone");
                    importResult.Highlights.Add(L($"Múi giờ: {tzElem.Value.Trim()}", $"Time Zone: {tzElem.Value.Trim()}"));
                }
            }

            // 3. Setup: ProductKey / Disk (chỉ đọc <Key> và <WillShowUI> nằm trong <ProductKey> để tránh nhầm <MetaData><Key>/IMAGE/INDEX</Key>)
            var productKeyNode = ElementsNamed("ProductKey", PassNode("windowsPE")).FirstOrDefault()
                              ?? ElementsNamed("ProductKey").FirstOrDefault();
            var keyElem = productKeyNode != null
                ? ElementsNamed("Key", productKeyNode).FirstOrDefault()
                : null;
            var willShowUiElem = productKeyNode != null
                ? ElementsNamed("WillShowUI", productKeyNode).FirstOrDefault()
                : null;
            var prodFeat = GetFeat("product");
            if (prodFeat != null && (keyElem != null || willShowUiElem != null))
            {
                string keyVal = keyElem?.Value.Trim() ?? "";
                string uiVal = willShowUiElem?.Value.Trim() ?? "";

                if (uiVal.Equals("Never", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(keyVal))
                {
                    prodFeat.SetSubValue("editionMode", "Lấy key từ BIOS/Firmware (UEFI)");
                    EnableFeat("product");
                }
                else if (!string.IsNullOrEmpty(keyVal) && keyVal != "00000-00000-00000-00000-00000")
                {
                    var matchedEd = _generator.WindowsEditions.Values.FirstOrDefault(ed =>
                        string.Equals(ed.ProductKey, keyVal, StringComparison.OrdinalIgnoreCase));
                    if (matchedEd != null)
                    {
                        prodFeat.SetSubValue("editionMode", "Chọn sẵn Windows Edition (Generic Key)");
                        var edOpts = prodFeat.SubFields.First(s => s.Key == "edition").SelectOptions;
                        prodFeat.SetSubValue("edition", MatchOption(edOpts, matchedEd.Id));
                    }
                    else
                    {
                        prodFeat.SetSubValue("editionMode", "Nhập Product Key thủ công");
                        prodFeat.SetSubValue("productKey", keyVal);
                    }
                    EnableFeat("product");
                }
            }

            var peCmdFile = embeddedFiles.FirstOrDefault(f => f.Path.EndsWith("pe.cmd", StringComparison.OrdinalIgnoreCase));
            var diskFeat = GetFeat("disk");
            if (peCmdFile != null)
            {
                if (diskFeat != null)
                {
                    bool hasAutoDisk = peCmdFile.Content.Contains("CONVERT GPT", StringComparison.OrdinalIgnoreCase)
                        || peCmdFile.Content.Contains("CONVERT MBR", StringComparison.OrdinalIgnoreCase);
                    if (hasAutoDisk)
                    {
                        diskFeat.SetSubValue("mode", "Tự động xóa đĩa & chia phân vùng (GPT/MBR)");
                        diskFeat.SetSubValue("layout", peCmdFile.Content.Contains("CONVERT MBR", StringComparison.OrdinalIgnoreCase)
                            ? "MBR (Legacy BIOS)"
                            : "GPT (UEFI - Khuyên dùng)");
                        var diskIdxMatch = Regex.Match(peCmdFile.Content, @"SELECT\s+DISK=(\d+)", RegexOptions.IgnoreCase);
                        if (diskIdxMatch.Success)
                            diskFeat.SetSubValue("diskIndex", diskIdxMatch.Groups[1].Value);
                        else if (peCmdFile.Content.Contains("TargetDisk", StringComparison.OrdinalIgnoreCase))
                            diskFeat.SetSubValue("diskIndex", "auto");
                        diskFeat.SetSubBool("compactOs", peCmdFile.Content.Contains("/Compact", StringComparison.OrdinalIgnoreCase));
                        EnableFeat("disk");
                    }
                }

                if (prodFeat != null)
                {
                    var imgIdxMatch = Regex.Match(peCmdFile.Content, @"IMG_PARAM=/Index:(\d+)", RegexOptions.IgnoreCase);
                    if (imgIdxMatch.Success)
                    {
                        prodFeat.SetSubValue("editionMode", "Chọn theo số Index trong WIM (install.wim)");
                        prodFeat.SetSubValue("imageIndex", imgIdxMatch.Groups[1].Value);
                        EnableFeat("product");
                    }
                    if (peCmdFile.Content.Contains("WinDefend", StringComparison.OrdinalIgnoreCase))
                    {
                        prodFeat.SetSubBool("disableDefenderPe", true);
                        EnableFeat("product");
                    }
                    if (peCmdFile.Content.Contains("NtfsDisable8dot3NameCreation", StringComparison.OrdinalIgnoreCase))
                    {
                        prodFeat.SetSubBool("disable8Dot3", true);
                        EnableFeat("product");
                    }
                }
            }

            // 4. Accounts, AutoLogon & OOBE
            var localAccountNodes = ElementsNamed("LocalAccount").ToList();
            var localFeat = GetFeat("local");
            if (localFeat != null)
            {
                localFeat.ListItems.Clear();
                if (localAccountNodes.Count > 0)
                {
                    foreach (var accNode in localAccountNodes)
                    {
                        string uname = accNode.Elements().FirstOrDefault(e => e.Name.LocalName == "Name")?.Value.Trim() ?? "";
                        if (string.IsNullOrEmpty(uname)) continue;
                        string dname = accNode.Elements().FirstOrDefault(e => e.Name.LocalName == "DisplayName")?.Value.Trim() ?? uname;
                        string grp = accNode.Elements().FirstOrDefault(e => e.Name.LocalName == "Group")?.Value.Trim() ?? "Administrators";
                        var pwdNode = accNode.Elements().FirstOrDefault(e => e.Name.LocalName == "Password");
                        bool isPlain = pwdNode?.Elements().FirstOrDefault(e => e.Name.LocalName == "PlainText")?.Value.Equals("true", StringComparison.OrdinalIgnoreCase) ?? true;
                        string pwdVal = isPlain ? (pwdNode?.Elements().FirstOrDefault(e => e.Name.LocalName == "Value")?.Value ?? "") : "";

                        localFeat.ListItems.Add(new Dictionary<string, string>
                        {
                            ["username"] = uname,
                            ["displayName"] = dname,
                            ["password"] = pwdVal,
                            ["group"] = grp.Contains("User", StringComparison.OrdinalIgnoreCase) && !grp.Contains("Admin", StringComparison.OrdinalIgnoreCase) ? "Users" : "Administrators"
                        });
                    }
                    EnableFeat("local");
                    importResult.Highlights.Add(L($"Tài khoản Local: {localFeat.ListItems.Count} user", $"Local Accounts: {localFeat.ListItems.Count} user(s)"));
                }
            }

            var autoLogonNode = ElementsNamed("AutoLogon").FirstOrDefault();
            var autoFeat = GetFeat("autologon");
            if (autoFeat != null)
            {
                if (autoLogonNode != null)
                {
                    string autoUser = autoLogonNode.Elements().FirstOrDefault(e => e.Name.LocalName == "Username")?.Value.Trim() ?? "";
                    bool enabled = autoLogonNode.Elements().FirstOrDefault(e => e.Name.LocalName == "Enabled")?.Value.Equals("true", StringComparison.OrdinalIgnoreCase) ?? false;
                    if (enabled && autoUser.Equals("Administrator", StringComparison.OrdinalIgnoreCase))
                        autoFeat.SetSubValue("autoLogonMode", "Bật Administrator ẩn và tự đăng nhập");
                    else if (enabled)
                        autoFeat.SetSubValue("autoLogonMode", "Tự đăng nhập tài khoản Admin đầu tiên");
                    else
                        autoFeat.SetSubValue("autoLogonMode", "Không tự động đăng nhập");

                    bool obscure = autoLogonNode.Descendants().Any(e => e.Name.LocalName == "PlainText" && e.Value.Equals("false", StringComparison.OrdinalIgnoreCase));
                    autoFeat.SetSubBool("obscurePasswords", obscure);
                    EnableFeat("autologon");
                }
                if (allScriptsText.Contains("/maxpwage:UNLIMITED", StringComparison.OrdinalIgnoreCase))
                {
                    autoFeat.SetSubBool("unlimitedPwAge", true);
                    EnableFeat("autologon");
                }
                if (allScriptsText.Contains("/lockoutthreshold:0", StringComparison.OrdinalIgnoreCase))
                {
                    autoFeat.SetSubBool("disableLockout", true);
                    EnableFeat("autologon");
                }
            }

            var oobeNode = ElementsNamed("OOBE").FirstOrDefault();
            var oobeFeat = GetFeat("oobe");
            if (oobeNode != null && oobeFeat != null)
            {
                string protectPc = oobeNode.Elements().FirstOrDefault(e => e.Name.LocalName == "ProtectYourPC")?.Value.Trim() ?? "";
                oobeFeat.SetSubValue("expressMode", protectPc switch
                {
                    "3" => "Tắt toàn bộ theo dõi/quảng cáo (Khuyên dùng)",
                    "1" => "Bật mặc định (EnableAll)",
                    _ => "Hỏi khi cài đặt (Interactive)"
                });
                oobeFeat.SetSubBool("hideOnline", oobeNode.Elements().Any(e => e.Name.LocalName == "HideOnlineAccountScreens" && e.Value.Equals("true", StringComparison.OrdinalIgnoreCase)) || allScriptsText.Contains("BypassNRO", StringComparison.OrdinalIgnoreCase));
                oobeFeat.SetSubBool("hideWireless", oobeNode.Elements().Any(e => e.Name.LocalName == "HideWirelessSetupInOOBE" && e.Value.Equals("true", StringComparison.OrdinalIgnoreCase)));
                EnableFeat("oobe");
            }

            // 5. Appearance
            var compElem = ElementsNamed("ComputerName").FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Value));
            var compFeat = GetFeat("computer");
            if (compElem != null && compFeat != null)
            {
                string compVal = compElem.Value.Trim();
                if (compVal == "*")
                {
                    compFeat.SetSubValue("nameMode", "Ngẫu nhiên theo Windows (*)");
                }
                else
                {
                    compFeat.SetSubValue("nameMode", "Nhập tên tùy chỉnh");
                    compFeat.SetSubValue("customName", compVal);
                }
                EnableFeat("computer");
                importResult.Highlights.Add(L($"Tên máy: {compVal}", $"Computer Name: {compVal}"));
            }

            var taskbarFeat = GetFeat("taskbar");
            if (taskbarFeat != null && (allScriptsText.Contains("TaskbarAl", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("SearchboxTaskbarMode", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("TaskbarDa", StringComparison.OrdinalIgnoreCase)))
            {
                if (Regex.IsMatch(allScriptsText, @"TaskbarAl\D+0\b", RegexOptions.IgnoreCase))
                    taskbarFeat.SetSubValue("alignment", "Căn trái");
                if (allScriptsText.Contains("TaskbarDa", StringComparison.OrdinalIgnoreCase))
                    taskbarFeat.SetSubBool("disableWidgets", true);
                if (allScriptsText.Contains("ShowTaskViewButton", StringComparison.OrdinalIgnoreCase))
                    taskbarFeat.SetSubBool("hideTaskView", true);
                if (allScriptsText.Contains("TaskbarEndTask", StringComparison.OrdinalIgnoreCase))
                    taskbarFeat.SetSubBool("showEndTask", true);
                EnableFeat("taskbar");
            }

            var extFeat = GetFeat("extensions");
            if (extFeat != null && (allScriptsText.Contains("HideFileExt", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("86ca1aa0-34aa-4e8b-a509-50c905bae2a2", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("LaunchTo", StringComparison.OrdinalIgnoreCase)))
            {
                extFeat.SetSubBool("showExt", Regex.IsMatch(allScriptsText, @"HideFileExt\D+0\b", RegexOptions.IgnoreCase));
                extFeat.SetSubBool("classicMenu", allScriptsText.Contains("86ca1aa0-34aa-4e8b-a509-50c905bae2a2", StringComparison.OrdinalIgnoreCase));
                extFeat.SetSubBool("launchThisPc", Regex.IsMatch(allScriptsText, @"LaunchTo\D+1\b", RegexOptions.IgnoreCase));
                EnableFeat("extensions");
            }

            // 6. Security
            var bypassFeat = GetFeat("bypass");
            if (bypassFeat != null && (allScriptsText.Contains("BypassTPMCheck", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("PreventDeviceEncryption", StringComparison.OrdinalIgnoreCase)))
            {
                bypassFeat.SetSubBool("bypassTpm", allScriptsText.Contains("BypassTPMCheck", StringComparison.OrdinalIgnoreCase));
                bypassFeat.SetSubBool("preventBitLocker", allScriptsText.Contains("PreventDeviceEncryption", StringComparison.OrdinalIgnoreCase));
                EnableFeat("bypass");
            }

            var privFeat = GetFeat("privacy");
            if (privFeat != null && (allScriptsText.Contains("EnableLUA", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("LongPathsEnabled", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("DisableSearchBoxSuggestions", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("fDenyTSConnections", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("DisableWpbtExecution", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("disableLastAccess", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("NtfsDisableLastAccessUpdate", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("ProcessCreationIncludeCmdLine_Enabled", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("auditpol", StringComparison.OrdinalIgnoreCase)))
            {
                privFeat.SetSubBool("disableUac", Regex.IsMatch(allScriptsText, @"EnableLUA\D+0\b", RegexOptions.IgnoreCase));
                privFeat.SetSubBool("enableLongPaths", Regex.IsMatch(allScriptsText, @"LongPathsEnabled\D+1\b", RegexOptions.IgnoreCase));
                privFeat.SetSubBool("disableBing", allScriptsText.Contains("DisableSearchBoxSuggestions", StringComparison.OrdinalIgnoreCase));
                privFeat.SetSubBool("enableRdp", Regex.IsMatch(allScriptsText, @"fDenyTSConnections\D+0\b", RegexOptions.IgnoreCase));
                privFeat.SetSubBool("disableWpbt", allScriptsText.Contains("DisableWpbtExecution", StringComparison.OrdinalIgnoreCase));
                privFeat.SetSubBool("disableLastAccess", allScriptsText.Contains("disableLastAccess", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("NtfsDisableLastAccessUpdate", StringComparison.OrdinalIgnoreCase));
                privFeat.SetSubBool("enableProcessAudit", allScriptsText.Contains("ProcessCreationIncludeCmdLine_Enabled", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("auditpol", StringComparison.OrdinalIgnoreCase));
                EnableFeat("privacy");
            }

            var updFeat = GetFeat("updates");
            if (updFeat != null && (allScriptsText.Contains("NoAutoUpdate", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("HiberbootEnabled", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("NoAutoRebootWithLoggedOnUsers", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("DisableAutomaticRestartSignOn", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("InitialKeyboardIndicators", StringComparison.OrdinalIgnoreCase)))
            {
                updFeat.SetSubBool("disableUpdates", allScriptsText.Contains("NoAutoUpdate", StringComparison.OrdinalIgnoreCase));
                updFeat.SetSubBool("preventAutoReboot", allScriptsText.Contains("NoAutoRebootWithLoggedOnUsers", StringComparison.OrdinalIgnoreCase));
                updFeat.SetSubBool("disableAutoRestartSignOn", allScriptsText.Contains("DisableAutomaticRestartSignOn", StringComparison.OrdinalIgnoreCase));
                updFeat.SetSubBool("disableFastStartup", Regex.IsMatch(allScriptsText, @"HiberbootEnabled\D+0\b", RegexOptions.IgnoreCase));
                updFeat.SetSubBool("enableNumLock", allScriptsText.Contains("InitialKeyboardIndicators", StringComparison.OrdinalIgnoreCase));
                EnableFeat("updates");
            }

            // 7. Network / Wi-Fi / Workgroup
            var wgElem = ElementsNamed("JoinWorkgroup").FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Value));
            var domainFeat = GetFeat("domain");
            if (wgElem != null && domainFeat != null)
            {
                domainFeat.CurrentValue = wgElem.Value.Trim();
                EnableFeat("domain");
                importResult.Highlights.Add($"Workgroup: {domainFeat.CurrentValue}");
            }
            var wifiFeat = GetFeat("wifi");
            var wlanFile = embeddedFiles.FirstOrDefault(f => f.Path.EndsWith("WlanProfile.xml", StringComparison.OrdinalIgnoreCase));
            if (wifiFeat != null && wlanFile != null)
            {
                var ssidMatch = Regex.Match(wlanFile.Content, @"<SSID>\s*<name>(.*?)</name>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
                if (ssidMatch.Success)
                {
                    wifiFeat.SetSubValue("mode", "Nạp sẵn cấu hình Wi-Fi (Auto Connect)");
                    wifiFeat.SetSubValue("ssid", ssidMatch.Groups[1].Value.Trim());
                    EnableFeat("wifi");
                }
            }
            if (allScriptsText.Contains("BypassNRO", StringComparison.OrdinalIgnoreCase))
            {
                var netOther = GetFeat("netother");
                if (netOther != null)
                {
                    netOther.BoolValue = true;
                    EnableFeat("netother");
                }
            }

            // 8. Apps / Bloatware
            var appsFeat = GetFeat("removeapps");
            if (appsFeat != null && (allScriptsText.Contains("Remove-AppxPackage", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("RemovePackages", StringComparison.OrdinalIgnoreCase)))
            {
                int checkedCount = 0;
                foreach (var opt in appsFeat.ChecklistOptions)
                {
                    if (_generator.Bloatwares.TryGetValue(opt.Id, out var bw))
                    {
                        bool found = allScriptsText.Contains(opt.Id, StringComparison.OrdinalIgnoreCase)
                            || bw.Steps.OfType<SelectorBloatwareStep>().Any(st => !string.IsNullOrEmpty(st.Selector) && allScriptsText.Contains(st.Selector, StringComparison.OrdinalIgnoreCase));
                        opt.IsChecked = found;
                        if (found) checkedCount++;
                    }
                }
                if (checkedCount > 0) EnableFeat("removeapps");
            }

            var oneDriveFeat = GetFeat("onedrive");
            if (oneDriveFeat != null && allScriptsText.Contains("OneDriveSetup", StringComparison.OrdinalIgnoreCase))
            {
                oneDriveFeat.SetSubBool("removeOneDrive", true);
                EnableFeat("onedrive");
            }

            var officeFeat = GetFeat("office");
            if (officeFeat != null && (allScriptsText.Contains("HideFirstRunExperience", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("StartupBoostEnabled", StringComparison.OrdinalIgnoreCase) || allScriptsText.Contains("Microsoft Edge.lnk", StringComparison.OrdinalIgnoreCase)))
            {
                officeFeat.SetSubBool("hideEdgeFre", allScriptsText.Contains("HideFirstRunExperience", StringComparison.OrdinalIgnoreCase));
                officeFeat.SetSubBool("disableEdgeBoost", allScriptsText.Contains("StartupBoostEnabled", StringComparison.OrdinalIgnoreCase));
                officeFeat.SetSubBool("deleteEdgeShortcut", allScriptsText.Contains("Microsoft Edge.lnk", StringComparison.OrdinalIgnoreCase));
                EnableFeat("office");
            }

            // 9. Scripts (Extract user scripts embedded by Schneegans <File path="...\unattend-xx.ext"> or standalone commands)
            var scriptsFeat = GetFeat("firstlogon");
            if (scriptsFeat != null)
            {
                var unattendScriptFiles = embeddedFiles
                    .Where(f => Regex.IsMatch(f.Path, @"unattend-[0-9a-f]+\.(cmd|ps1|reg|vbs)$", RegexOptions.IgnoreCase))
                    .ToList();

                if (unattendScriptFiles.Count > 0)
                {
                    scriptsFeat.ListItems.Clear();
                    foreach (var sf in unattendScriptFiles)
                    {
                        string ext = System.IO.Path.GetExtension(sf.Path).ToLowerInvariant();
                        string typeLabel = ext switch
                        {
                            ".ps1" => "PowerShell (.ps1)",
                            ".reg" => "Registry (.reg)",
                            ".vbs" => "VBScript (.vbs)",
                            _ => "Cmd (.cmd)"
                        };

                        string phaseLabel = "FirstLogon (Sau đăng nhập lần đầu)";
                        if (allScriptsText.Contains(sf.Path, StringComparison.OrdinalIgnoreCase))
                        {
                            // Check which sequence invokes this file
                            var specializeFile = embeddedFiles.FirstOrDefault(x => x.Path.EndsWith("Specialize.ps1", StringComparison.OrdinalIgnoreCase));
                            var defaultUserFile = embeddedFiles.FirstOrDefault(x => x.Path.EndsWith("DefaultUser.ps1", StringComparison.OrdinalIgnoreCase));
                            var userOnceFile = embeddedFiles.FirstOrDefault(x => x.Path.EndsWith("UserOnce.ps1", StringComparison.OrdinalIgnoreCase));
                            string fname = System.IO.Path.GetFileName(sf.Path);
                            if (specializeFile != null && specializeFile.Content.Contains(fname, StringComparison.OrdinalIgnoreCase))
                                phaseLabel = "System (Quyền SYSTEM trước logon)";
                            else if (defaultUserFile != null && defaultUserFile.Content.Contains(fname, StringComparison.OrdinalIgnoreCase))
                                phaseLabel = "DefaultUser (Registry cho User mặc định)";
                            else if (userOnceFile != null && userOnceFile.Content.Contains(fname, StringComparison.OrdinalIgnoreCase))
                                phaseLabel = "UserOnce (Chạy 1 lần mỗi User)";
                        }

                        scriptsFeat.ListItems.Add(new Dictionary<string, string>
                        {
                            ["phase"] = phaseLabel,
                            ["type"] = typeLabel,
                            ["content"] = sf.Content.Trim()
                        });
                    }
                    EnableFeat("firstlogon");
                    importResult.Highlights.Add(L($"Scripts: {scriptsFeat.ListItems.Count} khối lệnh", $"Scripts: {scriptsFeat.ListItems.Count} block(s)"));
                }
                else
                {
                    var firstLogonCmds = ElementsNamed("CommandLine", PassNode("oobeSystem"))
                        .Select(e => e.Value.Trim())
                        .Where(v => !string.IsNullOrEmpty(v) && !v.Contains("FirstLogon.ps1", StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    if (firstLogonCmds.Count > 0)
                    {
                        scriptsFeat.ListItems.Clear();
                        foreach (string cmd in firstLogonCmds)
                        {
                            scriptsFeat.ListItems.Add(new Dictionary<string, string>
                            {
                                ["phase"] = "FirstLogon (Sau đăng nhập lần đầu)",
                                ["type"] = "Cmd (.cmd)",
                                ["content"] = cmd
                            });
                        }
                        EnableFeat("firstlogon");
                    }
                }
            }

            // Activate matched categories
            foreach (var cat in categories)
            {
                cat.IsSelected = identifiedCats.Contains(cat.Id);
            }

            importResult.IdentifiedGroupCount = identifiedCats.Count;
            return importResult;
        }

        public string BuildFeatureSnippetXml(UnattendFeatureItem feature)
        {
            switch (feature.Id)
            {
                case "arch":
                    string arch = ExtractCodeBeforeDash(feature.CurrentValue, "amd64");
                    return $"<component ... processorArchitecture=\"{arch}\" />";

                case "uiLang":
                    string ui = ExtractCodeBeforeDash(feature.CurrentValue, "en-US");
                    return $"<SetupUILanguage>\n  <UILanguage>{ui}</UILanguage>\n</SetupUILanguage>\n<UILanguage>{ui}</UILanguage>";

                case "region":
                    string loc = ExtractCodeBeforeDash(feature.GetSubValue("locale"), "vi-VN");
                    string kbd = ExtractCodeBeforeDash(feature.GetSubValue("keyboard"), "00000409");
                    string geo = ExtractCodeBeforeDash(feature.GetSubValue("geo"), "251");
                    return $"<UserLocale>{loc}</UserLocale>\n<InputLocale>{kbd}</InputLocale>\n<!-- GeoID: {geo} -->";

                case "timezone":
                    string tz = ExtractCodeBeforeDash(feature.CurrentValue, "SE Asia Standard Time");
                    return $"<TimeZone>{tz}</TimeZone>";

                case "disk":
                    string diskMode = feature.GetSubValue("mode");
                    if (diskMode.Contains("Tự động xóa đĩa", StringComparison.OrdinalIgnoreCase))
                    {
                        string diskIdx = feature.GetSubValue("diskIndex", "0");
                        string layout = feature.GetSubValue("layout", "GPT");
                        return $"<!-- pe.cmd Diskpart (Disk {diskIdx} · {UnattendStudioLocalization.OptionLabel(layout)}) -->\nSELECT DISK={diskIdx}\nCLEAN\nCONVERT {(layout.Contains("MBR") ? "MBR" : "GPT")}";
                    }
                    if (diskMode.Contains("Diskpart", StringComparison.OrdinalIgnoreCase))
                        return feature.GetSubValue("diskpartScript");
                    return L("<!-- Chế độ an toàn: Người dùng tự chọn phân vùng trên Windows Setup -->", "<!-- Safe mode: User manually selects partition in Windows Setup -->");

                case "product":
                    string edMode = feature.GetSubValue("editionMode");
                    if (edMode.Contains("BIOS", StringComparison.OrdinalIgnoreCase))
                        return "<UserData>\n  <ProductKey><WillShowUI>Never</WillShowUI></ProductKey>\n</UserData>";
                    if (edMode.Contains("Chọn sẵn", StringComparison.OrdinalIgnoreCase))
                        return $"<!-- Edition: {ExtractCodeBeforeDash(feature.GetSubValue("edition"), "pro")} -->";
                    if (edMode.Contains("Index", StringComparison.OrdinalIgnoreCase))
                        return $"<!-- pe.cmd DISM /Index:{feature.GetSubValue("imageIndex", "1")} -->";
                    if (edMode.Contains("Nhập Product Key", StringComparison.OrdinalIgnoreCase))
                        return "<UserData>\n  <ProductKey><Key>XXXXX-XXXXX-XXXXX-XXXXX-XXXXX</Key><WillShowUI>OnError</WillShowUI></ProductKey>\n</UserData>";
                    return "<UserData>\n  <ProductKey><WillShowUI>Always</WillShowUI></ProductKey>\n</UserData>";

                case "oobe":
                    return $"<OOBE>\n  <HideEULAPage>true</HideEULAPage>\n  <HideOnlineAccountScreens>{(feature.GetSubBool("hideOnline", true) ? "true" : "false")}</HideOnlineAccountScreens>\n  <HideWirelessSetupInOOBE>{(feature.GetSubBool("hideWireless", false) ? "true" : "false")}</HideWirelessSetupInOOBE>\n</OOBE>";

                case "local":
                    if (feature.ListItems.Count == 0)
                        return L("<!-- Danh sách trống: Windows sẽ hỏi tạo tài khoản trong OOBE -->", "<!-- Empty list: Windows will prompt to create an account during OOBE -->");
                    var sbUsers = new StringBuilder("<UserAccounts>\n  <LocalAccounts>");
                    foreach (var row in feature.ListItems)
                    {
                        row.TryGetValue("username", out string? u);
                        row.TryGetValue("group", out string? g);
                        sbUsers.Append($"\n    <LocalAccount wcm:action=\"add\"><Name>{SanitizeUsername(u ?? "User")}</Name><Group>{g ?? "Administrators"}</Group></LocalAccount>");
                    }
                    sbUsers.Append("\n  </LocalAccounts>\n</UserAccounts>");
                    return sbUsers.ToString();

                case "autologon":
                    return $"<!-- Mode: {UnattendStudioLocalization.OptionLabel(feature.GetSubValue("autoLogonMode"))} -->\n<!-- ObscurePasswords: {feature.GetSubBool("obscurePasswords")} · UnlimitedPwAge: {feature.GetSubBool("unlimitedPwAge")} -->";

                case "computer":
                    string nameMode = feature.GetSubValue("nameMode");
                    if (nameMode.Contains("Hỏi", StringComparison.OrdinalIgnoreCase))
                        return L("<!-- PromptComputerNameSettings: Hỏi tên máy sau khi cài -->", "<!-- PromptComputerNameSettings: Prompt for ComputerName -->");
                    string comp = nameMode.Contains("Ngẫu nhiên", StringComparison.OrdinalIgnoreCase)
                        ? "*"
                        : SanitizeComputerName(feature.GetSubValue("customName", "HYPERLIS-PC"));
                    return $"<ComputerName>{comp}</ComputerName>\n<!-- Theme: {UnattendStudioLocalization.OptionLabel(feature.GetSubValue("themeMode"))} -->";

                case "taskbar":
                    int al = feature.GetSubValue("alignment").Contains("Căn trái", StringComparison.OrdinalIgnoreCase) ? 0 : 1;
                    return $"<!-- TaskbarAl = {al} · Search: {UnattendStudioLocalization.OptionLabel(feature.GetSubValue("searchBox"))} · Effects: {UnattendStudioLocalization.OptionLabel(feature.GetSubValue("effects"))} -->";

                case "extensions":
                    return $"<!-- HideFileExt={(feature.GetSubBool("showExt", true) ? 0 : 1)} · ClassicContextMenu={feature.GetSubBool("classicMenu")} · LaunchToThisPC={feature.GetSubBool("launchThisPc")} -->";

                case "bypass":
                    return $"<!-- BypassTPM={feature.GetSubBool("bypassTpm", true)} · PreventDeviceEncryption={feature.GetSubBool("preventBitLocker", true)} · DisableCoreIsolation={feature.GetSubBool("disableCoreIsolation")} -->";

                case "privacy":
                    return $"<!-- Telemetry={UnattendStudioLocalization.OptionLabel(feature.GetSubValue("telemetry"))} · DisableUac={feature.GetSubBool("disableUac")} · DisableWpbt={feature.GetSubBool("disableWpbt")} -->";

                case "updates":
                    return $"<!-- DisableWindowsUpdate={feature.GetSubBool("disableUpdates")} · PreventAutoReboot={feature.GetSubBool("preventAutoReboot")} · NumLock={feature.GetSubBool("enableNumLock")} -->";

                case "domain":
                    string wg = SanitizeComputerName(feature.CurrentValue);
                    return $"<component name=\"Microsoft-Windows-UnattendedJoin\" ...>\n  <Identification>\n    <JoinWorkgroup>{wg}</JoinWorkgroup>\n  </Identification>\n</component>";

                case "wifi":
                    string wifiMode = feature.GetSubValue("mode");
                    if (wifiMode.Contains("Skip", StringComparison.OrdinalIgnoreCase))
                        return "<HideWirelessSetupInOOBE>true</HideWirelessSetupInOOBE>";
                    if (wifiMode.Contains("Nạp sẵn", StringComparison.OrdinalIgnoreCase))
                        return $"<!-- WLANProfile.xml -->\n<SSID><name>{feature.GetSubValue("ssid")}</name></SSID>\n<!-- Auth: {feature.GetSubValue("auth")} -->";
                    return "<!-- Interactive Wi-Fi Setup -->";

                case "netother":
                    return feature.BoolValue
                        ? "reg.exe add \"HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\OOBE\" /v BypassNRO /t REG_DWORD /d 1 /f"
                        : L("<!-- BypassNRO đang tắt -->", "<!-- BypassNRO disabled -->");

                case "removeapps":
                    var selectedApps = feature.ChecklistOptions.Where(o => o.IsChecked).Select(o => o.Id).ToList();
                    return selectedApps.Count > 0
                        ? L($"<!-- Sẽ gỡ {selectedApps.Count} ứng dụng: -->\n", $"<!-- Will remove {selectedApps.Count} app(s): -->\n") + string.Join("\n", selectedApps.Take(15)) + (selectedApps.Count > 15 ? "\n..." : "")
                        : L("<!-- Không gỡ ứng dụng UWP nào -->", "<!-- No UWP apps selected for removal -->");

                case "firstlogon":
                    if (feature.ListItems.Count == 0)
                        return L("<!-- Chưa có script nào -->", "<!-- No scripts added -->");
                    return string.Join("\n\n", feature.ListItems.Select((row, idx) =>
                    {
                        row.TryGetValue("phase", out string? p);
                        row.TryGetValue("type", out string? t);
                        row.TryGetValue("content", out string? c);
                        return $"// Script #{idx + 1} [{UnattendStudioLocalization.OptionLabel(p ?? "")} | {t}]\n{c}";
                    }));

                case "extensionsxml":
                    return string.IsNullOrWhiteSpace(feature.CurrentValue)
                        ? L("<!-- Chưa nhập lệnh -->", "<!-- No commands entered -->")
                        : feature.CurrentValue;

                default:
                    return string.IsNullOrWhiteSpace(feature.PreviewXml) ? L("<!-- Không có mã minh họa -->", "<!-- No sample XML -->") : feature.PreviewXml;
            }
        }

        private static Color ParseDrawingColor(string hex, Color fallback)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(hex))
                {
                    string normalized = hex.Trim();
                    if (!normalized.StartsWith("#")) normalized = "#" + normalized;
                    return ColorTranslator.FromHtml(normalized);
                }
            }
            catch { }
            return fallback;
        }

        private static UnattendStudioBuildResult FailValidation(UnattendStudioBuildResult result, string title, string message)
        {
            result.IsSuccess = false;
            result.ErrorMessage = message;
            result.ValidationItems.Add(new UnattendValidationItem
            {
                Level = "error",
                Title = title,
                Message = message
            });
            return result;
        }

        private T LookupSafe<T>(string key, string fallbackKey) where T : class, IKeyed
        {
            try
            {
                return _generator.Lookup<T>(key);
            }
            catch
            {
                return _generator.Lookup<T>(fallbackKey);
            }
        }

        private static string ExtractCodeBeforeDash(string? raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            int dashIdx = raw.IndexOf(" —", StringComparison.Ordinal);
            if (dashIdx > 0) return raw[..dashIdx].Trim();
            string token = raw.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? fallback;
            return token.Trim();
        }

        private static string SanitizeComputerName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "HYPERLIS-PC";
            string clean = Regex.Replace(name.Trim(), @"[^\w\-]", "");
            if (clean.Length > 15) clean = clean[..15];
            if (clean.Length == 0 || clean.All(char.IsDigit))
            {
                clean = "PC-" + clean;
                if (clean.Length > 15) clean = clean[..15];
            }
            return clean;
        }

        private static string SanitizeUsername(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "User";
            string clean = Regex.Replace(name.Trim(), @"[/\\\[\]:;|=,+*?<>""%]", "").TrimEnd('.');
            if (clean.Length > 20) clean = clean[..20];
            return string.IsNullOrWhiteSpace(clean) ? "User" : clean;
        }
    }
}
