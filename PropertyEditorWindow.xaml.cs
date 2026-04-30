// PropertyEditorWindow.xaml.cs
using System.Windows;

namespace DiagramDesigner
{
    public partial class PropertyEditorWindow : Window
    {
        public PropertyEditorWindow(DesignerItem item)
        {
            InitializeComponent();

            DataContext = item;

            // 根据类型，显示不同面板
            switch (item.ComponentType)
            {
                case ComponentType.Node:
                    NodePanel.Visibility = Visibility.Visible;
                    RouterPanel.Visibility = Visibility.Collapsed;
                    break;
                case ComponentType.Router:
                    NodePanel.Visibility = Visibility.Collapsed;
                    RouterPanel.Visibility = Visibility.Visible;
                    break;
                default:
                    NodePanel.Visibility = Visibility.Collapsed;
                    RouterPanel.Visibility = Visibility.Collapsed;
                    break;
            }
        }
    }
}
