using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ConfigSetting.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using MessageBox = System.Windows.MessageBox;

namespace ConfigSetting.ViewModels
{
    /// <summary>
    /// 主窗口视图模型
    /// 负责管理配置界面的数据和命令，实现标准装配模型路径和保存路径的配置功能
    /// </summary>
    class MainViewModel : ObservableObject
    {
        //标准装配模型路径
        private string standardAssemblyModelPath;
        //保存路径
        private string savePath;

        /// <summary>
        /// 选择保存路径命令
        /// 点击后打开文件夹浏览对话框选择保存路径
        /// </summary>
        public RelayCommand SelectSavePathCommand { get; }

        /// <summary>
        /// 选择标准装配模型路径命令
        /// 点击后打开文件夹浏览对话框选择标准模型库路径
        /// </summary>
        public  RelayCommand SelectStandardAssemblyModelPathCommand { get; }

        /// <summary>
        /// 保存配置命令
        /// 点击后将当前配置写入SaveSetting.ini文件
        /// </summary>
        public RelayCommand SaveCommand { get; }

        /// <summary>
        /// 标准装配模型路径属性
        /// 绑定到界面显示和编辑标准模型库的位置
        /// </summary>
        public string StandardAssemblyModelPath { get => standardAssemblyModelPath; set { standardAssemblyModelPath = value; OnPropertyChanged(); } }

        /// <summary>
        /// 保存路径属性
        /// 绑定到界面显示和编辑生成模型的保存位置
        /// </summary>
        public string SavePath { get => savePath; set { savePath = value; OnPropertyChanged(); } }

        /// <summary>
        /// 构造函数
        /// 初始化所有命令并从配置文件加载已保存的路径信息
        /// </summary>
        public MainViewModel()
        {
            //初始化选择保存路径命令
            SelectSavePathCommand = new RelayCommand(SelectSavePath);
            //初始化选择标准模型路径命令
            SelectStandardAssemblyModelPathCommand = new RelayCommand(SelectStandardAssemblyModelPath);
            //初始化保存配置命令
            SaveCommand = new RelayCommand(SaveConfig);
            //创建配置服务实例
            IConfigSettingService configSettingService = new ConfigSettingService();
            //从配置文件加载保存路径
            SavePath= configSettingService.LoadSettingPath("SavePath");
            //从配置文件加载标准模型路径
            StandardAssemblyModelPath = configSettingService.LoadSettingPath("StandardAssemblyPath");
        }

        /// <summary>
        /// 保存配置到文件
        /// 将当前设置的保存路径和标准模型路径写入SaveSetting.ini文件
        /// </summary>
        public void SaveConfig()
        {
            try
            {
                //创建配置服务实例
                IConfigSettingService configSettingService = new ConfigSettingService();
                //保存保存路径配置
                configSettingService.SaveSettingPath("SavePath", SavePath);
                //保存标准模型路径配置
                configSettingService.SaveSettingPath("StandardAssemblyPath", StandardAssemblyModelPath);
                //显示成功提示
                MessageBox.Show($"成功保存配置文件", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                //显示错误提示
                MessageBox.Show($"保存配置文件错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            
        }

        /// <summary>
        /// 选择保存路径
        /// 打开文件夹浏览对话框让用户选择新的保存路径
        /// </summary>
        public void SelectSavePath()
        {
            //打开文件夹选择对话框
            string browserPath = SelectNewSpacifiactionPath();
            //如果用户选择了路径则更新SavePath属性
            if (!string.IsNullOrEmpty(browserPath))
                SavePath = browserPath;
        }

        /// <summary>
        /// 选择标准装配模型路径
        /// 打开文件夹浏览对话框让用户选择标准模型库的存放位置
        /// </summary>
        public void SelectStandardAssemblyModelPath()
        {
            //打开文件夹选择对话框
            string browserPath = SelectNewSpacifiactionPath();
            //如果用户选择了路径则更新StandardAssemblyModelPath属性
            if (!string.IsNullOrEmpty(browserPath))
                StandardAssemblyModelPath = browserPath;
        }

        /// <summary>
        /// 打开文件夹浏览对话框选择路径
        /// 通用方法供选择保存路径和标准模型路径使用
        /// </summary>
        /// <returns>用户选择的文件夹路径，如果取消选择或发生错误则返回空字符串</returns>
        private string SelectNewSpacifiactionPath()
        {
            string browserPath = "";
            try
            {
                //创建并显示文件夹浏览对话框
                using (var dialog = new FolderBrowserDialog())
                {
                    //如果用户点击确定按钮
                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        //获取用户选择的路径
                        browserPath = dialog.SelectedPath;
                    }
                }
            }
            catch (Exception ex)
            {
                //显示错误提示
                MessageBox.Show($"选择路径错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return browserPath;
        }
    }
}
