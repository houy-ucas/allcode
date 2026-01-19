using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace ParametricGenerationServer.Services
{
    /// <summary>
    /// 配置文件设置服务实现类
    /// 通过Windows API从INI文件读取标准模型路径和保存路径配置
    /// 支持自动创建递增序号的文件夹以避免覆盖
    /// </summary>
    public class ConfigSettingService : IConfigSettingService
    {
        /// <summary>
        /// 加载生成模型的保存路径
        /// 从SaveSetting.ini读取基础路径并创建带序号的子文件夹
        /// </summary>
        /// <param name="dirName">型号规格文件夹名称</param>
        /// <returns>完整保存路径，如果路径已存在则添加递增序号</returns>
        public string LoadSavePath(string dirName)
        {
            string savePath = "";
            try
            {
                //获取程序运行目录
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                //构建INI配置文件路径
                string iniPath = Path.Combine(exeDir, "SaveSetting.ini");
                if (File.Exists(iniPath))
                { 
                    //从INI文件读取基础保存路径
                    savePath = ReadValue(iniPath, "Setting", "SavePath");
                    //组合基础路径和规格文件夹名称，并获取递增路径
                    savePath = GetIncrementedFolderPath(Path.Combine(savePath, dirName));
                    //如果路径是绝对路径，则创建目录
                    if (Path.IsPathRooted(savePath))
                        Directory.CreateDirectory(savePath);
                }
            }
            catch
            {

            }
            return savePath;

        }

        /// <summary>
        /// 加载标准装配模型的存放路径
        /// 从SaveSetting.ini读取标准模型库根目录
        /// </summary>
        /// <returns>标准装配模型文件夹路径</returns>
        public string LoadStandardAssemblyPath()
        {
            string standardAssemblyPath = "";
            try
            {
                //获取程序运行目录
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                //构建INI配置文件路径
                string iniPath = Path.Combine(exeDir, "SaveSetting.ini");
                if (File.Exists(iniPath))
                {
                    //从INI文件读取标准装配体路径
                    standardAssemblyPath = ReadValue(iniPath, "Setting", "StandardAssemblyPath");
                }
            }
            catch
            {

            }
            return standardAssemblyPath;
        }

  

        /// <summary>
        /// 获取递增序号的文件夹路径
        /// 防止覆盖已有文件，每次生成带序号后缀的新目录
        /// </summary>
        /// <param name="basePath">基础路径</param>
        /// <returns>不冲突的新路径，如"路径_1"、"路径_2"等</returns>
        private string GetIncrementedFolderPath(string basePath)
        {
            //如果基础路径不存在，直接返回
            if (!Directory.Exists(basePath)) return basePath;
            int counter = 1;
            string newPath;
            //循环检查带序号的路径是否存在
            do
            {
                newPath = $"{basePath}_{counter}";
                counter++;
            } while (Directory.Exists(newPath));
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
        /// 调用Windows API读取指定节和键的值
        /// </summary>
        /// <param name="filePath">INI文件完整路径</param>
        /// <param name="section">节名称</param>
        /// <param name="key">键名称</param>
        /// <param name="defaultValue">默认值，读取失败时返回</param>
        /// <returns>读取到的配置值字符串</returns>
        private string ReadValue(string filePath, string section, string key, string defaultValue = "")
        {
            //定义缓冲区大小
            const int bufferSize = 255;
            //创建字符串构建器接收结果
            var sb = new StringBuilder(bufferSize);
            //调用Windows API读取INI文件
            GetPrivateProfileString(section, key, defaultValue, sb, bufferSize, filePath);
            return sb.ToString();
        }

        /// <summary>
        /// 写入INI文件配置值
        /// 调用Windows API写入指定节和键的值
        /// </summary>
        /// <param name="filePath">INI文件完整路径</param>
        /// <param name="section">节名称</param>
        /// <param name="key">键名称</param>
        /// <param name="value">要写入的配置值</param>
        private void WriteValue(string filePath, string section, string key, string value)
        {
            //调用Windows API写入INI文件
            WritePrivateProfileString(section, key, value, filePath);
        }
    }
}
