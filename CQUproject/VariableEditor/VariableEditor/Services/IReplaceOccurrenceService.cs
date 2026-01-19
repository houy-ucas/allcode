using VariableEditor.Models;

namespace VariableEditor.Services
{
    /// <summary>
    /// 替换部件服务接口
    /// 负责在Solid Edge总装中用新的部件文件替换现有的Occurrence
    /// </summary>
    interface IReplaceOccurrenceService
    {
        /// <summary>
        /// 替换新部件模型
        /// 将总装中的原有部件替换为指定路径的新部件模型，保持装配关系不变
        /// </summary>
        /// <param name="replacePath">替换模型的完整文件路径</param>
        /// <param name="oldOccurrence">要被替换的原有部件对象</param>
        /// <returns>true表示替换成功，false表示替换失败</returns>
        bool ReplaceNewOccurrence(string replacePath, OccurrenceModel oldOccurrence);
    }
}