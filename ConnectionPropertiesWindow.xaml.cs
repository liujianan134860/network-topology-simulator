// ConnectionPropertiesWindow.xaml.cs
using System.Windows;

namespace DiagramDesigner
{
    public partial class ConnectionPropertiesWindow : Window
    {
        public ConnectionPropertiesWindow(Connection connection)
        {
            InitializeComponent();
            this.DataContext = connection;
        }

        private void OK_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = true;
            this.Close();
        }

        private void TextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {

        }
    }
}
