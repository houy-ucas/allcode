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
    /// 参数编辑窗口类
    /// 显示选定装配体的参数列表（DataGrid绑定）
    /// 允许用户修改变量值并发送HTTP请求到ParametricGenerationServer
    /// 使用MVVM模式，通过DataContext绑定ParameterViewModel
    /// </summary>
    public partial class ParameterWindow : Window
    {
        /// <summary>
        /// 构造函数：初始化界面组件
        /// 由MainViewModel通过依赖注入创建，DataContext和Owner在外部设置
        /// </summary>
        public ParameterWindow()
        {
            InitializeComponent();
        }
    }
}
