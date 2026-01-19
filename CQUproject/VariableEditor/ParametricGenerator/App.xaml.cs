using Microsoft.Extensions.DependencyInjection;
using ParametricGenerator.Services;
using ParametricGenerator.ViewModels;
using ParametricGenerator.Views;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace ParametricGenerator
{
    /// <summary>
    /// WPF应用程序入口类
    /// 负责依赖注入容器的配置和主窗口的启动
    /// 使用Microsoft.Extensions.DependencyInjection实现服务注册
    /// </summary>
    public partial class App : Application
    {
        //依赖注入服务提供者（全局容器）
        private IServiceProvider _serviceProvider;

        /// <summary>
        /// 应用程序启动事件处理
        /// 执行流程：
        /// 1. 创建服务集合（ServiceCollection）
        /// 2. 注册所有服务和ViewModels（ConfigureServices）
        /// 3. 构建服务提供者（BuildServiceProvider）
        /// 4. 从容器解析主窗口和ViewModel并显示
        /// </summary>
        /// <param name="e">启动参数（命令行参数等）</param>
        protected override void OnStartup(StartupEventArgs e)
        {
            //步骤1：创建服务集合容器
            var services = new ServiceCollection();
            ConfigureServices(services);

            //步骤2：生成服务提供者（DI容器）
            _serviceProvider = services.BuildServiceProvider();

            //步骤3：从容器解析主窗口和ViewModel，设置DataContext，显示窗口
            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            mainWindow.DataContext = _serviceProvider.GetRequiredService<MainViewModel>();
            mainWindow.Show();

        }

        /// <summary>
        /// 配置依赖注入服务
        /// 注册所有窗口、ViewModel和业务服务
        /// 使用Transient生命周期：每次请求都创建新实例
        /// </summary>
        /// <param name="services">服务集合容器</param>
        private void ConfigureServices(IServiceCollection services)
        {
            //注册主窗口和ViewModel
            services.AddTransient<MainWindow>();
            services.AddTransient<MainViewModel>();
            //注册参数编辑窗口和ViewModel
            services.AddTransient<ParameterWindow>();
            services.AddTransient<ParameterViewModel>();
            //注册加载提示窗口
            services.AddTransient<LoadingWindow>();
            //注册SqlHelper项目的数据库设置窗口和服务
            services.AddTransient<SqlHelper.Views.SqlSettingWindow>();
            services.AddTransient<SqlHelper.ViewModels.SqlSettingViewModel>();
            services.AddTransient<SqlHelper.Services.ISqlSettingService, SqlHelper.Services.SqlSettingService>();
            services.AddTransient<SqlHelper.Services.IDatabase, SqlHelper.Services.MySqlDatabase>();
            //注册业务服务
            services.AddTransient<IShowVariableEditResultService, ShowVariableEditResultService>();
            services.AddTransient<IConfigSettingService, ConfigSettingService>();
        }
    }
}
