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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ParametricGenerator
{
    /// <summary>
    /// 主窗口类（应用程序入口界面）
    /// 显示数据库中的装配体类型和规格列表
    /// 提供数据库连接设置和模型生成功能
    /// 使用MVVM模式，通过DataContext绑定MainViewModel
    /// </summary>
    public partial class MainWindow : Window
    {
        /// <summary>
        /// 构造函数：初始化界面组件
        /// 由App.xaml.cs通过依赖注入创建，DataContext在外部设置
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
        }
    }
}
