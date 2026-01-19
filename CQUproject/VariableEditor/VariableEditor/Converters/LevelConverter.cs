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
    /// 层级转换
    /// </summary>
    public class LevelConverter : IValueConverter
    {
        /// <summary>
        /// 固定的层级宽度
        /// </summary>
        public GridLength LevelWidth { get; set; }

        /// <summary>
        /// 转换方法
        /// </summary>
        /// <param name="value">层级数值</param>
        /// <param name="targetType">目标类型</param>
        /// <param name="parameter">参数</param>
        /// <param name="culture">区域信息</param>
        /// <returns>计算后的宽度</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return ((int)value * LevelWidth.Value);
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
