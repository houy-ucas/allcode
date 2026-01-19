using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using ParametricGenerator.Models;
using ParametricGenerator.Views;
using SqlHelper.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace ParametricGenerator.ViewModels
{
    /// <summary>
    /// 主窗口视图模型类
    /// 负责从数据库加载装配体类型和规格列表
    /// 处理数据库设置、数据刷新和参数窗口打开逻辑
    /// 实现MVVM模式的ViewModel层
    /// </summary>
    class MainViewModel : ObservableObject
    {
        /// <summary>
        /// 服务接口
        /// </summary>
        private ISqlSettingService _sqlSettingService;
        private IServiceProvider _serviceProvider;
        private IDatabase _database;

        //存放“机床型号+规格”的列表数据
        private ObservableCollection<DatabaseInfo> databaseInfos;
        private DatabaseInfo selectedDatabaseInfo;
        private string selectedSpecification;

        /// <summary>
        /// 刷新命令
        /// </summary>
        public RelayCommand RefreshCommand { get; }
        /// <summary>
        /// 数据库设置命令
        /// </summary>
        public RelayCommand<Window> SqlSettingCommand { get; }
        /// <summary>
        /// 模型生成命令
        /// </summary>
        public RelayCommand<Window> CreateAssemblyCommand { get; }
        /// <summary>
        /// 查询出的数据库信息集合
        /// </summary>
        public ObservableCollection<DatabaseInfo> DatabaseInfos
        {
            get => databaseInfos; set
            {
                databaseInfos = value;

                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 选中的数据库对象
        /// Setter：当选中类型变化时，自动选择该类型下的第一个规格
        /// </summary>
        public DatabaseInfo SelectedDatabaseInfo
        {
            get => selectedDatabaseInfo; set
            {
                selectedDatabaseInfo = value;
                if ( selectedDatabaseInfo?.Specifications.Count > 0)
                    SelectedSpecification = selectedDatabaseInfo.Specifications[0];
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 选中的规格字符串
        /// 绑定到第二个ComboBox，显示当前类型下的规格选项
        /// </summary>
        public string SelectedSpecification { get => selectedSpecification; set { selectedSpecification = value; OnPropertyChanged(); } }

        /// <summary>
        /// 构造函数：通过依赖注入初始化服务并配置命令绑定
        /// </summary>
        /// <param name="serviceProvider">服务提供者（用于创建子窗口）</param>
        /// <param name="database">数据库操作服务</param>
        /// <param name="sqlSettingService">SQL配置服务</param>
        public MainViewModel(IServiceProvider serviceProvider, IDatabase database, ISqlSettingService sqlSettingService)
        {
            _database = database;
            _serviceProvider = serviceProvider;
            _sqlSettingService = sqlSettingService;
            //初始化命令绑定
            SqlSettingCommand = new RelayCommand<Window>(SqlSetting);
            CreateAssemblyCommand = new RelayCommand<Window>(CreateAssembly);
            RefreshCommand = new RelayCommand(Refresh);
            //加载初始数据
            LoadStandardAssemblyInfos();
        }
        
        /// <summary>
        /// 刷新数据：重新从数据库加载装配体类型和规格列表
        /// 绑定到RefreshCommand
        /// </summary>
        public void Refresh()
        {
            LoadStandardAssemblyInfos();
        }
        
        /// <summary>
        /// 打开参数编辑窗口并生成装配体模型
        /// 流程：
        /// 1. 验证用户是否选择了类型和规格
        /// 2. 创建ParameterViewModel并传递类型和规格
        /// 3. 打开ParameterWindow作为模态对话框
        /// </summary>
        /// <param name="currentWindow">当前主窗口（用于设置Owner）</param>
        public void CreateAssembly(Window currentWindow)
        {
            try
            {
                if (SelectedDatabaseInfo == null)
                {
                    MessageBox.Show($"请选择正确的总装类型与规格", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                //从DI容器获取ParameterViewModel
                var _parameterViewModel = _serviceProvider.GetRequiredService<ParameterViewModel>();
                //传递用户选择的类型和规格
                _parameterViewModel.AssemblyType = SelectedDatabaseInfo.Type;
                _parameterViewModel.Specification = selectedSpecification;
                //获取参数窗口并设置DataContext
                var _parameterWindow = _serviceProvider.GetRequiredService<ParameterWindow>();
                _parameterWindow.DataContext = _parameterViewModel;
                _parameterWindow.Owner = currentWindow;
                _parameterWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                //以模态对话框方式显示
                _parameterWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"生成模型错误，{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
          
        }

        /// <summary>
        /// 打开数据库设置窗口（SqlHelper项目的SqlSettingWindow）
        /// 允许用户配置MySQL连接参数
        /// </summary>
        /// <param name="currentWindow">当前主窗口（用于设置Owner）</param>
        public void SqlSetting(Window currentWindow)
        {
            try
            {
                var _sqlSettingViewModel = _serviceProvider.GetRequiredService<SqlHelper.ViewModels.SqlSettingViewModel>();
                var _sqlSettingWindow = _serviceProvider.GetRequiredService<SqlHelper.Views.SqlSettingWindow>();
                _sqlSettingWindow.DataContext = _sqlSettingViewModel;
                _sqlSettingWindow.Owner = currentWindow;
                _sqlSettingWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                _sqlSettingWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"数据库设置窗口启动错误，{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }

        /// <summary>
        /// 从数据库加载装配体类型和规格列表
        /// 流程：
        /// 1. 读取SQL配置文件（SqlSetting.ini）
        /// 2. 测试数据库连接
        /// 3. 查询装配体类型和规格表（Type, Spec字段）
        /// 4. 按Type分组，对Spec去重，生成DatabaseInfo列表
        /// 5. 绑定到UI并选中第一项
        /// </summary>
        private void LoadStandardAssemblyInfos()
        {
            try
            {
                //步骤1：读取SQL配置
                string connectResult, server, port, databaseStr, userName, password;
                _sqlSettingService.LoadSqlSetting(out server, out port, out databaseStr, out userName, out password);
                //步骤2：构建连接字符串并测试连接
                SqlHelper.Services.DbConfig.ConnectionString = $"Server={server};Port={port};Database={databaseStr};" +
                $"User={userName};Password={password};";
                if (!_database.SqlConnectCheck(DbConfig.ConnectionString, out connectResult))
                {
                    MessageBox.Show($"数据库连接失败：{connectResult}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                //步骤3：查询装配体类型和规格
                DatabaseInfos = new ObservableCollection<DatabaseInfo>();
                List<(string Type, string Spec)> results;
                string resultStr;
                int result = _database.GetAssemblyTypesAndSpecifications(out results, out resultStr);
                switch (result)
                {
                    case 0:
                        //步骤4：使用LINQ按Type分组并对Spec去重
                        var grouped = results
                            .GroupBy(r => r.Type)
                            .Select(g => new
                            {
                                Type = g.Key,
                                Specs = g.Select(x => x.Spec).Distinct().ToList()
                            })
                            .ToList();
                        //步骤5：构建DatabaseInfo集合
                        foreach (var item in grouped)
                        {
                            DatabaseInfo databaseInfo = new DatabaseInfo() { Type = item.Type };
                            foreach (var spec in item.Specs)
                            {
                                databaseInfo.Specifications.Add(spec);
                            }
                            DatabaseInfos.Add(databaseInfo);

                        }
                        //自动选中第一项
                        if (DatabaseInfos.Count > 0)
                            SelectedDatabaseInfo = DatabaseInfos[0];
                        break;
                    case -1:
                        MessageBox.Show($"{resultStr}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                        break;
                }
            }
            catch (Exception ex )
            {
                MessageBox.Show($"加载数据表错误{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
           
        }
    }
}
