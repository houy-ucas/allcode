using ParametricGenerationServer.Models;
using System.Collections.Generic;

namespace ParametricGenerationServer.Services
{
    /// <summary>
    /// 总装模型创建服务接口
    /// 定义基于标准模型生成参数化装配模型的核心操作
    /// </summary>
    public interface ICreateAssemblyService
    {
        /// <summary>
        /// 创建参数化总装模型
        /// 从标准装配模型打包副本，修改指定部件的变量值，生成新的总装文件
        /// 同时生成STEP格式文件和变更部件的JSON记录
        /// </summary>
        /// <param name="occurrenceModels">包含变量修改信息的部件对象集合</param>
        /// <param name="standardAssemblyPath">标准装配模型的完整文件路径</param>
        /// <param name="savePath">生成的新总装模型保存路径</param>
        /// <param name="resultInfo">输出参数：创建结果信息，成功或失败的详细描述</param>
        /// <returns>0表示成功，-1表示失败</returns>
        int CreateAssemblyModel(List<OccurrenceModel> occurrenceModels, string standardAssemblyPath, string savePath, out string resultInfo);
    }
}