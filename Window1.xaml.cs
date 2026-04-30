using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Windows.Controls.Ribbon;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using System;
using System.Threading;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Markup;
using System.Text;
using static System.Windows.Forms.LinkLabel;

namespace DiagramDesigner
{
    public partial class Window1 : Window, INotifyPropertyChanged
    {


        private bool _isRibbonContentVisible = true;
        public bool IsRibbonContentVisible
        {
            get { return _isRibbonContentVisible; }
            set
            {
                if (_isRibbonContentVisible != value)
                {
                    _isRibbonContentVisible = value;
                    OnPropertyChanged(nameof(IsRibbonContentVisible));
                }
            }
        }

        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                if (e.ClickCount == 2)
                {
                    // 双击最大化/还原
                    ToggleWindowState();
                }
                else
                {
                    DragMove();
                }
            }
        }
        private void ToggleWindowState()
        {
            if (this.WindowState == WindowState.Normal)
            {
                this.WindowState = WindowState.Maximized;
            }
            else
            {
                this.WindowState = WindowState.Normal;
            }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

      
        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
        private void ToggleRibbonContent_Click(object sender, RoutedEventArgs e)
        {
            IsRibbonContentVisible = !IsRibbonContentVisible;

            // 获取 Button
            var button = sender as Button;
            if (button != null)
            {
                // 尝试获取 Button 内部的 Image
                var image = button.Content as Image;
                if (image != null)
                {
                    // 根据状态设置不同图标
                    string newIcon = IsRibbonContentVisible
                        ? "Resources/Images/toggle.png"      // 显示 Ribbon 时用的图标
                        : "Resources/Images/toggle-on.png";  // 隐藏 Ribbon 时用的图标

                    image.Source = new BitmapImage(new Uri(newIcon, UriKind.Relative));
                }
            }

            // 控制 Ribbon 的可见高度
            RibbonRow.Height = IsRibbonContentVisible ? new GridLength(82.64) : new GridLength(0);
        }
        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Normal)
            {
                this.WindowState = WindowState.Maximized;
                MaxRestoreIcon.Text = "❐"; 
            }
            else
            {
                this.WindowState = WindowState.Normal;
                MaxRestoreIcon.Text = "🗖"; // 原始最大化图标
            }
        }

        private Random random = new Random();

        private GridLength _centerColumnWidth = new GridLength(0, GridUnitType.Star);
        public GridLength CenterColumnWidth
        {
            get => _centerColumnWidth;
            set
            {
                _centerColumnWidth = value;
                OnPropertyChanged();
            }
        }



        // 控制属性面板可见性的私有字段
        private bool _isPropertyVisible;
        // 属性面板可见性的公共属性，实现INotifyPropertyChanged
        public bool IsPropertyVisible
        {
            get => _isPropertyVisible;
            set
            {
                _isPropertyVisible = value;
                OnPropertyChanged(); // 触发属性变更通知
            }
        }

        // 当前选中的设计器项
        private DesignerItem _selectedItem;
        // 选中项的公共属性，实现INotifyPropertyChanged
        public DesignerItem SelectedItem
        {
            get => _selectedItem;
            set
            {
                _selectedItem = value;
                OnPropertyChanged(); // 触发属性变更通知
            }
        }
        //private void ClosePropertyPanel_Click(object sender, RoutedEventArgs e)
        //{
        //    if (this.DataContext is YourViewModel vm)
        //    {
        //        vm.IsPropertyVisible = false;
        //    }
        //}

        // 窗口构造函数
        public Window1()
        {
            InitializeComponent(); // 初始化XAML组件
            DataContext = this;     // 设置数据上下文为当前实例
            MyDesigner.AddHandler(DesignerItem.DesignItemDoubleClickEvent,
            new RoutedEventHandler(OnDesignItemDoubleClick));

            
        }






        private void NavRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            RadioButton rb = sender as RadioButton;
            if (rb == null || CenterColumn == null || CenterPanel == null)
                return;

            CenterColumn.Width = new GridLength(25, GridUnitType.Star);
            CenterPanel.Visibility = Visibility.Visible;
            PageTitle.Text = rb.Content?.ToString() ?? string.Empty;

            if (rb.Content?.ToString() == "Application")
            {
                var appPanel = new ApplicationPanel(MyDesigner);
                PropertyContent.Content = appPanel;
            }
            else if (rb.Content?.ToString() == "Links")
            {
                var linkPanel = new LinkPanel(MyDesigner);
                PropertyContent.Content = linkPanel;
            }
            else
            {
                PropertyContent.Content = null;
            }
        }



        private void CloseCenterPanel_Click(object sender, RoutedEventArgs e)
        {
            // 收起中间栏为0*
            CenterColumn.Width = new GridLength(0, GridUnitType.Star);
            CenterPanel.Visibility = Visibility.Collapsed;

            // 取消所有右侧导航按钮选中
            foreach (var child in RightNavPanel.Children)
            {
                if (child is RadioButton rb)
                    rb.IsChecked = false;
            }

          
        }


      
        private void MainScrollViewer_MouseMove(object sender, MouseEventArgs e)
        {
            Point pos = e.GetPosition(MyDesigner);
            CursorPositionText.Text = $"X: {(int)pos.X}, Y: {(int)pos.Y}";
        }
        private double _zoomFactor = 1.0;
        private void UpdateZoomLabel()
        {
            ZoomRatioText.Text = $"Zoom: {Math.Round(_zoomFactor * 100)}%";
        }

        private void Ribbon_Loaded(object sender, RoutedEventArgs e)
        {
            // 移除 ApplicationMenu
            MainRibbon.ApplicationMenu = null;
            MainRibbon.QuickAccessToolBar.Height = 0;

            // 通过反射找到并隐藏 ApplicationButton
            var ribbonType = typeof(System.Windows.Controls.Ribbon.Ribbon);
            var field = ribbonType.GetField("_applicationButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                var button = field.GetValue(MainRibbon) as FrameworkElement;
                if (button != null)
                {
                    button.Visibility = Visibility.Collapsed;
                }
            }

        }

        private void NavText_MouseEnter(object sender, MouseEventArgs e)
        {
            if (sender is TextBlock tb)
            {
                tb.TextDecorations = TextDecorations.Underline;
                tb.FontWeight = FontWeights.SemiBold;
            }
        }

        private void NavText_MouseLeave(object sender, MouseEventArgs e)
        {
            if (sender is TextBlock tb)
            {
                tb.TextDecorations = null;
                tb.FontWeight = FontWeights.Normal;
            }
        }

        private void NavText_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is TextBlock tb)
            {
                string label = tb.Text;
                MessageBox.Show($"You clicked: {label}", "Click Detected", MessageBoxButton.OK, MessageBoxImage.Information);
                // TODO: Replace with real logic later
            }
        }



        // 处理设计器项双击事件
        private void OnDesignItemDoubleClick(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is DesignerItem item) // 判断事件源是否为DesignerItem
            {
                SelectedItem = item;    // 更新选中项
            }
        }

        // 关闭属性面板的点击事件处理
        //private void ClosePropertyPanel_Click(object sender, RoutedEventArgs e)
        //{
        //    IsPropertyVisible = false; // 隐藏属性面板
        //    SelectedItem = null;      // 清除选中项
        //}

        // INotifyPropertyChanged接口实现
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        // 退出按钮点击事件处理
        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            this.Close(); // 关闭当前窗口
        }
        // 导出按钮点击事件处理
        private void btnExport_Click(object sender, RoutedEventArgs e)
        {
            SaveVisualAsImage(MyDesigner); // 将设计器内容导出为图片
        }

        // 将UI元素保存为PNG图片
        public void SaveVisualAsImage(FrameworkElement element)
        {
            Microsoft.Win32.SaveFileDialog saveDialog = new Microsoft.Win32.SaveFileDialog();
            saveDialog.Filter = "PNG 图片|*.png"; // 设置文件过滤器
            if (saveDialog.ShowDialog() == true) // 显示保存对话框
            {
                // 强制更新布局以确保渲染准确
                element.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                element.Arrange(new Rect(element.DesiredSize));

                // 创建位图渲染目标
                RenderTargetBitmap renderBitmap = new RenderTargetBitmap(
                    (int)element.ActualWidth,
                    (int)element.ActualHeight,
                    96, 96, PixelFormats.Pbgra32); // 96 DPI，32位带透明度格式
                renderBitmap.Render(element); // 渲染元素到位图

                // 配置PNG编码器并保存文件
                PngBitmapEncoder encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(renderBitmap));
                using (FileStream fs = new FileStream(saveDialog.FileName, FileMode.Create))
                {
                    encoder.Save(fs); // 写入文件流
                }
                MessageBox.Show("导出成功！"); // 提示导出完成
            }
        }

        // 功能区选项卡切换事件（预留逻辑）
        private void Ribbon_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            // 预留功能区选项卡切换时的处理逻辑
        }

        // 存储当前活动动画计数器
        private int activeAnimations = 0;
        private HashSet<Connection> globalProcessed = new HashSet<Connection>();// 全局已处理的连接集合

        // 运行动画按钮点击事件处理
        private void btnRun_Click(object sender, RoutedEventArgs e)
        {



            //ResetAnimationState(); // 重置动画状态
            //StartFullAnimation();  // 启动动画，仿真将在动画结束后自动执行
            RunSimulation();
            btnShowMatrix_Click();

        }
        private void btnShowMatrix_Click()
        {
            List<string> labels;
            double[,] adjacencyMatrix = MyDesigner.GenerateSymmetricConnectionMatrix(out labels);

            // 生成路由矩阵
            int[,] routingMatrix = MyDesigner.GenerateRoutingMatrix(adjacencyMatrix);

            StringBuilder sb = new StringBuilder();

            sb.AppendLine("===== 邻接矩阵 (Adjacency Matrix) =====");
            sb.Append("\t");
            foreach (var label in labels)
                sb.Append(label + "\t");
            sb.AppendLine();

            for (int i = 0; i < adjacencyMatrix.GetLength(0); i++)
            {
                sb.Append(labels[i] + "\t");
                for (int j = 0; j < adjacencyMatrix.GetLength(1); j++)
                {
                    sb.Append(adjacencyMatrix[i, j] + "\t");
                }
                sb.AppendLine();
            }

            sb.AppendLine();
            sb.AppendLine("===== 路由矩阵 (Routing Matrix) =====");

            sb.Append("\t");
            foreach (var label in labels)
                sb.Append(label + "\t");
            sb.AppendLine();

            for (int i = 0; i < routingMatrix.GetLength(0); i++)
            {
                sb.Append(labels[i] + "\t");
                for (int j = 0; j < routingMatrix.GetLength(1); j++)
                {
                    sb.Append((routingMatrix[i, j] >= 0
                               ? routingMatrix[i, j].ToString()
                               : "-") + "\t");
                }
                sb.AppendLine();
            }

            MessageBox.Show(sb.ToString(), "邻接矩阵与路由矩阵", MessageBoxButton.OK, MessageBoxImage.Information);
        }
      


        private void RunSimulation()
        {
            var items = MyDesigner.Children.OfType<DesignerItem>().ToList();

            var firstNode = items.FirstOrDefault(x => x.ComponentType == ComponentType.Node);
            var routers = items.Where(x => x.ComponentType == ComponentType.Router).ToList();

            if (firstNode == null)
            {
                MessageBox.Show("没有找到 node 组件！");
                return;
            }

            if (routers.Count == 0)
            {
                MessageBox.Show("没有找到 router 组件！");
                return;
            }

            // 从 Node 中获取参数
            int customerCount = firstNode.CustomerCount ?? 1_000_000;
            double arrivalRate = firstNode.ArrivalRate ?? 0.1;
            double avgPacketSize = firstNode.AveragePacketSize ?? 1.0;

            // 从所有 router 中获取服务率
            double[] serviceRates = routers
                .Select(r => r.ServiceRate ?? 1.0)
                .ToArray();

            try
            {
                double avgWaitMs = SimulationHelper.RunMultiHopSimulation(
                    customerCount,
                    arrivalRate,
                    avgPacketSize,
                    serviceRates);

                // 清理旧 result
                var oldResults = MyDesigner.Children
                    .OfType<DesignerItem>()
                    .Where(x => x.ComponentType == ComponentType.Result)
                    .ToList();

                foreach (var result in oldResults)
                    MyDesigner.Children.Remove(result);

                // 添加新 result
                AddResultItem(customerCount, arrivalRate, avgPacketSize, serviceRates, avgWaitMs);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"仿真出错: {ex.Message}");
            }
        }



        private void AddResultItem(
      int customerCount,
      double arrivalRate,
      double avgPacketSize,
      double[] serviceRates,
      double avgWaitMs)
        {
            var resultLines = new System.Text.StringBuilder();
            resultLines.AppendLine("运行结果:");
            resultLines.AppendLine($"客户数: {customerCount}");
            resultLines.AppendLine($"到达率: {arrivalRate:F4}");

            for (int i = 0; i < serviceRates.Length; i++)
                resultLines.AppendLine($"Router{i + 1} 服务率: {serviceRates[i]:F4}");

            resultLines.AppendLine($"平均时延: {avgWaitMs:F4} ms");

            string resultText = resultLines.ToString();

            string escapedText = System.Security.SecurityElement.Escape(resultText)
                .Replace("\n", "&#10;");

            string resultXaml =
            $@"<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' IsHitTestVisible='false'>
        <Border BorderBrush='#E0E0E0' BorderThickness='0,1,0,0'>
            <Border.Background>
                <LinearGradientBrush StartPoint='0,0' EndPoint='0,1'>
                    <GradientStop Offset='1.0' Color='SlateGray' />
                    <GradientStop Offset='0.0' Color='LightSlateGray' />
                </LinearGradientBrush>
            </Border.Background>
        </Border>
        <Border BorderBrush='Black' BorderThickness='0,0,0,1' />
        <Border Background='WhiteSmoke' Margin='2,2,2,2' IsHitTestVisible='False'/>
        <Border BorderBrush='White' BorderThickness='0,0,1,1' Margin='2,2,2,2'/>
        <Border BorderBrush='Black' BorderThickness='1,1,0,0' Margin='2,2,2,2'>
            <TextBox FontSize='12'
                     Margin='4'
                     Foreground='Black'
                     TextWrapping='Wrap'
                     AcceptsReturn='True'
                     BorderThickness='0'
                     Background='Transparent'
                     Text='{escapedText}'
                     IsReadOnly='True'
                     VerticalAlignment='Top'/>
        </Border>
    </Grid>";

            var dragObject = new ToolboxItem.DragObject()
            {
                Xaml = resultXaml,
                DesiredSize = new Size(220, 130)
            };

            AddDesignerItemFromDragObject(MyDesigner, dragObject, (item) =>
            {
                item.ResultText = resultText;
                item.ComponentType = ComponentType.Result;

                item.MouseDoubleClick += (s, e) =>
                {
                    MessageBox.Show(resultText, "仿真结果详细信息");
                    e.Handled = true;
                };
            });
        }



        private void AddDesignerItemFromDragObject(DesignerCanvas canvas, ToolboxItem.DragObject dragObject, Action<DesignerItem> afterAddAction = null)
        {
            if (dragObject == null || string.IsNullOrEmpty(dragObject.Xaml))
                return;

            object content = XamlReader.Parse(dragObject.Xaml);

            if (content == null)
                return;

            DesignerItem newItem = new DesignerItem();
            newItem.Content = content;

            string tag = null;
            if (content is FrameworkElement fe)
                tag = fe.Tag?.ToString()?.ToLower();

            ComponentType type = ComponentType.Node;
            if (tag == "node") type = ComponentType.Node;
            else if (tag == "router") type = ComponentType.Router;
            else if (tag == "result") type = ComponentType.Result;

            newItem.ComponentType = type;

            // 给显示名自动编号
            newItem.DisplayName = $"{type}_{DateTime.Now.Ticks % 100000}";

            if (content is StackPanel sp)
            {
                var textBlock = sp.Children.OfType<TextBlock>().FirstOrDefault();
                if (textBlock != null)
                    textBlock.Text = newItem.DisplayName;
            }

            if (dragObject.DesiredSize.HasValue)
            {
                Size sz = dragObject.DesiredSize.Value;
                newItem.Width = sz.Width;
                newItem.Height = sz.Height;
            }

            double left = 200;
            double top = 450;

            if (double.IsNaN(left) || double.IsInfinity(left)) left = 100;
            if (double.IsNaN(top) || double.IsInfinity(top)) top = 100;

            Canvas.SetLeft(newItem, left);
            Canvas.SetTop(newItem, top);

            canvas.Children.Add(newItem);

            afterAddAction?.Invoke(newItem);

            // 选中聚焦
            canvas.SelectionService.SelectItem(newItem);
            newItem.Focus();
        }


        // 重置动画状态
        private void ResetAnimationState()
        {
            activeAnimations = 0; // 重置计数器
            globalProcessed.Clear(); // 清空已处理连接
            // 移除所有动画红点
            MyDesigner.Children.OfType<Ellipse>().ToList().ForEach(e => MyDesigner.Children.Remove(e));
        }

        // 启动完整动画流程
        private void StartFullAnimation()
        {
            var startItems = FindStartNodes(); // 查找所有起始节点
            if (!startItems.Any())
            {
                MessageBox.Show("没有找到起始节点（无输入连接的节点）");
                return;
            }

            // 遍历所有起始节点的输出连接器
            foreach (var item in startItems)
            {
                var outputConnectors = GetOutputConnectors(item);
                foreach (var connector in outputConnectors)
                {
                    StartNewAnimationBranch(connector); // 启动新的动画分支
                }
            }
        }

       

        // 查找所有无输入连接的起始节点
        private List<DesignerItem> FindStartNodes()
        {
            var allItems = MyDesigner.Children.OfType<DesignerItem>().ToList();
            var startNodes = new List<DesignerItem>();

            foreach (var item in allItems)
            {
                if (!HasInputConnections(item)) // 检查是否有输入连接
                {
                    startNodes.Add(item);
                }
            }
            return startNodes;
        }

        // 检查设计器是否有输入连接
        private bool HasInputConnections(DesignerItem item)
        {
            var allConnections = MyDesigner.Children.OfType<Connection>();

            return allConnections.Any(c =>
                c.Sink.ParentDesignerItem == item &&  // 目标节点是当前项目
                c.Source.ParentDesignerItem != item   // 排除自连接
            );
        }

        // 修改后的获取输出连接器方法
        private List<Connector> GetOutputConnectors(DesignerItem item)
        {
            var connectors = GetAllConnectors(item);
            var outputConnectors = new List<Connector>();

            foreach (var connector in connectors)
            {
                // 连接器有输出连接且没有输入连接
                if (connector.Connections.Any(c => c.Source == connector) &&
                   !connector.Connections.Any(c => c.Sink == connector))
                {
                    outputConnectors.Add(connector);
                }
            }

            return outputConnectors;
        }

        // 递归获取设计器项内部的所有连接器
        private List<Connector> GetAllConnectors(DesignerItem item)
        {
            var connectors = new List<Connector>();
            var connectorDecorator = item.Template.FindName("PART_ConnectorDecorator", item) as Control;
            if (connectorDecorator != null)
            {
                GetConnectors(connectorDecorator, connectors); // 递归查找子元素
            }
            return connectors;
        }

        // 启动新的动画分支
        private void StartNewAnimationBranch(Connector startConnector)
        {
            StartAnimation(startConnector, new HashSet<Connection>());
        }



        private double GetUniformDelay(double minSeconds, double maxSeconds)
        {
            return minSeconds + (maxSeconds - minSeconds) * random.NextDouble();
        }

        private async Task StartRepeatedDots(Connection connection)
        {
            const int redDotCount = 5;

            for (int i = 0; i < redDotCount; i++)
            {
                Interlocked.Increment(ref activeAnimations);
                // 每个红点独立localProcessed
                CreateAndAnimateRedDot(connection, new HashSet<Connection>());
                if (i != 0)
                {
                    double delaySeconds = 1.5;
                    await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
                }
            }
        }


        // 启动沿连接路径的动画
        private void StartAnimation(Connector startConnector, HashSet<Connection> localProcessed)
        {
            foreach (var connection in startConnector.Connections.ToArray())
            {
                if (globalProcessed.Contains(connection)) continue;

                globalProcessed.Add(connection);

                // 每条路径起多个红点，每个红点独立生命周期
                _ = StartRepeatedDots(connection);
            }
        }


        // 创建红色圆点并沿连接路径运行动画
        private  void CreateAndAnimateRedDot(Connection connection, HashSet<Connection> localProcessed)
        {
            var redDot = new Ellipse
            {
                Width = 10,
                Height = 10,
                Fill = Brushes.Red,
                Stroke = Brushes.DarkRed,
                StrokeThickness = 1
            };

            Canvas.SetLeft(redDot, connection.AnchorPositionSource.X - 5);
            Canvas.SetTop(redDot, connection.AnchorPositionSource.Y - 5);
            MyDesigner.Children.Add(redDot);

            var pathGeometry = connection.PathGeometry.Clone();
            pathGeometry.Transform = new TranslateTransform(-5, -5);

            var storyboard = new Storyboard();
            TimeSpan duration = TimeSpan.FromSeconds(2);

            var xAnim = new DoubleAnimationUsingPath
            {
                PathGeometry = pathGeometry,
                Source = PathAnimationSource.X,
                Duration = duration
            };
            Storyboard.SetTarget(xAnim, redDot);
            Storyboard.SetTargetProperty(xAnim, new PropertyPath(Canvas.LeftProperty));

            var yAnim = new DoubleAnimationUsingPath
            {
                PathGeometry = pathGeometry,
                Source = PathAnimationSource.Y,
                Duration = duration
            };
            Storyboard.SetTarget(yAnim, redDot);
            Storyboard.SetTargetProperty(yAnim, new PropertyPath(Canvas.TopProperty));

            storyboard.Children.Add(xAnim);
            storyboard.Children.Add(yAnim);

            storyboard.Completed += (s, e) =>
            {
                MyDesigner.Children.Remove(redDot);
                Interlocked.Decrement(ref activeAnimations);

                var currentDesigner = connection.Sink.ParentDesignerItem;
                var arrivedConnector = connection.Sink;

                var nextConnectors = GetAllConnectors(currentDesigner)
                    .Where(c => c != arrivedConnector)
                    .ToList();

                foreach (var nextConnector in nextConnectors)
                {
                    var validConnections = nextConnector.Connections
                        .Where(c => !globalProcessed.Contains(c))
                        .Where(c => c.Sink.ParentDesignerItem != connection.Source.ParentDesignerItem)
                        .ToArray();

                    foreach (var nextConnection in validConnections)
                    {
                        if (!localProcessed.Contains(nextConnection))
                        {
                            localProcessed.Add(nextConnection);
                            StartAnimation(nextConnector, localProcessed); // 递归只属于当前红点
                        }
                    }
                }
            };
            storyboard.Begin();
        }



        // 递归查找父元素中的所有连接器
        private void GetConnectors(DependencyObject parent, List<Connector> connectors)
        {
            int childrenCount = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < childrenCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is Connector connector)
                    connectors.Add(connector); // 直接添加连接器
                else
                    GetConnectors(child, connectors); // 递归查找子元素
            }
        }
        private int CountAllConnectors()
        {
            List<Connector> connectors = new List<Connector>();
            GetConnectors(this.MyDesigner, connectors);  // 假设 DesignerCanvas 是你的画布
            int count = connectors.Count;
            return count/4;
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {

        }
    }
}