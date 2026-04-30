using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Xml;
using static DiagramDesigner.ToolboxItem;

namespace DiagramDesigner
{

    public partial class DesignerCanvas : Canvas
    {
        private Dictionary<string, int> componentCounters = new Dictionary<string, int>();
        private Point? rubberbandSelectionStartPoint = null;

        private SelectionService selectionService;
        internal SelectionService SelectionService
        {
            get
            {
                if (selectionService == null)
                    selectionService = new SelectionService(this);

                return selectionService;
            }
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Source == this)
            {
                // in case that this click is the start of a 
                // drag operation we cache the start point
                this.rubberbandSelectionStartPoint = new Point?(e.GetPosition(this));

                // if you click directly on the canvas all 
                // selected items are 'de-selected'
                SelectionService.ClearSelection();
                Focus();
                e.Handled = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            // if mouse button is not pressed we have no drag operation, ...
            if (e.LeftButton != MouseButtonState.Pressed)
                this.rubberbandSelectionStartPoint = null;

            // ... but if mouse button is pressed and start
            // point value is set we do have one
            if (this.rubberbandSelectionStartPoint.HasValue)
            {
                // create rubberband adorner
                AdornerLayer adornerLayer = AdornerLayer.GetAdornerLayer(this);
                if (adornerLayer != null)
                {
                    RubberbandAdorner adorner = new RubberbandAdorner(this, rubberbandSelectionStartPoint);
                    if (adorner != null)
                    {
                        adornerLayer.Add(adorner);
                    }
                }
            }
            e.Handled = true;
        }



        public double[,] GenerateSymmetricConnectionMatrix(out List<string> labels)
        {
            // 获取所有组件（router 在前，node 在后）
            var allItems = this.Children.OfType<DesignerItem>()
                .Where(di => di.ComponentType == ComponentType.Router || di.ComponentType == ComponentType.Node)
                .OrderBy(di => di.ComponentType == ComponentType.Router ? 0 : 1)
                .ThenBy(di => di.DisplayName)
                .ToList();

            int count = allItems.Count;
            double[,] matrix = new double[count, count];

            // 初始化矩阵
            for (int i = 0; i < count; i++)
                for (int j = 0; j < count; j++)
                    matrix[i, j] = 0;

            // 建立编号映射：DisplayName => index
            labels = new List<string>();
            var indexMap = new Dictionary<string, int>();
            for (int i = 0; i < count; i++)
            {
                string name = allItems[i].DisplayName;
                indexMap[name] = i;
                labels.Add(name);
            }

            // 遍历所有连接，只保留 type1，并排除 node-node
            foreach (var conn in this.Children.OfType<Connection>())
            {
                if (conn.Type != "type1")
                    continue;

                var source = conn.SourceDesignerItem;
                var sink = conn.SinkDesignerItem;

                if (source == null || sink == null)
                    continue;

                // 排除 node-node 的 type1 连接
                if (source.ComponentType == ComponentType.Node && sink.ComponentType == ComponentType.Node)
                    continue;

                string name1 = source.DisplayName;
                string name2 = sink.DisplayName;

                if (indexMap.TryGetValue(name1, out int i) && indexMap.TryGetValue(name2, out int j))
                {
                    double delay = conn.Delay > 0 ? conn.Delay : 1; // 默认延迟
                    matrix[i, j] = delay;
                    matrix[j, i] = delay; // 对称
                }
            }

            return matrix;
        }

        public Dictionary<string, double> GetRouterServiceRates()
        {
            // 只取 router 节点，按 DisplayName 排序
            var routers = this.Children.OfType<DesignerItem>()
                .Where(di => di.ComponentType == ComponentType.Router)
                .OrderBy(di => di.DisplayName);

            var serviceRates = new Dictionary<string, double>();
            foreach (var router in routers)
            {
                double rate = 0;
                if (router.ServiceRate != null)
                {
                    try
                    {
                        rate = (double)router.ServiceRate;
                    }
                    catch (InvalidCastException)
                    {
                        rate = 0;
                    }
                }
                else
                {
                    rate = 0;
                }

                serviceRates[router.DisplayName] = rate;
            }

            return serviceRates; // 长度 = router 个数
        }



        protected override void OnDrop(DragEventArgs e)
        {

            base.OnDrop(e);

            DragObject dragObject = e.Data.GetData(typeof(DragObject)) as DragObject;
            if (dragObject != null && !string.IsNullOrEmpty(dragObject.Xaml))
            {
                DesignerItem newItem = null;
                object content = XamlReader.Load(XmlReader.Create(new StringReader(dragObject.Xaml)));

                if (content != null)
                {
                    newItem = new DesignerItem();
                    newItem.Content = content;

                    // 获取 Tag
                    string tag = null;
                    if (content is FrameworkElement element)
                        tag = element.Tag?.ToString()?.ToLower();

                    // 先给默认类型
                    ComponentType type = ComponentType.Node;

                    if (tag == "node")
                    {
                        type = ComponentType.Node;
                        newItem.ComponentType = ComponentType.Node;
                    }
                    else if (tag == "router")
                    {
                        type = ComponentType.Router;
                        newItem.ComponentType = ComponentType.Router;
                    }
                    else if (tag == "result")
                    {
                        type = ComponentType.Result;
                        newItem.ComponentType = ComponentType.Result;
                    }
                    else
                    {
                        newItem.ComponentType = ComponentType.Node;
                    }

                    string typeName = type.ToString();

                    // 生成序号
                    int count = 1;
                    if (componentCounters.ContainsKey(typeName))
                    {
                        count = componentCounters[typeName] + 1;
                        componentCounters[typeName] = count;
                    }
                    else
                    {
                        componentCounters[typeName] = 1;
                        count = 1;
                    }

                    string displayName = $"{typeName}_{count}";

                    // 保存到 DesignerItem
                    newItem.DisplayName = displayName;

                    // 更新左侧模板里的 TextBlock
                    if (content is StackPanel sp)
                    {
                        var textBlock = sp.Children.OfType<TextBlock>().FirstOrDefault();
                        if (textBlock != null)
                        {
                            textBlock.Text = displayName;
                        }
                    }

                    // 设置位置
                    Point position = e.GetPosition(this);

                    if (dragObject.DesiredSize.HasValue)
                    {
                        Size desiredSize = dragObject.DesiredSize.Value;
                        newItem.Width = desiredSize.Width;
                        newItem.Height = desiredSize.Height;

                        DesignerCanvas.SetLeft(newItem, Math.Max(0, position.X - newItem.Width / 2));
                        DesignerCanvas.SetTop(newItem, Math.Max(0, position.Y - newItem.Height / 2));
                    }
                    else
                    {
                        DesignerCanvas.SetLeft(newItem, Math.Max(0, position.X));
                        DesignerCanvas.SetTop(newItem, Math.Max(0, position.Y));
                    }

                    Canvas.SetZIndex(newItem, this.Children.Count);
                    this.Children.Add(newItem);
                    SetConnectorDecoratorTemplate(newItem);

                    this.SelectionService.SelectItem(newItem);
                    newItem.Focus();
                }

                if (newItem != null)
                    newItem.MouseDoubleClick += DesignerItem_MouseDoubleClick;

                e.Handled = true;
                var win = Window.GetWindow(this) as Window1;
                if (win != null && win.PropertyContent.Content is ApplicationPanel ap)
                {
                    ap.LoadComponents();
                }

            }
        }
        public int[,] GenerateRoutingMatrix(double[,] adjacencyMatrix)
        {
            int n = adjacencyMatrix.GetLength(0);
            int[,] R = new int[n, n];

            for (int i = 0; i < n; i++)
            {
                var nextHops = ComputeNextHops(adjacencyMatrix, i + 1);

                for (int j = 0; j < n; j++)
                {
                    if (i == j)
                    {
                        R[i, j] = -1;
                    }
                    else if (nextHops.ContainsKey(j + 1))
                    {
                        R[i, j] = nextHops[j + 1];
                    }
                    else
                    {
                        R[i, j] = -1;
                    }
                }
            }

            return R;
        }


        public Dictionary<int, int> ComputeNextHops(double[,] adjacencyMatrix, int src)
        {
            int n = adjacencyMatrix.GetLength(0);
            double[] dist = new double[n];
            int[] prev = new int[n];
            bool[] visited = new bool[n];

            const int INF = int.MaxValue;

            for (int i = 0; i < n; i++)
            {
                dist[i] = INF;
                prev[i] = -1;
                visited[i] = false;
            }

            int srcIndex = src - 1;
            dist[srcIndex] = 0;

            for (int count = 0; count < n - 1; count++)
            {
                int u = -1;
                double minDist = INF;

                // 找尚未访问且距离最小的节点
                for (int v = 0; v < n; v++)
                {
                    if (!visited[v] && dist[v] <= minDist)
                    {
                        minDist = dist[v];
                        u = v;
                    }
                }

                if (u == -1)
                    break;

                visited[u] = true;

                for (int v = 0; v < n; v++)
                {
                    if (!visited[v] &&
                        adjacencyMatrix[u, v] > 0 &&
                        dist[u] != INF &&
                        dist[u] + adjacencyMatrix[u, v] < dist[v])
                    {
                        dist[v] = dist[u] + adjacencyMatrix[u, v];
                        prev[v] = u;
                    }
                }
            }

            var nextHops = new Dictionary<int, int>();

            for (int dest = 0; dest < n; dest++)
            {
                if (dest == srcIndex) continue;

                if (dist[dest] == INF)
                {
                    // 不可达
                    continue;
                }

                int next = dest;

                while (prev[next] != srcIndex && prev[next] != -1)
                {
                    next = prev[next];
                }

                if (prev[next] == -1)
                {
                    continue;
                }

                nextHops[dest + 1] = next + 1;  // 全部转成 1-based
            }

            return nextHops;
        }



        public static class ComponentIDGenerator
        {
            private static int currentId = 0;

            public static int GetNextId()
            {
                return ++currentId;
            }
        }

        protected override Size MeasureOverride(Size constraint)
        {
            Size size = new Size();

            foreach (UIElement element in this.InternalChildren)
            {
                double left = Canvas.GetLeft(element);
                double top = Canvas.GetTop(element);
                left = double.IsNaN(left) ? 0 : left;
                top = double.IsNaN(top) ? 0 : top;

                //measure desired size for each child
                element.Measure(constraint);

                Size desiredSize = element.DesiredSize;
                if (!double.IsNaN(desiredSize.Width) && !double.IsNaN(desiredSize.Height))
                {
                    size.Width = Math.Max(size.Width, left + desiredSize.Width);
                    size.Height = Math.Max(size.Height, top + desiredSize.Height);
                }
            }
            // add margin 
            size.Width += 10;
            size.Height += 10;
            return size;
        }

        private void DesignerItem_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is DesignerItem item)
            {
                var dialog = new PropertyEditorWindow(item);
                dialog.Owner = Window.GetWindow(this);
                dialog.ShowDialog();
            }
        }


        private void SetConnectorDecoratorTemplate(DesignerItem item)
        {
            if (item.ApplyTemplate() && item.Content is UIElement)
            {
                ControlTemplate template = DesignerItem.GetConnectorDecoratorTemplate(item.Content as UIElement);
                Control decorator = item.Template.FindName("PART_ConnectorDecorator", item) as Control;
                if (decorator != null && template != null)
                    decorator.Template = template;
            }
        }
    }
}
