using Newtonsoft.Json;
using ParametricGenerationServer.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGenerationServer.Services
{
    /// <summary>
    /// 部件保存服务实现类
    /// 负责将修改后的CAD模型导出为STEP格式文件
    /// 通过抑制未修改部件生成差异化STEP文件
    /// 同时生成修改部件列表的JSON记录
    /// </summary>
    public class SaveChangePartsService : ISaveChangePartsService
    {
        //日志记录器
        private ILogger<SaveChangePartsService> _logger;
        
        /// <summary>
        /// 构造函数：通过依赖注入初始化日志服务
        /// </summary>
        /// <param name="logger">日志记录器</param>
        public SaveChangePartsService(ILogger<SaveChangePartsService> logger)
        {
            _logger = logger;
        }


        /// <summary>
        /// 保存修改后的部件为STEP格式文件
        /// 导出两个版本：完整STEP和仅包含修改部件的STEP（抑制未修改部件）
        /// </summary>
        /// <param name="topAssemblyDocument">总装文档对象</param>
        /// <param name="savePath">保存路径（装配文件完整路径）</param>
        /// <param name="suppressModels">需要抑制的部件模型集合</param>
        /// <param name="resultInfo">输出参数：保存结果信息</param>
        /// <returns>0表示成功，-1表示失败</returns>
        public int SaveChangeParts(SolidEdgeAssembly.AssemblyDocument topAssemblyDocument, string savePath, List<SuppressModel> suppressModels, out string resultInfo)
        {
            resultInfo = "";
            try
            {
                string fileName = Path.GetFileNameWithoutExtension(savePath);
                string filePath = Path.GetDirectoryName(savePath);
                if (topAssemblyDocument != null)
                {
                    string stpName = fileName + ".stp";
                    string modifyStpName = $"{fileName}_Modify.stp";
                    string stpPath = Path.Combine(filePath, stpName);
                    string modifyStpPath = Path.Combine(filePath, modifyStpName);
                    //步骤1：导出完整的STEP文件（包含所有部件）
                    topAssemblyDocument.SaveAs(stpPath);
                    _logger.LogInformation($"总装{stpPath}模型Stp文件生成完成");
                    //步骤2：抑制未修改的部件
                    if (suppressModels?.Count > 0)
                    {
                        foreach (var suppressModel in suppressModels)
                        {
                            try
                            {
                                SolidEdgeAssembly.SuppressComponent suppressComponent;
                                SolidEdgeAssembly.AssemblyDocument assemblyDocument = suppressModel.ParentDocument as SolidEdgeAssembly.AssemblyDocument;
                                //跳过副本部件
                                if (suppressModel.suppressOccurrence.IsCopy)
                                    continue;
                                //处理阵列部件：需要特殊的抑制方法
                                else if (suppressModel.suppressOccurrence.IsPatternItem)
                                {
                                    SuppressPatternItemOccurrence(assemblyDocument, suppressModel.suppressOccurrence);
                                }
                                //普通部件：直接抑制
                                else
                                    assemblyDocument.SetSuppressComponent(suppressModel.suppressOccurrence, out suppressComponent);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogInformation($"模型{suppressModel.suppressOccurrence.Name}抑制错误，{ex.Message}");
                            }

                        }

                    }
                    //步骤3：导出仅包含修改部件的STEP文件
                    topAssemblyDocument.SaveAs(modifyStpPath);
                    _logger.LogInformation($"修改模型{modifyStpPath}模型Stp文件生成完成");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"另存Step文件错误,{ex.Message}");
                resultInfo = $"另存Step文件错误,{ex.Message}";
                return -1;
            }
            return 0;
        }
        
        /// <summary>
        /// 保存修改部件名称列表为JSON文件
        /// 生成JSON记录文件，包含所有发生变更的部件名称
        /// </summary>
        /// <param name="changeParts">修改的部件名称集合</param>
        /// <param name="savePath">保存路径（装配文件完整路径）</param>
        /// <param name="resultInfo">输出参数：保存结果信息</param>
        /// <returns>0表示成功，-1表示失败</returns>
        public int SaveChangePartsJson(List<string> changeParts, string savePath, out string resultInfo)
        {
            resultInfo = "";
            try
            {
                string fileName = Path.GetFileNameWithoutExtension(savePath);
                string filePath = Path.GetDirectoryName(savePath);
                //构建JSON对象
                var obj = new { ChangePart = changeParts };
                string jsonName = $"{fileName}_ChangePart.json";
                string jsonPath = Path.Combine(filePath, jsonName);
                //序列化为格式化的JSON字符串
                string json = JsonConvert.SerializeObject(obj, Formatting.Indented);
                //写入文件
                File.WriteAllText(jsonPath, json);
                _logger.LogInformation($"修改模型{jsonPath}模型Json文件生成完成");
            }
            catch (Exception ex)
            {
                _logger.LogError($"另存Json文件错误,{ex.Message}");
                resultInfo = $"另存Json文件错误,{ex.Message}";
                return -1;
            }
            return 0;

        }


        /// <summary>
        /// 抑制阵列中的特定部件
        /// 阵列部件需要通过AssemblyPattern查找并抑制
        /// </summary>
        /// <param name="assemblyDocument">装配文档对象</param>
        /// <param name="suppressOccurrence">要抑制的阵列部件</param>
        private void SuppressPatternItemOccurrence(SolidEdgeAssembly.AssemblyDocument assemblyDocument, SolidEdgeAssembly.Occurrence suppressOccurrence)
        {
            SolidEdgeAssembly.AssemblyPatternOccurrence suppressPatternOccurrence = null;
            if (assemblyDocument != null)
            {
                SolidEdgeAssembly.AssemblyPatterns patterns = assemblyDocument.AssemblyPatterns;
                bool existSamePattern = false;

                //遍历所有阵列模式
                if (patterns != null && patterns.Count > 0)
                {
                    foreach (SolidEdgeAssembly.AssemblyPattern pattern in patterns)
                    {
                        if (existSamePattern) break;
                        if (pattern.Count > 0)
                        {
                            //遍历阵列中的每个部件实例
                            foreach (SolidEdgeAssembly.AssemblyPatternOccurrence patternOccurrence in pattern)
                            {
                                if (existSamePattern) break;
                                //获取阵列部件包含的所有Occurrence
                                Array occurrences = Array.CreateInstance(typeof(SolidEdgeAssembly.Occurrence), 0);
                                patternOccurrence.GetOccurrences(ref occurrences);
                                //查找匹配的OccurrenceID
                                for (int i = 0; i < occurrences.Length; i++)
                                {
                                    if (suppressOccurrence.OccurrenceID == ((SolidEdgeAssembly.Occurrence)occurrences.GetValue(i)).OccurrenceID)
                                    {
                                        existSamePattern = true;
                                        suppressPatternOccurrence = patternOccurrence;
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            //找到后抑制该阵列部件实例
            if (suppressPatternOccurrence != null)
                suppressPatternOccurrence.Suppress = true;
        }


    }
}
