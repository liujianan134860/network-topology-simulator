using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace DiagramDesigner
{
    // Represents a selectable item in the Toolbox/>.
    public class ToolboxItem : ContentControl
    {

        // caches the start point of the drag operation

        private Point? dragStartPoint = null;

        static ToolboxItem()
        {
            // set the key to reference the style for this control
            FrameworkElement.DefaultStyleKeyProperty.OverrideMetadata(
                typeof(ToolboxItem), new FrameworkPropertyMetadata(typeof(ToolboxItem)));
        }

        protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseDown(e);
            this.dragStartPoint = new Point?(e.GetPosition(this));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {

            base.OnMouseMove(e);
            if (e.LeftButton != MouseButtonState.Pressed)
                this.dragStartPoint = null;

            if (this.dragStartPoint.HasValue)
            {
                string xamlString;

                // 判断是否是我们特殊的“Result”组件
                if (this.Content is FrameworkElement element && element.Tag.ToString() == "result")
                {
                    // 使用预定义的组件样式（可以是外部读取的XAML，也可以硬编码）
                   xamlString =
                        @"<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' IsHitTestVisible='false'>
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
                              <TextBox FontSize='11'
                                       Margin='1,1,0,0'
                                       Foreground='DimGray'
                                       TextWrapping='Wrap'
                                       AcceptsReturn='True'
                                       BorderThickness='0'
                                       Background='Transparent'
                                       Text='Simulation Result'
                                       IsReadOnly='True'
                                       Height='94'
                                       VerticalAlignment='Top'/>
                          </Border>
                        </Grid>";

                    DragObject dataObject = new DragObject();
                    dataObject.Xaml = xamlString;

                    WrapPanel panel = VisualTreeHelper.GetParent(this) as WrapPanel;
                    if (panel != null)
                    {
                        // desired size for DesignerCanvas is the stretched Toolbox item size
                        double scale = 1;
                        dataObject.DesiredSize = new Size(panel.ItemWidth * scale * 3, panel.ItemHeight * scale * 1.4);
                    }

                    DragDrop.DoDragDrop(this, dataObject, DragDropEffects.Copy);

                    e.Handled = true;
                }
                else 
                {

                    // 默认序列化逻辑
                    xamlString = XamlWriter.Save(this.Content);

                    DragObject dataObject = new DragObject();
                    dataObject.Xaml = xamlString;

                    WrapPanel panel = VisualTreeHelper.GetParent(this) as WrapPanel;
                    if (panel != null)
                    {
                        // desired size for DesignerCanvas is the stretched Toolbox item size
                        double scale = 1.3;
                        dataObject.DesiredSize = new Size(panel.ItemWidth * scale, panel.ItemHeight * scale);
                    }

                    DragDrop.DoDragDrop(this, dataObject, DragDropEffects.Copy);

                    e.Handled = true;

                    
                }
               
            }
        }
       
        // Wraps info of the dragged object into a class
        public class DragObject
        {
            // Xaml string that represents the serialized content
            public String Xaml { get; set; }

            // Defines width and height of the DesignerItem
            // when this DragObject is dropped on the DesignerCanvas
            public Size? DesiredSize { get; set; }
        }
    }
}
