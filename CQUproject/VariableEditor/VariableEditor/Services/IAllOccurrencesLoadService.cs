using SolidEdgeAssembly;
using SqlHelper.Models;
using System.Collections.Generic;
using VariableEditor.Models;

namespace VariableEditor.Services
{
    /// <summary>
    /// 加载所有部件接口服务
    /// 负责递归加载总装中的所有子装配和零件，构建树形结构
    /// </summary>
    interface IAllOccurrencesLoadService
    {
        /// <summary>
        /// 递归加载所有部件集合
        /// 遍历Solid Edge总装的Occurrence层次结构，为每个部件创建OccurrenceModel和加载变量
        /// </summary>
        /// <param name="occurrences">Solid Edge部件集合</param>
        /// <param name="rootElement">根节点（顶层总装模型）</param>
        /// <param name="parentElement">父节点（当前部件的父部件模型）</param>
        /// <param name="addedOccurrences">已添加的部件文件名集合，用于避免重复加载</param>
        /// <param name="parentOccurrenceSqlModel">父部件的SQL模型对象</param>
        /// <param name="CopyLinkedVariable">复制链接变量的委托方法</param>
        /// <param name="parentID">父部件ID，用于数据库层次结构</param>
        /// <param name="id">当前部件ID，传入ref以递增分配</param>
        void LoadOccurrences(Occurrences occurrences, OccurrenceModel rootElement, OccurrenceModel parentElement, 
            List<string> addedOccurrences, OccurrenceSqlModel parentOccurrenceSqlModel, CopyLinkedVariable CopyLinkedVariable, int parentID, ref int id);
    }
}