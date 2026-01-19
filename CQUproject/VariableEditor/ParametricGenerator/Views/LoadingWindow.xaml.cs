using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ParametricGenerator.Views
{
    /// <summary>
    /// 加载提示窗口类
    /// 在HTTP请求进行中显示加载动画，阻止用户操作
    /// 通过IsEnabled=false禁用父窗口，请求完成后自动关闭
    /// 由ParameterViewModel在CreateParametricAssembly方法中控制显示/隐藏
    /// </summary>
    public partial class LoadingWindow : Window
    {
        /// <summary>
        /// 构造函数：初始化界面组件
        /// 由ParameterViewModel通过依赖注入创建，Owner在外部设置
        /// </summary>
        public LoadingWindow()
        {
            InitializeComponent();
        }
    }
}
