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
using VariableEditor.ViewModels;

namespace VariableEditor
{
    /// <summary>
    /// 主窗口类
    /// 应用程序的主界面，显示Solid Edge总装的部件树和变量列表
    /// DataContext绑定MainViewModel
    /// </summary>
    public partial class MainWindow : Window
    {
        /// <summary>
        /// 构造函数
        /// 初始化窗口组件
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
        }
    }
}
