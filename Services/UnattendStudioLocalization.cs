using System;
using System.Collections.Generic;
using HyperLisUI.Helpers;
using HyperLisUI.Models;

namespace HyperLisUI.Services
{
    public record UnattendSelectChoice(string Value, string Label);

    public static class UnattendStudioLocalization
    {
        public static bool IsVietnamese =>
            string.Equals(LocalizationService.CurrentLanguage, "VN", StringComparison.OrdinalIgnoreCase);

        public static string Pick(string vi, string en) => IsVietnamese ? vi : en;

        // ==========================================
        // 1. UI & GENERAL STRINGS (Key -> (VI, EN))
        // ==========================================
        private static readonly Dictionary<string, (string Vi, string En)> _ui = new(StringComparer.Ordinal)
        {
            ["HeaderSubtitle"] = ("Chỉ chọn những phần bạn muốn cấu hình · Windows 10 / 11", "Select only the sections you want to configure · Windows 10 / 11"),
            ["BtnOverview"] = ("Danh mục", "Categories"),
            ["BtnPreviewXml"] = ("Xem trước XML", "Preview XML"),
            ["BtnExportXml"] = ("Xuất autounattend.xml", "Export autounattend.xml"),

            ["OverviewTitle"] = ("Chọn nhóm chủ đề muốn tinh chỉnh", "Choose categories to configure"),
            ["OverviewSubtitle"] = ("Tick những nhóm chủ đề bạn cần. Khi bật một nhóm, toàn bộ tính năng con sẽ tự động xuất hiện trong Workspace và được tick sẵn. Bạn có thể bật hoặc tắt từng tính năng ngay tại đó.", "Check the categories you need. Enabled groups automatically appear in Workspace with their sub-features pre-checked so you can customize or toggle any item."),
            ["OverviewBadge"] = ("Chọn nhóm · Tinh chỉnh trực tiếp", "Select groups · Configure live"),
            ["Step1"] = ("Chọn nhóm chủ đề", "Choose categories"),
            ["Step2"] = ("Bật / tắt tính năng trong Workspace", "Toggle & tune in Workspace"),
            ["Step3"] = ("Preview & xuất cấu hình", "Preview & export XML"),

            ["ImportTitle"] = ("Đã có AutoUnattend.xml?", "Already have an AutoUnattend.xml?"),
            ["ImportDesc"] = ("Nhập XML để tự nhận diện nhóm và các thiết lập đã có trong file.", "Import an XML file to auto-detect groups and restore existing settings."),
            ["ImportBtn"] = ("Nhập AutoUnattend.xml", "Import AutoUnattend.xml"),
            ["ImportDialogTitle"] = ("Chọn tệp AutoUnattend.xml để nhập cấu hình", "Select an AutoUnattend.xml file to import"),
            ["ImportErrorTitle"] = ("Lỗi nhập file", "Import Error"),

            ["PresetTitle"] = ("Preset nhanh cho người mới", "Quick starter presets"),
            ["PresetDefaultStatus"] = ("Chọn nhanh một cấu hình gợi ý an toàn, sau đó bạn vẫn có thể tinh chỉnh lại từng mục.", "Choose a safe recommended starter preset, then customize any setting."),
            ["PresetNone"] = ("Không chọn", "None"),
            ["PresetCleanWin11"] = ("Windows 11 sạch chuẩn", "Clean Windows 11"),
            ["PresetBypassOldPc"] = ("Máy yếu / Không TPM", "Low-end PC / Bypass TPM"),
            ["PresetOffice"] = ("Văn phòng / Triển khai nhanh", "Office / Quick Deploy"),

            ["SectionCategories"] = ("NHÓM CHỦ ĐỀ", "CATEGORIES"),
            ["CatEnableGroup"] = ("Sử dụng nhóm này", "Enable this group"),
            ["CatDefaultHint"] = ("Bật tất cả tính năng mặc định", "Enables all default features"),
            ["CatNotAdded"] = ("Chưa thêm vào Workspace", "Not added to Workspace"),

            ["BackToCategories"] = ("Trở về danh mục", "Back to categories"),
            ["WorkspaceTitle"] = ("Workspace tinh chỉnh", "Configuration Workspace"),
            ["WorkspaceSubtitle"] = ("Các tính năng con được tick sẵn. Bỏ tick để loại một mục khỏi cấu hình; nhấn Tinh chỉnh để thay đổi giá trị.", "Sub-features are pre-checked. Uncheck an item to exclude it, or click Configure to edit its values."),
            ["BtnAddRemoveGroups"] = ("Thêm / bỏ nhóm", "Add / remove groups"),
            ["EmptyWorkspaceTitle"] = ("Chưa chọn nhóm chủ đề", "No categories selected"),
            ["EmptyWorkspaceDesc"] = ("Hãy quay lại danh mục và tick những nhóm muốn tinh chỉnh để bắt đầu.", "Go back to categories and check at least one group to get started."),
            ["EmptyWorkspaceBtn"] = ("Chọn nhóm chủ đề", "Choose categories"),
            ["OpenWorkspace"] = ("Mở Workspace", "Open Workspace"),

            ["FooterEmpty"] = ("Chọn một danh mục để bắt đầu. Các tính năng con sẽ được tick sẵn khi thêm nhóm.", "Select a category to begin. Sub-features are pre-checked when added."),
            ["FooterOverviewActive"] = ("Tất cả tính năng con được tick sẵn khi thêm nhóm. Nhấn Mở Workspace để tinh chỉnh", "All sub-features are pre-checked when added. Click Open Workspace to configure"),
            ["FooterImportedSuffix"] = (" · Đã nhập XML.", " · XML imported."),

            ["TipEnabled"] = ("Đang bật — bỏ tick để loại khỏi cấu hình", "Enabled — uncheck to exclude from configuration"),
            ["TipDisabled"] = ("Đang tắt — tick để đưa vào cấu hình", "Disabled — check to include in configuration"),
            ["PillDanger"] = ("Rủi ro cao", "High risk"),
            ["PillWarn"] = ("Cần kiểm tra", "Review needed"),
            ["PillOff"] = ("Đang tắt", "Disabled"),
            ["BtnPreview"] = ("Preview", "Preview"),
            ["BtnConfigure"] = ("Tinh chỉnh", "Configure"),
            ["BtnCollapse"] = ("Thu gọn", "Collapse"),
            ["NoteFeatureOff"] = ("ℹ Tính năng đang tắt. Bạn vẫn có thể chỉnh giá trị, nhưng mục này sẽ không được đưa vào cấu hình cho đến khi bật lại.", "ℹ This feature is disabled. You can still adjust values, but it won't be included until re-enabled."),
            ["EnterValuePlaceholder"] = ("Nhập giá trị...", "Enter value..."),
            ["ToggleEnableLabel"] = ("Bật tùy chọn này", "Enable this option"),

            ["ChecklistRecommended"] = ("Chọn gợi ý", "Recommended"),
            ["ChecklistAll"] = ("Chọn hết", "Select all"),
            ["ChecklistNone"] = ("Bỏ chọn", "Clear"),
            ["ListEmpty"] = ("Chưa có mục nào. Nhấn \"+ Thêm mục\" để bắt đầu.", "No items yet. Click \"+ Add item\" to start."),
            ["ListRemove"] = ("Gỡ mục", "Remove"),
            ["ListAdd"] = ("+ Thêm mục", "+ Add item"),

            // Preview Window
            ["PrevWinTitle"] = ("Xem trước cấu hình Unattend", "Preview Unattend Configuration"),
            ["PrevWinSubtitle"] = ("Kiểm tra các thiết lập trước khi xuất bản nháp hoặc áp dụng", "Review settings before exporting or applying"),
            ["TabSummary"] = ("Tổng quan", "Overview"),
            ["TabXml"] = ("XML preview", "XML preview"),
            ["TabDesktop"] = ("Desktop", "Desktop"),
            ["TabChanges"] = ("Thay đổi", "Changes"),
            ["TabValidation"] = ("Kiểm tra", "Validation"),
            ["PrevCurrentDraft"] = ("Bản nháp hiện tại", "Current configuration"),
            ["PrevLblEdition"] = ("Phiên bản Windows", "Windows Edition"),
            ["PrevLblRegion"] = ("Ngôn ngữ & Múi giờ", "Language & Time Zone"),
            ["PrevLblAccount"] = ("Tài khoản & OOBE", "Accounts & OOBE"),
            ["PrevLblUi"] = ("Giao diện & Taskbar", "Appearance & Taskbar"),
            ["PrevLblApps"] = ("Ứng dụng rác chọn gỡ", "Bloatware Removal"),
            ["PrevLblScripts"] = ("Scripts tự động", "Automated Scripts"),
            ["PrevXmlHeading"] = ("Nội dung tệp autounattend.xml (Schneegans.Unattend)", "Generated autounattend.xml (Schneegans.Unattend)"),
            ["PrevCopyXml"] = ("Sao chép XML", "Copy XML"),
            ["PrevXmlFootnote"] = ("* Mã XML được sinh trực tiếp từ lõi Schneegans.Unattend và kiểm tra hợp lệ theo schema autounattend.xsd.", "* XML generated directly by the Schneegans.Unattend engine and validated against autounattend.xsd."),
            ["PrevDesktopHeading"] = ("Mô phỏng giao diện màn hình ban đầu", "Initial Desktop Layout Simulation"),
            ["PrevDesktopFootnote"] = ("* Mô phỏng trực quan cách bố trí thanh Taskbar và phong cách hiển thị Desktop.", "* Visual simulation of Taskbar alignment and Desktop layout."),
            ["PrevChangesHeading"] = ("Danh sách các mục thiết lập tùy biến", "Custom Settings Summary"),
            ["PrevValidationHeading"] = ("Kiểm tra tính tương thích và an toàn", "Compatibility & Safety Checks"),
            ["PrevClose"] = ("Đóng", "Close"),
            ["PrevStatusReady"] = ("Sẵn sàng xuất tệp autounattend.xml chuẩn Schneegans.Unattend", "Ready to export Schneegans.Unattend autounattend.xml"),
            ["PrevStatusOk"] = ("Đã sinh tệp autounattend.xml hợp lệ từ lõi Schneegans.Unattend", "Generated valid autounattend.xml using Schneegans.Unattend engine"),
            ["PrevStatusErr"] = ("Có lỗi cấu hình cần sửa trước khi xuất autounattend.xml", "Configuration errors detected before exporting autounattend.xml"),
            ["PrevCheckTitleOk"] = ("Trạng thái kiểm tra cấu hình", "Validation Status"),
            ["PrevCheckTitleErr"] = ("Phát hiện lỗi cấu hình", "Configuration Error Detected"),
            ["PrevChangesEmpty"] = ("Chưa có tùy biến nào được bật. Cấu hình sẽ dùng thiết lập mặc định tương tác của Windows Setup.", "No customizations enabled. Windows Setup will use standard interactive defaults."),
            ["PrevCopiedMsg"] = ("Đã sao chép nội dung autounattend.xml vào bộ nhớ tạm!", "Copied autounattend.xml content to clipboard!"),
            ["PrevExportDialogTitle"] = ("Xuất tệp autounattend.xml", "Export autounattend.xml"),
            ["PrevNoDataComment"] = ("<!-- Chưa có dữ liệu cấu hình để hiển thị -->", "<!-- No configuration data to display -->"),

            // Feature Preview Dialog
            ["FeatPrevSubtitle"] = ("Xem tác động trước khi cấu hình — không thực thi thay đổi", "Preview impact before applying — no changes executed"),
            ["FeatPrevWhatTitle"] = ("Mục này dùng để làm gì?", "What does this setting do?"),
            ["FeatPrevValueTitle"] = ("Giá trị trong workspace", "Current workspace value"),
            ["FeatPrevXmlTitle"] = ("Mã XML / ghi chú triển khai minh họa", "Sample XML / implementation notes"),
            ["FeatPrevWarn"] = ("Preview chỉ giải thích hành vi và ví dụ thành phần, chưa phải autounattend.xml đã được tạo hoặc kiểm chứng với Windows SIM.", "Preview shows sample output for this feature only; use Preview XML to validate the complete autounattend.xml."),
            ["FeatPrevFooter"] = ("Bạn có thể quay lại chỉnh giá trị bất cứ lúc nào.", "You can return and adjust values anytime."),
            ["FeatPrevGotIt"] = ("Đã hiểu", "Got it"),
            ["FeatPrevStateOn"] = ("Đã bật", "Enabled"),
            ["FeatPrevStateOff"] = ("Đang tắt", "Disabled"),
            ["FeatPrevEmptyInput"] = ("(chưa nhập)", "(not set)"),
            ["FeatPrevEmptyList"] = ("(Trống — hỏi khi cài đặt)", "(Empty — prompt during setup)"),
            ["FeatPrevNoXml"] = ("<!-- Không có mã minh họa -->", "<!-- No sample XML -->"),
        };

        public static string T(string key) =>
            _ui.TryGetValue(key, out var pair) ? (IsVietnamese ? pair.Vi : pair.En) : key;

        // ==========================================
        // 2. CATEGORIES (CatId -> (ViName, EnName, ViDesc, EnDesc))
        // ==========================================
        private static readonly Dictionary<string, (string ViName, string EnName, string ViDesc, string EnDesc)> _categories = new(StringComparer.Ordinal)
        {
            ["language"] = ("Ngôn ngữ & khu vực", "Language & Region", "Ngôn ngữ, bàn phím, định dạng vùng và múi giờ.", "Display language, keyboards, regional formats and time zone."),
            ["setup"] = ("Windows Setup & ổ đĩa", "Windows Setup & Disk", "Phân vùng, đích cài Windows và khóa sản phẩm.", "CPU architecture, disk partitioning, editions and WinPE."),
            ["accounts"] = ("Tài khoản & OOBE", "Accounts & OOBE", "Tài khoản cục bộ, màn hình khởi tạo và đăng nhập.", "Local accounts, OOBE screens, AutoLogon and password policies."),
            ["appearance"] = ("Giao diện & Explorer", "Appearance & Explorer", "Desktop, Taskbar, tên máy và File Explorer.", "Computer name, theme, Taskbar, Start Pins and File Explorer."),
            ["security"] = ("Hệ thống & bảo mật", "System & Security", "Thiết lập chuyên sâu, yêu cầu phần cứng và quyền riêng tư.", "Hardware bypasses, privacy, UAC, updates and power settings."),
            ["network"] = ("Wi-Fi & kết nối", "Wi-Fi & Network", "Kết nối Wi-Fi, cấu hình mạng và tên miền.", "Automatic Wi-Fi profiles, Workgroup/Domain and OOBE network bypass."),
            ["apps"] = ("Ứng dụng mặc định", "Default Apps & Bloatware", "Tùy chọn ứng dụng dựng sẵn và gỡ bloatware.", "Remove built-in UWP bloatware, OneDrive, suggestions and Edge tweaks."),
            ["scripts"] = ("Scripts & lệnh", "Scripts & Commands", "Các lệnh thiết lập theo từng giai đoạn Windows Setup.", "Multi-phase setup scripts and virtual machine Guest Tools."),
        };

        public static (string Name, string Description) GetCategoryText(string id) =>
            _categories.TryGetValue(id, out var c)
                ? (IsVietnamese ? c.ViName : c.EnName, IsVietnamese ? c.ViDesc : c.EnDesc)
                : (id, string.Empty);

        // ==========================================
        // 3. FEATURES (FeatId -> (ViName, EnName, ViDesc, EnDesc, ViDetail, EnDetail))
        // ==========================================
        private static readonly Dictionary<string, (string ViName, string EnName, string ViDesc, string EnDesc, string ViDetail, string EnDetail)> _features = new(StringComparer.Ordinal)
        {
            ["uiLang"] = (
                "Ngôn ngữ hiển thị Windows", "Windows Display Language",
                "Định nghĩa ngôn ngữ giao diện Windows Setup & hệ điều hành.", "Defines the UI language for Windows Setup and the OS.",
                "Chọn ngôn ngữ giao diện Windows (ISO cần chứa gói ngôn ngữ tương ứng). Bỏ tick mục này nếu muốn Windows Setup hỏi ngôn ngữ khi cài.", "Select the Windows display language (the ISO must contain the matching language pack). Uncheck to choose interactively during Windows Setup."),
            ["region"] = (
                "Khu vực, bàn phím & vị trí", "Region, Keyboards & Location",
                "Định dạng vùng, bố cục bàn phím chính/phụ và quốc gia.", "Configure user locale, up to 3 keyboard layouts and country/region.",
                "Ảnh hưởng định dạng ngày giờ, vị trí địa lý (GeoLocation) và cho phép cài sẵn tối đa 3 bố cục bàn phím (VD: US + Tiếng Việt).", "Controls date/time formatting, GeoLocation and preloads up to 3 input keyboard layouts."),
            ["timezone"] = (
                "Múi giờ (Time Zone)", "Time Zone",
                "Cài đặt múi giờ cho máy sau khi cài Windows.", "Set the default system time zone after Windows installation.",
                "Danh mục múi giờ đầy đủ theo chuẩn Windows. Việt Nam sử dụng SE Asia Standard Time (UTC+07:00).", "Full Windows time zone list. Vietnam uses SE Asia Standard Time (UTC+07:00)."),

            ["arch"] = (
                "Kiến trúc CPU (Processor Architecture)", "CPU Architecture",
                "Chọn 1 kiến trúc mục tiêu trong XML (amd64, x86 hoặc arm64).", "Select 1 target processor architecture (amd64, x86 or arm64).",
                "Windows 11 sử dụng amd64 (64-bit x64) hoặc arm64. Mặc định là amd64.", "Windows 11 supports amd64 (64-bit x64) or arm64. Defaults to amd64."),
            ["disk"] = (
                "Phân vùng & Đích cài Windows", "Disk Partitioning & Target",
                "Chọn hỏi thủ công hoặc tự động xóa & chia phân vùng GPT/MBR.", "Prompt manually or wipe and partition GPT/MBR disks automatically.",
                "CẢNH BÁO: Chọn chế độ tự động chia đĩa hoặc Diskpart sẽ XÓA SẠCH dữ liệu trên ổ đĩa đích. Người mới nên giữ chế độ \"Hỏi thủ công khi cài (An toàn)\".", "WARNING: Automatic partitioning or custom Diskpart scripts will WIPE all data on the target disk. Beginners should keep \"Ask manually during setup (Safe)\"."),
            ["product"] = (
                "Edition, Product Key & WinPE", "Edition, Product Key & WinPE",
                "Chọn phiên bản Windows, nhập khóa sản phẩm và tối ưu WinPE.", "Select Windows edition, product key and WinPE installation options.",
                "Có thể lấy bản quyền tự động từ BIOS/UEFI, chọn sẵn Edition (dùng Generic Key để chọn đúng phiên bản trong ISO) hoặc nhập Product Key thật.", "Use firmware-embedded keys, preselect an edition (via Generic Key), or enter a custom 25-character Product Key."),

            ["oobe"] = (
                "Màn hình OOBE & Quyền riêng tư", "OOBE & Privacy Screens",
                "Cấu hình bỏ qua EULA, tài khoản Microsoft và tùy chọn theo dõi.", "Skip EULA, Microsoft Account prompts and telemetry Express Settings.",
                "Giúp rút gọn tối đa các bước hỏi rườm rà sau khi cài xong Windows (chọn quyền riêng tư, đăng nhập Microsoft Account, thiết lập Wi-Fi).", "Streamlines post-install setup by configuring privacy telemetry, online account bypass and Wi-Fi screens."),
            ["local"] = (
                "Danh sách Tài khoản cục bộ (Local Accounts)", "Local User Accounts",
                "Thêm 1 hoặc nhiều tài khoản Local, hoặc để trống để hỏi khi cài.", "Add one or more local accounts, or leave empty to prompt during setup.",
                "Nếu danh sách trống (hoặc tắt mục này), Windows sẽ hỏi tạo tài khoản trong OOBE. Nếu có tài khoản, bắt buộc phải có ít nhất 1 tài khoản thuộc nhóm Administrators và không được trùng với tên máy tính.", "If empty or disabled, Windows prompts in OOBE. If populated, at least one user must be in Administrators and must not match the ComputerName."),
            ["autologon"] = (
                "Tự động đăng nhập & Chính sách mật khẩu", "AutoLogon & Password Policy",
                "Cấu hình AutoLogon, ẩn mật khẩu XML, thời hạn mật khẩu & khóa sai.", "Configure AutoLogon, password obscuring, expiration and lockout threshold.",
                "Tự đăng nhập giúp vào thẳng Desktop sau lần cài đầu tiên. Có thể bật mã hóa/ẩn mật khẩu trong XML và tắt chính sách hết hạn mật khẩu 42 ngày.", "Automatically logs in on first boot. Supports hiding plaintext passwords in XML and disabling the 42-day password expiration."),

            ["computer"] = (
                "Tên máy tính, Chủ đề & Hình nền", "Computer Name, Theme & Wallpaper",
                "Đặt tên máy tính, chế độ Sáng/Tối, màu nhấn và hình nền.", "Set ComputerName, Dark/Light mode, accent color and desktop wallpaper.",
                "Thiết lập ComputerName (không trùng với tên tài khoản cục bộ), kèm tùy chọn giao diện Dark/Light Mode và hình nền màu đơn sắc.", "Sets ComputerName (must differ from local usernames) alongside Dark/Light theme and solid wallpaper color options."),
            ["taskbar"] = (
                "Taskbar, Start Menu & Hiệu ứng", "Taskbar, Start Menu & Visual Effects",
                "Vị trí Taskbar, ô tìm kiếm, Widgets, Start Pins và hiệu năng đồ họa.", "Customize Taskbar alignment, Search button, Widgets, Start Pins and visual effects.",
                "Tinh chỉnh bố cục Taskbar Windows 11, ẩn các thành phần dư thừa (Widgets, Task View), làm sạch Start Pins và chọn mức hiệu ứng Windows.", "Customize Windows 11 Taskbar layout, hide Widgets/Task View, clean pinned Start/Taskbar icons and tune visual performance."),
            ["extensions"] = (
                "File Explorer, Chuột & Icon Desktop", "File Explorer, Mouse & Desktop Icons",
                "Hiện đuôi file, file ẩn, menu chuột phải Win 10 và icon ngoài Desktop.", "Show extensions, hidden files, classic context menu and Desktop icons.",
                "Cấu hình trải nghiệm Explorer quen thuộc (menu chuột phải cổ điển, mở thẳng This PC, hiện .exe/.txt) và bật các icon cần thiết trên Desktop.", "Configure classic Windows 10 right-click menu, open Explorer directly to This PC, reveal file extensions and show Desktop icons."),

            ["bypass"] = (
                "Bypass TPM, BitLocker & Phần cứng", "Bypass TPM, BitLocker & Hardware Checks",
                "Bỏ qua TPM/SecureBoot, chặn tự mã hóa BitLocker, Core Isolation.", "Bypass TPM/Secure Boot/RAM checks, prevent BitLocker and disable VBS.",
                "Phù hợp cho máy không đạt chuẩn TPM 2.0 hoặc người dùng muốn tránh việc Windows tự bật Device Encryption (BitLocker) ngoài ý muốn.", "Ideal for unsupported hardware without TPM 2.0 or preventing automatic BitLocker Device Encryption after installation."),
            ["privacy"] = (
                "Quyền riêng tư, UAC & Quyền hệ thống", "Privacy, UAC & System Policies",
                "Telemetry, Bing Search, UAC, SmartScreen, PowerShell & RDP.", "Configure telemetry, Bing Search removal, UAC, SmartScreen, PowerShell & RDP.",
                "Tinh chỉnh quyền riêng tư và quyền quản trị nâng cao. Cảnh báo: tắt UAC và SmartScreen làm giảm lớp bảo vệ mặc định của Windows.", "Advanced privacy and admin policies. Note: disabling UAC or SmartScreen reduces built-in Windows protection."),
            ["updates"] = (
                "Windows Update & Tối ưu nguồn/đĩa", "Windows Update, Power & Disk",
                "Kiểm soát Windows Update, Fast Startup, System Restore, Windows.old.", "Control Windows Update, Fast Startup, System Restore, Windows.old and sounds.",
                "Tùy biến hành vi cập nhật hệ thống, tắt Fast Startup để đảm bảo tắt máy sạch hoàn toàn hoặc tự dọn Windows.old.", "Control Windows Update behavior, disable Fast Startup for clean shutdowns, or auto-clean Windows.old."),

            ["wifi"] = (
                "Kết nối Wi-Fi tự động (WLAN Profile)", "Automatic Wi-Fi (WLAN Profile)",
                "Chọn hỏi khi cài, bỏ qua Wi-Fi, hoặc nạp sẵn SSID & mật khẩu.", "Prompt during setup, skip Wi-Fi, or preload an SSID and password.",
                "Khi chọn \"Nạp sẵn cấu hình Wi-Fi\", hệ thống sẽ nhúng WLANProfile.xml vào autounattend.xml để tự kết nối mạng ngay khi cài đặt.", "When \"Preload Wi-Fi profile\" is selected, a WLANProfile.xml is embedded into autounattend.xml for automatic connection."),
            ["domain"] = (
                "Tham gia Workgroup (UnattendedJoin)", "Join Workgroup (UnattendedJoin)",
                "Cấu hình tên Workgroup trong Microsoft-Windows-UnattendedJoin.", "Configure Workgroup name via Microsoft-Windows-UnattendedJoin.",
                "Tự động gán tên Workgroup cho máy (tối đa 15 ký tự NetBIOS, mặc định Windows là WORKGROUP).", "Automatically sets the machine Workgroup (max 15 NetBIOS chars, default WORKGROUP)."),
            ["netother"] = (
                "Bỏ qua yêu cầu mạng trong OOBE (BypassNRO)", "Bypass Network Requirement in OOBE (BypassNRO)",
                "Không bắt buộc kết nối Internet hay tạo tài khoản Microsoft.", "Skip mandatory Internet connectivity and Microsoft Account prompts.",
                "Bỏ qua màn hình bắt buộc kết nối mạng (BypassNRO) khi cài Windows 11.", "Skips the forced Internet connection screen (BypassNRO) during Windows 11 setup."),

            ["removeapps"] = (
                "Gỡ Bloatware UWP mặc định", "Remove Built-in UWP Bloatware",
                "Chọn chi tiết các ứng dụng dựng sẵn cần gỡ bỏ.", "Select specific preinstalled UWP apps and capabilities to remove.",
                "Chọn các ứng dụng UWP không cần sử dụng. Người mới có thể nhấn \"Chọn gợi ý\" để gỡ các ứng dụng rườm rà mà vẫn giữ Store, Calculator, Photos.", "Select unwanted preinstalled apps. Beginners can click \"Recommended\" to remove bloat while keeping Store, Calculator and Photos."),
            ["onedrive"] = (
                "OneDrive & Quảng cáo hệ thống", "OneDrive & System Suggestions",
                "Gỡ OneDrive tích hợp, tắt gợi ý cài app và ứng dụng OEM.", "Remove OneDrive and disable app suggestions and OEM bloatware.",
                "Ngăn Windows tự cài các ứng dụng quảng cáo (Candy Crush, TikTok...) trong Start Menu và gỡ OneDrive nếu không sử dụng.", "Prevents Windows from silently installing promoted Start Menu apps and optionally removes OneDrive."),
            ["office"] = (
                "Microsoft Edge & Office Hub", "Microsoft Edge & Office Hub",
                "Tùy chỉnh trang chào mừng Edge, gỡ Edge/shortcut và Office Hub.", "Configure Edge first-run screen, startup boost, uninstall option and Office Hub.",
                "Kiểm soát hành vi khởi chạy nền của Microsoft Edge, ẩn First Run Experience và loại bỏ shortcut dùng thử Office 365.", "Controls Edge background startup, hides First Run Experience and removes Office 365 trial shortcuts."),

            ["firstlogon"] = (
                "Danh sách Scripts đa giai đoạn", "Multi-Phase Setup Scripts",
                "Thêm lệnh CMD, PowerShell, Registry (.reg) hoặc VBS theo từng phase.", "Add CMD, PowerShell, Registry (.reg) or VBScript commands per phase.",
                "Hỗ trợ đầy đủ 4 giai đoạn: System (trước logon), DefaultUser (Registry user mặc định), UserOnce (1 lần mỗi user), FirstLogon (sau đăng nhập lần đầu).", "Supports all 4 phases: System, DefaultUser (default user registry), UserOnce (once per user) and FirstLogon."),
            ["runsync"] = (
                "Tùy chọn thực thi Script & Máy ảo (VM)", "Script Execution & VM Guest Tools",
                "Ẩn cửa sổ PowerShell, Restart Explorer và cài Guest Tools máy ảo.", "Hide PowerShell console windows, restart Explorer and install VM Guest Tools.",
                "Giúp chạy script PowerShell ngầm không chớp cửa sổ console, hoặc tự cài driver cho VMware / VirtualBox / QEMU-KVM / Parallels khi test file ISO.", "Runs PowerShell silently without flashing windows and optionally installs drivers for VMware / VirtualBox / QEMU-KVM / Parallels."),
            ["extensionsxml"] = (
                "PowerShell Script bổ sung nhanh", "Quick PowerShell Block",
                "Dán nhanh 1 khối lệnh PowerShell chạy ở FirstLogon.", "Paste a quick PowerShell block to run at FirstLogon.",
                "Tiện lợi khi bạn muốn dán nhanh vài dòng PowerShell mà không cần thêm mục mới trong danh sách script.", "Handy for quickly pasting a PowerShell snippet without adding a new item in the script list."),
        };

        public static (string Name, string Description, string Detail) GetFeatureText(string id, int checklistCount = 0)
        {
            if (!_features.TryGetValue(id, out var f))
                return (id, string.Empty, string.Empty);

            string name = IsVietnamese ? f.ViName : f.EnName;
            string desc = IsVietnamese ? f.ViDesc : f.EnDesc;
            string detail = IsVietnamese ? f.ViDetail : f.EnDetail;

            if (id == "removeapps" && checklistCount > 0)
            {
                desc = IsVietnamese
                    ? $"Chọn chi tiết trong {checklistCount} ứng dụng dựng sẵn cần gỡ bỏ."
                    : $"Choose from {checklistCount} built-in UWP apps & capabilities to remove.";
            }

            return (name, desc, detail);
        }

        public static string GetPassText(string pass)
        {
            if (IsVietnamese) return pass;
            return pass == "Tất cả pass" ? "All passes" : pass;
        }

        // ==========================================
        // 4. SUBFIELDS & LIST SCHEMAS ("featId.key" -> (ViLabel, EnLabel, ViHint, EnHint, ViPh, EnPh))
        // ==========================================
        private static readonly Dictionary<string, (string ViL, string EnL, string ViH, string EnH, string ViP, string EnP)> _fields = new(StringComparer.Ordinal)
        {
            ["region.locale"] = ("Định dạng vùng (User Locale)", "User Locale", "Định dạng ngày, giờ, tiền tệ", "Date, time and currency format", "", ""),
            ["region.keyboard"] = ("Bàn phím chính", "Primary keyboard", "Bố cục bàn phím mặc định khi khởi động", "Default keyboard layout at startup", "", ""),
            ["region.geo"] = ("Vị trí quốc gia (GeoLocation)", "Country / Region (GeoLocation)", "Quốc gia/khu vực cho Windows & Store", "Country/region for Windows & Microsoft Store", "", ""),
            ["region.enableSecond"] = ("Thêm bàn phím / ngôn ngữ thứ 2", "Add 2nd language / keyboard", "Hữu ích khi dùng song song bàn phím US và ngôn ngữ khác", "Useful when switching between US and another layout", "", ""),
            ["region.locale2"] = ("Ngôn ngữ thứ 2", "2nd language", "Locale phụ", "Secondary locale", "", ""),
            ["region.keyboard2"] = ("Bàn phím thứ 2", "2nd keyboard", "Bố cục bàn phím phụ", "Secondary keyboard layout", "", ""),
            ["region.enableThird"] = ("Thêm bàn phím / ngôn ngữ thứ 3", "Add 3rd language / keyboard", "Tùy chọn bổ sung", "Additional layout option", "", ""),
            ["region.locale3"] = ("Ngôn ngữ thứ 3", "3rd language", "Locale thứ 3", "Third locale", "", ""),
            ["region.keyboard3"] = ("Bàn phím thứ 3", "3rd keyboard", "Bố cục bàn phím thứ 3", "Third keyboard layout", "", ""),

            ["disk.mode"] = ("Chế độ phân vùng", "Partitioning mode", "Quyết định việc chọn ổ đĩa khi cài Windows", "Controls how target disks are selected and wiped", "", ""),
            ["disk.diskIndex"] = ("Số thứ tự ổ đĩa đích (Disk ID)", "Target Disk ID", "Nhập 0 cho ổ đầu tiên, 'auto' để tự chọn đĩa >= 100GB, hoặc để trống để hỏi", "Enter 0 for first disk, 'auto' to pick >= 100GB disk, or leave blank", "0 / auto", "0 / auto"),
            ["disk.layout"] = ("Chuẩn bảng phân vùng", "Partition table layout", "UEFI mới dùng GPT; Legacy BIOS cũ dùng MBR", "Modern UEFI uses GPT; Legacy BIOS uses MBR", "", ""),
            ["disk.recovery"] = ("Phân vùng Windows Recovery", "Windows Recovery partition", "Tạo phân vùng khôi phục hệ thống (WinRE)", "Creates a system recovery partition (WinRE)", "", ""),
            ["disk.efiSize"] = ("Dung lượng phân vùng EFI/System (MB)", "EFI / System partition size (MB)", "Mặc định 100 MB (khuyến nghị 100–300 MB)", "Default 100 MB (recommended 100–300 MB)", "100", "100"),
            ["disk.compactOs"] = ("Nén hệ thống CompactOS", "Enable CompactOS compression", "Tiết kiệm dung lượng ổ C khi bung image Windows", "Saves drive C: space when deploying Windows", "", ""),
            ["disk.pauseBeforeFormatting"] = ("Tạm dừng xác nhận trước khi format đĩa", "Pause before formatting disk", "Hiển thị 'Press any key' trước khi Diskpart xóa dữ liệu", "Prompts 'Press any key' before Diskpart wipes disk", "", ""),
            ["disk.diskpartScript"] = ("Lệnh Diskpart tùy chỉnh", "Custom Diskpart script", "Ghi chú: Cần gán ký tự S: (System/EFI) và W: (Windows)", "Note: Assign letter S: (System/EFI) and W: (Windows)", "", ""),

            ["product.editionMode"] = ("Chế độ chọn Edition / Key", "Edition / Product Key mode", "Xác định phiên bản Windows sẽ cài từ ISO", "Determines which Windows edition to install from ISO", "", ""),
            ["product.edition"] = ("Phiên bản Windows Edition", "Windows Edition", "Chọn đúng phiên bản có trong file ISO", "Select an edition present inside your ISO image", "", ""),
            ["product.imageIndex"] = ("Số thứ tự Image Index (WIM/ESD)", "Image Index (WIM/ESD)", "Ví dụ: 1, 2, 6 (chạy qua pe.cmd DISM /Index)", "Example: 1, 2, 6 (uses pe.cmd DISM /Index)", "1", "1"),
            ["product.productKey"] = ("Product Key (25 ký tự)", "Product Key (25 characters)", "Định dạng XXXXX-XXXXX-XXXXX-XXXXX-XXXXX", "Format XXXXX-XXXXX-XXXXX-XXXXX-XXXXX", "XXXXX-XXXXX-XXXXX-XXXXX-XXXXX", "XXXXX-XXXXX-XXXXX-XXXXX-XXXXX"),
            ["product.disableDefenderPe"] = ("Tắt Defender trong quá trình cài đặt", "Disable Windows Defender in setup", "Áp dụng khi dùng chế độ phân vùng tự động (pe.cmd)", "Applies when using PE script mode (pe.cmd)", "", ""),
            ["product.disable8Dot3"] = ("Tắt tạo tên file ngắn 8.3 (NTFS)", "Disable 8.3 short filenames (NTFS)", "Tăng tốc độ đọc ghi ổ SSD (pe.cmd)", "Improves SSD filesystem performance (pe.cmd)", "", ""),
            ["product.skipIntegrityCheck"] = ("Bỏ qua /CheckIntegrity /Verify khi bung WIM", "Skip WIM integrity verification", "Rút ngắn thời gian cài đặt từ ISO đáng tin cậy (pe.cmd)", "Speeds up deployment for trusted ISOs (pe.cmd)", "", ""),
            ["product.pagefileMode"] = ("Cấu hình Pagefile (RAM ảo)", "Pagefile (Virtual Memory)", "Áp dụng khi dùng chế độ PE Script (pe.cmd)", "Applies when using PE script mode (pe.cmd)", "", ""),
            ["product.pagefileSize"] = ("Dung lượng Pagefile cố định (MB)", "Fixed Pagefile size (MB)", "Ví dụ 4096 MB = 4 GB", "Example: 4096 MB = 4 GB", "4096", "4096"),

            ["oobe.expressMode"] = ("Quyền riêng tư (Express Settings)", "Privacy (Express Settings)", "Tương ứng mục ProtectYourPC trong OOBE", "Maps to ProtectYourPC in OOBE", "", ""),
            ["oobe.hideOnline"] = ("Ẩn màn hình tài khoản Microsoft (BypassNRO)", "Hide Microsoft Account screens (BypassNRO)", "Cho phép tạo/dùng Local Account không cần mạng", "Allows creating a Local Account offline", "", ""),
            ["oobe.hideWireless"] = ("Bỏ qua màn hình kết nối Wi-Fi trong OOBE", "Skip Wi-Fi setup screen in OOBE", "Ẩn bước hỏi Wi-Fi nếu không cần kết nối mạng lúc cài", "Hides Wi-Fi screen when offline installation is preferred", "", ""),

            ["local.username"] = ("Tên đăng nhập (Username)", "Username", "Không dấu, tối đa 20 ký tự, không trùng tên máy", "ASCII only, max 20 chars, must differ from ComputerName", "HyperLis", "HyperLis"),
            ["local.displayName"] = ("Tên hiển thị (Display Name)", "Display Name", "Tên hiển thị trên màn hình đăng nhập", "Full name shown on the sign-in screen", "HyperLis", "HyperLis"),
            ["local.password"] = ("Mật khẩu", "Password", "Để trống nếu không đặt mật khẩu", "Leave blank for no password", "", ""),
            ["local.group"] = ("Nhóm quyền", "Account group", "Phải có ít nhất 1 tài khoản Administrators", "At least one account must belong to Administrators", "", ""),

            ["autologon.autoLogonMode"] = ("Chế độ tự động đăng nhập", "AutoLogon mode", "Chỉ áp dụng khi đã cấu hình tài khoản cục bộ hoặc dùng Administrator ẩn", "Applies when using local accounts or built-in Administrator", "", ""),
            ["autologon.builtinPassword"] = ("Mật khẩu tài khoản Administrator ẩn", "Built-in Administrator password", "Để trống nếu không đặt mật khẩu", "Leave blank for no password", "", ""),
            ["autologon.obscurePasswords"] = ("Mã hóa/ẩn mật khẩu trong XML (ObscurePasswords)", "Obscure passwords in XML (ObscurePasswords)", "Tránh lưu mật khẩu dạng văn bản thuần (PlainText=false)", "Avoids storing plaintext passwords (PlainText=false)", "", ""),
            ["autologon.unlimitedPwAge"] = ("Mật khẩu không bao giờ hết hạn", "Password never expires", "Chạy net.exe accounts /maxpwage:UNLIMITED", "Runs net.exe accounts /maxpwage:UNLIMITED", "", ""),
            ["autologon.disableLockout"] = ("Không khóa tài khoản khi nhập sai mật khẩu", "Disable account lockout", "Chạy net.exe accounts /lockoutthreshold:0", "Runs net.exe accounts /lockoutthreshold:0", "", ""),

            ["computer.nameMode"] = ("Chế độ đặt tên máy tính", "Computer name mode", "Tự nhập tên cố định, để Windows sinh ngẫu nhiên (*), hay hỏi khi cài", "Enter fixed name, random (*), or prompt during setup", "", ""),
            ["computer.customName"] = ("Tên máy tính (ComputerName)", "ComputerName", "Tối đa 15 ký tự chữ/số/gạch ngang, không trùng username", "Max 15 alphanumeric/hyphen chars, must differ from usernames", "HYPERLIS-PC", "HYPERLIS-PC"),
            ["computer.themeMode"] = ("Chủ đề hệ thống & ứng dụng", "System & App Theme", "Áp dụng màu Sáng hoặc Tối cho Windows 10/11", "Apply Dark or Light color mode on Windows 10/11", "", ""),
            ["computer.accentColor"] = ("Màu nhấn Accent (Hex)", "Accent color (Hex)", "Ví dụ: #0078D4 (Xanh Windows), #0EA5E9", "Example: #0078D4 (Windows Blue), #0EA5E9", "#0078D4", "#0078D4"),
            ["computer.enableTransparency"] = ("Bật hiệu ứng trong suốt (Transparency)", "Enable transparency effects", "Áp dụng cho Start, Taskbar và cửa sổ Fluent", "Applies to Start, Taskbar and Fluent windows", "", ""),
            ["computer.accentOnStart"] = ("Tô màu nhấn lên Start Menu & Taskbar", "Show accent color on Start & Taskbar", "AccentColorOnStart", "AccentColorOnStart", "", ""),
            ["computer.accentOnBorders"] = ("Tô màu nhấn lên viền cửa sổ & tiêu đề", "Show accent color on title bars & borders", "AccentColorOnBorders", "AccentColorOnBorders", "", ""),
            ["computer.wallpaperMode"] = ("Hình nền Desktop", "Desktop Wallpaper", "Dùng hình nền mặc định hoặc tô màu đơn sắc", "Use default Windows wallpaper or solid color", "", ""),
            ["computer.wallpaperColor"] = ("Mã màu nền đơn sắc (Hex)", "Solid wallpaper color (Hex)", "Ví dụ: #0F2333 hoặc #1E293B", "Example: #0F2333 or #1E293B", "#0F2333", "#0F2333"),

            ["taskbar.alignment"] = ("Vị trí biểu tượng Taskbar", "Taskbar icon alignment", "Căn giữa (mặc định Win 11) hoặc căn trái giống Win 10", "Center (Win 11 default) or Left-aligned (classic)", "", ""),
            ["taskbar.searchBox"] = ("Hiển thị ô tìm kiếm (Search)", "Taskbar Search button", "Điều chỉnh nút Search trên Taskbar Windows 11", "Customize the Windows 11 Search icon/box", "", ""),
            ["taskbar.hideTaskView"] = ("Ẩn nút Task View", "Hide Task View button", "Gọn thanh Taskbar hơn", "Keeps the Taskbar cleaner", "", ""),
            ["taskbar.disableWidgets"] = ("Tắt Widgets / Tin tức", "Disable Widgets / News", "Tắt bảng tin thời tiết & quảng cáo Widgets", "Removes weather & news Widgets feed", "", ""),
            ["taskbar.showAllTray"] = ("Hiện tất cả icon khay hệ thống", "Show all system tray icons", "Không ẩn icon góc phải vào mũi tên ^", "Prevents hiding tray icons under the overflow arrow", "", ""),
            ["taskbar.showEndTask"] = ("Hiện nút End Task khi chuột phải Taskbar", "Show End Task on Taskbar right-click", "Tính năng tắt nhanh ứng dụng trên Win 11", "Quickly kill apps via Taskbar context menu (Win 11)", "", ""),
            ["taskbar.cleanStartPins"] = ("Dọn sạch app ghim sẵn trong Start Menu", "Clear default Start Menu pins", "Áp dụng EmptyStartPinsSettings", "Applies EmptyStartPinsSettings", "", ""),
            ["taskbar.cleanTaskbarIcons"] = ("Làm trống icon ghim mặc định trên Taskbar", "Clear default Taskbar pins", "Áp dụng EmptyTaskbarIcons", "Applies EmptyTaskbarIcons", "", ""),
            ["taskbar.startFolders"] = ("Thư mục ghim cạnh nút nguồn Start Menu", "Folders next to Start power button", "VisiblePlaces trên Start Menu Windows 11", "VisiblePlaces on Windows 11 Start Menu", "", ""),
            ["taskbar.effects"] = ("Hiệu ứng hình ảnh (Visual Effects)", "Visual Effects preset", "Cân bằng giữa độ mượt giao diện và hiệu năng", "Balance UI animations and system performance", "", ""),

            ["extensions.showExt"] = ("Hiển thị phần mở rộng tệp (.exe, .txt, .zip)", "Show file extensions (.exe, .txt, .zip)", "HideFileExt = 0", "HideFileExt = 0", "", ""),
            ["extensions.showHidden"] = ("Hiển thị tệp và thư mục ẩn", "Show hidden files and folders", "Bật hiện Hidden files (vẫn ẩn file hệ thống được bảo vệ)", "Shows hidden files (keeps protected OS files hidden)", "", ""),
            ["extensions.classicMenu"] = ("Menu chuột phải kiểu Windows 10 (Classic)", "Classic Windows 10 right-click menu", "Không cần bấm 'Show more options'", "Skips 'Show more options' in Windows 11 Explorer", "", ""),
            ["extensions.launchThisPc"] = ("Mở File Explorer thẳng vào This PC", "Open File Explorer to This PC", "Thay vì mở vào Home/Quick Access", "Instead of Home / Quick Access", "", ""),
            ["extensions.disablePointerPrecision"] = ("Tắt gia tốc chuột (Enhance Pointer Precision)", "Disable mouse acceleration", "Giúp di chuột chính xác 1:1 khi làm việc/chơi game", "Enables 1:1 raw mouse movement", "", ""),
            ["extensions.iconThisPc"] = ("Hiện biểu tượng This PC trên Desktop", "Show This PC Desktop icon", "DesktopIcons: ThisPC", "DesktopIcons: ThisPC", "", ""),
            ["extensions.iconRecycleBin"] = ("Hiện biểu tượng Recycle Bin trên Desktop", "Show Recycle Bin Desktop icon", "DesktopIcons: RecycleBin", "DesktopIcons: RecycleBin", "", ""),
            ["extensions.iconUserFiles"] = ("Hiện thư mục User Files trên Desktop", "Show User Files Desktop icon", "DesktopIcons: UserFiles", "DesktopIcons: UserFiles", "", ""),
            ["extensions.iconControlPanel"] = ("Hiện Control Panel trên Desktop", "Show Control Panel Desktop icon", "DesktopIcons: ControlPanel", "DesktopIcons: ControlPanel", "", ""),
            ["extensions.iconNetwork"] = ("Hiện Network trên Desktop", "Show Network Desktop icon", "DesktopIcons: Network", "DesktopIcons: Network", "", ""),

            ["bypass.bypassTpm"] = ("Bỏ qua kiểm tra TPM 2.0 / Secure Boot / RAM", "Bypass TPM 2.0 / Secure Boot / RAM checks", "Thêm khóa LabConfig trong Windows PE", "Adds LabConfig bypass keys in Windows PE", "", ""),
            ["bypass.preventBitLocker"] = ("Ngăn tự động mã hóa ổ đĩa (PreventDeviceEncryption)", "Prevent automatic BitLocker encryption", "Tránh khóa dữ liệu BitLocker tự động sau cài Windows", "Prevents Windows from auto-encrypting drives after setup", "", ""),
            ["bypass.disableCoreIsolation"] = ("Tắt Memory Integrity / Core Isolation (VBS)", "Disable Memory Integrity / Core Isolation (VBS)", "Giảm tải CPU trên máy cấu hình yếu hoặc chạy giả lập", "Reduces CPU overhead on older hardware or VMs", "", ""),
            ["bypass.disableStickyKeys"] = ("Tắt phím tắt Sticky Keys (nhấn Shift 5 lần)", "Disable Sticky Keys shortcut (5x Shift)", "DisabledStickyKeysSettings", "DisabledStickyKeysSettings", "", ""),

            ["privacy.telemetry"] = ("Chế độ thu thập dữ liệu chẩn đoán", "Diagnostic Telemetry level", "Kiểm soát ExpressSettings / Telemetry", "Controls ExpressSettings / Telemetry level", "", ""),
            ["privacy.disableBing"] = ("Tắt kết quả tìm kiếm Bing trong Start Menu", "Disable Bing search in Start Menu", "DisableBingResults", "DisableBingResults", "", ""),
            ["privacy.disableUac"] = ("Tắt cảnh báo UAC (User Account Control)", "Disable UAC prompts", "Không hỏi hộp thoại xác nhận Admin", "Turns off Admin elevation confirmation dialogs", "", ""),
            ["privacy.disableSmartScreen"] = ("Tắt Windows Defender SmartScreen", "Disable Windows Defender SmartScreen", "Không chặn cảnh báo file tải về không rõ nguồn", "Stops blocking unrecognized downloaded files", "", ""),
            ["privacy.allowPsScripts"] = ("Cho phép chạy PowerShell scripts (RemoteSigned)", "Allow PowerShell scripts (RemoteSigned)", "AllowPowerShellScripts", "AllowPowerShellScripts", "", ""),
            ["privacy.enableLongPaths"] = ("Hỗ trợ đường dẫn dài > 260 ký tự (Long Paths)", "Enable NTFS Long Paths (> 260 chars)", "LongPathsEnabled = 1", "LongPathsEnabled = 1", "", ""),
            ["privacy.enableRdp"] = ("Bật Remote Desktop (RDP)", "Enable Remote Desktop (RDP)", "Cho phép điều khiển máy từ xa qua RDP", "Allows incoming Remote Desktop connections", "", ""),
            ["privacy.disableWpbt"] = ("Chặn firmware OEM tự cài phần mềm (DisableWPBT)", "Block OEM firmware app injection (DisableWPBT)", "Ngăn Windows thực thi WPBT binary từ BIOS/UEFI", "Prevents Windows from executing firmware WPBT binaries", "", ""),
            ["privacy.disableLastAccess"] = ("Tắt ghi mốc thời gian truy cập tệp (DisableLastAccess)", "Disable NTFS Last Access timestamp", "Giảm ghi không cần thiết trên SSD", "Reduces unnecessary writes on SSDs", "", ""),
            ["privacy.enableProcessAudit"] = ("Ghi nhật ký dòng lệnh tiến trình (Process Audit)", "Enable process command-line auditing", "EnabledProcessAuditSettings (IncludeCommandLine)", "EnabledProcessAuditSettings (IncludeCommandLine)", "", ""),

            ["updates.disableUpdates"] = ("Tạm tắt / chặn Windows Update tự động", "Disable automatic Windows Updates", "DisableWindowsUpdate (chỉ dùng khi cần kiểm soát bản cập nhật)", "DisableWindowsUpdate (for controlled environments)", "", ""),
            ["updates.preventAutoReboot"] = ("Ngăn tự khởi động lại khi đang đăng nhập", "Prevent auto-reboot with logged-on users", "PreventAutomaticReboot (NoAutoRebootWithLoggedOnUsers)", "PreventAutomaticReboot (NoAutoRebootWithLoggedOnUsers)", "", ""),
            ["updates.disableFastStartup"] = ("Tắt Fast Startup (Khởi động nhanh)", "Disable Fast Startup", "Giúp Shutdown tắt hẳn phần cứng & tránh lỗi dual-boot", "Ensures full hardware shutdown & safer dual-booting", "", ""),
            ["updates.disableSystemRestore"] = ("Tắt System Restore", "Disable System Restore", "Không tự tạo điểm khôi phục tốn dung lượng SSD", "Stops creating restore points that consume SSD space", "", ""),
            ["updates.deleteWindowsOld"] = ("Tự động xóa thư mục Windows.old", "Automatically delete Windows.old", "Giải phóng dung lượng sau khi cài đè Windows", "Frees disk space after upgrade/reinstall", "", ""),
            ["updates.turnOffSounds"] = ("Tắt âm thanh hệ thống Windows", "Mute Windows system sounds", "TurnOffSystemSounds", "TurnOffSystemSounds", "", ""),
            ["updates.disableAutoRestartSignOn"] = ("Không tự đăng nhập lại sau khi khởi động lại", "Disable auto sign-on after restart", "DisableAutomaticRestartSignOn", "DisableAutomaticRestartSignOn", "", ""),
            ["updates.enableNumLock"] = ("Bật sẵn phím NumLock khi vào Windows", "Enable NumLock at sign-in", "ConfigureLockKeySettings (NumLock On)", "ConfigureLockKeySettings (NumLock On)", "", ""),

            ["wifi.mode"] = ("Chế độ thiết lập Wi-Fi", "Wi-Fi setup mode", "Interactive (hỏi), Skip (bỏ qua) hoặc Nạp sẵn SSID", "Interactive (ask), Skip or Preload WLAN profile", "", ""),
            ["wifi.ssid"] = ("Tên mạng Wi-Fi (SSID)", "Wi-Fi Network Name (SSID)", "Phân biệt chữ hoa/thường", "Case-sensitive network name", "Tên Wi-Fi...", "Wi-Fi network name..."),
            ["wifi.auth"] = ("Chuẩn bảo mật Wi-Fi", "Wi-Fi security type", "Phổ biến nhất là WPA2-Personal", "Most common is WPA2-Personal", "", ""),
            ["wifi.password"] = ("Mật khẩu Wi-Fi", "Wi-Fi password", "Để trống nếu chọn Open", "Leave blank if security is Open", "", ""),
            ["wifi.hidden"] = ("Mạng ẩn (Hidden / Non-Broadcast SSID)", "Hidden network (Non-Broadcast SSID)", "Bật nếu Wi-Fi ẩn tên SSID", "Enable if SSID is hidden", "", ""),

            ["onedrive.removeOneDrive"] = ("Gỡ bỏ OneDrive tích hợp khỏi Windows", "Remove built-in OneDrive", "Gỡ gói cài đặt OneDrive tự động", "Uninstalls OneDrive during setup", "", ""),
            ["onedrive.disableAppSuggestions"] = ("Tắt gợi ý cài app & quảng cáo Start/Settings", "Disable app suggestions & Start/Settings ads", "DisableAppSuggestions", "DisableAppSuggestions", "", ""),
            ["onedrive.preventDeviceApps"] = ("Ngăn tự động cài ứng dụng nhà sản xuất thiết bị", "Prevent automatic OEM device apps", "PreventDeviceApps", "PreventDeviceApps", "", ""),

            ["office.removeOfficeHub"] = ("Gỡ bỏ gói/shortcut quảng cáo Office 365 Hub", "Remove Office 365 Hub app/shortcuts", "RemoveOffice365", "RemoveOffice365", "", ""),
            ["office.hideEdgeFre"] = ("Tắt màn hình chào mừng lần đầu của Edge", "Hide Edge First Run Experience", "HideEdgeFre", "HideEdgeFre", "", ""),
            ["office.disableEdgeBoost"] = ("Tắt Edge Startup Boost chạy nền", "Disable Edge Startup Boost", "DisableEdgeStartupBoost", "DisableEdgeStartupBoost", "", ""),
            ["office.makeEdgeUninstallable"] = ("Cho phép gỡ cài đặt Microsoft Edge", "Make Microsoft Edge uninstallable", "MakeEdgeUninstallable", "MakeEdgeUninstallable", "", ""),
            ["office.deleteEdgeShortcut"] = ("Xóa biểu tượng Microsoft Edge trên Desktop", "Delete Edge Desktop shortcut", "DeleteEdgeDesktopIcon", "DeleteEdgeDesktopIcon", "", ""),

            ["firstlogon.phase"] = ("Giai đoạn chạy (Phase)", "Execution Phase", "Thời điểm thực thi script trong quá trình cài đặt", "When the script runs during Windows setup", "", ""),
            ["firstlogon.type"] = ("Loại script", "Script type", "Lưu ý: DefaultUser không hỗ trợ VBScript", "Note: DefaultUser does not support VBScript", "", ""),
            ["firstlogon.content"] = ("Nội dung lệnh", "Command / Script content", "Nhập lệnh thực thi hoặc nội dung file .reg/.ps1", "Enter shell command or .reg/.ps1 script body", "", ""),

            ["runsync.hidePsWindows"] = ("Ẩn cửa sổ PowerShell khi chạy script nền", "Hide PowerShell windows", "HidePowerShellWindows", "HidePowerShellWindows", "", ""),
            ["runsync.restartExplorer"] = ("Khởi động lại Explorer sau khi chạy script", "Restart Explorer after scripts", "ScriptSettings.RestartExplorer", "ScriptSettings.RestartExplorer", "", ""),
            ["runsync.vmware"] = ("Tự cài VMware Tools", "Install VMware Tools", "VMwareTools", "VMwareTools", "", ""),
            ["runsync.vbox"] = ("Tự cài VirtualBox Guest Additions", "Install VirtualBox Guest Additions", "VBoxGuestAdditions", "VBoxGuestAdditions", "", ""),
            ["runsync.virtio"] = ("Tự cài VirtIO Guest Tools (QEMU/KVM)", "Install VirtIO Guest Tools (QEMU/KVM)", "VirtIoGuestTools", "VirtIoGuestTools", "", ""),
            ["runsync.parallels"] = ("Tự cài Parallels Tools", "Install Parallels Tools", "ParallelsTools", "ParallelsTools", "", ""),
        };

        // ==========================================
        // 5. CANONICAL OPTION VALUE -> ENGLISH LABEL
        // ==========================================
        private static readonly Dictionary<string, string> _optionEn = new(StringComparer.Ordinal)
        {
            ["amd64 — 64-bit x64 (Phổ biến)"] = "amd64 — 64-bit x64 (Recommended)",
            ["x86 — 32-bit (Windows 10 cũ)"] = "x86 — 32-bit (Legacy Windows 10)",
            ["arm64 — ARM 64-bit (Snapdragon)"] = "arm64 — ARM 64-bit (Snapdragon)",

            ["Hỏi thủ công khi cài (An toàn)"] = "Ask manually during setup (Safe)",
            ["Tự động xóa đĩa & chia phân vùng (GPT/MBR)"] = "Automatically wipe disk & partition (GPT/MBR)",
            ["Script Diskpart tùy chỉnh"] = "Custom Diskpart script",

            ["GPT (UEFI - Khuyên dùng)"] = "GPT (UEFI - Recommended)",
            ["MBR (Legacy BIOS)"] = "MBR (Legacy BIOS)",
            ["Tự động theo firmware"] = "Automatic based on firmware",

            ["Tạo phân vùng Recovery (1000 MB)"] = "Create Recovery partition (1000 MB)",
            ["Tạo phân vùng Recovery (990 MB)"] = "Create Recovery partition (990 MB)",
            ["Không tạo Recovery"] = "No Recovery partition",

            ["Hỏi chọn Edition khi cài (Mặc định)"] = "Ask for Edition during setup (Default)",
            ["Lấy key từ BIOS/Firmware (UEFI)"] = "Use BIOS / UEFI firmware key",
            ["Chọn sẵn Windows Edition (Generic Key)"] = "Preselect Windows Edition (Generic Key)",
            ["Chọn theo số Index trong WIM (install.wim)"] = "Select by WIM Image Index (install.wim)",
            ["Nhập Product Key thủ công"] = "Enter Product Key manually",

            ["Tự động (Windows quản lý)"] = "Automatic (Windows managed)",
            ["Tắt Pagefile"] = "Disable Pagefile",
            ["Tùy chỉnh dung lượng (MB)"] = "Custom size (MB)",

            ["Tắt toàn bộ theo dõi/quảng cáo (Khuyên dùng)"] = "Disable telemetry & ads (Recommended)",
            ["Hỏi khi cài đặt (Interactive)"] = "Ask during setup (Interactive)",
            ["Bật mặc định (EnableAll)"] = "Enable defaults (EnableAll)",

            ["Tự đăng nhập tài khoản Admin đầu tiên"] = "Auto-logon first Admin account",
            ["Không tự động đăng nhập"] = "Do not auto-logon",
            ["Bật Administrator ẩn và tự đăng nhập"] = "Enable & auto-logon built-in Administrator",

            ["Nhập tên tùy chỉnh"] = "Custom name",
            ["Ngẫu nhiên theo Windows (*)"] = "Random generated by Windows (*)",
            ["Hỏi khi cài đặt"] = "Prompt during setup",

            ["Mặc định Windows"] = "Windows default",
            ["Chế độ Tối (Dark Mode)"] = "Dark Mode",
            ["Chế độ Sáng (Light Mode)"] = "Light Mode",

            ["Hình nền mặc định Windows"] = "Default Windows wallpaper",
            ["Màu nền đơn sắc (Solid Color)"] = "Solid color",

            ["Windows mặc định"] = "Windows default",
            ["Căn trái"] = "Left-aligned",
            ["Căn giữa"] = "Centered",

            ["Hộp tìm kiếm (Search Box)"] = "Search Box",
            ["Chỉ hiện Icon tìm kiếm"] = "Search Icon only",
            ["Nhãn tìm kiếm (Search Label)"] = "Search Label",
            ["Ẩn hoàn toàn (Hide)"] = "Hide completely",

            ["Ưu tiên hiệu năng (Best Performance)"] = "Best Performance",
            ["Ưu tiên đẹp mắt (Best Appearance)"] = "Best Appearance",

            ["Settings & File Explorer"] = "Settings & File Explorer",
            ["Đầy đủ (Settings, Explorer, Downloads, Documents)"] = "Full (Settings, Explorer, Downloads, Documents)",

            ["Hạn chế chẩn đoán tùy chọn [Security]"] = "Minimal diagnostic telemetry [Security]",

            ["Bỏ qua bước thiết lập Wi-Fi (Skip)"] = "Skip Wi-Fi setup (Skip)",
            ["Nạp sẵn cấu hình Wi-Fi (Auto Connect)"] = "Preload Wi-Fi profile (Auto Connect)",

            ["FirstLogon (Sau đăng nhập lần đầu)"] = "FirstLogon (After first sign-in)",
            ["System (Quyền SYSTEM trước logon)"] = "System (SYSTEM before logon)",
            ["DefaultUser (Registry cho User mặc định)"] = "DefaultUser (Default user registry)",
            ["UserOnce (Chạy 1 lần mỗi User)"] = "UserOnce (Once per user)",
        };

        public static string OptionLabel(string canonicalValue)
        {
            if (IsVietnamese || string.IsNullOrEmpty(canonicalValue))
                return canonicalValue;

            return _optionEn.TryGetValue(canonicalValue, out string? en) ? en : canonicalValue;
        }

        // ==========================================
        // 6. APPLY LOCALE TO IN-MEMORY MODELS
        // ==========================================
        public static void ApplyLocaleToModels(IList<UnattendCategoryItem> categories, IList<UnattendFeatureItem> features)
        {
            foreach (var cat in categories)
            {
                var (name, desc) = GetCategoryText(cat.Id);
                cat.Name = name;
                cat.Description = desc;
            }

            foreach (var feat in features)
            {
                var (name, desc, detail) = GetFeatureText(feat.Id, feat.ChecklistOptions.Count);
                feat.Name = name;
                feat.Description = desc;
                feat.Detail = detail;
                feat.Pass = GetPassText(feat.Pass);

                foreach (var sf in feat.SubFields)
                {
                    ApplyFieldLocale(feat.Id, sf);
                }
                foreach (var ls in feat.ListFieldSchemas)
                {
                    ApplyFieldLocale(feat.Id, ls);
                }
            }
        }

        private static void ApplyFieldLocale(string featId, UnattendFieldDefinition field)
        {
            if (_fields.TryGetValue($"{featId}.{field.Key}", out var f))
            {
                field.Label = IsVietnamese ? f.ViL : f.EnL;
                field.Hint = IsVietnamese ? f.ViH : f.EnH;
                string ph = IsVietnamese ? f.ViP : f.EnP;
                if (!string.IsNullOrEmpty(ph))
                {
                    field.Placeholder = ph;
                }
            }
        }
    }
}
