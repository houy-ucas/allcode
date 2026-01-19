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
using VariableEditor.ViewModels;

namespace VariableEditor.Views
{
    /// <summary>
    /// 函数向导窗口类（第一步）
    /// 引导用户选择函数名称和输入函数解析表达式
    /// </summary>
    public partial class FunctionWizardWindow : Window
    {
        /// <summary>
        /// 构造函数
        /// 初始化函数向导窗口组件
        /// </summary>
        public FunctionWizardWindow( )
        {
            InitializeComponent();
        }
    }
}
