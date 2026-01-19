using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using VariableEditor.ViewModels;

namespace VariableEditor.Services
{
    /// <summary>
    /// 消息注册服务实现类
    /// 负责注册WPF窗口的消息监听
    /// </summary>
    class RegisterMessageService : IRegisterMessageService
    {
        //消息接口
        private readonly IMessenger _messenger;
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="messenger">消息信使</param>
        public RegisterMessageService(IMessenger messenger)
        {
            _messenger = messenger;
        }

        /// <summary>
        /// 注册关闭窗口消息
        /// </summary>
        /// <param name="closeWindow">需关闭的窗口</param>
        public void ResigterCloseWindowMessage( Window closeWindow)
        {
            try
            {
                _messenger.Register<CloseWindowMessage>(closeWindow, (recipient, message) =>
                {
                    //获取窗口的数据上下文
                    var vm = closeWindow.DataContext as WindowViewModelBase;
                    if (vm != null)
                    {
                        //验证窗口ID并关闭窗口
                        if (message.WindowId == vm.WindowId)
                            closeWindow.Close();

                    }
                });
            }
            catch
            {

            }
        }

        
    }
}
