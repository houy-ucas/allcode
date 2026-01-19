using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace ConfigSetting.Services
{
    /// <summary>
    /// 配置设置服务实现类
    /// 负责从SaveSetting.ini文件读取和写入配置信息
    /// </summary>
    class ConfigSettingService : IConfigSettingService
    {
        /// <summary>
        /// 加载配置路径
        /// 从SaveSetting.ini文件中读取指定配置项的值
        /// </summary>
        /// <param name="configName">配置项名称，如SavePath或StandardAssemblyPath</param>
        /// <returns>配置路径字符串，如果读取失败则返回空字符串</returns>
        public string LoadSettingPath(string configName)
        {
            string savePath = "";
            try
            {
                //获取程序所在目录
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                //拼接配置文件完整路径
                string iniPath = Path.Combine(exeDir, "SaveSetting.ini");
                //如果配置文件存在则读取
                if (File.Exists(iniPath))
                {
                    savePath = ReadValue(iniPath, "Setting", configName);
                }
            }
            catch
            {
                //捕获异常但不处理，返回空字符串
            }
            return savePath;

        }

        /// <summary>
        /// 保存配置路径
        /// 将指定配置项的值写入SaveSetting.ini文件
        /// </summary>
        /// <param name="configName">配置项名称，如SavePath或StandardAssemblyPath</param>
        /// <param name="newPath">要保存的新路径值</param>
        public void SaveSettingPath(string configName, string newPath)
        {
            //获取程序所在目录
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            //拼接配置文件完整路径
            string iniPath = Path.Combine(exeDir, "SaveSetting.ini");
            //写入配置值
            WriteValue(iniPath, "Setting", configName, newPath);
        }

        /// <summary>
        /// 获取递增的文件夹路径
        /// 如果指定路径已存在，则在路径后添加递增数字后缀，确保路径唯一
        /// </summary>
        /// <param name="basePath">基础路径</param>
        /// <returns>唯一的文件夹路径，如果基础路径不存在则直接返回，否则返回添加数字后缀的路径</returns>
        private string GetIncrementedFolderPath(string basePath)
        {
            //如果目录不存在，直接返回原路径
            if (!Directory.Exists(basePath)) return basePath;
            //计数器初始化为1
            int counter = 1;
            string newPath;
            //循环查找不存在的路径
            do
            {
                //在基础路径后添加下划线和数字
                newPath = $"{basePath}_{counter}";
                counter++;
            } while (Directory.Exists(newPath)); //如果路径仍存在则继续递增
            return newPath;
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
        /// <param name="key">键名称，如SavePath</param>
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
        /// <param name="key">键名称，如SavePath</param>
        /// <param name="value">要写入的配置值</param>
        private void WriteValue(string filePath, string section, string key, string value)
        {
            //调用Windows API写入INI文件
            WritePrivateProfileString(section, key, value, filePath);
        }
    }
}
