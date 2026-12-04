using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using Schneegans.Unattend;

namespace UnattendUI;

public class MainForm : Form
{
    private readonly UnattendGenerator _generator = new();

    // Controls
    private TabControl tabControl = null!;
    private StatusStrip statusStrip = null!;
    private ToolStripStatusLabel lblStatus = null!;

    // Tab 1 Controls: Computer & Account
    private RadioButton rbCompRandom = null!;
    private RadioButton rbCompCustom = null!;
    private TextBox txtCompName = null!;

    private CheckBox chkCreateUser = null!;
    private TextBox txtUserName = null!;
    private TextBox txtDisplayName = null!;
    private TextBox txtPassword = null!;
    private ComboBox cmbGroup = null!;
    private CheckBox chkAutoLogon = null!;

    private RadioButton rbLangEn = null!;
    private RadioButton rbLangInteractive = null!;

    // Tab 2 Controls: Tweaks
    private CheckBox chkBypassHardware = null!;
    private CheckBox chkBypassNetwork = null!;
    private CheckBox chkClassicContextMenu = null!;
    private CheckBox chkLeftTaskbar = null!;
    private CheckBox chkShowFileExt = null!;
    private CheckBox chkDisableUac = null!;
    private CheckBox chkTurnOffSounds = null!;
    private CheckBox chkDisableWidgets = null!;
    private CheckBox chkDisableBing = null!;
    private CheckBox chkAllowPowerShell = null!;
    private CheckBox chkLaunchToThisPC = null!;

    // Tab 3 Controls: Bloatware
    private CheckedListBox clbBloatware = null!;
    private Button btnSelectAllBloatware = null!;
    private Button btnDeselectAllBloatware = null!;
    private Button btnSelectRecommendedBloatware = null!;

    // Tab 4 Controls: VM & Preview
    private CheckBox chkVirtIo = null!;
    private CheckBox chkVMware = null!;
    private CheckBox chkVBox = null!;
    private TextBox txtXmlPreview = null!;

    // Action Buttons
    private Button btnPreview = null!;
    private Button btnSaveXml = null!;
    private Button btnReset = null!;

    public MainForm()
    {
        InitializeComponents();
        LoadBloatwareList();
    }

    private void InitializeComponents()
    {
        Text = "Trình tạo cấu hình autounattend.xml - Unattend Generator UI";
        Size = new Size(950, 720);
        MinimumSize = new Size(850, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        BackColor = Color.FromArgb(245, 246, 248);

        // Header Panel
        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 75,
            BackColor = Color.FromArgb(24, 76, 120),
            Padding = new Padding(20, 12, 20, 12)
        };

        var lblTitle = new Label
        {
            Text = "Trình tạo tệp autounattend.xml (Windows 10 / Windows 11)",
            Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(18, 12)
        };

        var lblSubtitle = new Label
        {
            Text = "Tự động hóa quá trình cài đặt Windows: bỏ qua TPM/Secure Boot, tạo tài khoản cục bộ, gỡ bỏ bloatware",
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = Color.FromArgb(215, 230, 245),
            AutoSize = true,
            Location = new Point(20, 42)
        };

        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(lblSubtitle);
        Controls.Add(headerPanel);

        // Status Strip
        statusStrip = new StatusStrip
        {
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9f)
        };
        lblStatus = new ToolStripStatusLabel
        {
            Text = "Sẵn sàng. Tùy chỉnh các thông số và bấm 'Tạo & Lưu file' hoặc 'Xem trước XML'.",
            Spring = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        statusStrip.Items.Add(lblStatus);
        Controls.Add(statusStrip);

        // Bottom Action Panel
        var bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 60,
            BackColor = Color.FromArgb(238, 240, 244),
            Padding = new Padding(20, 10, 20, 10)
        };

        btnReset = new Button
        {
            Text = "Đặt lại mặc định",
            Size = new Size(130, 38),
            Location = new Point(20, 11),
            BackColor = Color.White,
            FlatStyle = FlatStyle.System
        };
        btnReset.Click += (s, e) => ResetToDefaults();

        btnPreview = new Button
        {
            Text = "Xem trước XML",
            Size = new Size(140, 38),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(620, 11),
            BackColor = Color.White,
            FlatStyle = FlatStyle.System
        };
        btnPreview.Click += (s, e) => GenerateAndShowXml(previewOnly: true);

        btnSaveXml = new Button
        {
            Text = "Tạo & Lưu file XML...",
            Size = new Size(160, 38),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(770, 11),
            BackColor = Color.FromArgb(0, 120, 215),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            FlatStyle = FlatStyle.Flat
        };
        btnSaveXml.FlatAppearance.BorderSize = 0;
        btnSaveXml.Click += (s, e) => GenerateAndShowXml(previewOnly: false);

        bottomPanel.Controls.Add(btnReset);
        bottomPanel.Controls.Add(btnPreview);
        bottomPanel.Controls.Add(btnSaveXml);
        Controls.Add(bottomPanel);

        // Tab Control
        tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Padding = new Point(12, 8),
            Font = new Font("Segoe UI", 9.5f)
        };

        var tabAccount = new TabPage("1. Tài khoản & Máy tính");
        var tabTweaks = new TabPage("2. Tinh chỉnh Windows 11");
        var tabBloatware = new TabPage("3. Gỡ bỏ Bloatware");
        var tabPreview = new TabPage("4. Máy ảo & Xem trước XML");

        SetupTabAccount(tabAccount);
        SetupTabTweaks(tabTweaks);
        SetupTabBloatware(tabBloatware);
        SetupTabPreview(tabPreview);

        tabControl.TabPages.Add(tabAccount);
        tabControl.TabPages.Add(tabTweaks);
        tabControl.TabPages.Add(tabBloatware);
        tabControl.TabPages.Add(tabPreview);

        Controls.Add(tabControl);
        tabControl.BringToFront();
    }

    private void SetupTabAccount(TabPage tab)
    {
        tab.AutoScroll = true;
        tab.Padding = new Padding(20);

        // GroupBox Computer Name
        var grpComp = new GroupBox
        {
            Text = "Tên máy tính (Computer Name)",
            Location = new Point(20, 15),
            Size = new Size(880, 100),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        rbCompRandom = new RadioButton
        {
            Text = "Tạo ngẫu nhiên theo mặc định của Windows",
            Location = new Point(25, 28),
            AutoSize = true,
            Checked = true
        };

        rbCompCustom = new RadioButton
        {
            Text = "Đặt tên máy tính cụ thể (tối đa 15 ký tự):",
            Location = new Point(25, 58),
            AutoSize = true
        };

        txtCompName = new TextBox
        {
            Location = new Point(310, 56),
            Size = new Size(200, 25),
            Text = "DESKTOP-PC",
            Enabled = false,
            MaxLength = 15
        };

        rbCompCustom.CheckedChanged += (s, e) => txtCompName.Enabled = rbCompCustom.Checked;

        grpComp.Controls.Add(rbCompRandom);
        grpComp.Controls.Add(rbCompCustom);
        grpComp.Controls.Add(txtCompName);
        tab.Controls.Add(grpComp);

        // GroupBox User Account
        var grpUser = new GroupBox
        {
            Text = "Tài khoản người dùng cục bộ (Local User Account)",
            Location = new Point(20, 125),
            Size = new Size(880, 200),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        chkCreateUser = new CheckBox
        {
            Text = "Tạo tài khoản cục bộ tự động (Bỏ qua ép buộc tài khoản Microsoft)",
            Location = new Point(25, 28),
            AutoSize = true,
            Checked = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };

        var lblUser = new Label { Text = "Tên đăng nhập:", Location = new Point(25, 68), AutoSize = true };
        txtUserName = new TextBox { Location = new Point(140, 65), Size = new Size(200, 25), Text = "Admin" };

        var lblDisplay = new Label { Text = "Tên hiển thị:", Location = new Point(380, 68), AutoSize = true };
        txtDisplayName = new TextBox { Location = new Point(480, 65), Size = new Size(200, 25), Text = "Administrator" };

        var lblPass = new Label { Text = "Mật khẩu:", Location = new Point(25, 108), AutoSize = true };
        txtPassword = new TextBox { Location = new Point(140, 105), Size = new Size(200, 25), Text = "" };

        var lblGroup = new Label { Text = "Nhóm quyền:", Location = new Point(380, 108), AutoSize = true };
        cmbGroup = new ComboBox
        {
            Location = new Point(480, 105),
            Size = new Size(200, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        cmbGroup.Items.Add(Constants.AdministratorsGroup);
        cmbGroup.Items.Add(Constants.UsersGroup);
        cmbGroup.SelectedIndex = 0;

        chkAutoLogon = new CheckBox
        {
            Text = "Tự động đăng nhập vào Windows sau khi cài xong (Auto-Logon)",
            Location = new Point(25, 150),
            AutoSize = true,
            Checked = true
        };

        chkCreateUser.CheckedChanged += (s, e) =>
        {
            bool en = chkCreateUser.Checked;
            txtUserName.Enabled = en;
            txtDisplayName.Enabled = en;
            txtPassword.Enabled = en;
            cmbGroup.Enabled = en;
            chkAutoLogon.Enabled = en;
        };

        grpUser.Controls.Add(chkCreateUser);
        grpUser.Controls.Add(lblUser);
        grpUser.Controls.Add(txtUserName);
        grpUser.Controls.Add(lblDisplay);
        grpUser.Controls.Add(txtDisplayName);
        grpUser.Controls.Add(lblPass);
        grpUser.Controls.Add(txtPassword);
        grpUser.Controls.Add(lblGroup);
        grpUser.Controls.Add(cmbGroup);
        grpUser.Controls.Add(chkAutoLogon);
        tab.Controls.Add(grpUser);

        // GroupBox Language
        var grpLang = new GroupBox
        {
            Text = "Ngôn ngữ & Vùng (Language & Region)",
            Location = new Point(20, 335),
            Size = new Size(880, 95),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        rbLangEn = new RadioButton
        {
            Text = "Tự động cấu hình chuẩn tiếng Anh Mỹ (English - US / bàn phím US)",
            Location = new Point(25, 28),
            AutoSize = true,
            Checked = true
        };

        rbLangInteractive = new RadioButton
        {
            Text = "Để người dùng tự chọn khi bắt đầu cài đặt (Interactive)",
            Location = new Point(25, 58),
            AutoSize = true
        };

        grpLang.Controls.Add(rbLangEn);
        grpLang.Controls.Add(rbLangInteractive);
        tab.Controls.Add(grpLang);
    }

    private void SetupTabTweaks(TabPage tab)
    {
        tab.AutoScroll = true;
        tab.Padding = new Padding(20);

        var grpBypass = new GroupBox
        {
            Text = "Vượt rào kiểm tra yêu cầu phần cứng & kết nối (Bypass)",
            Location = new Point(20, 15),
            Size = new Size(880, 100),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        chkBypassHardware = new CheckBox
        {
            Text = "Bỏ qua yêu cầu TPM 2.0, Secure Boot, RAM và CPU tối thiểu của Windows 11",
            Location = new Point(25, 28),
            AutoSize = true,
            Checked = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };

        chkBypassNetwork = new CheckBox
        {
            Text = "Bỏ qua bắt buộc kết nối mạng OOBE (cho phép hoàn tất cài đặt không cần Internet)",
            Location = new Point(25, 60),
            AutoSize = true,
            Checked = true
        };

        grpBypass.Controls.Add(chkBypassHardware);
        grpBypass.Controls.Add(chkBypassNetwork);
        tab.Controls.Add(grpBypass);

        var grpTweaks = new GroupBox
        {
            Text = "Tinh chỉnh giao diện và hệ thống (Tweaks)",
            Location = new Point(20, 125),
            Size = new Size(880, 290),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        chkClassicContextMenu = new CheckBox
        {
            Text = "Khôi phục menu chuột phải kiểu cổ điển như Windows 10 (Classic Context Menu)",
            Location = new Point(25, 30),
            AutoSize = true,
            Checked = true
        };

        chkLeftTaskbar = new CheckBox
        {
            Text = "Căn nút Start và biểu tượng Taskbar sang bên trái (Left-aligned Taskbar)",
            Location = new Point(25, 60),
            AutoSize = true,
            Checked = true
        };

        chkShowFileExt = new CheckBox
        {
            Text = "Luôn hiển thị phần mở rộng tệp tin (.txt, .exe, .zip...)",
            Location = new Point(25, 90),
            AutoSize = true,
            Checked = true
        };

        chkLaunchToThisPC = new CheckBox
        {
            Text = "Mở File Explorer trực tiếp vào 'This PC' thay vì Home/Quick Access",
            Location = new Point(25, 120),
            AutoSize = true,
            Checked = true
        };

        chkAllowPowerShell = new CheckBox
        {
            Text = "Cho phép chạy script PowerShell tự do (Unrestricted Execution Policy)",
            Location = new Point(25, 150),
            AutoSize = true,
            Checked = true
        };

        chkDisableUac = new CheckBox
        {
            Text = "Tắt hộp thoại thông báo kiểm soát người dùng (Disable UAC)",
            Location = new Point(25, 180),
            AutoSize = true,
            Checked = false
        };

        chkTurnOffSounds = new CheckBox
        {
            Text = "Tắt toàn bộ hiệu ứng âm thanh cảnh báo của hệ thống",
            Location = new Point(25, 210),
            AutoSize = true,
            Checked = false
        };

        chkDisableWidgets = new CheckBox
        {
            Text = "Vô hiệu hóa tính năng Widgets trên thanh Taskbar",
            Location = new Point(25, 240),
            AutoSize = true,
            Checked = true
        };

        chkDisableBing = new CheckBox
        {
            Text = "Tắt kết quả tìm kiếm web Bing trong thanh tìm kiếm Windows",
            Location = new Point(480, 30),
            AutoSize = true,
            Checked = true
        };

        grpTweaks.Controls.Add(chkClassicContextMenu);
        grpTweaks.Controls.Add(chkLeftTaskbar);
        grpTweaks.Controls.Add(chkShowFileExt);
        grpTweaks.Controls.Add(chkLaunchToThisPC);
        grpTweaks.Controls.Add(chkAllowPowerShell);
        grpTweaks.Controls.Add(chkDisableUac);
        grpTweaks.Controls.Add(chkTurnOffSounds);
        grpTweaks.Controls.Add(chkDisableWidgets);
        grpTweaks.Controls.Add(chkDisableBing);
        tab.Controls.Add(grpTweaks);
    }

    private void SetupTabBloatware(TabPage tab)
    {
        tab.Padding = new Padding(20);

        var lblNote = new Label
        {
            Text = "Chọn các ứng dụng mặc định muốn gỡ bỏ hoàn toàn trong quá trình cài đặt Windows:",
            Location = new Point(20, 15),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };
        tab.Controls.Add(lblNote);

        var pnlButtons = new Panel
        {
            Location = new Point(20, 45),
            Size = new Size(880, 35),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        btnSelectRecommendedBloatware = new Button
        {
            Text = "Chọn danh sách gợi ý gỡ bỏ",
            Size = new Size(200, 30),
            Location = new Point(0, 0),
            FlatStyle = FlatStyle.System
        };
        btnSelectRecommendedBloatware.Click += (s, e) => SelectRecommendedBloatware();

        btnSelectAllBloatware = new Button
        {
            Text = "Chọn tất cả",
            Size = new Size(110, 30),
            Location = new Point(210, 0),
            FlatStyle = FlatStyle.System
        };
        btnSelectAllBloatware.Click += (s, e) => SetAllBloatwareState(true);

        btnDeselectAllBloatware = new Button
        {
            Text = "Bỏ chọn tất cả",
            Size = new Size(110, 30),
            Location = new Point(330, 0),
            FlatStyle = FlatStyle.System
        };
        btnDeselectAllBloatware.Click += (s, e) => SetAllBloatwareState(false);

        pnlButtons.Controls.Add(btnSelectRecommendedBloatware);
        pnlButtons.Controls.Add(btnSelectAllBloatware);
        pnlButtons.Controls.Add(btnDeselectAllBloatware);
        tab.Controls.Add(pnlButtons);

        clbBloatware = new CheckedListBox
        {
            Location = new Point(20, 90),
            Size = new Size(880, 370),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            CheckOnClick = true,
            IntegralHeight = false
        };
        tab.Controls.Add(clbBloatware);
    }

    private void SetupTabPreview(TabPage tab)
    {
        tab.Padding = new Padding(20);

        var grpVm = new GroupBox
        {
            Text = "Tích hợp Driver máy ảo (Virtualization Drivers)",
            Location = new Point(20, 15),
            Size = new Size(880, 75),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        chkVirtIo = new CheckBox
        {
            Text = "VirtIO Guest Tools (KVM / Proxmox)",
            Location = new Point(25, 30),
            AutoSize = true
        };

        chkVMware = new CheckBox
        {
            Text = "VMware Tools",
            Location = new Point(310, 30),
            AutoSize = true
        };

        chkVBox = new CheckBox
        {
            Text = "VirtualBox Guest Additions",
            Location = new Point(480, 30),
            AutoSize = true
        };

        grpVm.Controls.Add(chkVirtIo);
        grpVm.Controls.Add(chkVMware);
        grpVm.Controls.Add(chkVBox);
        tab.Controls.Add(grpVm);

        var lblPreview = new Label
        {
            Text = "Nội dung tệp XML sinh ra:",
            Location = new Point(20, 100),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };
        tab.Controls.Add(lblPreview);

        txtXmlPreview = new TextBox
        {
            Location = new Point(20, 125),
            Size = new Size(880, 335),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Multiline = true,
            ScrollBars = ScrollBars.Both,
            ReadOnly = true,
            Font = new Font("Consolas", 9.5f, FontStyle.Regular),
            BackColor = Color.FromArgb(250, 250, 250),
            WordWrap = false
        };
        tab.Controls.Add(txtXmlPreview);
    }

    private void LoadBloatwareList()
    {
        clbBloatware.Items.Clear();
        var bloatwares = _generator.Bloatwares.Values
            .OrderBy(b => b.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        foreach (var b in bloatwares)
        {
            clbBloatware.Items.Add(new BloatwareItem(b), IsRecommendedBloatware(b));
        }
    }

    private static bool IsRecommendedBloatware(Bloatware b)
    {
        return b.Id is "RemoveTeams" or "RemoveOutlook" or "RemoveCortana" or "RemoveOneDrive"
            or "RemoveBingSearch" or "RemoveNews" or "RemoveClipchamp" or "RemoveGetHelp"
            or "RemoveFeedbackHub" or "RemoveTips" or "RemoveWeather" or "RemoveSkype";
    }

    private void SetAllBloatwareState(bool state)
    {
        for (int i = 0; i < clbBloatware.Items.Count; i++)
        {
            clbBloatware.SetItemChecked(i, state);
        }
    }

    private void SelectRecommendedBloatware()
    {
        for (int i = 0; i < clbBloatware.Items.Count; i++)
        {
            if (clbBloatware.Items[i] is BloatwareItem item)
            {
                clbBloatware.SetItemChecked(i, IsRecommendedBloatware(item.Bloatware));
            }
        }
    }

    private void ResetToDefaults()
    {
        rbCompRandom.Checked = true;
        txtCompName.Text = "DESKTOP-PC";

        chkCreateUser.Checked = true;
        txtUserName.Text = "Admin";
        txtDisplayName.Text = "Administrator";
        txtPassword.Text = "";
        cmbGroup.SelectedIndex = 0;
        chkAutoLogon.Checked = true;

        rbLangEn.Checked = true;

        chkBypassHardware.Checked = true;
        chkBypassNetwork.Checked = true;

        chkClassicContextMenu.Checked = true;
        chkLeftTaskbar.Checked = true;
        chkShowFileExt.Checked = true;
        chkLaunchToThisPC.Checked = true;
        chkAllowPowerShell.Checked = true;
        chkDisableUac.Checked = false;
        chkTurnOffSounds.Checked = false;
        chkDisableWidgets.Checked = true;
        chkDisableBing.Checked = true;

        chkVirtIo.Checked = false;
        chkVMware.Checked = false;
        chkVBox.Checked = false;

        SelectRecommendedBloatware();
        lblStatus.Text = "Đã đặt lại các thiết lập về mặc định.";
    }

    private Configuration BuildConfiguration()
    {
        // 1. Language
        ILanguageSettings langSettings = rbLangEn.Checked
            ? new UnattendedLanguageSettings(
                ImageLanguage: _generator.Lookup<ImageLanguage>("en-US"),
                LocaleAndKeyboard: new LocaleAndKeyboard(
                    _generator.Lookup<UserLocale>("en-US"),
                    _generator.Lookup<KeyboardIdentifier>("00000409")
                ),
                LocaleAndKeyboard2: null,
                LocaleAndKeyboard3: null,
                GeoLocation: _generator.Lookup<GeoLocation>("244")
            )
            : new InteractiveLanguageSettings();

        // 2. Computer Name
        IComputerNameSettings compNameSettings = rbCompCustom.Checked && !string.IsNullOrWhiteSpace(txtCompName.Text)
            ? new CustomComputerNameSettings(txtCompName.Text.Trim())
            : new RandomComputerNameSettings();

        // 3. Account
        IAccountSettings accountSettings;
        if (chkCreateUser.Checked)
        {
            string userName = string.IsNullOrWhiteSpace(txtUserName.Text) ? "Admin" : txtUserName.Text.Trim();
            string displayName = string.IsNullOrWhiteSpace(txtDisplayName.Text) ? userName : txtDisplayName.Text.Trim();
            string password = txtPassword.Text ?? "";
            string group = cmbGroup.SelectedItem?.ToString() ?? Constants.AdministratorsGroup;

            var account = new Account(userName, displayName, password, group);
            IAutoLogonSettings autoLogon = (chkAutoLogon.Checked && group == Constants.AdministratorsGroup)
                ? new OwnAutoLogonSettings()
                : new NoneAutoLogonSettings();

            accountSettings = new UnattendedAccountSettings(
                accounts: ImmutableList.Create(account),
                autoLogonSettings: autoLogon,
                obscurePasswords: false
            );
        }
        else
        {
            accountSettings = new InteractiveLocalAccountSettings();
        }

        // 4. Bloatware
        var selectedBloatware = clbBloatware.CheckedItems
            .OfType<BloatwareItem>()
            .Select(item => item.Bloatware)
            .ToImmutableList();

        // 5. PE Settings (Bypass Requirements)
        IPESettings peSettings = new DefaultPESettings(
            EditionSettings: new InteractiveEditionSettings(),
            BypassRequirementsCheck: chkBypassHardware.Checked,
            UseConfigurationSet: false
        );

        // 6. Return Configuration
        return Configuration.Default with
        {
            LanguageSettings = langSettings,
            ComputerNameSettings = compNameSettings,
            AccountSettings = accountSettings,
            PESettings = peSettings,
            Bloatwares = selectedBloatware,
            BypassNetworkCheck = chkBypassNetwork.Checked,
            ClassicContextMenu = chkClassicContextMenu.Checked,
            LeftTaskbar = chkLeftTaskbar.Checked,
            ShowFileExtensions = chkShowFileExt.Checked,
            DisableUac = chkDisableUac.Checked,
            AllowPowerShellScripts = chkAllowPowerShell.Checked,
            TurnOffSystemSounds = chkTurnOffSounds.Checked,
            DisableWidgets = chkDisableWidgets.Checked,
            DisableBingResults = chkDisableBing.Checked,
            LaunchToThisPC = chkLaunchToThisPC.Checked,
            VirtIoGuestTools = chkVirtIo.Checked,
            VMwareTools = chkVMware.Checked,
            VBoxGuestAdditions = chkVBox.Checked
        };
    }

    private void GenerateAndShowXml(bool previewOnly)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            lblStatus.Text = "Đang tạo tệp XML...";

            var config = BuildConfiguration();
            XmlDocument doc = _generator.GenerateXml(config);
            byte[] bytes = UnattendGenerator.Serialize(doc);
            string xmlContent = Encoding.UTF8.GetString(bytes);

            txtXmlPreview.Text = xmlContent;

            if (previewOnly)
            {
                tabControl.SelectedTab = tabControl.TabPages[3]; // Switch to Preview tab
                lblStatus.Text = $"Đã sinh tệp XML thành công! Dung lượng: {bytes.Length:N0} bytes.";
                return;
            }

            using var sfd = new SaveFileDialog
            {
                Filter = "Tệp XML (*.xml)|*.xml|Tất cả tệp (*.*)|*.*",
                FileName = "autounattend.xml",
                Title = "Chọn nơi lưu tệp cấu hình autounattend.xml"
            };

            if (sfd.ShowDialog(this) == DialogResult.OK)
            {
                File.WriteAllBytes(sfd.FileName, bytes);
                lblStatus.Text = $"Đã lưu tệp XML thành công tại: {sfd.FileName}";
                MessageBox.Show(
                    $"Tệp autounattend.xml đã được lưu thành công tại:\n{sfd.FileName}\n\nBạn có thể sao chép tệp này vào thư mục gốc của USB cài Windows để tiến hành cài đặt tự động.",
                    "Thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
            else
            {
                lblStatus.Text = "Đã hủy lưu tệp.";
            }
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"Lỗi: {ex.Message}";
            MessageBox.Show(
                $"Đã xảy ra lỗi khi tạo XML:\n\n{ex.Message}",
                "Lỗi cấu hình",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private record BloatwareItem(Bloatware Bloatware)
    {
        public override string ToString() => Bloatware.DisplayName;
    }
}

