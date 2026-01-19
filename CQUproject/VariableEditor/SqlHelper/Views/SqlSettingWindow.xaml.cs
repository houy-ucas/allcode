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

namespace SqlHelper.Views
{
    /// <summary>
    /// 数据库配置窗口
    /// 为用户提供MySQL数据库连接参数设置界面
    /// 包含服务器地址、端口、数据库名、用户名、密码输入和测试连接功能
    /// </summary>
    public partial class SqlSettingWindow : Window
    {
        /// <summary>
        /// 构造函数：初始化数据库配置窗口
        /// 加载XAML界面组件
        /// </summary>
        public SqlSettingWindow()
        {
            //初始化窗口组件（从XAML加载UI定义）
            InitializeComponent();
        }
    }
}
