using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGenerator.Models
{
    /// <summary>
    /// HTTP响应数据模型
    /// 从ParametricGenerationServer返回的生成结果
    /// 包含操作状态、结果路径和变量修改详情
    /// </summary>
    public class ResponseModel
    {
        /// <summary>
        /// 返回状态码
        /// "OK"表示成功，"Error"表示失败
        /// 客户端根据此字段判断是否需要展示错误信息
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// 生成结果路径或错误信息
        /// 成功时：返回生成的.asm文件完整路径
        /// 失败时：返回错误描述信息
        /// </summary>
        public string Result { get; set; }

        /// <summary>
        /// 修改后的部件集合（含变量编辑结果）
        /// 每个部件的Variables中包含EditResult字段
        /// 用于在界面中显示每个变量的修改状态
        /// </summary>
        public List<OccurrenceModel> Occurrences { get; set; }
    }
}
