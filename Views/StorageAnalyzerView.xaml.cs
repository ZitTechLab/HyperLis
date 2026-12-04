using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using HyperLisUI.Services.StorageAnalyzer;

namespace HyperLisUI.Views;

public class DriveComboItem
{
    public string Name { get; set; } = string.Empty;
    public string RootPath { get; set; } = string.Empty;
    public long TotalSize { get; set; }
    public long FreeSpace { get; set; }
    public bool IsCustom { get; set; }

    public override string ToString() => Name;
}

public class ExplorerFileRowItem
{
    public int NodeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public long Size { get; set; }
    public string FormattedSize { get; set; } = string.Empty;
    public string DisplayType { get; set; } = string.Empty;
    public bool IsDirectory { get; set; }
    public double RelativeBarWidth { get; set; }
    public Brush RelativeBarBrush { get; set; } = Brushes.DodgerBlue;
    public Geometry IconGeometry { get; set; } = Geometry.Empty;
    public Brush IconColor { get; set; } = Brushes.SlateGray;
}

public class LargestFolderRowItem
{
    public int NodeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string FormattedSize { get; set; } = string.Empty;
    public string PercentOfUsed { get; set; } = string.Empty;
}

public partial class StorageAnalyzerView : UserControl
{
    private static readonly Color[] CategoryColors =
    {
        Color.FromRgb(0x39, 0xA8, 0xEC), // System & Windows
        Color.FromRgb(0x91, 0x87, 0xE9), // Applications
        Color.FromRgb(0x48, 0xBE, 0xA9), // Media & Photos
        Color.FromRgb(0xEF, 0xB8, 0x6B), // Archives & Disk Images
        Color.FromRgb(0xE8, 0x8B, 0x9C), // Documents & Code
        Color.FromRgb(0x75, 0xC3, 0xE9)  // Other
    };

    private readonly StorageScanEngine _scanEngine = new();
    private CancellationTokenSource? _scanCts;
    private StorageTree? _currentTree;
    private DriveComboItem? _selectedDrive;

    private int _explorerCurrentNodeId = 0;
    private int _treemapCurrentNodeId = 0;
    private StorageNode? _selectedTreemapNode;
    private readonly HashSet<int> _expandedFolderIds = new();
    private bool _loadingOverlayCancelledHooked = false;

    public StorageAnalyzerView()
    {
        try
        {
            InitializeComponent();
            Loaded += StorageAnalyzerView_Loaded;
            Unloaded += StorageAnalyzerView_Unloaded;
            HyperLisUI.Helpers.LocalizationService.LanguageChanged += ApplyTranslations;
        }
        catch (Exception ex)
        {
            HyperLisUI.Helpers.Logger.LogCrash(ex, "StorageAnalyzerView Constructor");
        }
    }

    private void StorageAnalyzerView_Unloaded(object sender, RoutedEventArgs e)
    {
        HyperLisUI.Helpers.LocalizationService.LanguageChanged -= ApplyTranslations;
    }

    private void StorageAnalyzerView_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            if (LoadingOverlay != null && !_loadingOverlayCancelledHooked)
            {
                LoadingOverlay.Cancelled += (s, ev) => { _scanCts?.Cancel(); };
                _loadingOverlayCancelledHooked = true;
            }
            PopulateDrives();
            ApplyTranslations();
        }
        catch (Exception ex)
        {
            HyperLisUI.Helpers.Logger.LogCrash(ex, "StorageAnalyzerView_Loaded");
        }
    }

    private void ContextMenu_Opened(object sender, RoutedEventArgs e)
    {
        try
        {
            if (MenuOpenInExplorer != null) MenuOpenInExplorer.Header = HyperLisUI.Helpers.LocalizationService.Get("SSA_OpenInWinExplorer");
            if (MenuCopyPath != null) MenuCopyPath.Header = HyperLisUI.Helpers.LocalizationService.Get("SSA_CopyPath");
        }
        catch (Exception ex)
        {
            HyperLisUI.Helpers.Logger.LogCrash(ex, "ContextMenu_Opened");
        }
    }

    private void ApplyTranslations()
    {
        try
        {
            Dispatcher.Invoke(() =>
            {
                try
                {
                    // 1. Heading & Actions
                    if (TxtHeadingTitle != null) TxtHeadingTitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_Title");
                    if (TxtHeadingSubtitle != null) TxtHeadingSubtitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_Subtitle");
                    if (BtnExportCsvText != null) BtnExportCsvText.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ExportCsv");
                    if (BtnScanDriveText != null) BtnScanDriveText.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ScanDrive");

                    // 2. Toolbar
                    if (TxtSearchPlaceholder != null) TxtSearchPlaceholder.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_SearchPlaceholder");
                    if (BtnResetText != null) BtnResetText.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_Reset");

                    // 3. Stats Cards Titles
                    if (LblStatTotalTitle != null) LblStatTotalTitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_TotalCapacity");
                    if (LblStatUsedTitle != null) LblStatUsedTitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_UsedSpace");
                    if (LblStatFreeTitle != null) LblStatFreeTitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_FreeSpace");
                    if (LblStatIndexedTitle != null) LblStatIndexedTitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_IndexedItems");
                    if (TxtStatFreeDesc != null) TxtStatFreeDesc.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_FreeAvailable");

                    // 4. Storage Distribution Strip
                    if (LblStorageDistTitle != null) LblStorageDistTitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_StorageDistribution");
                    if (LblStorageDistSub != null) LblStorageDistSub.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_StorageDistributionSub");

                    // 5. Tabs
                    if (TabBtnOverview != null) TabBtnOverview.Content = HyperLisUI.Helpers.LocalizationService.Get("SSA_TabOverview");
                    if (TabBtnExplorer != null) TabBtnExplorer.Content = HyperLisUI.Helpers.LocalizationService.Get("SSA_TabExplorer");
                    if (TabBtnTreemap != null) TabBtnTreemap.Content = HyperLisUI.Helpers.LocalizationService.Get("SSA_TabTreemap");

                    // 6. Overview
                    if (LblStorageBreakdownTitle != null) LblStorageBreakdownTitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_StorageBreakdown");
                    if (LblByCategory != null) LblByCategory.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ByCategory");
                    if (LblAtAGlanceTitle != null) LblAtAGlanceTitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_AtAGlance");
                    if (LblAtAGlanceSub != null) LblAtAGlanceSub.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_AtAGlanceSub");
                    if (LblDonutUsedDesc != null) LblDonutUsedDesc.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_UsedSpaceDesc");

                    if (LblLargestFoldersTitle != null) LblLargestFoldersTitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_LargestFolders");
                    if (BtnViewExplorerText != null) BtnViewExplorerText.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ViewInExplorer");
                    if (LblColFolderName != null) LblColFolderName.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ColFolderName");
                    if (LblColSize != null) LblColSize.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ColSize");
                    if (LblColDriveUsage != null) LblColDriveUsage.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ColDriveUsage");

                    if (LblSmartSuggestionsTitle != null) LblSmartSuggestionsTitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_SmartSuggestions");
                    if (LblSuggestionTitle != null) LblSuggestionTitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_SuggestionTitle");
                    if (LblSuggestionDesc != null) LblSuggestionDesc.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_SuggestionDesc");
                    if (BtnExploreTreemapText != null) BtnExploreTreemapText.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ExploreTreemap");

                    // 7. Explorer
                    if (LblFolderTreeTitle != null) LblFolderTreeTitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_FolderTree");
                    if (LblFolderTreeSub != null) LblFolderTreeSub.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_BrowseFolderHierarchy");
                    if (LblDirectoryContentsTitle != null) LblDirectoryContentsTitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_DirectoryContents");
                    if (BtnUpLevelText != null) BtnUpLevelText.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_UpOneLevel");

                    if (ColHeaderName != null) ColHeaderName.Header = HyperLisUI.Helpers.LocalizationService.Get("SSA_ColName");
                    if (ColHeaderSize != null) ColHeaderSize.Header = HyperLisUI.Helpers.LocalizationService.Get("SSA_ColSize") + " ↓";
                    if (ColHeaderType != null) ColHeaderType.Header = HyperLisUI.Helpers.LocalizationService.Get("SSA_ColType");
                    if (ColHeaderRelSize != null) ColHeaderRelSize.Header = HyperLisUI.Helpers.LocalizationService.Get("SSA_ColRelativeSize");

                    if (MenuOpenInExplorer != null) MenuOpenInExplorer.Header = HyperLisUI.Helpers.LocalizationService.Get("SSA_OpenInWinExplorer");
                    if (MenuCopyPath != null) MenuCopyPath.Header = HyperLisUI.Helpers.LocalizationService.Get("SSA_CopyPath");
                    if (LblExplorerHint != null) LblExplorerHint.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ExplorerFooterHint");

                    // 8. Treemap
                    if (BtnTreemapBackText != null) BtnTreemapBackText.Text = "← " + HyperLisUI.Helpers.LocalizationService.Get("SSA_Back");
                    if (BtnTreemapRootText != null) BtnTreemapRootText.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_Root");
                    if (LblTreemapHint != null) LblTreemapHint.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_TreemapHint");
                    if (LblItemDetailsTitle != null) LblItemDetailsTitle.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ItemDetails");
                    if (LblSelectedItemHeading != null) LblSelectedItemHeading.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_SelectedItem");
                    if (TxtDetailName != null && _selectedTreemapNode == null) TxtDetailName.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_SelectItemInMap");
                    if (LblDetailSizeHeading != null) LblDetailSizeHeading.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ColSize") + ":";
                    if (LblDetailTypeHeading != null) LblDetailTypeHeading.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ColType") + ":";
                    if (LblDetailShareHeading != null) LblDetailShareHeading.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ShareOfParent") + ":";
                    if (LblDetailItemsHeading != null) LblDetailItemsHeading.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ItemsCount") + ":";
                    if (BtnDetailOpenInExplorerText != null) BtnDetailOpenInExplorerText.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_OpenInWinExplorer");

                    if (_selectedTreemapNode != null)
                    {
                        if (TxtDetailType != null) TxtDetailType.Text = _selectedTreemapNode.DisplayType;
                        if (TxtDetailItems != null)
                        {
                            TxtDetailItems.Text = _selectedTreemapNode.Kind == StorageItemKind.Dir ?
                                $"{_selectedTreemapNode.ChildrenIds.Count} {HyperLisUI.Helpers.LocalizationService.Get("SSA_DirectItems")}" :
                                HyperLisUI.Helpers.LocalizationService.Get("SSA_FileType");
                        }
                    }

                    // 9. Loading Overlay
                    if (LoadingOverlay != null) LoadingOverlay.Localize();

                    // 10. Dynamic texts & charts
                    UpdateDrivePickerLocalization();

                    if (_currentTree == null)
                    {
                        if (TxtScanStatus != null) TxtScanStatus.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_StatusReady");
                        if (TxtStatItems != null) TxtStatItems.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_NotScanned");
                        if (TxtStatFolderCount != null) TxtStatFolderCount.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ClickScanToStart");
                        if (TxtExplorerRowCount != null) TxtExplorerRowCount.Text = $"0 {HyperLisUI.Helpers.LocalizationService.Get("SSA_Items")}";

                        if (_selectedDrive != null && _selectedDrive.TotalSize > 0)
                        {
                            long used = Math.Max(0, _selectedDrive.TotalSize - _selectedDrive.FreeSpace);
                            double pct = (double)used / _selectedDrive.TotalSize * 100;
                            if (TxtStatUsedPct != null) TxtStatUsedPct.Text = $"{pct:0.#}% {HyperLisUI.Helpers.LocalizationService.Get("SSA_OfCapacity")}";
                            UpdateDonutChart(pct, used, _selectedDrive.FreeSpace);
                        }
                    }
                    else
                    {
                        ApplyScanResults(_currentTree);
                    }
                }
                catch (Exception exInner)
                {
                    HyperLisUI.Helpers.Logger.LogCrash(exInner, "ApplyTranslations - Inner");
                }
            });
        }
        catch (Exception ex)
        {
            HyperLisUI.Helpers.Logger.LogCrash(ex, "ApplyTranslations - Outer");
        }
    }

    private void UpdateDrivePickerLocalization()
    {
        try
        {
            for (int i = 0; i < CmbDrives.Items.Count; i++)
            {
                if (CmbDrives.Items[i] is DriveComboItem item && item.IsCustom)
                {
                    item.Name = HyperLisUI.Helpers.LocalizationService.Get("SSA_CustomFolderPicker");
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            HyperLisUI.Helpers.Logger.LogCrash(ex, "UpdateDrivePickerLocalization");
        }
    }

    private void PopulateDrives()
    {
        try
        {
            if (CmbDrives == null) return;
            CmbDrives.Items.Clear();
            var drives = DriveInfo.GetDrives();
            DriveComboItem? defaultItem = null;

            foreach (var d in drives)
            {
                try
                {
                    if (!d.IsReady) continue;

                    string label = "Local Disk";
                    try
                    {
                        if (!string.IsNullOrWhiteSpace(d.VolumeLabel))
                            label = d.VolumeLabel;
                    }
                    catch { }

                    long totalSize = 0;
                    long freeSpace = 0;
                    try
                    {
                        totalSize = d.TotalSize;
                        freeSpace = d.TotalFreeSpace;
                    }
                    catch { }

                    string display = $"{label} ({d.Name.TrimEnd('\\')})";
                    var item = new DriveComboItem
                    {
                        Name = display,
                        RootPath = d.RootDirectory.FullName,
                        TotalSize = totalSize,
                        FreeSpace = freeSpace,
                        IsCustom = false
                    };

                    CmbDrives.Items.Add(item);

                    if (d.Name.StartsWith("C", StringComparison.OrdinalIgnoreCase))
                    {
                        defaultItem = item;
                    }
                }
                catch (Exception exDrive)
                {
                    HyperLisUI.Helpers.Logger.LogCrash(exDrive, $"PopulateDrives - Drive {d.Name}");
                }
            }

            // Add custom folder option
            CmbDrives.Items.Add(new DriveComboItem
            {
                Name = HyperLisUI.Helpers.LocalizationService.Get("SSA_CustomFolderPicker"),
                RootPath = string.Empty,
                IsCustom = true
            });

            if (defaultItem != null)
            {
                CmbDrives.SelectedItem = defaultItem;
            }
            else if (CmbDrives.Items.Count > 0)
            {
                CmbDrives.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            HyperLisUI.Helpers.Logger.LogCrash(ex, "PopulateDrives");
        }
    }

    private void CmbDrives_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (CmbDrives.SelectedItem is not DriveComboItem item) return;

            if (item.IsCustom)
            {
                var dialog = new Microsoft.Win32.OpenFolderDialog
                {
                    Title = HyperLisUI.Helpers.LocalizationService.Get("SSA_ChooseFolderDialogTitle")
                };

                if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.FolderName))
                {
                    string folder = dialog.FolderName;
                    var customItem = new DriveComboItem
                    {
                        Name = $"📁 {System.IO.Path.GetFileName(folder)} ({folder})",
                        RootPath = folder,
                        TotalSize = 0,
                        FreeSpace = 0,
                        IsCustom = false
                    };
                    CmbDrives.Items.Insert(CmbDrives.Items.Count - 1, customItem);
                    CmbDrives.SelectedItem = customItem;
                    return;
                }
                else
                {
                    // Revert to first item
                    if (CmbDrives.Items.Count > 0)
                        CmbDrives.SelectedIndex = 0;
                    return;
                }
            }

            _selectedDrive = item;
            UpdateInitialDriveStats(item);
        }
        catch (Exception ex)
        {
            HyperLisUI.Helpers.Logger.LogCrash(ex, "CmbDrives_SelectionChanged");
        }
    }

    private void UpdateInitialDriveStats(DriveComboItem item)
    {
        try
        {
            if (item.TotalSize > 0)
            {
                long used = Math.Max(0, item.TotalSize - item.FreeSpace);
                if (TxtStatTotal != null) TxtStatTotal.Text = StorageNode.FormatBytes(item.TotalSize);
                if (TxtStatDriveName != null) TxtStatDriveName.Text = item.Name;
                if (TxtStatUsed != null) TxtStatUsed.Text = StorageNode.FormatBytes(used);
                double pct = item.TotalSize > 0 ? (double)used / item.TotalSize * 100 : 0;
                if (TxtStatUsedPct != null) TxtStatUsedPct.Text = $"{pct:0.#}% {HyperLisUI.Helpers.LocalizationService.Get("SSA_OfCapacity")}";
                if (TxtStatFree != null) TxtStatFree.Text = StorageNode.FormatBytes(item.FreeSpace);
                if (TxtStatItems != null) TxtStatItems.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_NotScanned");
                if (TxtStatFolderCount != null) TxtStatFolderCount.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ClickScanToStart");
                if (TxtScanStatus != null) TxtScanStatus.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_StatusReady");
                if (StatusDot != null) StatusDot.Fill = new SolidColorBrush(Color.FromRgb(0x10, 0xB9, 0x81));

                // Set Donut
                UpdateDonutChart(pct, used, item.FreeSpace);
            }
            else
            {
                if (TxtStatTotal != null) TxtStatTotal.Text = "—";
                if (TxtStatDriveName != null) TxtStatDriveName.Text = item.Name;
                if (TxtStatUsed != null) TxtStatUsed.Text = "—";
                if (TxtStatUsedPct != null) TxtStatUsedPct.Text = "—";
                if (TxtStatFree != null) TxtStatFree.Text = "—";
                if (TxtStatItems != null) TxtStatItems.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_NotScanned");
                if (TxtStatFolderCount != null) TxtStatFolderCount.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_ClickScanToStart");
            }
        }
        catch (Exception ex)
        {
            HyperLisUI.Helpers.Logger.LogCrash(ex, "UpdateInitialDriveStats");
        }
    }

    private async void BtnScanDrive_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedDrive == null || string.IsNullOrWhiteSpace(_selectedDrive.RootPath))
        {
            MessageBox.Show(HyperLisUI.Helpers.LocalizationService.Get("SSA_PromptSelectDrive"), "HyperLis", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _scanCts?.Cancel();
        _scanCts = new CancellationTokenSource();

        if (LoadingOverlay != null)
        {
            LoadingOverlay.Reset();
            LoadingOverlay.SetTitle($"{HyperLisUI.Helpers.LocalizationService.Get("SSA_Scanning")} {_selectedDrive.Name}...");
            LoadingOverlay.StatusSubTitle.Visibility = Visibility.Collapsed;
            LoadingOverlay.UpdateProgress(0, 0, HyperLisUI.Helpers.LocalizationService.Get("SSA_InitializingBfs"));
            LoadingOverlay.Visibility = Visibility.Visible;
        }

        TxtScanStatus.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_StatusScanning");
        StatusDot.Fill = new SolidColorBrush(Color.FromRgb(0x3B, 0x82, 0xF6));

        _scanEngine.ProgressChanged += ScanEngine_ProgressChanged;

        try
        {
            var tree = await _scanEngine.ScanDriveOrFolderAsync(_selectedDrive.RootPath, _selectedDrive.Name, _scanCts.Token);
            _currentTree = tree;
            _explorerCurrentNodeId = tree.RootId;
            _treemapCurrentNodeId = tree.RootId;

            _expandedFolderIds.Clear();
            _expandedFolderIds.Add(tree.RootId);
            var topDirs = tree.GetChildren(tree.RootId)
                .Where(x => x.Kind == StorageItemKind.Dir && x.Size > 0)
                .OrderByDescending(x => x.Size)
                .Take(6);
            foreach (var d in topDirs)
            {
                _expandedFolderIds.Add(d.Id);
            }

            ApplyScanResults(tree);

            TxtScanStatus.Text = $"{HyperLisUI.Helpers.LocalizationService.Get("SSA_StatusCompleted")} ({tree.TotalFileCount:N0} {HyperLisUI.Helpers.LocalizationService.Get("SSA_Files")}, {tree.TotalFolderCount:N0} {HyperLisUI.Helpers.LocalizationService.Get("SSA_Folders")})";
            StatusDot.Fill = new SolidColorBrush(Color.FromRgb(0x10, 0xB9, 0x81));
        }
        catch (OperationCanceledException)
        {
            TxtScanStatus.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_StatusCancelled");
            StatusDot.Fill = new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B));
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error: {ex.Message}", "HyperLis", MessageBoxButton.OK, MessageBoxImage.Error);
            TxtScanStatus.Text = HyperLisUI.Helpers.LocalizationService.Get("SSA_StatusFailed");
            StatusDot.Fill = new SolidColorBrush(Color.FromRgb(0xEF, 0x44, 0x44));
        }
        finally
        {
            _scanEngine.ProgressChanged -= ScanEngine_ProgressChanged;
            if (LoadingOverlay != null)
            {
                LoadingOverlay.Visibility = Visibility.Collapsed;
            }
        }
    }

    private void ScanEngine_ProgressChanged(StorageScanProgress p)
    {
        Dispatcher.InvokeAsync(() =>
        {
            if (LoadingOverlay != null && LoadingOverlay.Visibility == Visibility.Visible)
            {
                int pct = 0;
                long totalUsed = _selectedDrive != null && _selectedDrive.TotalSize > 0 ? (_selectedDrive.TotalSize - _selectedDrive.FreeSpace) : 0;
                if (totalUsed > 0)
                {
                    pct = (int)Math.Clamp((p.ScannedBytes * 100) / totalUsed, 0, 99);
                }

                string dir = p.CurrentDirectory;
                string statsText = $"{p.ScannedFiles:N0} {HyperLisUI.Helpers.LocalizationService.Get("SSA_Files")} • {StorageNode.FormatBytes(p.ScannedBytes)}";
                string speedText = $"{p.ElapsedSeconds:0.#}s" + (p.ErrorCount > 0 ? $" • {p.ErrorCount} {HyperLisUI.Helpers.LocalizationService.Get("SSA_PermissionErrors")}" : string.Empty);

                LoadingOverlay.UpdateStorageScanProgress(
                    percentage: pct,
                    subtitle: string.Empty,
                    currentDir: dir,
                    fileStats: statsText,
                    timeStats: speedText
                );
            }
        });
    }

    private void BtnCancelScan_Click(object sender, RoutedEventArgs e)
    {
        _scanCts?.Cancel();
    }

    private void ApplyScanResults(StorageTree tree)
    {
        long totalScannedBytes = tree.TotalAllocatedBytes;
        long capacity = _selectedDrive != null && _selectedDrive.TotalSize > 0 ? _selectedDrive.TotalSize : totalScannedBytes;
        long free = _selectedDrive != null && _selectedDrive.TotalSize > 0 ? _selectedDrive.FreeSpace : 0;
        double usedPct = capacity > 0 ? (double)totalScannedBytes / capacity * 100 : 0;

        TxtStatTotal.Text = StorageNode.FormatBytes(capacity);
        TxtStatUsed.Text = StorageNode.FormatBytes(totalScannedBytes);
        TxtStatUsedPct.Text = $"{usedPct:0.#}% {HyperLisUI.Helpers.LocalizationService.Get("SSA_OfCapacity")}";
        TxtStatFree.Text = StorageNode.FormatBytes(free);
        TxtStatItems.Text = $"{tree.TotalFileCount:N0}";
        TxtStatFolderCount.Text = $"{tree.TotalFolderCount:N0} {HyperLisUI.Helpers.LocalizationService.Get("SSA_FoldersScanned")}";

        // 1. Storage Distribution Strip & Legend
        RenderStorageDistributionStrip(tree, capacity);

        // 2. Overview: Categories & Donut
        RenderOverviewCategories(tree);
        UpdateDonutChart(usedPct, totalScannedBytes, free);
        RenderLargestFolders(tree);

        // 3. Explorer
        RenderExplorer();

        // 4. Treemap
        RenderTreemap();
    }

    #region Storage Distribution Strip
    private void RenderStorageDistributionStrip(StorageTree tree, long capacity)
    {
        StripBarGrid.Children.Clear();
        StripBarGrid.ColumnDefinitions.Clear();
        StripLegendPanel.Children.Clear();

        if (capacity <= 0) return;

        var categories = tree.GetCategoryDistribution();
        int colorIdx = 0;

        foreach (var kvp in categories.OrderByDescending(x => x.Value))
        {
            if (kvp.Value <= 0) continue;

            double ratio = (double)kvp.Value / capacity;
            if (ratio < 0.005) ratio = 0.005; // visible minimum

            var col = new ColumnDefinition { Width = new GridLength(ratio, GridUnitType.Star) };
            StripBarGrid.ColumnDefinitions.Add(col);

            var color = CategoryColors[colorIdx % CategoryColors.Length];
            string localizedCatName = StorageCategoryHelper.GetLocalizedName(kvp.Key);
            var block = new Border
            {
                Background = new SolidColorBrush(color),
                ToolTip = $"{localizedCatName}: {StorageNode.FormatBytes(kvp.Value)} ({(double)kvp.Value / capacity * 100:0.#}%)"
            };
            Grid.SetColumn(block, StripBarGrid.ColumnDefinitions.Count - 1);
            StripBarGrid.Children.Add(block);

            // Legend item
            var legendItem = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 14, 4)
            };
            var dot = new Border
            {
                Width = 8,
                Height = 8,
                CornerRadius = new CornerRadius(2),
                Background = new SolidColorBrush(color),
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            var text = new TextBlock
            {
                Text = $"{localizedCatName} ({StorageNode.FormatBytes(kvp.Value)})",
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                VerticalAlignment = VerticalAlignment.Center
            };
            legendItem.Children.Add(dot);
            legendItem.Children.Add(text);
            StripLegendPanel.Children.Add(legendItem);

            colorIdx++;
        }

        // Free space in strip
        long freeBytes = _selectedDrive != null && _selectedDrive.TotalSize > 0 ? _selectedDrive.FreeSpace : 0;
        if (freeBytes > 0)
        {
            double freeRatio = (double)freeBytes / capacity;
            var freeCol = new ColumnDefinition { Width = new GridLength(freeRatio, GridUnitType.Star) };
            StripBarGrid.ColumnDefinitions.Add(freeCol);

            string freeTextStr = HyperLisUI.Helpers.LocalizationService.Get("SSA_Free");
            var freeBlock = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                ToolTip = $"{freeTextStr}: {StorageNode.FormatBytes(freeBytes)} ({freeRatio * 100:0.#}%)"
            };
            Grid.SetColumn(freeBlock, StripBarGrid.ColumnDefinitions.Count - 1);
            StripBarGrid.Children.Add(freeBlock);

            var freeLegend = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 14, 4)
            };
            var freeDot = new Border
            {
                Width = 8,
                Height = 8,
                CornerRadius = new CornerRadius(2),
                Background = new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1)),
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            var freeText = new TextBlock
            {
                Text = $"{freeTextStr} ({StorageNode.FormatBytes(freeBytes)})",
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                VerticalAlignment = VerticalAlignment.Center
            };
            freeLegend.Children.Add(freeDot);
            freeLegend.Children.Add(freeText);
            StripLegendPanel.Children.Add(freeLegend);
        }
    }
    #endregion

    #region Overview Tab
    private void RenderOverviewCategories(StorageTree tree)
    {
        CategoryListPanel.Children.Clear();
        var categories = tree.GetCategoryDistribution();
        long totalUsed = tree.TotalAllocatedBytes;
        int colorIdx = 0;

        foreach (var kvp in categories.OrderByDescending(x => x.Value))
        {
            if (kvp.Value <= 0) continue;

            double pct = totalUsed > 0 ? (double)kvp.Value / totalUsed * 100 : 0;
            var color = CategoryColors[colorIdx % CategoryColors.Length];

            var row = new Grid { Margin = new Thickness(0, 4, 0, 8) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(85) });

            // Category Name with color dot
            var nameSp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            nameSp.Children.Add(new Border
            {
                Width = 8,
                Height = 8,
                CornerRadius = new CornerRadius(2),
                Background = new SolidColorBrush(color),
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            nameSp.Children.Add(new TextBlock
            {
                Text = StorageCategoryHelper.GetLocalizedName(kvp.Key),
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetColumn(nameSp, 0);

            // Progress bar
            var barContainer = new Border
            {
                Height = 8,
                Background = new SolidColorBrush(Color.FromRgb(0xF1, 0xF5, 0xF9)),
                CornerRadius = new CornerRadius(4),
                ClipToBounds = true,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 10, 0)
            };
            var barFill = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = Math.Max(4, pct * 2.2), // scaled representation
                Background = new SolidColorBrush(color),
                CornerRadius = new CornerRadius(4)
            };
            barContainer.Child = barFill;
            Grid.SetColumn(barContainer, 1);

            // Size Text
            var sizeTxt = new TextBlock
            {
                Text = StorageNode.FormatBytes(kvp.Value),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(sizeTxt, 2);

            row.Children.Add(nameSp);
            row.Children.Add(barContainer);
            row.Children.Add(sizeTxt);

            CategoryListPanel.Children.Add(row);
            colorIdx++;
        }
    }

    private void UpdateDonutChart(double usedPct, long usedBytes, long freeBytes)
    {
        try
        {
            usedPct = Math.Clamp(usedPct, 0, 100);
            if (TxtDonutUsedPct != null) TxtDonutUsedPct.Text = $"{usedPct:0.#}%";

            if (usedPct <= 0.05)
            {
                if (DonutUsedArc != null) DonutUsedArc.Data = null;
            }
            else if (DonutUsedArc != null)
            {
                double angle = usedPct * 3.6;
                if (angle >= 360.0) angle = 359.99;

                double center = 85.0;
                double radius = 65.0;

                double startAngleRad = -Math.PI / 2.0;
                double endAngleRad = startAngleRad + (angle * Math.PI / 180.0);

                Point startPoint = new Point(
                    center + radius * Math.Cos(startAngleRad),
                    center + radius * Math.Sin(startAngleRad));

                Point endPoint = new Point(
                    center + radius * Math.Cos(endAngleRad),
                    center + radius * Math.Sin(endAngleRad));

                bool isLargeArc = angle > 180.0;

                var pathFigure = new PathFigure
                {
                    StartPoint = startPoint,
                    IsClosed = false
                };
                pathFigure.Segments.Add(new ArcSegment
                {
                    Point = endPoint,
                    Size = new Size(radius, radius),
                    IsLargeArc = isLargeArc,
                    SweepDirection = SweepDirection.Clockwise
                });

                var pathGeometry = new PathGeometry();
                pathGeometry.Figures.Add(pathFigure);
                DonutUsedArc.Data = pathGeometry;
            }

            // Donut Legend
            if (DonutLegendPanel != null)
            {
                DonutLegendPanel.Children.Clear();
                string usedLabelStr = HyperLisUI.Helpers.LocalizationService.Get("SSA_UsedLabel");
                var usedLegend = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 16, 0) };
                usedLegend.Children.Add(new Border
                {
                    Width = 9,
                    Height = 9,
                    CornerRadius = new CornerRadius(2.5),
                    Background = new SolidColorBrush(Color.FromRgb(0x00, 0xA3, 0xFF)),
                    Margin = new Thickness(0, 0, 6, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
                usedLegend.Children.Add(new TextBlock
                {
                    Text = $"{usedLabelStr} {StorageNode.FormatBytes(usedBytes)}",
                    FontSize = 11,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                    VerticalAlignment = VerticalAlignment.Center
                });

                string freeLabelStr = HyperLisUI.Helpers.LocalizationService.Get("SSA_FreeLabel");
                var freeLegend = new StackPanel { Orientation = Orientation.Horizontal };
                freeLegend.Children.Add(new Border
                {
                    Width = 9,
                    Height = 9,
                    CornerRadius = new CornerRadius(2.5),
                    Background = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                    Margin = new Thickness(0, 0, 6, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
                freeLegend.Children.Add(new TextBlock
                {
                    Text = $"{freeLabelStr} {StorageNode.FormatBytes(freeBytes)}",
                    FontSize = 11,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                    VerticalAlignment = VerticalAlignment.Center
                });

                DonutLegendPanel.Children.Add(usedLegend);
                DonutLegendPanel.Children.Add(freeLegend);
            }
        }
        catch (Exception ex)
        {
            HyperLisUI.Helpers.Logger.LogCrash(ex, "UpdateDonutChart");
        }
    }

    private void RenderLargestFolders(StorageTree tree)
    {
        var top = tree.GetLargestFolders(5);
        long totalUsed = tree.TotalAllocatedBytes;

        var items = top.Select(n => new LargestFolderRowItem
        {
            NodeId = n.Id,
            Name = n.Name,
            FormattedSize = n.FormattedSize,
            PercentOfUsed = totalUsed > 0 ? $"{(double)n.Size / totalUsed * 100:0.#}%" : "0%"
        }).ToList();

        LargestFoldersItemsControl.ItemsSource = items;
    }

    private void BtnViewExplorer_Click(object sender, RoutedEventArgs e)
    {
        TabBtnExplorer.IsChecked = true;
    }

    private void BtnExploreTreemap_Click(object sender, RoutedEventArgs e)
    {
        TabBtnTreemap.IsChecked = true;
    }
    #endregion

    #region Explorer Tab
    private void RenderExplorer()
    {
        if (_currentTree == null) return;

        var currentNode = _currentTree.GetNode(_explorerCurrentNodeId) ?? _currentTree.GetNode(_currentTree.RootId);
        if (currentNode == null) return;

        // 1. Breadcrumbs
        ExplorerBreadcrumbsPanel.Children.Clear();
        var ancestors = _currentTree.GetPathAncestors(currentNode.Id);
        for (int i = 0; i < ancestors.Count; i++)
        {
            var anc = ancestors[i];
            bool isLast = (i == ancestors.Count - 1);

            string crumbName = (anc.Id == _currentTree.RootId && !string.IsNullOrWhiteSpace(anc.FullPath))
                ? anc.FullPath.TrimEnd('\\')
                : anc.Name;

            var btn = new Button
            {
                Content = crumbName,
                Tag = anc.Id,
                Cursor = Cursors.Hand,
                FontSize = 11.5,
                Margin = new Thickness(0, 0, 2, 0)
            };

            if (isLast)
            {
                btn.Background = new SolidColorBrush(Color.FromRgb(0xED, 0xF6, 0xFF));
                btn.BorderBrush = new SolidColorBrush(Color.FromRgb(0xBA, 0xE6, 0xFD));
                btn.BorderThickness = new Thickness(1);
                btn.Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x86, 0xE8));
                btn.FontWeight = FontWeights.Bold;
                btn.Padding = new Thickness(8, 3, 8, 3);

                var template = new ControlTemplate(typeof(Button));
                var borderFactory = new FrameworkElementFactory(typeof(Border));
                borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
                borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
                borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
                borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
                borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
                var cpFactory = new FrameworkElementFactory(typeof(ContentPresenter));
                cpFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
                borderFactory.AppendChild(cpFactory);
                template.VisualTree = borderFactory;
                btn.Template = template;
            }
            else
            {
                btn.Background = Brushes.Transparent;
                btn.BorderBrush = Brushes.Transparent;
                btn.BorderThickness = new Thickness(0);
                btn.Foreground = new SolidColorBrush(Color.FromRgb(0x60, 0x74, 0x8D));
                btn.FontWeight = FontWeights.Medium;
                btn.Padding = new Thickness(4, 3, 4, 3);

                var template = new ControlTemplate(typeof(Button));
                var borderFactory = new FrameworkElementFactory(typeof(Border));
                borderFactory.SetValue(Border.BackgroundProperty, Brushes.Transparent);
                borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
                var cpFactory = new FrameworkElementFactory(typeof(ContentPresenter));
                cpFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
                borderFactory.AppendChild(cpFactory);
                template.VisualTree = borderFactory;
                btn.Template = template;

                btn.MouseEnter += (s, ev) => btn.Foreground = new SolidColorBrush(Color.FromRgb(0x0C, 0x91, 0xE6));
                btn.MouseLeave += (s, ev) => btn.Foreground = new SolidColorBrush(Color.FromRgb(0x60, 0x74, 0x8D));
            }

            btn.Click += (s, ev) =>
            {
                if (s is Button b && b.Tag is int id)
                {
                    _explorerCurrentNodeId = id;
                    RenderExplorer();
                }
            };
            ExplorerBreadcrumbsPanel.Children.Add(btn);

            if (!isLast)
            {
                ExplorerBreadcrumbsPanel.Children.Add(new TextBlock
                {
                    Text = "›",
                    FontSize = 13,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8)),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(2, 0, 4, 0)
                });
            }
        }

        BtnUpLevel.IsEnabled = currentNode.ParentId >= 0;
        string displayPath = (currentNode.Id == _currentTree.RootId && !string.IsNullOrWhiteSpace(currentNode.FullPath))
            ? currentNode.FullPath.TrimEnd('\\')
            : currentNode.FullPath;
        TxtExplorerDirectoryHint.Text = $"{displayPath} • {currentNode.FormattedSize} {HyperLisUI.Helpers.LocalizationService.Get("SSA_Total")}";

        // 2. Folder tree hierarchy (left pane)
        RenderFolderTree(_currentTree, currentNode.Id);

        // 3. Children files & subdirectories (right pane)
        var children = _currentTree.GetChildren(currentNode.Id);
        long parentSize = currentNode.Size > 0 ? currentNode.Size : 1;

        var rows = children.OrderByDescending(x => x.Size).Select(c =>
        {
            double ratio = (double)c.Size / parentSize;
            double barWidth = Math.Max(2, ratio * 180.0);

            Geometry iconGeom = (Geometry)FindResource(c.Kind == StorageItemKind.Dir ? "IconFolder" : "IconFile");
            Brush iconColor = c.Kind == StorageItemKind.Dir ?
                new SolidColorBrush(Color.FromRgb(0xEA, 0x9A, 0x3E)) :
                new SolidColorBrush(Color.FromRgb(0x7B, 0x85, 0xB5));

            return new ExplorerFileRowItem
            {
                NodeId = c.Id,
                Name = c.Name,
                FullPath = c.FullPath,
                Size = c.Size,
                FormattedSize = c.FormattedSize,
                DisplayType = c.DisplayType,
                IsDirectory = c.Kind == StorageItemKind.Dir,
                RelativeBarWidth = barWidth,
                RelativeBarBrush = new LinearGradientBrush(
                    Color.FromRgb(0x1C, 0xB4, 0xE9),
                    Color.FromRgb(0x7C, 0x86, 0xE5),
                    new Point(0, 0),
                    new Point(1, 0)),
                IconGeometry = iconGeom,
                IconColor = iconColor
            };
        }).ToList();

        FileListView.ItemsSource = rows;
        TxtExplorerRowCount.Text = $"{rows.Count} {HyperLisUI.Helpers.LocalizationService.Get(rows.Count == 1 ? "SSA_Item" : "SSA_Items")}";
    }

    private void BtnUpLevel_Click(object sender, RoutedEventArgs e)
    {
        if (_currentTree == null) return;
        var node = _currentTree.GetNode(_explorerCurrentNodeId);
        if (node != null && node.ParentId >= 0)
        {
            _explorerCurrentNodeId = node.ParentId;
            RenderExplorer();
        }
    }

    private void FileListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (FileListView.SelectedItem is ExplorerFileRowItem item)
        {
            if (item.IsDirectory)
            {
                _explorerCurrentNodeId = item.NodeId;
                RenderExplorer();
            }
            else
            {
                OpenInWindowsExplorer(item.FullPath);
            }
        }
    }

    private void MenuOpenInExplorer_Click(object sender, RoutedEventArgs e)
    {
        if (FileListView.SelectedItem is ExplorerFileRowItem item)
        {
            OpenInWindowsExplorer(item.FullPath);
        }
    }

    private void MenuCopyPath_Click(object sender, RoutedEventArgs e)
    {
        if (FileListView.SelectedItem is ExplorerFileRowItem item)
        {
            Clipboard.SetText(item.FullPath);
            MessageBox.Show($"{HyperLisUI.Helpers.LocalizationService.Get("SSA_PathCopied")}{item.FullPath}", "HyperLis", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void RenderFolderTree(StorageTree tree, int currentNodeId)
    {
        ExplorerFolderTreePanel.Children.Clear();
        var rootNode = tree.GetNode(tree.RootId);
        if (rootNode == null) return;

        // Ensure root and ancestors along the active path are expanded
        _expandedFolderIds.Add(tree.RootId);
        foreach (var anc in tree.GetPathAncestors(currentNodeId))
        {
            _expandedFolderIds.Add(anc.Id);
        }

        // 1. Root Node Row
        bool isRootActive = currentNodeId == tree.RootId;
        var rootRow = CreateTreeRow(rootNode, isRootActive, isDrive: true, depth: 0);
        ExplorerFolderTreePanel.Children.Add(rootRow);

        // 2. Root Children (if expanded)
        if (_expandedFolderIds.Contains(tree.RootId))
        {
            var childrenPanel = new StackPanel();
            var childrenBorder = new Border
            {
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                BorderThickness = new Thickness(1, 0, 0, 0),
                Margin = new Thickness(14, 1, 0, 1),
                Padding = new Thickness(4, 0, 0, 0),
                Child = childrenPanel
            };

            var rootDirs = tree.GetChildren(tree.RootId)
                .Where(x => x.Kind == StorageItemKind.Dir && x.Size > 0)
                .OrderByDescending(x => x.Size)
                .ToList();

            foreach (var dir in rootDirs)
            {
                RenderFolderTreeNode(tree, dir, currentNodeId, childrenPanel, depth: 1);
            }

            ExplorerFolderTreePanel.Children.Add(childrenBorder);
        }
    }

    private void RenderFolderTreeNode(StorageTree tree, StorageNode node, int currentNodeId, StackPanel parentPanel, int depth)
    {
        bool isActive = node.Id == currentNodeId;
        bool isExpanded = _expandedFolderIds.Contains(node.Id);

        var subDirs = tree.GetChildren(node.Id)
            .Where(x => x.Kind == StorageItemKind.Dir && x.Size > 0)
            .OrderByDescending(x => x.Size)
            .ToList();

        bool hasSubDirs = subDirs.Count > 0;

        var rowElement = CreateTreeRow(node, isActive, isDrive: false, depth: depth, hasSubDirs: hasSubDirs, isExpanded: isExpanded);
        parentPanel.Children.Add(rowElement);

        if (isExpanded && hasSubDirs)
        {
            var subPanel = new StackPanel();
            var branchBorder = new Border
            {
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)),
                BorderThickness = new Thickness(1, 0, 0, 0),
                Margin = new Thickness(14, 1, 0, 1),
                Padding = new Thickness(4, 0, 0, 0),
                Child = subPanel
            };

            int maxChildren = depth >= 3 ? 12 : 25;
            foreach (var subDir in subDirs.Take(maxChildren))
            {
                RenderFolderTreeNode(tree, subDir, currentNodeId, subPanel, depth + 1);
            }

            if (subDirs.Count > maxChildren)
            {
                var moreText = new TextBlock
                {
                    Text = $"+{subDirs.Count - maxChildren} {HyperLisUI.Helpers.LocalizationService.Get("SSA_OtherFolders")}",
                    FontSize = 10,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8)),
                    Margin = new Thickness(14, 2, 0, 4)
                };
                subPanel.Children.Add(moreText);
            }

            parentPanel.Children.Add(branchBorder);
        }
    }

    private UIElement CreateTreeRow(StorageNode node, bool isActive, bool isDrive, int depth, bool hasSubDirs = false, bool isExpanded = false)
    {
        var border = new Border
        {
            CornerRadius = new CornerRadius(7),
            Background = isActive ? new SolidColorBrush(Color.FromRgb(0xED, 0xF6, 0xFF)) : Brushes.Transparent,
            BorderBrush = isActive ? new SolidColorBrush(Color.FromRgb(0xBA, 0xE6, 0xFD)) : Brushes.Transparent,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(7, 5, 8, 5),
            Margin = new Thickness(0, 1, 0, 1),
            Cursor = Cursors.Hand,
            ToolTip = $"{node.FullPath}\n{node.FormattedSize} ({node.FileCount:N0} {HyperLisUI.Helpers.LocalizationService.Get("SSA_Files")})"
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var leftSp = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };

        if (isDrive)
        {
            leftSp.Children.Add(new System.Windows.Shapes.Path
            {
                Data = (Geometry)FindResource("LucideHardDrive"),
                Stroke = isActive ? new SolidColorBrush(Color.FromRgb(0x00, 0x86, 0xE8)) : new SolidColorBrush(Color.FromRgb(0x02, 0x84, 0xC7)),
                StrokeThickness = 1.8,
                Width = 14,
                Height = 14,
                Stretch = Stretch.Uniform,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 7, 0)
            });
        }
        else
        {
            leftSp.Children.Add(new System.Windows.Shapes.Path
            {
                Data = (Geometry)FindResource("IconFolder"),
                Stroke = new SolidColorBrush(Color.FromRgb(0xEA, 0x9A, 0x3E)),
                StrokeThickness = 1.8,
                Width = 14,
                Height = 14,
                Stretch = Stretch.Uniform,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 7, 0)
            });
        }

        string displayName = isDrive && !string.IsNullOrWhiteSpace(node.FullPath)
            ? node.FullPath.TrimEnd('\\')
            : node.Name;

        var txtName = new TextBlock
        {
            Text = displayName,
            FontSize = 11.5,
            FontWeight = isActive ? FontWeights.Bold : FontWeights.Medium,
            Foreground = isActive 
                ? new SolidColorBrush(Color.FromRgb(0x00, 0x86, 0xE8)) 
                : new SolidColorBrush(Color.FromRgb(0x40, 0x52, 0x6A)),
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
        leftSp.Children.Add(txtName);
        Grid.SetColumn(leftSp, 0);

        var txtSize = new TextBlock
        {
            Text = node.FormattedSize,
            FontSize = 10,
            FontWeight = isActive ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = isActive 
                ? new SolidColorBrush(Color.FromRgb(0x00, 0x86, 0xE8)) 
                : new SolidColorBrush(Color.FromRgb(0x9C, 0xAB, 0xBC)),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0)
        };
        Grid.SetColumn(txtSize, 1);

        grid.Children.Add(leftSp);
        grid.Children.Add(txtSize);
        border.Child = grid;

        if (!isActive)
        {
            border.MouseEnter += (s, ev) =>
            {
                border.Background = new SolidColorBrush(Color.FromRgb(0xED, 0xF6, 0xFF));
                txtName.Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x86, 0xE8));
            };
            border.MouseLeave += (s, ev) =>
            {
                border.Background = Brushes.Transparent;
                txtName.Foreground = new SolidColorBrush(Color.FromRgb(0x40, 0x52, 0x6A));
            };
        }

        border.MouseLeftButtonDown += (s, ev) =>
        {
            ev.Handled = true;
            if (node.Id == _explorerCurrentNodeId)
            {
                if (_expandedFolderIds.Contains(node.Id))
                    _expandedFolderIds.Remove(node.Id);
                else
                    _expandedFolderIds.Add(node.Id);
            }
            else
            {
                _explorerCurrentNodeId = node.Id;
                _expandedFolderIds.Add(node.Id);
            }
            RenderExplorer();
        };

        return border;
    }
    #endregion

    #region Treemap Tab
    private void RenderTreemap()
    {
        if (_currentTree == null) return;

        var currentNode = _currentTree.GetNode(_treemapCurrentNodeId) ?? _currentTree.GetNode(_currentTree.RootId);
        if (currentNode == null) return;

        // 1. Breadcrumbs
        TreemapBreadcrumbsPanel.Children.Clear();
        var ancestors = _currentTree.GetPathAncestors(currentNode.Id);
        for (int i = 0; i < ancestors.Count; i++)
        {
            var anc = ancestors[i];
            var btn = new Button
            {
                Content = anc.Name,
                Tag = anc.Id,
                Style = (Style)FindResource("SecondaryActionBtnStyle"),
                Height = 26,
                Padding = new Thickness(8, 0, 8, 0),
                FontSize = 11,
                Margin = new Thickness(0, 0, 4, 4)
            };
            btn.Click += (s, ev) =>
            {
                if (s is Button b && b.Tag is int id)
                {
                    _treemapCurrentNodeId = id;
                    RenderTreemap();
                }
            };
            TreemapBreadcrumbsPanel.Children.Add(btn);

            if (i < ancestors.Count - 1)
            {
                TreemapBreadcrumbsPanel.Children.Add(new TextBlock
                {
                    Text = "›",
                    FontSize = 14,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8)),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(2, 0, 6, 4)
                });
            }
        }

        BtnTreemapBack.IsEnabled = currentNode.ParentId >= 0;

        // 2. Compute Squarified Treemap Layout
        double width = TreemapCanvas.ActualWidth > 50 ? TreemapCanvas.ActualWidth : 760;
        double height = TreemapCanvas.ActualHeight > 50 ? TreemapCanvas.ActualHeight : 420;

        var children = _currentTree.GetChildren(currentNode.Id).Where(x => x.Size > 0).ToList();
        var treemapItems = children.Select((c, idx) => new TreemapItem
        {
            NodeId = c.Id,
            Name = c.Name,
            Size = c.Size,
            IsDirectory = c.Kind == StorageItemKind.Dir,
            Category = c.Category,
            Color = CategoryColors[idx % CategoryColors.Length]
        }).ToList();

        var bounds = new Rect(0, 0, width, height);
        var layoutRects = SquarifiedTreemapLayout.Calculate(treemapItems, bounds, minArea: 80.0);

        // 3. Render onto Canvas
        TreemapCanvas.Children.Clear();

        foreach (var rect in layoutRects)
        {
            var tileBorder = new Border
            {
                Width = Math.Max(2, rect.Bounds.Width - 3),
                Height = Math.Max(2, rect.Bounds.Height - 3),
                Background = new SolidColorBrush(rect.Color),
                CornerRadius = new CornerRadius(5),
                BorderBrush = new SolidColorBrush(Colors.White),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                ToolTip = $"{rect.Name}\n{rect.FormattedSize}\n{(rect.IsDirectory ? HyperLisUI.Helpers.LocalizationService.Get("SSA_FolderType") : HyperLisUI.Helpers.LocalizationService.Get("SSA_FileType"))}"
            };

            var stack = new StackPanel
            {
                Margin = new Thickness(6),
                ClipToBounds = true
            };

            if (tileBorder.Width >= 45 && tileBorder.Height >= 25)
            {
                var txtName = new TextBlock
                {
                    Text = rect.Name,
                    FontWeight = FontWeights.Bold,
                    FontSize = 11,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x0F, 0x17, 0x2A)),
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                stack.Children.Add(txtName);
            }

            if (tileBorder.Width >= 55 && tileBorder.Height >= 40)
            {
                var txtSize = new TextBlock
                {
                    Text = rect.FormattedSize,
                    FontSize = 10,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                    Opacity = 0.85
                };
                stack.Children.Add(txtSize);
            }

            tileBorder.Child = stack;

            // Tile events
            int nodeId = rect.NodeId;
            tileBorder.MouseLeftButtonDown += (s, ev) =>
            {
                SelectTreemapTile(nodeId, tileBorder);
                if (ev.ClickCount == 2)
                {
                    var clickedNode = _currentTree.GetNode(nodeId);
                    if (clickedNode != null && clickedNode.Kind == StorageItemKind.Dir)
                    {
                        _treemapCurrentNodeId = nodeId;
                        RenderTreemap();
                    }
                }
            };

            Canvas.SetLeft(tileBorder, rect.Bounds.X + 1.5);
            Canvas.SetTop(tileBorder, rect.Bounds.Y + 1.5);
            TreemapCanvas.Children.Add(tileBorder);
        }

        // Update default selection
        if (children.Count > 0)
        {
            SelectTreemapTile(children[0].Id, null);
        }
        else
        {
            SelectTreemapTile(currentNode.Id, null);
        }
    }

    private void TreemapContainer_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (ViewTreemap.Visibility == Visibility.Visible)
        {
            RenderTreemap();
        }
    }

    private void SelectTreemapTile(int nodeId, Border? tileBorder)
    {
        if (_currentTree == null) return;
        var node = _currentTree.GetNode(nodeId);
        if (node == null) return;

        _selectedTreemapNode = node;
        TxtDetailName.Text = node.Name;
        TxtDetailSize.Text = node.FormattedSize;
        TxtDetailType.Text = node.DisplayType;

        var parent = _currentTree.GetNode(node.ParentId);
        if (parent != null && parent.Size > 0)
        {
            double share = (double)node.Size / parent.Size * 100;
            TxtDetailShare.Text = $"{share:0.#}%";
        }
        else
        {
            TxtDetailShare.Text = "100%";
        }

        TxtDetailItems.Text = node.Kind == StorageItemKind.Dir ? $"{node.ChildrenIds.Count} {HyperLisUI.Helpers.LocalizationService.Get("SSA_DirectItems")}" : HyperLisUI.Helpers.LocalizationService.Get("SSA_FileType");
        BtnDetailOpenInExplorer.IsEnabled = !string.IsNullOrWhiteSpace(node.FullPath);
    }

    private void BtnTreemapBack_Click(object sender, RoutedEventArgs e)
    {
        if (_currentTree == null) return;
        var node = _currentTree.GetNode(_treemapCurrentNodeId);
        if (node != null && node.ParentId >= 0)
        {
            _treemapCurrentNodeId = node.ParentId;
            RenderTreemap();
        }
    }

    private void BtnTreemapRoot_Click(object sender, RoutedEventArgs e)
    {
        if (_currentTree == null) return;
        _treemapCurrentNodeId = _currentTree.RootId;
        RenderTreemap();
    }

    private void BtnDetailOpenInExplorer_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedTreemapNode != null)
        {
            OpenInWindowsExplorer(_selectedTreemapNode.FullPath);
        }
    }
    #endregion

    #region Tabs Switching & Helpers
    private void TabButton_Checked(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ViewOverview == null || ViewExplorer == null || ViewTreemap == null) return;
            if (TabBtnOverview == null || TabBtnExplorer == null || TabBtnTreemap == null) return;

            ViewOverview.Visibility = TabBtnOverview.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            ViewExplorer.Visibility = TabBtnExplorer.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            ViewTreemap.Visibility = TabBtnTreemap.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

            if (TabBtnExplorer.IsChecked == true)
                RenderExplorer();
            else if (TabBtnTreemap.IsChecked == true)
                RenderTreemap();
        }
        catch (Exception ex)
        {
            HyperLisUI.Helpers.Logger.LogCrash(ex, "TabButton_Checked");
        }
    }

    private void TxtSearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        string q = TxtSearchBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(q))
        {
            if (TabBtnExplorer.IsChecked == true) RenderExplorer();
            return;
        }

        if (_currentTree == null) return;

        // Switch to explorer tab to show search results
        TabBtnExplorer.IsChecked = true;

        var results = _currentTree.Search(q, 100);
        long rootSize = _currentTree.TotalAllocatedBytes > 0 ? _currentTree.TotalAllocatedBytes : 1;

        var rows = results.Select(c =>
        {
            double ratio = (double)c.Size / rootSize;
            double barWidth = Math.Max(2, ratio * 160.0);

            Geometry iconGeom = (Geometry)FindResource(c.Kind == StorageItemKind.Dir ? "IconFolder" : "IconFile");
            Brush iconColor = c.Kind == StorageItemKind.Dir ?
                new SolidColorBrush(Color.FromRgb(0xEA, 0x9A, 0x3E)) :
                new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B));

            return new ExplorerFileRowItem
            {
                NodeId = c.Id,
                Name = c.Name,
                FullPath = c.FullPath,
                Size = c.Size,
                FormattedSize = c.FormattedSize,
                DisplayType = c.DisplayType,
                IsDirectory = c.Kind == StorageItemKind.Dir,
                RelativeBarWidth = barWidth,
                RelativeBarBrush = new LinearGradientBrush(
                    Color.FromRgb(0x1C, 0xB4, 0xE9),
                    Color.FromRgb(0x7C, 0x86, 0xE5),
                    new Point(0, 0),
                    new Point(1, 0)),
                IconGeometry = iconGeom,
                IconColor = iconColor
            };
        }).ToList();

        FileListView.ItemsSource = rows;
        TxtExplorerRowCount.Text = $"{rows.Count} {HyperLisUI.Helpers.LocalizationService.Get(rows.Count == 1 ? "SSA_Item" : "SSA_Items")}";
        TxtExplorerDirectoryHint.Text = $"\"{q}\"";
    }

    private void BtnReset_Click(object sender, RoutedEventArgs e)
    {
        TxtSearchBox.Text = string.Empty;
        if (_currentTree != null)
        {
            _explorerCurrentNodeId = _currentTree.RootId;
            _treemapCurrentNodeId = _currentTree.RootId;
            TabBtnOverview.IsChecked = true;
            ApplyScanResults(_currentTree);
        }
    }

    private void BtnExportCsv_Click(object sender, RoutedEventArgs e)
    {
        if (_currentTree == null)
        {
            MessageBox.Show("Please scan a drive before exporting CSV.", "HyperLis", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var saveDialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "CSV File (*.csv)|*.csv",
            FileName = $"HyperLis_StorageReport_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };

        if (saveDialog.ShowDialog() == true)
        {
            try
            {
                var sb = new StringBuilder();
                // Add BOM for Excel UTF-8 display
                sb.AppendLine("ID,Name,Path,Bytes,FormattedSize,Type,Category");

                for (int i = 0; i < _currentTree.TotalNodeCount; i++)
                {
                    var node = _currentTree.GetNode(i);
                    if (node == null) continue;

                    string safeName = $"\"{node.Name.Replace("\"", "\"\"")}\"";
                    string safePath = $"\"{node.FullPath.Replace("\"", "\"\"")}\"";
                    sb.AppendLine($"{node.Id},{safeName},{safePath},{node.Size},{node.FormattedSize},{node.DisplayType},{node.Category}");
                }

                File.WriteAllText(saveDialog.FileName, sb.ToString(), Encoding.UTF8);
                MessageBox.Show($"{HyperLisUI.Helpers.LocalizationService.Get("msgExtendSuccess")}:\n{saveDialog.FileName}", "HyperLis", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"{HyperLisUI.Helpers.LocalizationService.Get("msgExtendError")}: {ex.Message}", "HyperLis", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private static void OpenInWindowsExplorer(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"/select,\"{path}\"",
                    UseShellExecute = true
                });
            }
            else if (Directory.Exists(path))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{path}\"",
                    UseShellExecute = true
                });
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Cannot open folder: {ex.Message}", "HyperLis", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
    #endregion
}
