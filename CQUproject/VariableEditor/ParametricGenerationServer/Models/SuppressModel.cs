using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGenerationServer.Models
{
    /// <summary>
    /// 抑制部件模型
    /// 用于标记需要在STEP导出时抑制（隐藏）的CAD部件
    /// 未修改的部件会被抑制以减小导出文件大小
    /// </summary>
    public class SuppressModel
    {
        /// <summary>
        /// 抑制部件所属的父文档
        /// 可以是装配文档或子装配文档
        /// </summary>
        public SolidEdgeFramework.SolidEdgeDocument ParentDocument { get; set; }
        
        /// <summary>
        /// 需要被抑制的部件对象
        /// 抑制后该部件不会出现在导出的STEP文件中
        /// </summary>
        public SolidEdgeAssembly.Occurrence suppressOccurrence { get; set; }
    }
}
