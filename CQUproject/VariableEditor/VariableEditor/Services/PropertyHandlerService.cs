using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VariableEditor.Services
{
    /// <summary>
    /// 属性处理服务实现类
    /// 提供Solid Edge文档自定义属性的读写操作
    /// </summary>
    class PropertyHandlerService : IPropertyHandlerService
    {
        /// <summary>
        /// 获取文档自定义属性值
        /// 从Custom属性集中读取指定属性
        /// </summary>
        public string GetPropertyValue(dynamic document, string propertyName)
        {
            string value = "";
            try
            {
                if (document != null)
                {
                    //步骤1：获取文档的属性集合
                    SolidEdgeFramework.PropertySets propertySets = document.Properties;
                    //步骤2：获取Custom自定义属性集
                    SolidEdgeFramework.Properties properties = propertySets.Item("Custom");
                    //步骤3：获取指定名称的属性对象
                    SolidEdgeFramework.Property property = properties.Item(propertyName);
                    //步骤4：读取属性值
                    value = ((dynamic)property).Value;
                }
            }
            catch
            {
                //属性不存在或读取失败时返回空字符串
            }
            return value;
        }

        /// <summary>
        /// 设置文档自定义属性值
        /// 向Custom属性集中添加新属性
        /// </summary>
        public void SetPropertyValue(dynamic document, string propertyName, string propertyValue)
        {
            try
            {
                if (document != null)
                {
                    //步骤1：获取文档的属性集合
                    SolidEdgeFramework.PropertySets propertySets = document.Properties;
                    //步骤2：获取Custom自定义属性集
                    SolidEdgeFramework.Properties properties = propertySets.Item("Custom");
                    //步骤3：添加新属性（如果已存在则更新）
                    properties.Add(propertyName, propertyValue);
                }
            }
            catch
            {
                //添加失败时忽略异常
            }
        }
    }
}
