using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace StlinkGui
{
    public partial class FlashDialog : Window
    {
        public string AddressText => flash_dialog_entry.Text;

        public FlashDialog(string defaultAddress)
        {
            InitializeComponent();
            flash_dialog_entry.Text = defaultAddress;
            flash_dialog_entry.Focus();
            flash_dialog_entry.SelectAll();
        }

        private void OnOkClick(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}

