using ParametricGenerationServer.Models;
using SolidEdgeAssembly;
using System.Collections.Generic;

namespace ParametricGenerationServer.Services
{
    /// <summary>
    /// 部件保存服务接口
    /// 定义修改部件的STEP文件导出和变更记录JSON生成操作
    /// </summary>
    public interface ISaveChangePartsService
    {
        /// <summary>
        /// 保存修改后的部件为STEP格式文件
        /// 抑制未修改的部件后导出，生成完整STEP和仅包含修改部件的STEP
        /// </summary>
        /// <param name="topAssemblyDocument">总装文档对象</param>
        /// <param name="savePath">保存路径</param>
        /// <param name="suppressModels">需要抑制的部件模型集合</param>
        /// <param name="resultInfo">输出参数：保存结果信息</param>
        /// <returns>0表示成功，-1表示失败</returns>
        int SaveChangeParts(AssemblyDocument topAssemblyDocument, string savePath, List<SuppressModel> suppressModels,out string resultInfo);

        /// <summary>
        /// 保存修改部件名称列表为JSON文件
        /// 生成包含所有变更部件名称的JSON记录文件
        /// </summary>
        /// <param name="changeParts">变更部件名称集合</param>
        /// <param name="savePath">保存路径</param>
        /// <param name="resultInfo">输出参数：保存结果信息</param>
        /// <returns>0表示成功，-1表示失败</returns>
        public int SaveChangePartsJson(List<string> changeParts, string savePath, out string resultInfo);
    }
}