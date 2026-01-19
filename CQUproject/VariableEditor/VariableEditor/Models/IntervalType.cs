using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VariableEditor.Models
{
    /// <summary>
    /// 范围限制开闭区间类型
    /// 用于表示数值范围的左右边界是否包含边界值
    /// </summary>
    enum IntervalType
    {
        //开区间-开区间：(a, b)
        OpenOpen = 5,
        //开区间-闭区间：(a, b]
        OpenClosed = 13,
        //开区间-无穷：(a, +∞)
        OpenInfinite = 1,
        //无穷-开区间：(-∞, b)
        InfiniteOpen = 4,
        //闭区间-开区间：[a, b)
        ClosedOpen = 7,
        //闭区间-闭区间：[a, b]
        ClosedClosed = 15,
        //闭区间-无穷：[a, +∞)
        CloseInfinite = 3,
        //无穷-闭区间：(-∞, b]
        InfiniteClose = 12,
        //无效的区间类型
        Invalid =-1
    }
}
