using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using HyperLisUI.Services;
using Microsoft.Win32;

namespace HyperLisUI.Views.Components
{
    public partial class UnattendPreviewWindow : Window
    {
        private readonly UnattendStudioBuildResult? _buildResult;

        public UnattendPreviewWindow() : this(null)
        {
        }

        public UnattendPreviewWindow(UnattendStudioBuildResult? buildResult)
        {
            InitializeComponent();
            _buildResult = buildResult;
            ApplyStaticTranslations();
            BindBuildResult();
        }

        private void ApplyStaticTranslations()
        {
            var L = UnattendStudioLocalization.T;
            Title = L("PrevWinTitle");
            TxtWindowTitle.Text = L("PrevWinTitle");
            TxtWindowSubtitle.Text = L("PrevWinSubtitle");
            TabSummary.Content = L("TabSummary");
            TabXml.Content = L("TabXml");
            TabDesktop.Content = L("TabDesktop");
            TabChanges.Content = L("TabChanges");
            TabValidation.Content = L("TabValidation");
            TxtPrevCurrentDraft.Text = L("PrevCurrentDraft");
            TxtPrevLblEdition.Text = L("PrevLblEdition");
            TxtPrevLblRegion.Text = L("PrevLblRegion");
            TxtPrevLblAccount.Text = L("PrevLblAccount");
            TxtPrevLblUi.Text = L("PrevLblUi");
            TxtPrevLblApps.Text = L("PrevLblApps");
            TxtPrevLblScripts.Text = L("PrevLblScripts");
            TxtPrevXmlHeading.Text = L("PrevXmlHeading");
            TxtPrevCopyXml.Text = L("PrevCopyXml");
            TxtPrevXmlFootnote.Text = L("PrevXmlFootnote");
            TxtPrevDesktopHeading.Text = L("PrevDesktopHeading");
            TxtPrevDesktopFootnote.Text = L("PrevDesktopFootnote");
            TxtPrevChangesHeading.Text = L("PrevChangesHeading");
            TxtPrevValidationHeading.Text = L("PrevValidationHeading");
            TxtPrevClose.Text = L("PrevClose");
            TxtPrevExportXml.Text = L("BtnExportXml");
            TxtFooterStatus.Text = L("PrevStatusReady");
        }

        private void BindBuildResult()
        {
            if (_buildResult == null)
            {
                TxtXmlCode.Text = UnattendStudioLocalization.T("PrevNoDataComment");
                BtnExportXml.IsEnabled = false;
                return;
            }

            TxtChangesCount.Text = UnattendStudioLocalization.Pick(
                $"{_buildResult.Changes.Count} thay đổi so với mặc định",
                $"{_buildResult.Changes.Count} change(s) from default");
            TxtSummaryEdition.Text = _buildResult.SummaryEdition;
            TxtSummaryRegion.Text = _buildResult.SummaryRegion;
            TxtSummaryAccount.Text = _buildResult.SummaryAccount;
            TxtSummaryUi.Text = _buildResult.SummaryUi;
            TxtSummaryApps.Text = _buildResult.SummaryApps;
            TxtSummaryScripts.Text = _buildResult.SummaryScripts;

            MockTaskbarIcons.HorizontalAlignment = _buildResult.IsLeftTaskbar
                ? HorizontalAlignment.Left
                : HorizontalAlignment.Center;

            if (_buildResult.IsSuccess)
            {
                TxtXmlCode.Text = _buildResult.XmlContent;
                BtnExportXml.IsEnabled = true;
                TxtFooterStatus.Text = UnattendStudioLocalization.T("PrevStatusOk");

                BorderSummaryStatus.Background = new SolidColorBrush(Color.FromRgb(240, 253, 244));
                BorderSummaryStatus.BorderBrush = new SolidColorBrush(Color.FromRgb(220, 252, 231));
                TxtSummaryStatusTitle.Text = UnattendStudioLocalization.T("PrevCheckTitleOk");
                TxtSummaryStatusTitle.Foreground = new SolidColorBrush(Color.FromRgb(22, 101, 52));
                if (Application.Current?.TryFindResource("LucideCircleCheck") is System.Windows.Media.Geometry okGeo)
                    IconSummaryStatus.Data = okGeo;
                IconSummaryStatus.Stroke = new SolidColorBrush(Color.FromRgb(21, 128, 61));
                TxtSummaryStatusDesc.Text = UnattendStudioLocalization.Pick(
                    $"Hợp lệ theo schema autounattend.xsd ({_buildResult.Changes.Count} mục tùy biến). Sẵn sàng xuất file autounattend.xml.",
                    $"Valid against schema autounattend.xsd ({_buildResult.Changes.Count} custom setting(s)). Ready to export autounattend.xml.");
                TxtSummaryStatusDesc.Foreground = new SolidColorBrush(Color.FromRgb(21, 128, 61));
            }
            else
            {
                TxtXmlCode.Text = UnattendStudioLocalization.Pick(
                    $"<!-- Không thể sinh XML do lỗi cấu hình:\n{_buildResult.ErrorMessage}\n-->",
                    $"<!-- Unable to generate XML due to configuration error:\n{_buildResult.ErrorMessage}\n-->");
                BtnExportXml.IsEnabled = false;
                TxtFooterStatus.Text = UnattendStudioLocalization.T("PrevStatusErr");

                BorderSummaryStatus.Background = new SolidColorBrush(Color.FromRgb(254, 242, 242));
                BorderSummaryStatus.BorderBrush = new SolidColorBrush(Color.FromRgb(254, 202, 202));
                TxtSummaryStatusTitle.Text = UnattendStudioLocalization.T("PrevCheckTitleErr");
                TxtSummaryStatusTitle.Foreground = new SolidColorBrush(Color.FromRgb(153, 27, 27));
                if (Application.Current?.TryFindResource("LucideCircleX") is System.Windows.Media.Geometry errGeo)
                    IconSummaryStatus.Data = errGeo;
                IconSummaryStatus.Stroke = new SolidColorBrush(Color.FromRgb(185, 28, 28));
                TxtSummaryStatusDesc.Text = _buildResult.ErrorMessage;
                TxtSummaryStatusDesc.Foreground = new SolidColorBrush(Color.FromRgb(185, 28, 28));
            }

            PopulateChanges();
            PopulateValidations();
        }

        private void PopulateChanges()
        {
            ChangesListPanel.Children.Clear();
            if (_buildResult == null || _buildResult.Changes.Count == 0)
            {
                ChangesListPanel.Children.Add(new TextBlock
                {
                    Text = UnattendStudioLocalization.T("PrevChangesEmpty"),
                    FontSize = 13.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
                    TextWrapping = TextWrapping.Wrap
                });
                return;
            }

            for (int i = 0; i < _buildResult.Changes.Count; i++)
            {
                var ch = _buildResult.Changes[i];
                var row = new Grid { Margin = new Thickness(0, 4, 0, 4) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                row.Children.Add(new TextBlock
                {
                    Text = $"{ch.Category} · {ch.Label}:",
                    FontSize = 13.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 8, 0)
                });

                var valText = new TextBlock
                {
                    Text = ch.Value,
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(Color.FromRgb(0, 120, 212)),
                    TextWrapping = TextWrapping.Wrap
                };
                Grid.SetColumn(valText, 1);
                row.Children.Add(valText);
                ChangesListPanel.Children.Add(row);

                if (i < _buildResult.Changes.Count - 1)
                {
                    ChangesListPanel.Children.Add(new Border
                    {
                        Height = 1,
                        Background = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                        Margin = new Thickness(0, 6, 0, 6)
                    });
                }
            }
        }

        private void PopulateValidations()
        {
            ValidationListPanel.Children.Clear();
            if (_buildResult == null || _buildResult.ValidationItems.Count == 0) return;

            foreach (var item in _buildResult.ValidationItems)
            {
                (Color bg, Color border, Color titleColor, Color textColor, string iconKey) = item.Level switch
                {
                    "error" => (Color.FromRgb(254, 242, 242), Color.FromRgb(254, 202, 202), Color.FromRgb(153, 27, 27), Color.FromRgb(185, 28, 28), "LucideCircleX"),
                    "warn" => (Color.FromRgb(255, 251, 235), Color.FromRgb(253, 230, 138), Color.FromRgb(146, 64, 14), Color.FromRgb(180, 83, 9), "LucideTriangleAlert"),
                    "success" => (Color.FromRgb(240, 253, 244), Color.FromRgb(220, 252, 231), Color.FromRgb(22, 101, 52), Color.FromRgb(21, 128, 61), "LucideCircleCheck"),
                    _ => (Color.FromRgb(239, 246, 255), Color.FromRgb(219, 234, 254), Color.FromRgb(30, 64, 175), Color.FromRgb(29, 78, 216), "LucideInfo")
                };

                var box = new Border
                {
                    Background = new SolidColorBrush(bg),
                    BorderBrush = new SolidColorBrush(border),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(16, 12, 16, 12),
                    Margin = new Thickness(0, 0, 0, 10)
                };

                var rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var iconPath = new System.Windows.Shapes.Path
                {
                    Data = Application.Current?.TryFindResource(iconKey) as Geometry,
                    Width = 17,
                    Height = 17,
                    Stretch = Stretch.Uniform,
                    Stroke = new SolidColorBrush(titleColor),
                    StrokeThickness = 2,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    StrokeLineJoin = PenLineJoin.Round,
                    Margin = new Thickness(0, 2, 10, 0),
                    VerticalAlignment = VerticalAlignment.Top
                };
                Grid.SetColumn(iconPath, 0);
                rowGrid.Children.Add(iconPath);

                var stack = new StackPanel();
                stack.Children.Add(new TextBlock
                {
                    Text = item.Title,
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(titleColor),
                    TextWrapping = TextWrapping.Wrap
                });
                stack.Children.Add(new TextBlock
                {
                    Text = item.Message,
                    FontSize = 13,
                    Foreground = new SolidColorBrush(textColor),
                    Margin = new Thickness(0, 3, 0, 0),
                    TextWrapping = TextWrapping.Wrap
                });
                Grid.SetColumn(stack, 1);
                rowGrid.Children.Add(stack);

                box.Child = rowGrid;
                ValidationListPanel.Children.Add(box);
            }
        }

        private void Tab_Checked(object sender, RoutedEventArgs e)
        {
            if (PanelSummary == null) return;

            PanelSummary.Visibility = TabSummary.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            PanelXml.Visibility = TabXml.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            PanelDesktop.Visibility = TabDesktop.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            PanelChanges.Visibility = TabChanges.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            PanelValidation.Visibility = TabValidation.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }

        private void CopyXml_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(TxtXmlCode.Text);
                CustomMessageBoxWindow.Show(UnattendStudioLocalization.T("PrevCopiedMsg"), "Unattend Studio");
            }
            catch { }
        }

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            ExportXmlResult(_buildResult);
        }

        public static void ExportXmlResult(UnattendStudioBuildResult? buildResult)
        {
            if (buildResult == null || !buildResult.IsSuccess || buildResult.XmlBytes.Length == 0)
            {
                string errDetail = string.IsNullOrWhiteSpace(buildResult?.ErrorMessage)
                    ? string.Empty
                    : UnattendStudioLocalization.Pick(
                        $":\n{buildResult.ErrorMessage}\n\nBạn có thể mở \"Xem trước XML\" -> tab \"Kiểm tra\" để xem chi tiết.",
                        $":\n{buildResult.ErrorMessage}\n\nOpen \"Preview XML\" -> \"Validation\" tab for details.");
                CustomMessageBoxWindow.Show(
                    UnattendStudioLocalization.Pick(
                        $"Cấu hình hiện tại chưa hợp lệ để xuất tệp autounattend.xml{errDetail}",
                        $"Current configuration is not valid to export autounattend.xml{errDetail}"),
                    "Unattend Studio");
                return;
            }

            var saveDialog = new SaveFileDialog
            {
                Filter = "Windows Unattend XML (autounattend.xml)|*.xml|All Files (*.*)|*.*",
                FileName = "autounattend.xml",
                Title = UnattendStudioLocalization.T("PrevExportDialogTitle")
            };

            if (saveDialog.ShowDialog() == true)
            {
                try
                {
                    File.WriteAllBytes(saveDialog.FileName, buildResult.XmlBytes);
                    CustomMessageBoxWindow.Show(
                        UnattendStudioLocalization.Pick(
                            $"Đã xuất thành công tệp autounattend.xml tại:\n{saveDialog.FileName}",
                            $"Successfully exported autounattend.xml to:\n{saveDialog.FileName}"),
                        "Unattend Studio");
                }
                catch (Exception ex)
                {
                    CustomMessageBoxWindow.Show(
                        UnattendStudioLocalization.Pick($"Lỗi khi lưu tệp XML: {ex.Message}", $"Failed to save XML file: {ex.Message}"),
                        UnattendStudioLocalization.Pick("Lỗi", "Error"));
                }
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                try { DragMove(); } catch { }
            }
        }

        private void SurfaceGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (sender is FrameworkElement fe && e.NewSize.Width > 0 && e.NewSize.Height > 0)
            {
                fe.Clip = new RectangleGeometry(new Rect(0, 0, e.NewSize.Width, e.NewSize.Height), 15, 15);
            }
        }
    }
}
