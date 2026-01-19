using SolidEdgeFramework;

namespace VariableEditor.Services
{
    /// <summary>
    /// 属性处理接口服务
    /// 负责读取和设置Solid Edge文档的自定义属性（Custom Properties）
    /// </summary>
    interface IPropertyHandlerService
    {
        /// <summary>
        /// 获取文档自定义属性值
        /// 从Solid Edge文档的Custom属性集中读取指定名称的属性值
        /// </summary>
        /// <param name="document">Solid Edge文档对象（动态类型）</param>
        /// <param name="propertyName">属性名称（如：规格、版本等）</param>
        /// <returns>属性值字符串，属性不存在时返回空字符串</returns>
        string GetPropertyValue(dynamic document, string propertyName);
        /// <summary>
        /// 设置文档自定义属性值
        /// 向Solid Edge文档的Custom属性集中添加或更新指定名称的属性
        /// </summary>
        /// <param name="document">Solid Edge文档对象（动态类型）</param>
        /// <param name="propertyName">属性名称</param>
        /// <param name="propertyValue">要设置的属性值</param>
        void SetPropertyValue(dynamic document, string propertyName, string propertyValue);
    }
}