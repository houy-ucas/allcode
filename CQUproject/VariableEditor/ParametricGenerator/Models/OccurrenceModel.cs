using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGenerator.Models
{
    /// <summary>
    /// 装配体部件模型类
    /// 表示装配树中的单个部件及其关联的变量集合
    /// 用于HTTP请求/响应中传递部件信息
    /// </summary>
    public class OccurrenceModel
    {
        /// <summary>
        /// 部件在装配树中的完整路径
        /// 格式：顶层部件\子部件\孙部件（使用\\分隔）
        /// 示例："TopAssembly\\SubAssy1\\Part1"
        /// </summary>
        public string Path { get; set; }
        
        /// <summary>
        /// 部件的变量集合
        /// 包含该部件中需要修改或已修改的所有变量
        /// </summary>
        public List<VariableModel> Variables { get; set; }
    }
}
