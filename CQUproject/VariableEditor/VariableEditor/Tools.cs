using System.Collections.Generic;
using System.Linq;
using VariableEditor.Models;
using AdvancedWpfTreeGrid;
using System;

namespace VariableEditor
{
    /// <summary>
    /// 工具类
    /// 提供树形网格节点遍历和变量提取的静态辅助方法
    /// </summary>
    public static class Tools
    {
        /// <summary>
        /// 递归获取树形网格中所有变量模型对象
        /// 遍历OccurrenceModel和VariableTypeModel的子节点，提取所有VariableModel实例
        /// </summary>
        /// <param name="collection">树形网格节点集合（可能包含OccurrenceModel、VariableTypeModel、VariableModel）</param>
        /// <returns>扁平化的所有VariableModel对象集合</returns>
        public static IEnumerable<VariableModel> GetAllVariables(IEnumerable<TreeGridNode> collection)
        {
            //使用SelectMany扁平化树形结构
            return collection.SelectMany(item =>
            {
                //情况1：当前节点是VariableModel，直接返回
                if (item is VariableModel varItem)
                {
                    return new[] { varItem };
                }
                //情况2：当前节点是OccurrenceModel，递归遍历其子节点
                else if (item is OccurrenceModel occItem)
                {
                    return GetAllVariables(occItem.ChildNodes);
                }
                //情况3：当前节点是VariableTypeModel，递归遍历其子节点
                else
                {
                    VariableTypeModel varTypeItem = item as VariableTypeModel;
                    return GetAllVariables(varTypeItem.ChildNodes);
                }
            });
        }

     
    }
}
