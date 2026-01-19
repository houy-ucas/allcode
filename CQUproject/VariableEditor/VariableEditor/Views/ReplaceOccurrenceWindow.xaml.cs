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
using VariableEditor.Services;

namespace VariableEditor.Views
{
    /// <summary>
    /// 替换部件窗口类
    /// 用于在装配体中替换部件引用，支持消息通信关闭窗口
    /// </summary>
    public partial class ReplaceOccurrenceWindow : Window
    {
        /// <summary>
        /// 构造函数
        /// 初始化窗口并注册关闭窗口消息监听
        /// </summary>
        /// <param name="registerMessageService">消息注册服务，用于监听CloseWindowMessage</param>
        public ReplaceOccurrenceWindow(IRegisterMessageService registerMessageService)
        {
            InitializeComponent();
            //注册关闭窗口消息，当收到消息时自动关闭窗口
            registerMessageService.ResigterCloseWindowMessage(this);
        }
    }
}
