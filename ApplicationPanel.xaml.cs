using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace DiagramDesigner
{
    public partial class ApplicationPanel : UserControl
    {
        private DesignerCanvas _canvas;

        public ApplicationPanel(DesignerCanvas designerCanvas)
        {
            InitializeComponent();

            _canvas = designerCanvas;

            LoadComponents();
        }

        public ApplicationPanel()
        {
        }

        public void LoadComponents()
        {
            if (_canvas == null)
                return;

            // 保存刷新前的选中项
            var previouslySelected = ComponentComboBox.SelectedItem as ComponentViewModel;
            string prevName = previouslySelected?.Name;

            var items = _canvas.Children
                       .OfType<UIElement>()
                       .Where(x => x is DesignerItem di && (di.ComponentType == ComponentType.Node || di.ComponentType == ComponentType.Router))
                       .Select(x => new ComponentViewModel((DesignerItem)x))
                       .ToList();

       

            ComponentComboBox.ItemsSource = items;

            //尝试恢复之前选中项
            if (!string.IsNullOrEmpty(prevName))
            {
                var found = items.FirstOrDefault(x => x.Name == prevName);
                if (found != null)
                {
                    ComponentComboBox.SelectedItem = found;
                }
                else if (items.Count > 0)
                {
                    ComponentComboBox.SelectedIndex = 0;
                }
            }
            else if (items.Count > 0)
            {
                ComponentComboBox.SelectedIndex = 0;
            }
        }

        private void ComponentComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            PropertyStackPanel.Children.Clear();

            if (ComponentComboBox.SelectedItem is ComponentViewModel vm)
            {
                var item = vm.DesignerItem;

                // 公共属性
                PropertyStackPanel.Children.Add(CreatePropertyRow("Name", vm.Name));

                // 节点
                if (item.ComponentType == ComponentType.Node)
                {
                    PropertyStackPanel.Children.Add(CreateBindingRow("Customer Count", item, "CustomerCountText"));
                    PropertyStackPanel.Children.Add(CreateBindingRow("Arrival Rate", item, "ArrivalRateText"));
                }
                

                else if (item.ComponentType == ComponentType.Router)
                {
                    PropertyStackPanel.Children.Add(CreateBindingRow("Service Rate", item, "ServiceRateText"));
                }
            }
        }
       

        private UIElement CreatePropertyRow(string label, string value)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
            sp.Children.Add(new TextBlock
            {
                Text = label + ":",
                Width = 150,
                VerticalAlignment = VerticalAlignment.Center
            });
            sp.Children.Add(new TextBlock
            {
                Text = value,
                VerticalAlignment = VerticalAlignment.Center
            });
            return sp;
        }

        private UIElement CreateBindingRow(string label, DesignerItem item, string bindingPath)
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
                Source = item,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
            };
            tb.SetBinding(TextBox.TextProperty, binding);

            sp.Children.Add(tb);
            return sp;
        }
    }

    public class ComponentViewModel
    {
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public DesignerItem DesignerItem { get; set; }
        public Connection Connection { get; set; }

        public ComponentViewModel(DesignerItem item)
        {
            DesignerItem = item;
            Name = item.DisplayName;
            DisplayName = $"[{item.ComponentType.ToString()}] {Name}";
        }

        
    }

}
