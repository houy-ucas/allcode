using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace ParametricGenerator.Services
{
    /// <summary>
    /// 配置文件设置服务实现类
    /// 通过Windows API读写INI格式配置文件
    /// 管理ParametricGenerationServer的连接地址
    /// </summary>
    class ConfigSettingService : IConfigSettingService
    {
        /// <summary>
        /// 从ServerSetting.ini加载服务器路径
        /// INI文件位置：程序所在目录\ServerSetting.ini
        /// 配置格式：[Setting]节下的ServerPath键
        /// </summary>
        /// <returns>服务器URL地址，失败返回空字符串</returns>
        public string LoadServerPath()
        {
            string serverPath = "";
            try
            {
                //获取程序根目录
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string iniPath = Path.Combine(exeDir, "ServerSetting.ini");
                //读取INI文件中的ServerPath键值
                if (File.Exists(iniPath))
                    serverPath = ReadValue(iniPath, "Setting", "ServerPath");
            }
            catch
            {
                //静默处理异常，返回空字符串
            }
            return serverPath;
        }

        /// <summary>
        /// 保存服务器路径到ServerSetting.ini
        /// 用户修改服务器地址后持久化保存
        /// </summary>
        /// <param name="serverPath">要保存的服务器URL地址</param>
        public void SaveServerPath(string serverPath)
        {
            try
            {
                //步骤1：获取程序所在的文件夹路径
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                //步骤2：拼接配置文件的完整路径
                string iniPath = Path.Combine(exeDir, "ServerSetting.ini");
                //步骤3：如果配置文件存在，就写入服务器地址
                if (File.Exists(iniPath))
                    WriteValue(iniPath, "Setting", "ServerPath", serverPath);
            }
            catch
            {
                //静默处理异常
            }

        }


        /// <summary>
        /// Windows API：从INI文件读取字符串值
        /// kernel32.dll导出函数
        /// </summary>
        [DllImport("kernel32")]
        private static extern int GetPrivateProfileString(string section, string key, string def,
       StringBuilder retVal, int size, string filePath);

        /// <summary>
        /// Windows API：向INI文件写入字符串值
        /// kernel32.dll导出函数
        /// </summary>
        [DllImport("kernel32")]
        private static extern long WritePrivateProfileString(string section, string key,
            string val, string filePath);

        /// <summary>
        /// 读取INI文件中的键值
        /// 封装Windows API调用，处理缓冲区和字符串转换
        /// </summary>
        /// <param name="filePath">INI文件完整路径</param>
        /// <param name="section">节名称（例如：Setting）</param>
        /// <param name="key">键名称（例如：ServerPath）</param>
        /// <param name="defaultValue">默认值（键不存在时返回）</param>
        /// <returns>读取到的字符串值</returns>
        private string ReadValue(string filePath, string section, string key, string defaultValue = "")
        {
            const int bufferSize = 255;
            var sb = new StringBuilder(bufferSize);
            GetPrivateProfileString(section, key, defaultValue, sb, bufferSize, filePath);
            return sb.ToString();
        }

        /// <summary>
        /// 写入INI文件键值对
        /// 封装Windows API调用
        /// </summary>
        /// <param name="filePath">INI文件完整路径</param>
        /// <param name="section">节名称</param>
        /// <param name="key">键名称</param>
        /// <param name="value">要写入的值</param>
        private void WriteValue(string filePath, string section, string key, string value)
        {
            WritePrivateProfileString(section, key, value, filePath);
        }
    }
}
