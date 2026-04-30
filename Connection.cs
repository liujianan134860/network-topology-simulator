using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace DiagramDesigner
{
    public class Connection : Control, ISelectable, INotifyPropertyChanged
    {
        private string type = "type1"; // 默认值

        public string Type
        {
            get => type;
            set
            {
                if (type != value)
                {
                    type = value;
                    OnPropertyChanged(nameof(Type));
                }
            }
        }
        private double arrivalRate = 0;
        private string arrivalRateText = "0";
        public string ArrivalRateText
        {
            get => arrivalRateText;
            set
            {
                arrivalRateText = value;
                if (double.TryParse(value,
                                    System.Globalization.NumberStyles.Float,
                                    System.Globalization.CultureInfo.InvariantCulture,
                                    out double result))
                {
                    arrivalRate = result;
                }
                else
                {
                    arrivalRate = 0;
                }
                OnPropertyChanged(nameof(ArrivalRateText));
                OnPropertyChanged(nameof(ArrivalRate));
            }
        }

        public double ArrivalRate
        {
            get => arrivalRate;
            set
            {
                if (arrivalRate != value)
                {
                    arrivalRate = value;
                    arrivalRateText = arrivalRate.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    OnPropertyChanged(nameof(ArrivalRate));
                    OnPropertyChanged(nameof(ArrivalRateText));
                }
            }
        }

        private double demand = 1;
        public double Demand
        {
            get => demand;
            set
            {
                if (demand != value)
                {
                    demand = value;
                    OnPropertyChanged(nameof(Demand));
                }
            }
        }

        private double capacity;
        public double Capacity
        {
            get => capacity;
            set
            {
                if (capacity != value)
                {
                    capacity = value;
                    OnPropertyChanged(nameof(Capacity));
                }
            }
        }
        private int totalPackets = 0;
        public int TotalPackets
        {
            get => totalPackets;
            set
            {
                if (totalPackets != value)
                {
                    totalPackets = value;
                    OnPropertyChanged(nameof(TotalPackets));
                }
            }
        }

        // 内部存储
        private double delay = 1;

        // 用于 TextBox 绑定的字符串属性
        private string delayText = "1";
        public string DelayText
        {
            get => delayText;
            set
            {
                delayText = value;

                // 尝试解析为 double
                if (double.TryParse(value,
                                    System.Globalization.NumberStyles.Float,
                                    System.Globalization.CultureInfo.InvariantCulture,
                                    out double result))
                {
                    delay = result;
                }
                else
                {
                    delay = 0; // 或者保持原值
                }

                OnPropertyChanged(nameof(DelayText));
                OnPropertyChanged(nameof(Delay));
            }
        }

        // 用于逻辑计算的属性
        public double Delay
        {
            get => delay;
            set
            {
                if (delay != value)
                {
                    delay = value;
                    delayText = delay.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    OnPropertyChanged(nameof(Delay));
                    OnPropertyChanged(nameof(DelayText));
                }
            }
        }
        public static readonly DependencyProperty StrokeBrushProperty =
            DependencyProperty.Register(
                nameof(StrokeBrush),
                typeof(Brush),
                typeof(Connection),
                new PropertyMetadata(Brushes.DimGray));

        public Brush StrokeBrush
        {
            get => (Brush)GetValue(StrokeBrushProperty);
            set => SetValue(StrokeBrushProperty, value);
        }

        // 线条粗细
        public static readonly DependencyProperty LineThicknessProperty =
            DependencyProperty.Register(
                nameof(LineThickness),
                typeof(double),
                typeof(Connection),
                new PropertyMetadata(2.0));

        public double LineThickness
        {
            get => (double)GetValue(LineThicknessProperty);
            set => SetValue(LineThicknessProperty, value);
        }

        // 是否显示箭头（终点箭头）
        public static readonly DependencyProperty HasArrowProperty =
            DependencyProperty.Register(
                nameof(HasArrow),
                typeof(bool),
                typeof(Connection),
                new PropertyMetadata(false));

        public bool HasArrow
        {
            get => (bool)GetValue(HasArrowProperty);
            set => SetValue(HasArrowProperty, value);
        }


        private Adorner connectionAdorner;

        #region Properties

        public Guid ID { get; set; }

        // source connector
        private Connector source;
        public Connector Source
        {

            get
            {
                return source;
            }
            set
            {
                if (source != value)
                {
                    if (source != null)
                    {
                        source.PropertyChanged -= new PropertyChangedEventHandler(OnConnectorPositionChanged);
                        source.Connections.Remove(this);
                    }

                    source = value;

                    if (source != null)
                    {
                        source.Connections.Add(this);
                        source.PropertyChanged += new PropertyChangedEventHandler(OnConnectorPositionChanged);
                    }

                    UpdatePathGeometry();
                }
            }
        }

        // 新增只读属性
        public bool IsSourceConnection(Connector connector) => Source == connector;
        public bool IsSinkConnection(Connector connector) => Sink == connector;
        // 增强导航属性
        public DesignerItem SourceDesignerItem => Source?.ParentDesignerItem;
        public DesignerItem SinkDesignerItem => Sink?.ParentDesignerItem;

        // 双向连接检测
        private Connection _reverseConnection;
        public Connection ReverseConnection
        {
            get => _reverseConnection;
            set
            {
                if (_reverseConnection != value)
                {
                    _reverseConnection = value;
                    if (value != null && value.ReverseConnection != this)
                    {
                        value.ReverseConnection = this;
                    }
                }
            }
        }

        // 修改Sink属性设置器
        private Connector sink;
        public Connector Sink
        {
            get => sink;
            set
            {
                if (sink == value) return;

                var oldSink = sink;
                if (oldSink != null)
                {
                    oldSink.PropertyChanged -= OnConnectorPositionChanged;
                    oldSink.Connections.Remove(this);
                }

                sink = value;

                if (sink != null)
                {
                    sink.Connections.Add(this);
                    sink.PropertyChanged += OnConnectorPositionChanged;

                    // 自动建立双向关系
                    foreach (var conn in sink.Connections)
                    {
                        if (conn.Sink == this.Source && conn != this)
                        {
                            this.ReverseConnection = conn;
                            conn.ReverseConnection = this;
                        }
                    }
                }

                UpdatePathGeometry();
                OnPropertyChanged(nameof(Sink));
            }
        }

        protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
        {
            double tolerance = 8; // 8 像素点击容差，可调整
            Point pt = hitTestParameters.HitPoint;

            if (this.PathGeometry != null)
            {
                if (this.PathGeometry.StrokeContains(new Pen(Brushes.Black, tolerance), pt))
                {
                    return new PointHitTestResult(this, pt);
                }
            }
            return null;
        }


        // connection path geometry
        private PathGeometry pathGeometry;
        public PathGeometry PathGeometry
        {
            get { return pathGeometry; }
            set
            {
                if (pathGeometry != value)
                {
                    pathGeometry = value;
                    OnPropertyChanged("PathGeometry");
                }
            }
        }


        // between source connector position and the beginning 
        // of the path geometry we leave some space for visual reasons; 
        // so the anchor position source really marks the beginning 
        // of the path geometry on the source side
        private Point anchorPositionSource;
        public Point AnchorPositionSource
        {
            get { return anchorPositionSource; }
            set
            {
                if (anchorPositionSource != value)
                {
                    anchorPositionSource = value;
                    OnPropertyChanged("AnchorPositionSource");
                }
            }
        }

        // slope of the path at the anchor position
        // needed for the rotation angle of the arrow
        private double anchorAngleSource = 0;
        public double AnchorAngleSource
        {
            get { return anchorAngleSource; }
            set
            {
                if (anchorAngleSource != value)
                {
                    anchorAngleSource = value;
                    OnPropertyChanged("AnchorAngleSource");
                }
            }
        }

        // analogue to source side
        private Point anchorPositionSink;
        public Point AnchorPositionSink
        {
            get { return anchorPositionSink; }
            set
            {
                if (anchorPositionSink != value)
                {
                    anchorPositionSink = value;
                    OnPropertyChanged("AnchorPositionSink");
                }
            }
        }
        // analogue to source side
        private double anchorAngleSink = 0;
        public double AnchorAngleSink
        {
            get { return anchorAngleSink; }
            set
            {
                if (anchorAngleSink != value)
                {
                    anchorAngleSink = value;
                    OnPropertyChanged("AnchorAngleSink");
                }
            }
        }

        private ArrowSymbol sourceArrowSymbol = ArrowSymbol.None;
        public ArrowSymbol SourceArrowSymbol
        {
            get { return sourceArrowSymbol; }
            set
            {
                if (sourceArrowSymbol != value)
                {
                    sourceArrowSymbol = value;
                    OnPropertyChanged("SourceArrowSymbol");
                }
            }
        }

        public ArrowSymbol sinkArrowSymbol = ArrowSymbol.Arrow;
        public ArrowSymbol SinkArrowSymbol
        {
            get { return sinkArrowSymbol; }
            set
            {
                if (sinkArrowSymbol != value)
                {
                    sinkArrowSymbol = value;
                    OnPropertyChanged("SinkArrowSymbol");
                }
            }
        }

        // specifies a point at half path length
        private Point labelPosition;
        public Point LabelPosition
        {
            get { return labelPosition; }
            set
            {
                if (labelPosition != value)
                {
                    labelPosition = value;
                    OnPropertyChanged("LabelPosition");
                }
            }
        }

        // pattern of dashes and gaps that is used to outline the connection path
        private DoubleCollection strokeDashArray;
        public DoubleCollection StrokeDashArray
        {
            get
            {
                return strokeDashArray;
            }
            set
            {
                if (strokeDashArray != value)
                {
                    strokeDashArray = value;
                    OnPropertyChanged("StrokeDashArray");
                }
            }
        }
        // if connected, the ConnectionAdorner becomes visible
        public static readonly DependencyProperty IsSelectedProperty =
    DependencyProperty.Register(
        nameof(IsSelected),                // 属性名
        typeof(bool),                     // 属性类型
        typeof(Connection),               // 所属类
        new PropertyMetadata(false, OnIsSelectedChanged)); // 默认值和回调

        public bool IsSelected
        {
            get => (bool)GetValue(IsSelectedProperty);
            set => SetValue(IsSelectedProperty, value);
        }

        // 当 IsSelected 变化时调用
        private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var connection = (Connection)d;
            bool isSelected = (bool)e.NewValue;

            if (isSelected)
                connection.ShowAdorner();
            else
                connection.HideAdorner();
        }


        #endregion

        public Connection(Connector source, Connector sink)
        {
            this.Capacity = 1;
            this.Delay = 1;
            this.ID = Guid.NewGuid();
            this.Source = source;
            this.Sink = sink;
            this.IsHitTestVisible = true;
            base.Unloaded += new RoutedEventHandler(Connection_Unloaded);

        }

        protected override void OnMouseDoubleClick(MouseButtonEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            var designer = VisualTreeHelper.GetParent(this) as DesignerCanvas;
            if (designer != null && DesignerCanvas.OpenConnectionPropertyWindow.CanExecute(null, designer))
            {
                DesignerCanvas.OpenConnectionPropertyWindow.Execute(null, designer);
            }
            e.Handled = true;
        }




        protected override void OnMouseDown(System.Windows.Input.MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);

            // usual selection business
            DesignerCanvas designer = VisualTreeHelper.GetParent(this) as DesignerCanvas;
            if (designer != null)
            {
                if ((Keyboard.Modifiers & (ModifierKeys.Shift | ModifierKeys.Control)) != ModifierKeys.None)
                    if (this.IsSelected)
                    {
                        designer.SelectionService.RemoveFromSelection(this);
                    }
                    else
                    {
                        designer.SelectionService.AddToSelection(this);
                    }
                else if (!this.IsSelected)
                {
                    designer.SelectionService.SelectItem(this);
                }

                Focus();
            }
            e.Handled = false;
        }

        void OnConnectorPositionChanged(object sender, PropertyChangedEventArgs e)
        {
            // whenever the 'Position' property of the source or sink Connector 
            // changes we must update the connection path geometry
            if (e.PropertyName.Equals("Position"))
            {
                UpdatePathGeometry();
            }
        }

        public void UpdatePathGeometry()
        {
            if (this.SourceDesignerItem != null && this.SinkDesignerItem != null)
            {
                Point sourceCenter = GetItemCenter(this.SourceDesignerItem);
                Point sinkCenter = GetItemCenter(this.SinkDesignerItem);

                var geometry = new PathGeometry();
                var figure = new PathFigure
                {
                    StartPoint = sourceCenter
                };
                figure.Segments.Add(new LineSegment(sinkCenter, true));
                geometry.Figures.Add(figure);

                this.PathGeometry = geometry;

                this.UpdateAnchorPosition(sourceCenter, sinkCenter);
            }
        }
        private Point GetItemCenter(DesignerItem item)
        {
            double left = DesignerCanvas.GetLeft(item);
            double top = DesignerCanvas.GetTop(item);

            return new Point(
                left + item.ActualWidth / 2,   // 水平方向居中
                top + item.ActualHeight * 0.37  // 垂直方向在40%
            );
        }






        private void UpdateAnchorPosition(Point startPoint, Point endPoint)
        {
            var midPoint = new Point(
                (startPoint.X + endPoint.X) / 2,
                (startPoint.Y + endPoint.Y) / 2);

            var deltaX = endPoint.X - startPoint.X;
            var deltaY = endPoint.Y - startPoint.Y;
            double angle = Math.Atan2(deltaY, deltaX) * 180 / Math.PI;

            this.AnchorAngleSource = angle;
            this.AnchorAngleSink = angle;

            startPoint.Offset(-deltaX * 0.05, -deltaY * 0.05);
            endPoint.Offset(deltaX * 0.05, deltaY * 0.05);

            this.AnchorPositionSource = startPoint;
            this.AnchorPositionSink = endPoint;
            this.LabelPosition = midPoint;

            this.AnchorPositionSink = midPoint;
        }



        private void ShowAdorner()
        {
            // the ConnectionAdorner is created once for each Connection
            if (this.connectionAdorner == null)
            {
                DesignerCanvas designer = VisualTreeHelper.GetParent(this) as DesignerCanvas;

                AdornerLayer adornerLayer = AdornerLayer.GetAdornerLayer(this);
                if (adornerLayer != null)
                {
                    this.connectionAdorner = new ConnectionAdorner(designer, this);
                    adornerLayer.Add(this.connectionAdorner);
                }
            }
            this.connectionAdorner.Visibility = Visibility.Visible;
        }

        internal void HideAdorner()
        {
            if (this.connectionAdorner != null)
                this.connectionAdorner.Visibility = Visibility.Collapsed;
        }

        void Connection_Unloaded(object sender, RoutedEventArgs e)
        {
            // do some housekeeping when Connection is unloaded

            // remove event handler
            this.Source = null;
            this.Sink = null;

            // remove adorner
            if (this.connectionAdorner != null)
            {
                DesignerCanvas designer = VisualTreeHelper.GetParent(this) as DesignerCanvas;

                AdornerLayer adornerLayer = AdornerLayer.GetAdornerLayer(this);
                if (adornerLayer != null)
                {
                    adornerLayer.Remove(this.connectionAdorner);
                    this.connectionAdorner = null;
                }
            }
        }

        #region INotifyPropertyChanged Members

        // we could use DependencyProperties as well to inform others of property changes
        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string name)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(name));
            }
        }

        #endregion
    }

    public enum ArrowSymbol
    {
        None,
        Arrow,
        Diamond
    }
}
