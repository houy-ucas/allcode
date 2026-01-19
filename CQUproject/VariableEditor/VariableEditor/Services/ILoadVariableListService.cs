using System.Collections.Generic;
using VariableEditor.Models;

namespace VariableEditor.Services
{
    /// <summary>
    /// 加载变量列表服务接口
    /// 负责从Solid Edge文档中读取各类变量并构建变量模型树
    /// </summary>
    interface ILoadVariableListService
    {
        /// <summary>
        /// 加载部件的所有变量
        /// 从Solid Edge文档中提取材料变量、物理属性、仿真变量、用户变量、PMI变量、尺寸变量
        /// 并构建VariableModel树形结构添加到部件模型的子节点中
        /// </summary>
        /// <param name="occurrenceModel">部件模型对象，包含Document和Variables属性</param>
        void LoadVariables(OccurrenceModel occurrenceModel);
        /// <summary>
        /// 加载关键变量
        /// 将变量模型集合中标记为关键变量的项添加到对应部件的SqlModel中
        /// 用于数据库存储和查询
        /// </summary>
        /// <param name="variableModels">变量模型集合</param>
        void LoadKeyVariables(IEnumerable<VariableModel> variableModels);
    }
}