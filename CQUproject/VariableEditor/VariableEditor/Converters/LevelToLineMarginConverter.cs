using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;

namespace VariableEditor.Converters
{
    /// <summary>
    /// 层级转换为引导线边距
    /// </summary>
   public class LevelToLineMarginConverter : IValueConverter
    {
        /// <summary>
        /// 转换方法
        /// </summary>
        /// <param name="value">层级值</param>
        /// <param name="targetType">目标类型</param>
        /// <param name="parameter">参数</param>
        /// <param name="culture">区域信息</param>
        /// <returns>边距 Thickness</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {

            int level = (int)value;
            return level == 0 ? new Thickness(20, 0, 0, 0) : new Thickness(19, 0, 0, 0);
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
