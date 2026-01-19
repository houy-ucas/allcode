using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace VariableEditor.Converters
{
    /// <summary>
    /// 层级转换为边距
    /// </summary>
    class LevelToMarginConverter
    {
        /// <summary>
        /// 缩进大小常量
        /// </summary>
        private const double c_IndentSize = 15.0;

        /// <summary>
        /// 转换方法
        /// </summary>
        /// <param name="o">层级值</param>
        /// <param name="type">目标类型</param>
        /// <param name="parameter">参数</param>
        /// <param name="culture">区域信息</param>
        /// <returns>边距 Thickness</returns>
        public object Convert(object o, Type type, object parameter,
                             CultureInfo culture)
        {
            return new Thickness((int)o * c_IndentSize, 0, 0, 0);
        }

        /// <summary>
        /// 逆向转换（不支持）
        /// </summary>
        /// <param name="o">值</param>
        /// <param name="type">目标类型</param>
        /// <param name="parameter">参数</param>
        /// <param name="culture">区域信息</param>
        /// <returns>对象</returns>
        public object ConvertBack(object o, Type type, object parameter,
                                  CultureInfo culture)
        {
            throw new NotSupportedException();
        }

      
    }
}
