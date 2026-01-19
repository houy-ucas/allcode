using SqlHelper.Models;
using System.Collections.Generic;

namespace SqlHelper.Services
{
    /// <summary>
    /// MySQL数据库操作接口
    /// 定义总装模型数据库的所有核心操作
    /// 包括连接测试、表创建、数据加载、关键变量判断等功能
    /// </summary>
    public interface IDatabase
    {
        /// <summary>
        /// 数据库连接校验
        /// 测试指定连接字符串是否能成功连接到MySQL数据库
        /// </summary>
        /// <param name="connString">MySQL连接字符串，格式：server=地址;port=端口;database=库名;user=用户;password=密码</param>
        /// <param name="result">校验结果消息，连接成功或失败的详细信息</param>
        /// <returns>true表示连接成功，false表示连接失败</returns>
        bool SqlConnectCheck(string connString, out string result);

        /// <summary>
        /// 判断指定变量是否为关键变量
        /// 查询数据表中特定部件路径的变量是否标记为关键变量
        /// </summary>
        /// <param name="tableName">总装模型对应的数据表名</param>
        /// <param name="path">部件在装配树中的完整路径</param>
        /// <param name="variableName">变量名称</param>
        /// <returns>true表示是关键变量，false表示不是关键变量</returns>
        bool CheckIsKeyVariable(string tableName, string path, string variableName);

        /// <summary>
        /// 创建总装模型数据表
        /// 根据装配树结构在数据库中创建新的总表和规格表
        /// 递归插入所有部件节点和变量信息
        /// </summary>
        /// <param name="root">装配树根节点对象，包含完整的层级结构</param>
        /// <param name="assemblyType">总装类型（如设备类别）</param>
        /// <param name="assemblySpecification">总装规格（如型号规格）</param>
        /// <param name="specificationRule">规格规则（如命名规则或编码规则）</param>
        /// <param name="resultInfo">创建结果信息，包含成功或失败的详细描述</param>
        /// <returns>返回码：0表示成功，非0表示失败</returns>
        int CreateAssemblyTable(OccurrenceSqlModel root, string assemblyType, string assemblySpecification, string specificationRule,out string resultInfo);

        /// <summary>
        /// 获取标准总装模型的类型、规格和规则信息
        /// 根据总装模型路径查询对应的配置信息
        /// </summary>
        /// <param name="assemblyPath">总装模型文件的完整路径</param>
        /// <param name="type">输出参数：总装类型</param>
        /// <param name="spec">输出参数：总装规格</param>
        /// <param name="rule">输出参数：规格规则</param>
        /// <returns>true表示查询成功，false表示查询失败或未找到</returns>
        bool GetStandardAssemblyInfo(string assemblyPath, out string type, out string spec, out string rule);

        /// <summary>
        /// 获取数据库中所有总装类型和规格的组合列表
        /// 用于展示可用的总装配置选项
        /// </summary>
        /// <param name="results">输出参数：类型和规格的元组列表</param>
        /// <param name="resultStr">输出参数：查询结果消息，成功或失败的详细信息</param>
        /// <returns>返回码：0表示成功，非0表示失败</returns>
        int GetAssemblyTypesAndSpecifications(out List<(string Type, string Spec)> results, out string resultStr);

        /// <summary>
        /// 加载指定总装表和规格表的数据
        /// 从数据库读取部件层级结构、变量信息和关键变量标记
        /// 重建完整的装配树对象模型
        /// </summary>
        /// <param name="tableName">总装表名称</param>
        /// <param name="occurrenceSqlModels">输出参数：部件对象信息集合，包含完整的树状结构</param>
        /// <param name="resultInfo">输出参数：加载结果消息，包含成功或失败的详细描述</param>
        /// <returns>返回码：0表示成功，非0表示失败</returns>
         int LoadAssemblyTableAndSpecificationTable(string tableName, out List<OccurrenceSqlModel> occurrenceSqlModels, out string resultInfo);
    }
}