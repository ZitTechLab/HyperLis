using System.Windows;
using System.Windows.Input;

namespace HyperLisUI.Views.Components
{
    public partial class UnattendConflictWindow : Window
    {
        public bool ChoseUseAdvanced { get; private set; } = false;

        public UnattendConflictWindow()
        {
            InitializeComponent();
        }

        private void KeepHyperLis_Click(object sender, RoutedEventArgs e)
        {
            ChoseUseAdvanced = false;
            try { DialogResult = false; } catch { }
            Close();
        }

        private void UseAdvanced_Click(object sender, RoutedEventArgs e)
        {
            ChoseUseAdvanced = true;
            try { DialogResult = true; } catch { }
            Close();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            try { DragMove(); } catch { }
        }
    }
}
