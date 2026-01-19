using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGenerator.Models
{
    /// <summary>
    /// HTTP请求数据模型
    /// 发送到ParametricGenerationServer的生成请求结构
    /// 包含标准模型路径和所有需要修改的部件变量
    /// </summary>
    public class RequestModel
    {
        /// <summary>
        /// 标准模型库中的装配体文件路径
        /// 必须是.asm格式的Solid Edge装配文件
        /// 服务器将基于此模型进行变量修改和生成
        /// </summary>
        public string StandardAssemblyPath { get; set; }

        /// <summary>
        /// 装配体类型标识
        /// 用于分类和查询，对应数据库中的Type字段
        /// </summary>
        public string Type { get; set; }
        
        /// <summary>
        /// 装配体规格标识
        /// 用于确定具体的配置版本，对应数据库中的Spec字段
        /// </summary>
        public string Spec { get; set; }
        
        /// <summary>
        /// 需要修改变量的部件集合
        /// 每个部件包含路径和变量列表
        /// 服务器将逐个处理这些部件并修改其变量
        /// </summary>
        public List<OccurrenceModel> Occurrences { get; set; }
    }
}
