using VariableEditor.Models;

namespace VariableEditor.Services
{
    /// <summary>
    /// 新建规格接口
    /// 用于基于现有总装模型创建新的规格变体
    /// </summary>
    interface ICreateNewSpecificationService
    {
        
        /// <summary>
        /// 创建新规格
        /// 使用DesignManager复制整个装配体到新目录并重命名顶层文件
        /// </summary>
        /// <param name="topDocumentFileName">原始总装文档完整路径</param>
        /// <param name="newTopDocumentName">新规格总装文档名称（不含路径）</param>
        /// <returns>成功返回新总装文档完整路径，失败返回空字符串</returns>
        string CreateNewSpecification( string topDocumentFileName,string newTopDocumentName);


    }
}