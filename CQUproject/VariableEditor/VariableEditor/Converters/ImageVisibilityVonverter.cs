using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using VariableEditor.Models;

namespace VariableEditor.Converters
{
    /// <summary>
    /// 图标显示转换
    /// </summary>
    class ImageVisibilityVonverter:IValueConverter
    {
        /// <summary>
        /// 转换方法
        /// </summary>
        /// <param name="value">值</param>
        /// <param name="targetType">目标类型</param>
        /// <param name="parameter">参数</param>
        /// <param name="culture">区域信息</param>
        /// <returns>可见性</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            
            return value is OccurrenceModel ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 逆向转换（未实现）
        /// </summary>
        /// <param name="value">值</param>
        /// <param name="targetType">目标类型</param>
        /// <param name="parameter">参数</param>
        /// <param name="culture">区域信息</param>
        /// <returns>对象</returns>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
