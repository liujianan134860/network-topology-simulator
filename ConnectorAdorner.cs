using System.Collections.Generic;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Controls;
using System;

namespace DiagramDesigner
{
    public class ConnectorAdorner : Adorner
    {
        private PathGeometry pathGeometry;
        private DesignerCanvas designerCanvas;
        private Connector sourceConnector;
        private Pen drawingPen;

        private DesignerItem hitDesignerItem;
        private DesignerItem HitDesignerItem
        {
            get { return hitDesignerItem; }
            set
            {
                if (hitDesignerItem != value)
                {
                    if (hitDesignerItem != null)
                        hitDesignerItem.IsDragConnectionOver = false;

                    hitDesignerItem = value;

                    if (hitDesignerItem != null)
                        hitDesignerItem.IsDragConnectionOver = true;
                }
            }
        }

        private Connector hitConnector;
        private Connector HitConnector
        {
            get { return hitConnector; }
            set
            {
                if (hitConnector != value)
                {
                    hitConnector = value;
                }
            }
        }

        public ConnectorAdorner(DesignerCanvas designer, Connector sourceConnector)
            : base(designer)
        {
            this.designerCanvas = designer;
            this.sourceConnector = sourceConnector;
            drawingPen = new Pen(Brushes.LightSlateGray, 1);
            drawingPen.LineJoin = PenLineJoin.Round;
            this.Cursor = Cursors.Cross;
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            if (HitConnector != null)
            {
                Connector sourceConnector = this.sourceConnector;
                Connector sinkConnector = this.HitConnector;
                Connection newConnection = new Connection(sourceConnector, sinkConnector);

                // ====== 新增：如果两个端点都是 node，自动设置成 type2 + 浅红色 + 箭头 ======
                var sourceItem = GetOwnerDesignerItem(sourceConnector);
                var sinkItem = GetOwnerDesignerItem(sinkConnector);

                if (sourceItem?.ComponentType == ComponentType.Node && sinkItem?.ComponentType == ComponentType.Node)
                {
                    newConnection.Type = "type2";
                    newConnection.StrokeBrush = Brushes.LightCoral; // 浅红色
                    newConnection.LineThickness = 2;
                    newConnection.HasArrow = true;
                }

                this.designerCanvas.Children.Add(newConnection);
                Canvas.SetZIndex(newConnection, 0);

                // 确保组件在连线上方
                foreach (var child in this.designerCanvas.Children)
                {
                    if (child is DesignerItem item)
                    {
                        Canvas.SetZIndex(item, 100);
                    }
                }

                // 刷新 LinkPanel 下拉
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    var linkPanel = FindLinkPanel();
                    linkPanel?.LoadLinks();
                }), System.Windows.Threading.DispatcherPriority.Background);
            }

            if (HitDesignerItem != null)
                this.HitDesignerItem.IsDragConnectionOver = false;

            if (this.IsMouseCaptured)
                this.ReleaseMouseCapture();

            AdornerLayer adornerLayer = AdornerLayer.GetAdornerLayer(this.designerCanvas);
            if (adornerLayer != null)
                adornerLayer.Remove(this);
        }
        private DesignerItem GetOwnerDesignerItem(Connector connector)
        {
            DependencyObject cur = connector;
            while (cur != null && !(cur is DesignerItem))
            {
                cur = VisualTreeHelper.GetParent(cur);
            }
            return cur as DesignerItem;
        }
        private LinkPanel FindLinkPanel()
        {
            DependencyObject parent = this.designerCanvas;
            while (parent != null)
            {
                if (parent is Window window)
                {
                    return FindChild<LinkPanel>(window);
                }
                parent = VisualTreeHelper.GetParent(parent);
            }
            return null;
        }

        private T FindChild<T>(DependencyObject parent) where T : DependencyObject
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                if (child is T target)
                    return target;

                var result = FindChild<T>(child);
                if (result != null)
                    return result;
            }
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                if (!this.IsMouseCaptured) this.CaptureMouse();
                HitTesting(e.GetPosition(this));
                this.pathGeometry = GetPathGeometry(e.GetPosition(this));
                this.InvalidateVisual();
            }
            else
            {
                if (this.IsMouseCaptured) this.ReleaseMouseCapture();
            }
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            dc.DrawGeometry(null, drawingPen, this.pathGeometry);

            // without a background the OnMouseMove event would not be fired
            // Alternative: implement a Canvas as a child of this adorner, like
            // the ConnectionAdorner does.
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        }

        private PathGeometry GetPathGeometry(Point position)
        {
            var geometry = new PathGeometry();

            var startPoint = GetItemCenter(sourceConnector.ParentDesignerItem);

            var figure = new PathFigure
            {
                StartPoint = startPoint
            };
            figure.Segments.Add(new LineSegment(position, true));
            geometry.Figures.Add(figure);

            return geometry;
        }
        private Point GetItemCenter(DesignerItem item)
        {
            double left = DesignerCanvas.GetLeft(item);
            double top = DesignerCanvas.GetTop(item);
            return new Point(
                left + item.ActualWidth / 2,
                top + item.ActualHeight / 2
            );
        }



        private void HitTesting(Point hitPoint)
        {
            bool hitConnectorFlag = false;

            DependencyObject hitObject = designerCanvas.InputHitTest(hitPoint) as DependencyObject;
            while (hitObject != null &&
                   hitObject != sourceConnector.ParentDesignerItem &&
                   hitObject.GetType() != typeof(DesignerCanvas))
            {
                if (hitObject is Connector)
                {
                    HitConnector = hitObject as Connector;
                    hitConnectorFlag = true;
                }

                if (hitObject is DesignerItem)
                {
                    HitDesignerItem = hitObject as DesignerItem;
                    if (!hitConnectorFlag)
                        HitConnector = null;
                    return;
                }
                hitObject = VisualTreeHelper.GetParent(hitObject);
            }

            HitConnector = null;
            HitDesignerItem = null;
        }
    }
}
