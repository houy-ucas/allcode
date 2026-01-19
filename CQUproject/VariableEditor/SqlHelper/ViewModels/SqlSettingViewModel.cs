using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SqlHelper.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace SqlHelper.ViewModels
{
    /// <summary>
    /// 数据库设置视图模型
    /// 处理数据库连接配置界面的业务逻辑
    /// 包含连接参数绑定和测试连接功能
    /// </summary>
  public  class SqlSettingViewModel : ObservableObject
    {
        //SQL配置服务：负责INI文件读写
        private ISqlSettingService _sqlSettingService;
        //MySQL数据库服务：负责连接测试和数据库操作
        private IDatabase _mysqlDatabase;

        private string serverPath;
        private string port;
        private string database;
        private string userName;
        private string password;

        /// <summary>
        /// 服务器路径
        /// </summary>
        public string ServerPath { get => serverPath; set { serverPath = value; OnPropertyChanged(); } }
        /// <summary>
        /// 端口
        /// </summary>
        public string Port { get => port; set { port = value; OnPropertyChanged(); } }
        /// <summary>
        /// 数据库名称
        /// </summary>
        public string Database
        {
            get => database; set
            {
                database = value;
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 用户名
        /// </summary>
        public string UserName
        {
            get => userName; set
            {
                userName = value;
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 密码
        /// </summary>
        public string Password
        {
            get => password; set
            {
                password = value;
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 测试数据库连接命令
        /// 绑定到UI的"测试连接"按钮
        /// </summary>
        public RelayCommand SqlConnectTestCommand { get; }

        /// <summary>
        /// 构造函数：初始化数据库设置视图模型
        /// 通过依赖注入获取服务实例并加载已保存的配置
        /// </summary>
        /// <param name="sqlSettingService">SQL配置服务接口实例</param>
        /// <param name="mysqlDatabase">MySQL数据库服务接口实例</param>
        public SqlSettingViewModel(ISqlSettingService sqlSettingService,IDatabase mysqlDatabase)
        {
            SqlConnectTestCommand = new RelayCommand(SqlConnectTest);
            _sqlSettingService = sqlSettingService;
            _mysqlDatabase = mysqlDatabase;

        }

        /// <summary>
        /// 执行数据库连接测试
        /// 使用当前配置参数尝试连接MySQL数据库
        /// 连接成功后保存配置并更新全局连接字符串
        /// </summary>
        public void SqlConnectTest()
        {
            try
            {
                string result;
                //构建MySQL连接字符串格式：server=地址;port=端口;database=库名;user=用户;password=密码
                string connString = $"server={serverPath};port={port};database={database};" +
                    $"user={userName};password={password};";
                //调用数据库服务检查连接是否成功
                bool success = _mysqlDatabase.SqlConnectCheck(connString, out result);
                //显示测试结果
                if (success)
                {
                    //连接成功：显示成功消息
                    MessageBox.Show(result, "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    //将配置保存到INI文件
                    _sqlSettingService.SaveSqlSetting(ServerPath, Port, Database, UserName, Password);
                    //更新全局静态连接字符串配置供其他模块使用
                    DbConfig.ConnectionString = $"Server={ServerPath};Port={Port};Database={Database};" +
               $"User={UserName};Password={Password};";
                }
                else
                {
                    //连接失败：显示错误消息
                    MessageBox.Show(result, "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                //捕获异常：显示错误详情
                MessageBox.Show($"测试错误+{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
           
        }
    }
}
