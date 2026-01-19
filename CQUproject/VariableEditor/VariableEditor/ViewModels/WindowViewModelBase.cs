using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VariableEditor.ViewModels
{
    /// <summary>
    /// 窗口ViewModel基类
    /// 继承ObservableObject实现属性变更通知，为每个窗口ViewModel提供唯一标识符
    /// </summary>
    class WindowViewModelBase : ObservableObject
    {
        /// <summary>
        /// 窗口唯一标识符
        /// 用于区分不同窗口实例，支持窗口间消息通信
        /// </summary>
        public Guid WindowId { get; } = Guid.NewGuid();
    }
}
