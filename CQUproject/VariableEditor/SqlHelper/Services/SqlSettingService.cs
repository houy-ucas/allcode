using MySqlConnector;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace SqlHelper.Services
{
    /// <summary>
    /// 数据库设置服务实现类
    /// 负责从 SqlSetting.ini 文件读取和保存MySQL数据库连接配置
    /// 包括服务器地址、端口、数据库名、用户名和密码
    /// </summary>
    public class SqlSettingService : ISqlSettingService
    {
        /// <summary>
        /// 加载数据库设置
        /// 从 SqlSetting.ini 文件读取所有数据库连接参数
        /// </summary>
        /// <param name="serverPath">输出服务器地址（如127.0.0.1或localhost）</param>
        /// <param name="port">输出MySQL端口号（默认3306）</param>
        /// <param name="database">输出数据库名称</param>
        /// <param name="userName">输出数据库用户名</param>
        /// <param name="password">输出数据库密码</param>
        public void LoadSqlSetting(out string serverPath, out string port, out string database, out string userName, out string password)
        {
            //初始化所有输出参数为空字符串
            serverPath = "";
            port = "";
            database = "";
            userName = "";
            password = "";
            try
            {
                //获取程序所在目录
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                //拼接配置文件完整路径
                string iniPath = Path.Combine(exeDir, "SqlSetting.ini");
                //如果配置文件存在则读取各项配置
                if (File.Exists(iniPath))
                {
                    serverPath = ReadValue(iniPath, "Setting", "server");
                    database = ReadValue(iniPath, "Setting", "database");
                    port = ReadValue(iniPath, "Setting", "Port");
                    userName = ReadValue(iniPath, "Setting", "userName");
                    password = ReadValue(iniPath, "Setting", "password");
                }
            }
            catch
            {
                //捕获异常但不处理，返回空字符串
            }
        }

        /// <summary>
        /// 保存数据库设置
        /// 将所有数据库连接参数写入 SqlSetting.ini 文件
        /// </summary>
        /// <param name="serverPath">服务器地址（如127.0.0.1或localhost）</param>
        /// <param name="port">MySQL端口号（默认3306）</param>
        /// <param name="database">数据库名称</param>
        /// <param name="userName">数据库用户名</param>
        /// <param name="password">数据库密码</param>
        public void SaveSqlSetting(string serverPath, string port, string database, string userName, string password)
        {
            try
            {
                //获取程序所在目录
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                //拼接配置文件完整路径
                string iniPath = Path.Combine(exeDir, "SqlSetting.ini");
                //分别写入各项配置
                WriteValue(iniPath, "Setting", "server", serverPath);
                WriteValue(iniPath, "Setting", "port", port);
                WriteValue(iniPath, "Setting", "database", database);
                WriteValue(iniPath, "Setting", "userName", userName);
                WriteValue(iniPath, "Setting", "password", password);
            }
            catch
            {
                //捕获异常但不处理
            }

        }

        /// <summary>
        /// Windows API函数：从INI文件读取字符串值
        /// </summary>
        [DllImport("kernel32")]
        private static extern int GetPrivateProfileString(string section, string key, string def,
       StringBuilder retVal, int size, string filePath);

        /// <summary>
        /// Windows API函数：向INI文件写入字符串值
        /// </summary>
        [DllImport("kernel32")]
        private static extern long WritePrivateProfileString(string section, string key,
            string val, string filePath);

        /// <summary>
        /// 读取INI文件中的配置值
        /// 调用Windows API读取指定节、键的值
        /// </summary>
        /// <param name="filePath">INI文件完整路径</param>
        /// <param name="section">节名称，如Setting</param>
        /// <param name="key">键名称，如server、database等</param>
        /// <param name="defaultValue">默认值，当读取失败时返回</param>
        /// <returns>读取到的配置值字符串</returns>
        private string ReadValue(string filePath, string section, string key, string defaultValue = "")
        {
            //定义缓冲区大小为255字符
            const int bufferSize = 255;
            //创建字符串构建器接收读取结果
            var sb = new StringBuilder(bufferSize);
            //调用Windows API读取INI文件
            GetPrivateProfileString(section, key, defaultValue, sb, bufferSize, filePath);
            return sb.ToString();
        }

        /// <summary>
        /// 写入INI文件配置值
        /// 调用Windows API写入指定节、键的值
        /// </summary>
        /// <param name="filePath">INI文件完整路径</param>
        /// <param name="section">节名称，如Setting</param>
        /// <param name="key">键名称，如server、database等</param>
        /// <param name="value">要写入的配置值</param>
        private void WriteValue(string filePath, string section, string key, string value)
        {
            //调用Windows API写入INI文件
            WritePrivateProfileString(section, key, value, filePath);
        }

    }
}
