using ConfigSetting.ViewModels;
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

namespace ConfigSetting
{
    /// <summary>
    /// MainWindow.xaml的交互逻辑
    /// 配置工具的主窗口，用于显示和编辑模型生成系统的配置路径
    /// </summary>
    public partial class MainWindow : Window
    {
        /// <summary>
        /// 构造函数
        /// 初始化窗口组件并绑定视图模型
        /// </summary>
        public MainWindow()
        {
            //初始化XAML组件
            InitializeComponent();
            //设置数据上下文为主视图模型，实现数据绑定
            this.DataContext = new MainViewModel();
        }
    }
}
