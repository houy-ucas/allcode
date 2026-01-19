using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Media;

namespace VariableEditor.Converters
{
    /// <summary>
    /// bool值转换为名称边框颜色
    /// </summary>
    class BoolToBorderColorConverter : IValueConverter
    {
        /// <summary>
        /// 将布尔值转换为画笔颜色
        /// </summary>
        /// <param name="value">要转换的值</param>
        /// <param name="targetType">目标类型</param>
        /// <param name="parameter">参数</param>
        /// <param name="culture">区域信息</param>
        /// <returns>颜色画笔</returns>
        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool nameValid = (bool)value;
            return nameValid ? Brushes.Transparent : Brushes.Red;
        }

        /// <summary>
        /// 逆向转换（未实现）
        /// </summary>
        /// <param name="value">要转换的值</param>
        /// <param name="targetType">目标类型</param>
        /// <param name="parameter">参数</param>
        /// <param name="culture">区域信息</param>
        /// <returns>转换回的对象</returns>
        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
