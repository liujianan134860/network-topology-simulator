using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace DiagramDesigner
{
    public partial class LinkPanel : UserControl
    {
        private DesignerCanvas _canvas;

        public LinkPanel(DesignerCanvas designerCanvas)
        {
            InitializeComponent();
            _canvas = designerCanvas;
            LoadLinks();
        }

        public void LoadLinks()
        {
            if (_canvas == null)
                return;

            // ⬇⬇⬇ 保存之前的选中项（用起点和终点的名称匹配）
            var previouslySelected = LinkComboBox.SelectedItem as ConnectionViewModel;
            string prevSource = previouslySelected?.SourceName;
            string prevSink = previouslySelected?.SinkName;

            var connections = _canvas.Children
                .OfType<Connection>()
                .Select(c => new ConnectionViewModel(c))
                .ToList();

            LinkComboBox.ItemsSource = connections;

            // ⬇⬇⬇ 恢复选中项
            if (!string.IsNullOrEmpty(prevSource) && !string.IsNullOrEmpty(prevSink))
            {
                var found = connections.FirstOrDefault(c =>
                    c.SourceName == prevSource && c.SinkName == prevSink);

                if (found != null)
                {
                    LinkComboBox.SelectedItem = found;
                }
                else if (connections.Count > 0)
                {
                    LinkComboBox.SelectedIndex = 0;
                }
            }
            else if (connections.Count > 0)
            {
                LinkComboBox.SelectedIndex = 0;
            }
        }

        private void LinkComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            PropertyStackPanel.Children.Clear();

            if (LinkComboBox.SelectedItem is ConnectionViewModel vm)
            {
                var conn = vm.Connection;

                // 先添加 Type 下拉菜单
                PropertyStackPanel.Children.Add(CreateTypeComboBox(conn));

                // 再添加其他属性行
                PropertyStackPanel.Children.Add(CreateBindingRow("Capacity", conn, "Capacity"));
                PropertyStackPanel.Children.Add(CreateBindingRow("Delay", conn, "Delay"));

                if (conn is Connection wiredConn)
                {
                    PropertyStackPanel.Children.Add(CreateBindingRow("Demand", wiredConn, "Demand"));
                }
            }
        }

        private UIElement CreateBindingRow(string label, object source, string bindingPath)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };

            sp.Children.Add(new TextBlock
            {
                Text = label + ":",
                Width = 150,
                VerticalAlignment = VerticalAlignment.Center
            });

            var tb = new TextBox
            {
                Width = 80,
                VerticalAlignment = VerticalAlignment.Center
            };

            var binding = new Binding(bindingPath)
            {
                Source = source,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
            };
            tb.SetBinding(TextBox.TextProperty, binding);

            sp.Children.Add(tb);
            return sp;
        }

        private UIElement CreateTypeComboBox(Connection conn)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };

            sp.Children.Add(new TextBlock
            {
                Text = "Type:",
                Width = 150,
                VerticalAlignment = VerticalAlignment.Center
            });

            var cb = new ComboBox
            {
                Width = 80,
                ItemsSource = new string[] { "type1", "type2" },
                VerticalAlignment = VerticalAlignment.Center
            };

            var binding = new Binding("Type")
            {
                Source = conn,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
            };

            cb.SetBinding(ComboBox.SelectedItemProperty, binding);
            sp.Children.Add(cb);
            return sp;
        }

        public void RefreshLinks()
        {
            LoadLinks();
        }
    }

    public class ConnectionViewModel
    {
        public Connection Connection { get; }

        public string SourceName { get; }
        public string SinkName { get; }

        public string DisplayText => $"[{SourceName} - {SinkName}]";

        public ConnectionViewModel(Connection conn)
        {
            Connection = conn;

            // 提取起点与终点组件的名称（DisplayName）
            SourceName = conn.Source?.ParentDesignerItem?.DisplayName ?? "(Unknown)";
            SinkName = conn.Sink?.ParentDesignerItem?.DisplayName ?? "(Unknown)";
        }
    }

}
