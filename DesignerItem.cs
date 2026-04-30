using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DiagramDesigner.Controls;

namespace DiagramDesigner
{
    //These attributes identify the types of the named parts that are used for templating
    [TemplatePart(Name = "PART_DragThumb", Type = typeof(DragThumb))]//[]是一个特性（Attribute）语法​​，用于声明控件模板中必须包含的组成部分
    [TemplatePart(Name = "PART_ResizeDecorator", Type = typeof(Control))]//TemplatePart​​是WPF框架中定义的​​特性类,用于标记控件模板中需要包含的部件
    [TemplatePart(Name = "PART_ConnectorDecorator", Type = typeof(Control))]
    [TemplatePart(Name = "PART_ContentPresenter", Type = typeof(ContentPresenter))]
    public class DesignerItem : ContentControl, ISelectable, IGroupable, INotifyPropertyChanged
    {
        public string DisplayName { get; set; }
        public static event Action<DesignerItem> NodeClicked;
        public ComponentType ComponentType { get; set; }

        private string resultText;
        public string ResultText
        {
            get => resultText;
            set
            {
                resultText = value;
            }
        }


        public bool IsResultItem => ComponentType == ComponentType.Result;

        private string customerCountText = "";
        private int? customerCount = null;
        private string averagePacketSizeText = "";
        private double? averagePacketSize = null;

        public string AveragePacketSizeText
        {
            get => averagePacketSizeText;
            set
            {
                averagePacketSizeText = value;

                if (string.IsNullOrWhiteSpace(value))
                {
                    averagePacketSize = null;
                }
                else
                {
                    if (double.TryParse(
                            value,
                            System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture,
                            out double result))
                    {
                        averagePacketSize = result;
                    }
                    else
                    {
                        averagePacketSize = null;
                    }
                }

            }
        }

  
        public double? AveragePacketSize => averagePacketSize;

        public string CustomerCountText
        {
            get => customerCountText;
            set
            {
                customerCountText = value;
                if (string.IsNullOrWhiteSpace(value))
                {
                    customerCount = null;
                }
                else if (int.TryParse(value, out int result))
                {
                    customerCount = result;
                }
                else
                {
                    customerCount = null;
                }

           
            }
        }

        public int? CustomerCount => customerCount;

        private string arrivalRateText = "";
        private double? arrivalRate = null;
        public string ArrivalRateText
        {
            get => arrivalRateText;
            set
            {
                arrivalRateText = value;
                if (string.IsNullOrWhiteSpace(value))
                {
                    arrivalRate = null;
                }
                else if (double.TryParse(value, System.Globalization.NumberStyles.Float,
                                         System.Globalization.CultureInfo.InvariantCulture,
                                         out double result))
                {
                    arrivalRate = result;
                }
            }
        }
        public double? ArrivalRate => arrivalRate;

        private string serviceRateText = "";
        private double? serviceRate = null;
        public string ServiceRateText
        {
            get => serviceRateText;
            set
            {
                serviceRateText = value;
                if (string.IsNullOrWhiteSpace(value))
                {
                    serviceRate = null;
                }
                else if (double.TryParse(value, System.Globalization.NumberStyles.Float,
                                         System.Globalization.CultureInfo.InvariantCulture,
                                         out double result))
                {
                    serviceRate = result;
                }
            }
        }
        public double? ServiceRate => serviceRate;



        public int DeviceID { get; set; }

        public List<Connection> Connections { get; set; } = new List<Connection>();
        public DesignerCanvas DesignerCanvas
        {
            get
            {
                return VisualTreeHelper.GetParent(this) as DesignerCanvas;
            }
        }
        public bool IsConnected => Connections.Count > 0;

        #region ID
        private Guid id;
        public Guid ID
        {
            get { return id; }
        }
        #endregion

        #region ParentID
        public Guid ParentID
        {
            get { return (Guid)GetValue(ParentIDProperty); }
            set { SetValue(ParentIDProperty, value); }
        }
        public static readonly DependencyProperty ParentIDProperty = DependencyProperty.Register("ParentID", typeof(Guid), typeof(DesignerItem));
        #endregion

        #region IsGroup
        public bool IsGroup
        {
            get { return (bool)GetValue(IsGroupProperty); }
            set { SetValue(IsGroupProperty, value); }
        }
        public static readonly DependencyProperty IsGroupProperty =
            DependencyProperty.Register("IsGroup", typeof(bool), typeof(DesignerItem));
        #endregion

        #region IsSelected Property

        public bool IsSelected
        {
            get { return (bool)GetValue(IsSelectedProperty); }
            set { SetValue(IsSelectedProperty, value); }
        }
        public static readonly DependencyProperty IsSelectedProperty =
          DependencyProperty.Register("IsSelected",
                                       typeof(bool),
                                       typeof(DesignerItem),
                                       new FrameworkPropertyMetadata(false));

        #endregion

        #region DragThumbTemplate Property

        // can be used to replace the default template for the DragThumb
        public static readonly DependencyProperty DragThumbTemplateProperty =
            DependencyProperty.RegisterAttached("DragThumbTemplate", typeof(ControlTemplate), typeof(DesignerItem));

        public static ControlTemplate GetDragThumbTemplate(UIElement element)
        {
            return (ControlTemplate)element.GetValue(DragThumbTemplateProperty);
        }

        public static void SetDragThumbTemplate(UIElement element, ControlTemplate value)
        {
            element.SetValue(DragThumbTemplateProperty, value);
        }

        #endregion

        #region ConnectorDecoratorTemplate Property

        // can be used to replace the default template for the ConnectorDecorator
        public static readonly DependencyProperty ConnectorDecoratorTemplateProperty =
            DependencyProperty.RegisterAttached("ConnectorDecoratorTemplate", typeof(ControlTemplate), typeof(DesignerItem));

        public static ControlTemplate GetConnectorDecoratorTemplate(UIElement element)
        {
            return (ControlTemplate)element.GetValue(ConnectorDecoratorTemplateProperty);
        }

        public static void SetConnectorDecoratorTemplate(UIElement element, ControlTemplate value)
        {
            element.SetValue(ConnectorDecoratorTemplateProperty, value);
        }

        #endregion

        #region IsDragConnectionOver

        // while drag connection procedure is ongoing and the mouse moves over 
        // this item this value is true; if true the ConnectorDecorator is triggered
        // to be visible, see template
        public bool IsDragConnectionOver
        {
            get { return (bool)GetValue(IsDragConnectionOverProperty); }
            set { SetValue(IsDragConnectionOverProperty, value); }
        }
        public static readonly DependencyProperty IsDragConnectionOverProperty =
            DependencyProperty.Register("IsDragConnectionOver",
                                         typeof(bool),
                                         typeof(DesignerItem),
                                         new FrameworkPropertyMetadata(false));

        #endregion

        #region 获取连接器
        public IEnumerable<Connector> GetAllConnectors()
        {
            var connectors = new List<Connector>();
            var connectorDecorator = Template.FindName("PART_ConnectorDecorator", this) as Control;
            if (connectorDecorator != null)
            {
                GetConnectors(connectorDecorator, connectors);
            }
            return connectors;
        }

        private void GetConnectors(DependencyObject parent, List<Connector> connectors)
        {
            int childrenCount = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < childrenCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is Connector connector)
                    connectors.Add(connector);
                else
                    GetConnectors(child, connectors);
            }
        }
        #endregion

        static DesignerItem()
        {
            // set the key to reference the style for this control
            FrameworkElement.DefaultStyleKeyProperty.OverrideMetadata(
                typeof(DesignerItem), new FrameworkPropertyMetadata(typeof(DesignerItem)));
        }

        public DesignerItem(Guid id)
        {
            this.id = id;
            this.Loaded += new RoutedEventHandler(DesignerItem_Loaded);
        }

        public DesignerItem()
            : this(Guid.NewGuid())
        {
        }

        // 添加双击事件
        public static readonly RoutedEvent DesignItemDoubleClickEvent =
            EventManager.RegisterRoutedEvent("DesignItemDoubleClick",
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(DesignerItem));

        public event PropertyChangedEventHandler PropertyChanged;

        public event RoutedEventHandler DesignItemDoubleClick
        {
            add => AddHandler(DesignItemDoubleClickEvent, value);
            remove => RemoveHandler(DesignItemDoubleClickEvent, value);
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.ChangedButton == MouseButton.Left && e.ClickCount == 2)
            {
                RaiseEvent(new RoutedEventArgs(DesignItemDoubleClickEvent, this));
                e.Handled = true;
            }
        }

        protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseDown(e);
            DesignerCanvas designer = VisualTreeHelper.GetParent(this) as DesignerCanvas;

            // update selection
            if (e.ClickCount == 2 && e.ChangedButton == MouseButton.Left)
            {
                // 触发自定义的双击事件
                RaiseEvent(new RoutedEventArgs(DesignItemDoubleClickEvent, this));
                e.Handled = true;
            }
            else
            {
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
            }
            e.Handled = false;
        }

        void DesignerItem_Loaded(object sender, RoutedEventArgs e)
        {
            if (base.Template != null)
            {
                ContentPresenter contentPresenter =
                    this.Template.FindName("PART_ContentPresenter", this) as ContentPresenter;
                if (contentPresenter != null)
                {
                    UIElement contentVisual = VisualTreeHelper.GetChild(contentPresenter, 0) as UIElement;
                    if (contentVisual != null)
                    {
                        DragThumb thumb = this.Template.FindName("PART_DragThumb", this) as DragThumb;
                        if (thumb != null)
                        {
                            ControlTemplate template =
                                DesignerItem.GetDragThumbTemplate(contentVisual) as ControlTemplate;
                            if (template != null)
                                thumb.Template = template;
                        }
                    }
                }
            }
        }

    }
}
