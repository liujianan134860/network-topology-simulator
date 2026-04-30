using System;
using System.Globalization;
using System.Windows.Data;

namespace DiagramDesigner.Converters
{
    public class DoubleConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null)
                return "";
            if (value is double d)
                return d.ToString("G", CultureInfo.InvariantCulture);
            return "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null)
                return 0.0;

            string str = value.ToString().Trim();

            // 若空字符串，保留空 → 在ViewModel里可保留上一次值
            if (string.IsNullOrEmpty(str))
                return 0.0;

            // 支持科学计数法
            if (double.TryParse(str, NumberStyles.Float, CultureInfo.InvariantCulture, out double result))
                return result;

            // 不可解析 → 可返回 DependencyProperty.UnsetValue 表示解析失败
            return 0.0;
        }
    }
}
