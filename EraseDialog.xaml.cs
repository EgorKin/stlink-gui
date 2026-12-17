using System.Windows;


namespace StlinkGui
{
    public partial class EraseDialog : Window
    {
        public EraseDialog()
        {
            InitializeComponent();
        }

        private void OnOkClick(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}
