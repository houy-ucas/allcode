using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace VariableEditor.Converters
{
    /// <summary>
    /// 名称后缀转换为图标路径
    /// </summary>
    class ExtensionToImagePathConverter : IValueConverter
    { 
        /// <summary>
        /// 转换方法
        /// </summary>
        /// <param name="value">值</param>
        /// <param name="targetType">目标类型</param>
        /// <param name="parameter">参数</param>
        /// <param name="culture">区域信息</param>
        /// <returns>图片源路径</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string extension = value.ToString();
            return GetImageSource(extension);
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

        /// <summary>
        /// 获取图标
        /// </summary>
        /// <param name="extension">文件后缀</param>
        /// <returns></returns>
        private string GetImageSource(string extension)
        {
            string imageSource = "";
            switch (extension.ToLower())
            {
                case ".par":
                    imageSource = @"..\Res\109.ico";
                    break;
                case ".asm":
                    imageSource = @"..\Res\104.ico";
                    break;
                case ".psm":
                    imageSource = @"..\Res\103.ico";
                    break;

            }
            return imageSource;
        }
    }

  
}
