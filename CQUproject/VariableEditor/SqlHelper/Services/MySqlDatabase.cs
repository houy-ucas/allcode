using MySqlConnector;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SqlHelper.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace SqlHelper.Services
{
    /// <summary>
    /// MySQL数据库操作实现类
    /// 实现IDatabase接口，提供总装模型数据库的完整CRUD操作
    /// 管理StandardAssembliesTable总表和各个总装规格表的创建、查询、加载
    /// 支持装配树的递归插入和JSON变量存储
    /// </summary>
    public class MySqlDatabase : IDatabase
    {
        /// <summary>
        /// 测试MySQL数据库连接是否成功
        /// 尝试打开连接并捕获常见的MySQL错误码
        /// </summary>
        /// <param name="connString">MySQL连接字符串</param>
        /// <param name="result">输出参数：连接结果消息，包含成功或详细的错误信息</param>
        /// <returns>true表示连接成功，false表示连接失败</returns>
        public bool SqlConnectCheck(string connString, out string result)
        {
            result = "";
            try
            {
                //创建MySQL连接并测试打开
                using (var conn = new MySqlConnection(connString))
                {
                    conn.Open();
                    result = $"成功连接";
                    return true;

                }
            }
            catch (MySqlException ex)
            {
                //根据MySQL错误码返回友好的错误提示
                switch (ex.Number)
                {
                    case 0:
                        result = $"服务器拒绝连接：{ex.Message}";
                        break;
                    case 1042:
                        result = $"无法解析服务器地址";
                        break;
                    case 1045:
                        result = $"认证失败：请检查用户名/密码";
                        break;
                    default:
                        result = $"MySQL错误({ex.Number})：{ex.Message}";
                        break;
                }
                return false;
            }
            catch (TimeoutException)
            {
                //连接超时异常
                result = "连接超时：请检查网络或服务器状态";
                return false;
            }
            catch (Exception ex)
            {
                //其他系统异常
                result = $"系统错误：{ex.GetType().Name} - {ex.Message}";
                return false;
            }
        }

        /// <summary>
        /// 创建总装模型数据表
        /// 在StandardAssembliesTable中记录总装信息，并创建专属的"类型_规格"表存储装配树
        /// 使用事务确保数据一致性，递归插入所有节点和变量信息
        /// </summary>
        /// <param name="root">装配树根节点，包含完整的层级结构和变量</param>
        /// <param name="assemblyType">总装类型，如"设备类别"</param>
        /// <param name="assemblySpecification">总装规格，如"型号规格"</param>
        /// <param name="specificationRule">规格命名规则</param>
        /// <param name="resultInfo">输出参数：创建结果信息</param>
        /// <returns>0表示成功，-1表示失败</returns>
        public int CreateAssemblyTable(OccurrenceSqlModel root, string assemblyType, string assemblySpecification, string specificationRule, out string resultInfo)
        {
            int result = 0;
            resultInfo = "";
            using (var conn = new MySqlConnection(DbConfig.ConnectionString))
            {
                conn.Open();
                //首先在StandardAssembliesTable总表中创建或更新记录
                result = CreateAllStandardAssembliesTableInfo(conn, assemblyType, root.OccurrenceName, assemblySpecification, specificationRule, out resultInfo);
                if (result != 0) return result;
                //构建表名：类型_规格
                string tableName = $"{assemblyType}_{assemblySpecification}";
                try
                {
                    //创建总装表结构：支持父子关系的层级结构和JSON变量存储
                    string sql = $@"
            CREATE TABLE IF NOT EXISTS `{tableName}` (
            id BIGINT PRIMARY KEY,
            parent_id BIGINT NULL,
            name VARCHAR(255) NOT NULL,
            path VARCHAR(1000) NOT NULL,
            variables JSON,
            FOREIGN KEY (parent_id) REFERENCES `{tableName}`(id) ON DELETE CASCADE
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";
                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
                catch (Exception ex)
                {
                    resultInfo = $"创建{tableName}错误：{ex.Message}";
                    return -1;
                }

                try
                {
                    //清空表中的旧数据
                    using (var cmd = new MySqlCommand($"TRUNCATE TABLE {tableName}", conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                    //开启事务：确保所有节点要么全部插入成功，要么全部回滚
                    using (var tran = conn.BeginTransaction())
                    {
                        try
                        {
                            //递归插入根节点及其所有子节点
                            InsertNodeRecursive(conn, tran, tableName, root, assemblyType, assemblySpecification);
                            tran.Commit(); //提交事务
                        }
                        catch
                        {
                            tran.Rollback(); //发生异常时回滚事务
                            throw;
                        }
                    }

                }
                catch (Exception ex)
                {
                    resultInfo = $"写入{tableName}错误：{ex.Message}";
                    return -1;
                }

            }
            return result;
        }

        /// <summary>
        /// 获取标准总装模型的类型、规格和规则信息
        /// 根据总装路径在StandardAssembliesTable中查询配置
        /// 同时验证对应的"类型_规格"表是否存在
        /// </summary>
        /// <param name="assemblyPath">总装模型完整路径</param>
        /// <param name="type">输出参数：总装类型</param>
        /// <param name="spec">输出参数：总装规格</param>
        /// <param name="rule">输出参数：规格规则</param>
        /// <returns>true表示查询成功且表存在，false表示失败或不存在</returns>
        public bool GetStandardAssemblyInfo(string assemblyPath, out string type, out string spec, out string rule)
        {
            type = "";
            spec = "";
            rule = "";
            bool existInfo = true;
            try
            {
                using (var conn = new MySqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    //首先检查StandardAssembliesTable总表是否存在
                    if (!CheckExistTable(conn, "StandardAssembliesTable"))
                        return false;
                    //根据Path查询总装信息
                    string sql = @"
            SELECT Type, Spec, SpecRule
            FROM StandardAssembliesTable
            WHERE Path = @path";
                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@path", assemblyPath);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                type = reader.GetString("Type");
                                spec = reader.GetString("Spec");
                                rule = reader.GetString("SpecRule");
                            }
                            else
                            {
                                existInfo = false;
                            }
                        }
                    }
                    //验证对应的"类型_规格"表是否存在
                    if (existInfo)
                        existInfo = CheckExistTable(conn, $"{type}_{spec}");
                }
            }
            catch
            {
                existInfo = false;
            }
            return existInfo;
        }

        /// <summary>
        /// 获取数据库中所有总装类型和规格的组合列表
        /// 从StandardAssembliesTable中查询DISTINCT的类型和规格对
        /// 用于UI展示可选的总装配置
        /// </summary>
        /// <param name="results">输出参数：类型和规格的元组列表</param>
        /// <param name="resultStr">输出参数：查询结果消息</param>
        /// <returns>0表示成功，-1表示失败</returns>
        public int GetAssemblyTypesAndSpecifications(out List<(string Type, string Spec)> results, out string resultStr)
        {
            resultStr = "";
            results = new List<(string Type, string Spec)>();
            try
            {
                using (var conn = new MySqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    if (!CheckExistTable(conn, "StandardAssembliesTable")) //不存在标准库表
                    {
                        resultStr = "不存在标准库表";
                        return -1;
                    }
                    else
                    {
                        //查询所有不重复的类型和规格组合
                        string sql = "SELECT DISTINCT Type, Spec FROM StandardAssembliesTable";
                        using (var cmd = new MySqlCommand(sql, conn))
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string type = reader.GetString("Type");
                                string spec = reader.GetString("Spec");
                                results.Add((type, spec));
                            }
                        }
                        //按类型分组整理规格列表（供后续使用）
                        var grouped = results
                            .GroupBy(r => r.Type)
                            .Select(g => new
                            {
                                Type = g.Key,
                                Specs = g.Select(x => x.Spec).Distinct().ToList()
                            })
                            .ToList();
                    }
                }
            }
            catch (Exception ex)
            {
                resultStr = $"获取数据错误:{ex.Message}";
                return -1;
            }
            return 0;
        }

        /// <summary>
        /// 加载指定总装表的完整数据
        /// 从"类型_规格"表中读取所有节点和变量信息
        /// 重建装配树的平铺列表（不重建父子关系，仅提供数据集合）
        /// </summary>
        /// <param name="tableName">总装表名称，格式为"类型_规格"</param>
        /// <param name="occurrenceSqlModels">输出参数：部件对象列表</param>
        /// <param name="resultInfo">输出参数：加载结果消息</param>
        /// <returns>0表示成功，-1表示失败</returns>
        public int LoadAssemblyTableAndSpecificationTable(string tableName, out List<OccurrenceSqlModel> occurrenceSqlModels, out string resultInfo)
        {
            occurrenceSqlModels = new List<OccurrenceSqlModel>();
            resultInfo = "";
            try
            {
                using (var conn = new MySqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    //检查StandardAssembliesTable总表是否存在
                    if (!CheckExistTable(conn, "StandardAssembliesTable"))
                    {
                        resultInfo = "不存在标准库总表";
                        return -1;
                    }
                    //检查指定的总装表是否存在
                    if (!CheckExistTable(conn, tableName))
                    {
                        resultInfo = "不存在标准库表";
                        return -1;
                    }
                    //查询表中所有节点数据
                    string sql = $"SELECT ID, Parent_ID, Name, Path, Variables FROM `{tableName}`;";
                    using (var cmd = new MySqlCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var row = new OccurrenceSqlModel
                            {
                                ID = reader.GetInt64("ID"),
                                OccurrenceName = reader.GetString("Name"),
                            };
                            //读取Parent_ID（可能为NULL）
                            if (!reader.IsDBNull(reader.GetOrdinal("Parent_ID")))
                                row.ParentID = reader.GetInt64("Parent_ID");

                            //反序列化JSON格式的变量列表
                            if (!reader.IsDBNull(reader.GetOrdinal("Variables")))
                            {
                                var Variables = JsonConvert.DeserializeObject<List<dynamic>>(reader.GetString("variables"));
                                foreach (var item in Variables)
                                {
                                    row.Variables.Add(item);
                                }
                            }
                            occurrenceSqlModels.Add(row);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                resultInfo = $"加载错误:{ex.Message}";
                return -1;
            }

            return 0;
        }

        /// <summary>
        /// 检查指定数据表是否存在
        /// 通过查询information_schema.tables元数据表验证
        /// </summary>
        /// <param name="conn">MySQL数据库连接对象</param>
        /// <param name="tableName">要检查的表名</param>
        /// <returns>true表示表存在，false表示不存在或发生错误</returns>
        private bool CheckExistTable(MySqlConnection conn, string tableName)
        {
            try
            {
                string dbName = conn.Database;

                //查询information_schema中的表记录数
                string checkTableSql = @"SELECT COUNT(*) 
                                 FROM information_schema.tables 
                                 WHERE table_schema = @db
                                   AND table_name = @table";
                using (var cmdCheck = new MySqlCommand(checkTableSql, conn))
                {
                    cmdCheck.Parameters.AddWithValue("@db", dbName);
                    cmdCheck.Parameters.AddWithValue("@table", tableName);
                    var count = Convert.ToInt32(cmdCheck.ExecuteScalar());
                    if (count != 0)
                    {
                        return true; //表存在
                    }
                }
                return false; //表不存在

            }
            catch
            {
                return false; //发生异常视为表不存在
            }

        }

        /// <summary>
        /// 判断指定变量是否为关键变量
        /// 使用JSON_SEARCH函数在JSON数组中查找变量名
        /// </summary>
        /// <param name="tableName">总装表名</param>
        /// <param name="path">部件路径</param>
        /// <param name="variableName">变量名称</param>
        /// <returns>true表示是关键变量，false表示不是或查询失败</returns>
        public bool CheckIsKeyVariable(string tableName, string path, string variableName)
        {
            try
            {
                //使用MySQL的JSON_SEARCH函数在variables字段中搜索变量名
                string sql = $@"SELECT JSON_SEARCH(variables, 'one', @varName) IS NOT NULL AS found
                        FROM `{tableName}`
                        WHERE path = @path
                        LIMIT 1";
                using (var conn = new MySqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@varName", variableName);
                        cmd.Parameters.AddWithValue("@path", path);
                        var result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            return Convert.ToInt32(result) == 1; //1表示找到，0表示未找到
                        }
                    }
                }
            }
            catch
            {
                return false;
            }
            return false;
        }

        /// <summary>
        /// 递归插入装配树节点到数据库表
        /// 插入当前节点后递归插入所有子节点
        /// 变量信息序列化为JSON格式存储
        /// </summary>
        /// <param name="conn">MySQL连接对象</param>
        /// <param name="tran">事务对象，确保原子性</param>
        /// <param name="tableName">目标表名</param>
        /// <param name="node">当前要插入的节点对象</param>
        /// <param name="assemblyType">总装类型</param>
        /// <param name="assemblySpecification">总装规格</param>
        private void InsertNodeRecursive(MySqlConnection conn, MySqlTransaction tran, string tableName, OccurrenceSqlModel node, string assemblyType, string assemblySpecification)
        {
            //INSERT语句插入节点数据
            string insertSql = $@"
            INSERT INTO `{tableName}` (id, parent_id, name, path, variables) 
            VALUES (@id, @parentId, @name, @path, @variables)";
            //构建节点路径：类型_规格\节点名称
            string occurrencePath = $"{assemblyType}_{assemblySpecification}\\{node.OccurrenceName}";
            using (var cmd = new MySqlCommand(insertSql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@id", node.ID);
                cmd.Parameters.AddWithValue("@parentId", node.ParentID);
                cmd.Parameters.AddWithValue("@name", node.OccurrenceName ?? "");
                cmd.Parameters.AddWithValue("@path", occurrencePath ?? "");
                //将变量列表序列化为JSON字符串
                cmd.Parameters.AddWithValue("@variables", JsonConvert.SerializeObject(node.Variables));
                cmd.ExecuteNonQuery();
            }
            //递归插入所有子节点
            foreach (var child in node.Children)
            {
                InsertNodeRecursive(conn, tran, tableName, child, assemblyType, assemblySpecification);
            }
        }
        
        /// <summary>
        /// 在StandardAssembliesTable总表中创建或更新总装信息记录
        /// 处理记录的插入、更新、重复检查和旧表删除逻辑
        /// </summary>
        /// <param name="conn">MySQL连接对象</param>
        /// <param name="assemblyType">总装类型</param>
        /// <param name="assemblyName">总装名称</param>
        /// <param name="assemblySpecification">总装规格</param>
        /// <param name="specificationRule">规格规则</param>
        /// <param name="resultInfo">输出参数：操作结果信息</param>
        /// <returns>0表示成功，-1表示失败</returns>
        private int CreateAllStandardAssembliesTableInfo(MySqlConnection conn, string assemblyType, string assemblyName, string assemblySpecification,
            string specificationRule, out string resultInfo)
        {
            resultInfo = "";
            //构建完整的总装路径
            string assemblyPath = $"{assemblyType}_{assemblySpecification}\\{assemblyName}";
            try
            {
                //确保StandardAssembliesTable总表存在
                EnsureTableExists(conn);
            }
            catch (Exception ex)
            {
                resultInfo = $"总表存在错误:{ex.Message}";
                return -1;
            }

            //查询是否已存在相同路径的记录
            string queryByPath = "SELECT Type, Spec, SpecRule, Path FROM StandardAssembliesTable WHERE Path = @path";
            try
            {

                using (var cmd = new MySqlCommand(queryByPath, conn))
                {

                    cmd.Parameters.AddWithValue("@path", assemblyPath);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            //记录已存在：读取现有数据
                            string dbType = reader.GetString("Type");
                            string dbSpec = reader.GetString("Spec");
                            string dbSpecRule = reader.GetString("SpecRule");
                            string dbPath = reader.GetString("Path");
                            reader.Close();

                            //检查所有字段是否完全相同
                            if (dbType == assemblyType && dbSpec == assemblySpecification && dbSpecRule == specificationRule && dbPath == assemblyPath)
                                return 0; //完全相同，无需更新
                            else
                            {
                                //数据不同：检查是否与其他记录冲突
                                if (CheckTypeAndSpecDuplicate(conn, assemblyType, assemblySpecification, " AND Path <> @path", assemblyPath))
                                {
                                    resultInfo = $"该总装类型已经规格存在！";
                                    return -1;
                                }
                                if (CheckTypeAndSpecRuleDuplicate(conn, assemblyType, specificationRule, " AND Path <> @path", assemblyPath))
                                {
                                    resultInfo = $"{assemblyType}类型中该规则条件已经存在！";
                                    return -1;
                                }
                                //更新记录并删除旧的"类型_规格"表
                                UpdateRecord(conn, assemblyType, assemblySpecification, specificationRule, assemblyPath);
                                DeleteTable(conn, $"{dbType}_{dbSpec}");
                            }
                        }
                        else
                        {
                            //记录不存在：插入新记录前检查冲突
                            reader.Close();
                            if (CheckTypeAndSpecDuplicate(conn, assemblyType, assemblySpecification, "", ""))
                            {
                                resultInfo = $"该总装类型已经规格存在！";
                                return -1;
                            }
                            if (CheckTypeAndSpecRuleDuplicate(conn, assemblyType, specificationRule, "", ""))
                            {
                                resultInfo = $"{assemblyType}类型中该规则条件已经存在！";
                                return -1;
                            }
                            InsertRecord(conn, assemblyType, assemblySpecification, specificationRule, assemblyPath);
                        }
                    }
                }

            }
            catch (Exception ex)
            {
                resultInfo = $"错误:{ex.Message}";
                return -1;
            }
            return 0;
        }
        
        /// <summary>
        /// 向StandardAssembliesTable总表插入新的总装记录
        /// </summary>
        /// <param name="conn">MySQL连接对象</param>
        /// <param name="type">总装类型</param>
        /// <param name="spec">总装规格</param>
        /// <param name="specRule">规格规则</param>
        /// <param name="path">总装路径</param>
        private void InsertRecord(MySqlConnection conn, string type, string spec, string specRule, string path)
        {
            string sql = "INSERT INTO StandardAssembliesTable (Type, Spec, SpecRule, Path) VALUES (@t, @s, @sr, @p)";
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@t", type);
                cmd.Parameters.AddWithValue("@s", spec);
                cmd.Parameters.AddWithValue("@sr", specRule);
                cmd.Parameters.AddWithValue("@p", path);
                cmd.ExecuteNonQuery();
            }

        }
        
        /// <summary>
        /// 删除指定的数据表
        /// 用于清理旧的"类型_规格"表
        /// </summary>
        /// <param name="conn">MySQL连接对象</param>
        /// <param name="tableName">要删除的表名</param>
        private void DeleteTable(MySqlConnection conn, string tableName)
        {
            string sql = $"DROP TABLE IF EXISTS `{tableName}`;";

            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.ExecuteNonQuery();
            }
        }
        
        /// <summary>
        /// 更新StandardAssembliesTable总表中的总装记录
        /// 根据Path更新Type、Spec、SpecRule字段
        /// </summary>
        /// <param name="conn">MySQL连接对象</param>
        /// <param name="type">新的总装类型</param>
        /// <param name="spec">新的总装规格</param>
        /// <param name="specRule">新的规格规则</param>
        /// <param name="path">总装路径（WHERE条件）</param>
        private void UpdateRecord(MySqlConnection conn, string type, string spec, string specRule, string path)
        {
            string sql = "UPDATE StandardAssembliesTable SET Type=@t, Spec=@s, SpecRule=@sr WHERE Path=@p";
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@t", type);
                cmd.Parameters.AddWithValue("@s", spec);
                cmd.Parameters.AddWithValue("@sr", specRule);
                cmd.Parameters.AddWithValue("@p", path);
                cmd.ExecuteNonQuery();
            }
        }
        
        /// <summary>
        /// 确保StandardAssembliesTable总表存在
        /// 如果不存在则创建表结构
        /// 表结构包含：Type、Spec、SpecRule、Path（唯一）
        /// </summary>
        /// <param name="conn">MySQL连接对象</param>
        private void EnsureTableExists(MySqlConnection conn)
        {
            string createSql = @"
            CREATE TABLE IF NOT EXISTS StandardAssembliesTable (
                Type VARCHAR(255) NOT NULL,
                Spec VARCHAR(255) NOT NULL,
                SpecRule VARCHAR(255) NOT NULL,
                Path VARCHAR(500) NOT NULL UNIQUE
            );";
            using (var cmd = new MySqlCommand(createSql, conn))
            {
                cmd.ExecuteNonQuery();
            }

        }
        
        /// <summary>
        /// 检查指定的类型和规格组合是否已存在
        /// 用于防止重复创建相同的总装配置
        /// </summary>
        /// <param name="conn">MySQL连接对象</param>
        /// <param name="type">总装类型</param>
        /// <param name="spec">总装规格</param>
        /// <param name="samePath">额外的SQL WHERE条件（如排除当前路径）</param>
        /// <param name="path">路径参数值</param>
        /// <returns>true表示存在重复，false表示不重复</returns>
        private bool CheckTypeAndSpecDuplicate(MySqlConnection conn, string type, string spec, string samePath, string path)
        {
            string sql = $"SELECT COUNT(*) FROM StandardAssembliesTable WHERE Type = @type AND Spec = @spec{samePath}";
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@type", type);
                cmd.Parameters.AddWithValue("@spec", spec);
                if (!string.IsNullOrEmpty(samePath))
                    cmd.Parameters.AddWithValue("@path", path);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }

        }

        /// <summary>
        /// 检查指定的类型和规格规则组合是否已存在
        /// 用于防止同一类型下重复使用相同的规格规则
        /// </summary>
        /// <param name="conn">MySQL连接对象</param>
        /// <param name="type">总装类型</param>
        /// <param name="specRule">规格规则</param>
        /// <param name="samePath">额外的SQL WHERE条件（如排除当前路径）</param>
        /// <param name="path">路径参数值</param>
        /// <returns>true表示存在重复，false表示不重复</returns>
        private bool CheckTypeAndSpecRuleDuplicate(MySqlConnection conn, string type, string specRule, string samePath, string path)
        {
            string sql = $"SELECT COUNT(*) FROM StandardAssembliesTable WHERE Type = @type AND SpecRule = @specRule{samePath}";
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@type", type);
                cmd.Parameters.AddWithValue("@specRule", specRule);
                if (!string.IsNullOrEmpty(samePath))
                    cmd.Parameters.AddWithValue("@path", path);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }
    }
}
