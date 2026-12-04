using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using HyperLisUI.Models;
using HyperLisUI.Services;

namespace HyperLisUI.Views.Components
{
    public partial class UnattendFeaturePreviewDialog : Window
    {
        public UnattendFeaturePreviewDialog(UnattendFeatureItem feature, string categoryName, string? dynamicXml = null)
        {
            InitializeComponent();

            var L = UnattendStudioLocalization.T;
            Title = L("BtnPreview") + $" · {feature.Name}";
            TxtTitle.Text = $"Preview · {feature.Name}";
            TxtSubtitle.Text = L("FeatPrevSubtitle");
            TxtWhatTitle.Text = L("FeatPrevWhatTitle");
            TxtValueTitle.Text = L("FeatPrevValueTitle");
            TxtXmlTitle.Text = L("FeatPrevXmlTitle");
            TxtWarnNote.Text = L("FeatPrevWarn");
            TxtFooterNote.Text = L("FeatPrevFooter");
            BtnGotIt.Content = L("FeatPrevGotIt");

            TxtGroupName.Text = categoryName;
            TxtPass.Text = $"Pass: {feature.Pass}";

            if (feature.Risk == "danger")
            {
                PillRisk.Visibility = Visibility.Visible;
                PillRisk.Background = new SolidColorBrush(Color.FromRgb(255, 241, 238));
                PillRisk.BorderBrush = new SolidColorBrush(Color.FromRgb(248, 211, 203));
                TxtRisk.Text = L("PillDanger");
                TxtRisk.Foreground = new SolidColorBrush(Color.FromRgb(191, 68, 42));
            }
            else if (feature.Risk == "warn")
            {
                PillRisk.Visibility = Visibility.Visible;
                PillRisk.Background = new SolidColorBrush(Color.FromRgb(255, 250, 238));
                PillRisk.BorderBrush = new SolidColorBrush(Color.FromRgb(246, 226, 196));
                TxtRisk.Text = L("PillWarn");
                TxtRisk.Foreground = new SolidColorBrush(Color.FromRgb(181, 114, 43));
            }
            else
            {
                PillRisk.Visibility = Visibility.Collapsed;
            }

            TxtDetail.Text = string.IsNullOrWhiteSpace(feature.Detail) ? feature.Description : feature.Detail;

            if (feature.EditorMode == "checklist")
            {
                int selectedCount = feature.ChecklistOptions.Count(o => o.IsChecked);
                TxtValue.Text = UnattendStudioLocalization.Pick(
                    $"{selectedCount} / {feature.ChecklistOptions.Count} mục đã chọn",
                    $"{selectedCount} / {feature.ChecklistOptions.Count} items selected");
            }
            else if (feature.EditorMode == "list")
            {
                TxtValue.Text = feature.ListItems.Count > 0
                    ? UnattendStudioLocalization.Pick(
                        $"{feature.ListItems.Count} mục đã cấu hình",
                        $"{feature.ListItems.Count} configured item(s)")
                    : L("FeatPrevEmptyList");
            }
            else if (feature.EditorMode == "multi" || feature.SubFields.Count > 0)
            {
                var summaryParts = feature.SubFields
                    .Where(sf => sf.Type != "password")
                    .Select(sf => sf.Type == "toggle"
                        ? $"{sf.Label}: {(sf.BoolValue ? L("FeatPrevStateOn") : L("FeatPrevStateOff"))}"
                        : $"{sf.Label}: {UnattendStudioLocalization.OptionLabel(sf.Value)}")
                    .Take(2);
                TxtValue.Text = string.Join(" · ", summaryParts);
            }
            else if (feature.Type == "toggle")
            {
                TxtValue.Text = feature.BoolValue ? L("FeatPrevStateOn") : L("FeatPrevStateOff");
            }
            else
            {
                TxtValue.Text = string.IsNullOrWhiteSpace(feature.CurrentValue)
                    ? L("FeatPrevEmptyInput")
                    : UnattendStudioLocalization.OptionLabel(feature.CurrentValue);
            }

            string xmlText = !string.IsNullOrWhiteSpace(dynamicXml) ? dynamicXml : feature.PreviewXml;
            TxtXmlCode.Text = string.IsNullOrWhiteSpace(xmlText) ? L("FeatPrevNoXml") : xmlText;
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void SurfaceGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (sender is FrameworkElement fe && e.NewSize.Width > 0 && e.NewSize.Height > 0)
            {
                fe.Clip = new System.Windows.Media.RectangleGeometry(new Rect(0, 0, e.NewSize.Width, e.NewSize.Height), 15, 15);
            }
        }
    }
}

