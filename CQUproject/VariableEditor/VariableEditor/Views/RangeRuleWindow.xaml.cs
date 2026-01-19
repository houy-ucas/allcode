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
using VariableEditor.ViewModels;

namespace VariableEditor.Views
{
    /// <summary>
    /// 范围限制规则窗口类
    /// 用于编辑变量的取值范围限制（连续范围或离散值），支持消息通信关闭窗口
    /// </summary>
    public partial class RangeRuleWindow : Window
    {
        /// <summary>
        /// 构造函数
        /// 初始化窗口并注册关闭窗口消息监听
        /// </summary>
        /// <param name="_registerMessageService">消息注册服务，用于监听CloseWindowMessage</param>
        public RangeRuleWindow(IRegisterMessageService _registerMessageService)
        {
            InitializeComponent();
            //注册关闭窗口消息，当收到消息时自动关闭窗口
            _registerMessageService.ResigterCloseWindowMessage(this);
        }
    }
}
