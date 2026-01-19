using CommunityToolkit.Mvvm.Messaging;
using System.Windows;

namespace VariableEditor.Services
{
    /// <summary>
    /// 消息注册接口
    /// 负责注册WPF窗口的关闭消息监听，使用WeakReferenceMessenger实现窗口间通信
    /// </summary>
   public interface IRegisterMessageService
    {
        /// <summary>
        /// 注册关闭窗口消息监听
        /// 为指定窗口注册CloseWindowMessage消息的接收处理，当收到关闭消息时自动关闭窗口
        /// </summary>
        /// <param name="closeWindow">需要注册关闭消息的窗口对象</param>
        void ResigterCloseWindowMessage(Window closeWindow);
    }
}