using VariableEditor.Models;

namespace VariableEditor.Services
{
    /// <summary>
    /// 写入变量服务接口
    /// 负责将变量模型中的修改（公式、范围、注释）写入Solid Edge文档
    /// </summary>
    interface IWriteToVariableService
    {
        /// <summary>
        /// 编辑变量
        /// 将变量模型中的公式、范围限制、注释等修改写入Solid Edge变量对象，并更新模型
        /// </summary>
        /// <param name="variableModel">包含修改内容的变量模型对象</param>
        void EditVariable(VariableModel variableModel);
    }
}