using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VariableEditor.Services
{
    /// <summary>
    /// 关闭窗口消息类
    /// 用于WPF消息传递，通知窗口关闭事件
    /// </summary>
    class CloseWindowMessage
    {
        /// <summary>
        /// 窗口唯一标识符
        /// 用于区分不同的窗口实例
        /// </summary>
        public Guid WindowId { get; }
        /// <summary>
        /// 构造函数
        /// 初始化窗口ID
        /// </summary>
        /// <param name="id">窗口唯一标识符</param>
        public CloseWindowMessage(Guid id)
        {
            WindowId = id;
        }
    }
}
