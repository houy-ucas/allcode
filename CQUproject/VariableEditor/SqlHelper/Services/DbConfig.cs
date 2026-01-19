using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SqlHelper.Services
{
    /// <summary>
    /// 数据库配置类
    /// 静态类，提供全局的MySQL数据库连接字符串配置
    /// 该连接字符串会在用户测试连接成功后被动态更新
    /// </summary>
    public static class DbConfig
    {
        /// <summary>
        /// MySQL数据库连接字符串
        /// 包含服务器地址、端口、数据库名、用户名和密码
        /// 默认连接到本地MySQL服务器的sys数据库
        /// 格式：Server=地址;Port=端口;Database=库名;User=用户;Password=密码;
        /// </summary>
        public static string ConnectionString = "Server=127.0.0.1;Port=3306;Database=sys;User=root;Password=root;";
    }
}
