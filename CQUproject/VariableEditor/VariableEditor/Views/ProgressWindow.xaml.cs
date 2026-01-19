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

namespace VariableEditor.Views
{
    /// <summary>
    /// 进度窗口类
    /// 显示长时间操作的进度指示（如加载变量、写入变量等）
    /// </summary>
    public partial class ProgressWindow : Window
    {
        /// <summary>
        /// 构造函数
        /// 初始化进度窗口组件
        /// </summary>
        public ProgressWindow()
        {
            InitializeComponent();
        }
    }
}
