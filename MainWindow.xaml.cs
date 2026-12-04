using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using HyperLisUI.Helpers;

namespace HyperLisUI;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private Views.DashboardView? _dashboardView;
    private Views.GeneralView? _generalView;
    private Views.WindowsView? _windowsView;
    private Views.WindowsDescriptionView? _windowsDescriptionView;
    private Views.GameConfigsView? _gameConfigsView;
    private Views.GameConfigsDescriptionView? _gameConfigsDescriptionView;
    private bool _isJobCancelled = false;

    private Views.DefaultDescriptionView? _defaultDescriptionView;
    private Views.CleaningView? _cleaningView;
    private Views.CleaningRightView? _cleaningRightView;
    private Views.StartupAppsView? _startupAppsView;
    private Views.StartupDescriptionView? _startupDescriptionView;
    private Views.UWPAppsView? _uwpAppsView;
    private Views.UWPDescriptionView? _uwpDescriptionView;
    private Views.ExtendFeaturesView? _extendFeaturesView;
    private Views.ExtendFeaturesDescriptionView? _extendFeaturesDescriptionView;
    private Views.USBBootView? _usbBootView;
    private Views.USBBootDescriptionView? _usbBootDescriptionView;
    private Views.WSAPView? _wsapView;
    private Views.WSAPDescriptionView? _wsapDescriptionView;
    private Views.FixGameErrorsView? _fixGameErrorsView;
    private Views.FixGameErrorsDescriptionView? _fixGameErrorsDescriptionView;
    private Views.PrinterErrorsView? _printerErrorsView;
    private Views.PrinterErrorsDescriptionView? _printerErrorsDescriptionView;
    private Views.WindowsErrorsView? _windowsErrorsView;
    private Views.WindowsErrorsDescriptionView? _windowsErrorsDescriptionView;
    private Views.HardwareInfoView? _hardwareInfoView;
    private Views.HardwareInfoDescriptionView? _hardwareInfoDescriptionView;
    private Views.StorageAnalyzerView? _storageAnalyzerView;
    private Views.SettingsView? _settingsView;
    private Views.SettingsDescriptionView? _settingsDescriptionView;
    private Views.DownloadView? _downloadView;
    private Views.NetworkView? _networkView;
    private Views.NetworkDescriptionView? _networkDescriptionView;
    private Views.OfficeView? _officeView;
    private Views.ConvertSKUView? _convertSKUView;
    private Views.LicenseView? _licenseView;
    private Views.UnattendStudioView? _unattendStudioView;

    // Lazy-loaded properties for high performance and instant startup
    private Views.GeneralView GeneralView => _generalView ??= new Views.GeneralView();
    private Views.WindowsView WindowsView => _windowsView ??= new Views.WindowsView();
    private Views.WindowsDescriptionView WindowsDescriptionView => _windowsDescriptionView ??= new Views.WindowsDescriptionView();
    private Views.GameConfigsView GameConfigsView => _gameConfigsView ??= new Views.GameConfigsView();
    private Views.GameConfigsDescriptionView GameConfigsDescriptionView => _gameConfigsDescriptionView ??= new Views.GameConfigsDescriptionView();
    private Views.CleaningView CleaningView => _cleaningView ??= new Views.CleaningView();
    private Views.CleaningRightView CleaningRightView => _cleaningRightView ??= new Views.CleaningRightView();
    private Views.StartupAppsView StartupAppsView => _startupAppsView ??= new Views.StartupAppsView();
    private Views.StartupDescriptionView StartupDescriptionView => _startupDescriptionView ??= new Views.StartupDescriptionView();
    private Views.UWPAppsView UWPAppsView => _uwpAppsView ??= new Views.UWPAppsView();
    private Views.UWPDescriptionView UWPDescriptionView => _uwpDescriptionView ??= new Views.UWPDescriptionView();
    private Views.ExtendFeaturesView ExtendFeaturesView => _extendFeaturesView ??= new Views.ExtendFeaturesView();
    private Views.ExtendFeaturesDescriptionView ExtendFeaturesDescriptionView => _extendFeaturesDescriptionView ??= new Views.ExtendFeaturesDescriptionView();
    private Views.USBBootView USBBootView => _usbBootView ??= new Views.USBBootView();
    private Views.USBBootDescriptionView USBBootDescriptionView => _usbBootDescriptionView ??= new Views.USBBootDescriptionView();
    private Views.WSAPView WSAPView => _wsapView ??= new Views.WSAPView();
    private Views.WSAPDescriptionView WSAPDescriptionView => _wsapDescriptionView ??= new Views.WSAPDescriptionView();
    private Views.FixGameErrorsView FixGameErrorsView => _fixGameErrorsView ??= new Views.FixGameErrorsView();
    private Views.FixGameErrorsDescriptionView FixGameErrorsDescriptionView => _fixGameErrorsDescriptionView ??= new Views.FixGameErrorsDescriptionView();
    private Views.PrinterErrorsView PrinterErrorsView => _printerErrorsView ??= new Views.PrinterErrorsView();
    private Views.PrinterErrorsDescriptionView PrinterErrorsDescriptionView => _printerErrorsDescriptionView ??= new Views.PrinterErrorsDescriptionView();
    private Views.WindowsErrorsView WindowsErrorsView => _windowsErrorsView ??= new Views.WindowsErrorsView();
    private Views.WindowsErrorsDescriptionView WindowsErrorsDescriptionView => _windowsErrorsDescriptionView ??= new Views.WindowsErrorsDescriptionView();
    private Views.HardwareInfoView HardwareInfoView => _hardwareInfoView ??= new Views.HardwareInfoView();
    private Views.HardwareInfoDescriptionView HardwareInfoDescriptionView => _hardwareInfoDescriptionView ??= new Views.HardwareInfoDescriptionView();
    private Views.StorageAnalyzerView StorageAnalyzerView => _storageAnalyzerView ??= new Views.StorageAnalyzerView();
    private Views.SettingsView SettingsView => _settingsView ??= new Views.SettingsView();
    private Views.SettingsDescriptionView SettingsDescriptionView => _settingsDescriptionView ??= new Views.SettingsDescriptionView();
    private Views.DownloadView DownloadView => _downloadView ??= new Views.DownloadView();
    private Views.NetworkView NetworkView => _networkView ??= new Views.NetworkView();
    private Views.NetworkDescriptionView NetworkDescriptionView => _networkDescriptionView ??= new Views.NetworkDescriptionView();
    private Views.OfficeView OfficeView => _officeView ??= new Views.OfficeView();
    private Views.ConvertSKUView ConvertSKUView => _convertSKUView ??= new Views.ConvertSKUView();
    private Views.LicenseView LicenseView
    {
        get
        {
            if (_licenseView == null)
            {
                _licenseView = new Views.LicenseView();
                _licenseView.NavigateRequested += DashboardView_NavigateRequested;
            }
            return _licenseView;
        }
    }
    private Views.DefaultDescriptionView DefaultDescriptionView => _defaultDescriptionView ??= new Views.DefaultDescriptionView();
    private Views.UnattendStudioView UnattendStudioView => _unattendStudioView ??= new Views.UnattendStudioView();

    public MainWindow()
    {
        InitializeComponent();
        this.Loaded += MainWindow_Loaded;

        // Initialize localization: load saved language preference
        string savedLang = LocalizationService.LoadLanguagePreference();
        LocalizationService.LoadLanguage(savedLang);
        LocalizationService.LanguageChanged += OnLanguageChanged;

        _dashboardView = new Views.DashboardView();
        _dashboardView.NavigateRequested += DashboardView_NavigateRequested;

        UpdateView(_dashboardView, null, true);
        
        // Hide SearchContainer by default (General tab is active)
        if (SearchContainer != null) SearchContainer.Visibility = Visibility.Collapsed;

        if (GlobalLoadingOverlay != null)
        {
            GlobalLoadingOverlay.Cancelled += GlobalLoadingOverlay_Cancelled;
        }
    }
    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        // Fix for app starting in background/minimized
        this.Activate();
        this.Topmost = true;
        this.Topmost = false;
        this.Focus();

        // Apply translations to MainWindow (navigation sidebar)
        ApplyMainWindowTranslations();

        // Dynamically scale down if the screen logical resolution is too small
        double workAreaWidth = SystemParameters.WorkArea.Width;
        double workAreaHeight = SystemParameters.WorkArea.Height;

        if (this.Height > workAreaHeight || this.Width > workAreaWidth)
        {
            double scaleY = (workAreaHeight * 0.95) / this.Height;
            double scaleX = (workAreaWidth * 0.95) / this.Width;
            double minScale = Math.Min(scaleX, Math.Min(scaleY, 1.0));

            this.Width *= minScale;
            this.Height *= minScale;

            this.Left = (workAreaWidth - this.Width) / 2 + SystemParameters.WorkArea.Left;
            this.Top = (workAreaHeight - this.Height) / 2 + SystemParameters.WorkArea.Top;
        }
    }

    private void OnLanguageChanged()
    {
        // Refresh navigation sidebar text when language changes
        Dispatcher.Invoke(() => ApplyMainWindowTranslations());
    }

    private void ApplyMainWindowTranslations()
    {
        // Direct assignments — safer than visual tree traversal for custom templates
        if (NavDashboard != null) NavDashboard.Content = LocalizationService.Get("NavDashboard") ?? "Dashboard";
        if (NavGeneral != null) NavGeneral.Content = LocalizationService.Get("NavGeneral") ?? "General";
        if (NavWindows != null) NavWindows.Content = LocalizationService.Get("NavWindows") ?? "Windows";
        if (NavUWPApps != null) NavUWPApps.Content = LocalizationService.Get("NavUWPApps") ?? "UWP Apps";
        if (NavStartup != null) NavStartup.Content = LocalizationService.Get("NavStartup") ?? "Startup Apps";
        if (NavDownload != null) NavDownload.Content = LocalizationService.Get("NavDownload") ?? "App Installer";
        if (NavCleaning != null) NavCleaning.Content = LocalizationService.Get("NavCleaning") ?? "Cleaning";
        if (NavNetwork != null) NavNetwork.Content = LocalizationService.Get("NavNetwork") ?? "Network";
        if (NavUSBBoot != null) NavUSBBoot.Content = LocalizationService.Get("NavUSBBoot") ?? "USB Boot";
        if (NavHardware != null) NavHardware.Content = LocalizationService.Get("NavHardware") ?? "Hardware Info";
        if (NavStorageAnalyzer != null) NavStorageAnalyzer.Content = LocalizationService.Get("NavStorageAnalyzer") ?? "Storage Space Analyzer";
        if (NavPrinterErrors != null) NavPrinterErrors.Content = LocalizationService.Get("NavPrinterErrors") ?? "Printer Errors";
        if (NavWindowsErrors != null) NavWindowsErrors.Content = LocalizationService.Get("titleWindowsErrors") ?? "Fix Windows Error";
        if (NavOffice != null) NavOffice.Content = LocalizationService.Get("NavOffice") ?? "Office Setup";
        if (NavExtendFeatures != null) NavExtendFeatures.Content = LocalizationService.Get("NavExtendFeatures") ?? "Extend Features";
        if (NavGameConfigs != null) NavGameConfigs.Content = LocalizationService.Get("NavGameConfigs") ?? "Game Configs";
        if (NavFixGame != null) NavFixGame.Content = LocalizationService.Get("NavFixGame") ?? "Fix game errors";
        if (NavWSAP != null) NavWSAP.Content = LocalizationService.Get("NavWSAP") ?? "WSAP";
        if (NavConvertSKU != null) NavConvertSKU.Content = LocalizationService.Get("NavConvertSKU") ?? "Convert SKUs";
        if (NavLicense != null) NavLicense.Content = LocalizationService.Get("NavLicense") ?? "Manage License";
        if (NavUnattendStudio != null) NavUnattendStudio.Content = LocalizationService.Get("NavUnattendStudio") ?? "Unattend Studio";
        if (NavSettings != null) NavSettings.Content = LocalizationService.Get("Settings") ?? "Settings";

        // Group Titles & Subtitles
        if (LblGroupOptimization != null) LblGroupOptimization.Text = LocalizationService.Get("NavGroupOptimization") ?? "Optimization";
        if (LblGroupOptimizationSub != null) LblGroupOptimizationSub.Text = LocalizationService.Get("NavGroupOptimizationSub") ?? "Tối ưu hiệu năng";
        if (LblGroupWindowsApps != null) LblGroupWindowsApps.Text = LocalizationService.Get("NavGroupWindowsApps") ?? "Apps & Software";
        if (LblGroupWindowsAppsSub != null) LblGroupWindowsAppsSub.Text = LocalizationService.Get("NavGroupWindowsAppsSub") ?? "Install & Remove";
        if (LblGroupRepairRecovery != null) LblGroupRepairRecovery.Text = LocalizationService.Get("NavGroupRepairRecovery") ?? "Repair & Recovery";
        if (LblGroupRepairRecoverySub != null) LblGroupRepairRecoverySub.Text = LocalizationService.Get("NavGroupRepairRecoverySub") ?? "Sửa lỗi và khôi phục";
        if (LblGroupHardwareSystem != null) LblGroupHardwareSystem.Text = LocalizationService.Get("NavGroupHardwareSystem") ?? "Hardware & System";
        if (LblGroupHardwareSystemSub != null) LblGroupHardwareSystemSub.Text = LocalizationService.Get("NavGroupHardwareSystemSub") ?? "Thông tin thiết bị";
        if (LblGroupAdvancedTools != null) LblGroupAdvancedTools.Text = LocalizationService.Get("NavGroupAdvancedTools") ?? "Advanced Tools";
        if (LblGroupAdvancedToolsSub != null) LblGroupAdvancedToolsSub.Text = LocalizationService.Get("NavGroupAdvancedToolsSub") ?? "Công cụ chuyên sâu";

        // Global Restart Button
        if (BtnGlobalRestart != null)
        {
            string restartText = LocalizationService.Get("btnRestartToApply");
            BtnGlobalRestart.Content = !string.IsNullOrWhiteSpace(restartText) ? restartText : "⟳ Restart to apply changes";
        }
    }

    private void GlobalLoadingOverlay_Cancelled(object sender, EventArgs e)
    {
        _isJobCancelled = true;
        HideLoading();
        // The running task will fail on next progress update or if it checks flags
    }

    private void UpdateView(UserControl mainView, UserControl? rightView, bool spansTwoColumns = true)
    {
        if (MainContentControl != null)
        {
            MainContentControl.Content = mainView;
            Grid.SetColumnSpan(MainContentControl, spansTwoColumns ? 2 : 1);
            MainContentControl.Margin = spansTwoColumns ? new Thickness(20, 20, 20, 20) : new Thickness(30, 20, 10, 20);
        }
        if (RightPanelContent != null)
        {
            RightPanelContent.Content = rightView;
        }
        if (RightPanelBorder != null)
        {
            // If spansTwoColumns is true and rightView is null (or specific logic), we might want to hide the border to avoid blocking clicks.
            // For DownloadView specifically, we want full width and NO right panel overlay.
            // A simple heuristic: if rightView is null, hide the border.
            RightPanelBorder.Visibility = (rightView == null) ? Visibility.Collapsed : Visibility.Visible;
        }
        if (SearchContainer != null)
        {
            // Show search only for Download View
            bool isDownload = mainView is Views.DownloadView;
            SearchContainer.Visibility = isDownload ? Visibility.Visible : Visibility.Collapsed;

            if (isDownload && SearchBox != null)
            {
                SearchBox.Text = "Type here to search...";
                SearchBox.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#555"));
            }
        }

        if (MainBackgroundBorder != null)
        {
            bool isTransparentView = (mainView == _dashboardView || mainView is Views.UWPAppsView);
            MainBackgroundBorder.Visibility = isTransparentView ? Visibility.Collapsed : Visibility.Visible;
            if (!isTransparentView)
            {
                // If rightView is null (Download View), expand background to 2 columns and adjust margin for symmetry.
                // Otherwise, keep it in column 1.
                Grid.SetColumnSpan(MainBackgroundBorder, (rightView == null) ? 2 : 1);
                MainBackgroundBorder.Margin = (rightView == null) ? new Thickness(20, 20, 20, 20) : new Thickness(20, 20, 10, 20);
            }
        }
    }

    // --- ACCORDION GROUP CONTROLS ---
    private void GroupOptimization_Click(object sender, RoutedEventArgs e) => ToggleGroup(PanelOptimization, ChevronOptimization, HeaderOptimization);
    private void GroupWindowsApps_Click(object sender, RoutedEventArgs e) => ToggleGroup(PanelWindowsApps, ChevronWindowsApps, HeaderWindowsApps);
    private void GroupRepairRecovery_Click(object sender, RoutedEventArgs e) => ToggleGroup(PanelRepairRecovery, ChevronRepairRecovery, HeaderRepairRecovery);
    private void GroupHardwareSystem_Click(object sender, RoutedEventArgs e) => ToggleGroup(PanelHardwareSystem, ChevronHardwareSystem, HeaderHardwareSystem);
    private void GroupAdvancedTools_Click(object sender, RoutedEventArgs e) => ToggleGroup(PanelAdvancedTools, ChevronAdvancedTools, HeaderAdvancedTools);

    private void SetGroupOpen(StackPanel? targetPanel, Path? targetChevron, Border? targetHeader, bool open)
    {
        if (targetPanel == null || targetChevron == null || targetHeader == null) return;
        targetPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        targetChevron.RenderTransform = new RotateTransform(open ? 180 : 0);
        targetHeader.Background = open 
            ? new SolidColorBrush(Color.FromArgb(0x55, 0xFF, 0xFF, 0xFF)) 
            : Brushes.Transparent;
    }

    private void ToggleGroup(StackPanel targetPanel, Path targetChevron, Border targetHeader)
    {
        bool willOpen = targetPanel.Visibility != Visibility.Visible;
        CloseAllGroups();
        if (willOpen)
        {
            SetGroupOpen(targetPanel, targetChevron, targetHeader, true);
        }
    }

    private void CloseAllGroups()
    {
        SetGroupOpen(PanelOptimization, ChevronOptimization, HeaderOptimization, false);
        SetGroupOpen(PanelWindowsApps, ChevronWindowsApps, HeaderWindowsApps, false);
        SetGroupOpen(PanelRepairRecovery, ChevronRepairRecovery, HeaderRepairRecovery, false);
        SetGroupOpen(PanelHardwareSystem, ChevronHardwareSystem, HeaderHardwareSystem, false);
        SetGroupOpen(PanelAdvancedTools, ChevronAdvancedTools, HeaderAdvancedTools, false);
    }

    private void EnsureGroupOpenForTab(RadioButton tab)
    {
        if (tab == NavGeneral || tab == NavWindows || tab == NavStartup || tab == NavCleaning || tab == NavNetwork)
        {
            CloseAllGroups();
            SetGroupOpen(PanelOptimization, ChevronOptimization, HeaderOptimization, true);
        }
        else if (tab == NavUWPApps || tab == NavDownload || tab == NavOffice)
        {
            CloseAllGroups();
            SetGroupOpen(PanelWindowsApps, ChevronWindowsApps, HeaderWindowsApps, true);
        }
        else if (tab == NavWindowsErrors || tab == NavPrinterErrors || tab == NavWSAP || tab == NavUSBBoot)
        {
            CloseAllGroups();
            SetGroupOpen(PanelRepairRecovery, ChevronRepairRecovery, HeaderRepairRecovery, true);
        }
        else if (tab == NavHardware || tab == NavStorageAnalyzer)
        {
            CloseAllGroups();
            SetGroupOpen(PanelHardwareSystem, ChevronHardwareSystem, HeaderHardwareSystem, true);
        }
        else if (tab == NavLicense || tab == NavConvertSKU || tab == NavExtendFeatures || tab == NavUnattendStudio)
        {
            CloseAllGroups();
            SetGroupOpen(PanelAdvancedTools, ChevronAdvancedTools, HeaderAdvancedTools, true);
        }
    }

    private void Dashboard_Checked(object sender, RoutedEventArgs e)
    {
        CloseAllGroups();
        UpdateView(_dashboardView, null, true);
    }

    private void DashboardView_NavigateRequested(object? sender, string target)
    {
         switch (target)
         {
             case "General": NavGeneral.IsChecked = true; break;
             case "Windows": NavWindows.IsChecked = true; break;
             case "Download": NavDownload.IsChecked = true; break;
             case "Office": NavOffice.IsChecked = true; break;
             case "ExtendFeatures": NavExtendFeatures.IsChecked = true; break;
             case "UWPApps": NavUWPApps.IsChecked = true; break;
             case "StartupApps": NavStartup.IsChecked = true; break;
             case "Cleaning": NavCleaning.IsChecked = true; break;
             case "Network": NavNetwork.IsChecked = true; break;
             case "USBBoot": NavUSBBoot.IsChecked = true; break;
             case "HardwareInfo": NavHardware.IsChecked = true; break;
             case "StorageAnalyzer": NavStorageAnalyzer.IsChecked = true; break;
             case "GameConfigs": NavGameConfigs.IsChecked = true; break;
             case "FixGameErrors": NavFixGame.IsChecked = true; break;
             case "WSAP": NavWSAP.IsChecked = true; break;
             case "ConvertSKU": NavConvertSKU.IsChecked = true; break;
             case "License": NavLicense.IsChecked = true; break;
             case "UnattendStudio": NavUnattendStudio.IsChecked = true; break;
             case "PrinterErrors": NavPrinterErrors.IsChecked = true; break;
             case "WindowsErrors": NavWindowsErrors.IsChecked = true; break;
         }
    }

    private void General_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavGeneral);
        UpdateView(GeneralView, DefaultDescriptionView);
    }
    private void Windows_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavWindows);
        UpdateView(WindowsView, WindowsDescriptionView);
    }
    private void GameConfigs_Checked(object sender, RoutedEventArgs e) 
    {
        UpdateView(GameConfigsView, GameConfigsDescriptionView);
        ShowInProgressMessage();
    }
    private void Cleaning_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavCleaning);
        UpdateView(CleaningView, CleaningRightView);
    }
    private void Startup_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavStartup);
        UpdateView(StartupAppsView, StartupDescriptionView);
    }
    private void UWPApps_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavUWPApps);
        UpdateView(UWPAppsView, null, true);
    }
    private void Download_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavDownload);
        UpdateView(DownloadView, null, true);
    }
    private void Office_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavOffice);
        UpdateView(OfficeView, null, true);
    }
    private void ConvertSKU_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavConvertSKU);
        UpdateView(ConvertSKUView, null, true);
    }
    private void ExtendFeatures_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavExtendFeatures);
        UpdateView(ExtendFeaturesView, ExtendFeaturesDescriptionView, false);
    }
    private void UnattendStudio_Checked(object sender, RoutedEventArgs e)
    {
        EnsureGroupOpenForTab(NavUnattendStudio);
        UpdateView(UnattendStudioView, null, true);
    }
    private void USBBoot_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavUSBBoot);
        UpdateView(USBBootView, USBBootDescriptionView, false);
    }
    private void FixGameErrors_Checked(object sender, RoutedEventArgs e) 
    {
        UpdateView(FixGameErrorsView, FixGameErrorsDescriptionView, false);
        ShowInProgressMessage();
    }
    private void WSAP_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavWSAP);
        WSAPView.ApplyTranslations();
        WSAPDescriptionView.ApplyTranslations();
        UpdateView(WSAPView, WSAPDescriptionView, false);
        WSAPView.AttachDescriptionView(WSAPDescriptionView);
        WSAPView.ResetScrollPosition();
        if (WSAPView.Disks.Count == 0 || (WSAPView.Disks.Count == 1 && WSAPView.Disks[0].Index == -1))
        {
            _ = WSAPView.ReloadDisks();
        }
    }
    private void License_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavLicense);
        UpdateView(LicenseView, null, true);
    }
    private void HardwareInfo_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavHardware);
        UpdateView(HardwareInfoView, HardwareInfoDescriptionView, false);
    }
    private void StorageAnalyzer_Checked(object sender, RoutedEventArgs e) 
    {
        try
        {
            EnsureGroupOpenForTab(NavStorageAnalyzer);
            UpdateView(StorageAnalyzerView, null, true);
        }
        catch (Exception ex)
        {
            Logger.LogCrash(ex, "StorageAnalyzer_Checked");
        }
    }
    private void PrinterErrors_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavPrinterErrors);
        UpdateView(PrinterErrorsView, PrinterErrorsDescriptionView, false);
    }
    private void WindowsErrors_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavWindowsErrors);
        UpdateView(WindowsErrorsView, WindowsErrorsDescriptionView, false);
    }
    private void Network_Checked(object sender, RoutedEventArgs e) 
    {
        EnsureGroupOpenForTab(NavNetwork);
        UpdateView(NetworkView, NetworkDescriptionView, false);
    }
    private void Settings_Checked(object sender, RoutedEventArgs e)
    {
        CloseAllGroups();
        UpdateView(SettingsView, SettingsDescriptionView, false);
    }

    private void ShowInProgressMessage()
    {
        string message1 = "This feature is still being polished. Many of the buttons in this area hide fun Easter eggs—go ahead and try them out!";
        string message2 = "Tính năng này vẫn đang được hoàn thiện. Nhiều nút trong khu vực này ẩn chứa các easter eggs thú vị, hãy bấm thử và khám phá nhé!";
        
        var msg = new Views.InfoPopupWindow(message1, "Info", message2);
        if (this.IsVisible) msg.Owner = this;
        msg.ShowDialog();
    }



    private void GlobalRestart_Click(object sender, RoutedEventArgs e)
    {
        var confirm = new Views.ModernConfirmationWindow("Are you sure you want to restart your computer now to apply changes?", "Restart Confirmation", "Restart Now", "Cancel");
        confirm.Owner = this; 
        if (confirm.ShowDialog() == true)
        {
             System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("shutdown", "/r /t 0") { CreateNoWindow = true, UseShellExecute = false });
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = WindowState.Minimized;
    }
    private void SearchBox_GotFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox textBox && textBox.Text == "Type here to search...")
        {
            textBox.Text = string.Empty;
            textBox.Foreground = new SolidColorBrush(Colors.Black);
        }
    }

    private void SearchBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox textBox && string.IsNullOrWhiteSpace(textBox.Text))
        {
            textBox.Text = "Type here to search...";
            textBox.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#555"));
        }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_downloadView != null)
        {
            string query = SearchBox.Text;
            if (query == "Type here to search...") query = string.Empty;
            _downloadView.FilterApps(query);
        }
    }

    private void Border_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
            this.DragMove();
    }

    public void ShowLoading(string message = "Loading...", int step = 1, int percentage = 0)
    {
        if (GlobalLoadingOverlay != null)
        {
             _isJobCancelled = false;
             GlobalLoadingOverlay.Visibility = Visibility.Visible;
             GlobalLoadingOverlay.UpdateProgress(step, percentage, message);
        }
    }

    public void HideLoading()
    {
        if (GlobalLoadingOverlay != null)
        {
             GlobalLoadingOverlay.Visibility = Visibility.Collapsed;
             GlobalLoadingOverlay.Reset();
        }
    }

    public void UpdateLoadingProgress(int step, int percentage, string taskName)
    {
        if (GlobalLoadingOverlay != null)
        {
             if (_isJobCancelled) throw new OperationCanceledException("Operation cancelled by user.");
             GlobalLoadingOverlay.UpdateProgress(step, percentage, taskName);
        }
    }

    public void UpdateDetailedProgress(int step, int overallPercentage, int filePercentage, string taskName, string fileName, string transferSize, string speed)
    {
        if (GlobalLoadingOverlay != null)
        {
             if (_isJobCancelled) throw new OperationCanceledException("Operation cancelled by user.");
             GlobalLoadingOverlay.UpdateDetailedProgress(step, overallPercentage, filePercentage, taskName, fileName, transferSize, speed);
        }
    }
}
