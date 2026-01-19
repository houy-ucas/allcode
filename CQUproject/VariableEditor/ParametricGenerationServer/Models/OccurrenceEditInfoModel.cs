using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGenerationServer.Models
{
    /// <summary>
    /// 部件修改信息模型
    /// 记录部件的原始位置矩阵、修改后位置矩阵以及变量编辑状态
    /// 用于跟踪CAD装配中部件的变换和变量修改情况
    /// </summary>
    public class OccurrenceEditInfoModel
    {
        /// <summary>
        /// Solid Edge部件对象引用
        /// 对应装配树中的一个零部件实例
        /// </summary>
       public  SolidEdgeAssembly.Occurrence Occurrence;

        /// <summary>
        /// 原始位置矩阵（4×4变换矩阵）
        /// 记录部件在变量修改前的空间位置和姿态
        /// </summary>
        public Array OldMatrix { get; set; }
        
        /// <summary>
        /// 修改后位置矩阵（4×4变换矩阵）
        /// 记录部件在变量修改后的空间位置和姿态
        /// </summary>
        public Array NewMatrix { get; set; }
        
        /// <summary>
        /// 是否存在变量编辑标志
        /// true表示部件的变量值发生了修改
        /// </summary>
        public bool IsExistEdit { get; set; }
    }
}
