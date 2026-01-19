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
using VariableEditor.Models;
using VariableEditor.Services;
using VariableEditor.ViewModels;

namespace VariableEditor.Views
{
    /// <summary>
    /// 函数向导窗口类（第二步）
    /// 引导用户为解析出的函数参数配置变量值，支持消息通信关闭窗口
    /// </summary>
    public partial class FunctionWizardSecondStepWindow : Window
    {
        /// <summary>
        /// 构造函数
        /// 初始化窗口并注册关闭窗口消息监听
        /// </summary>
        /// <param name="_registerMessageService">消息注册服务，用于监听CloseWindowMessage</param>
        public FunctionWizardSecondStepWindow(IRegisterMessageService _registerMessageService)
        {
            InitializeComponent();
            //注册关闭窗口消息，当收到消息时自动关闭窗口
            _registerMessageService.ResigterCloseWindowMessage(this);
        }
    }
}
