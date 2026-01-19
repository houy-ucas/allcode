using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using VariableEditor.Services;
using VariableEditor.ViewModels;
using VariableEditor.Views;
using SqlHelper.Services;
using CommunityToolkit.Mvvm.Messaging;

namespace VariableEditor
{
    /// <summary>
    /// 应用程序入口类
    /// 负责配置依赖注入容器并启动主窗口
    /// </summary>
    public partial class App : Application
    {
        //依赖注入服务提供者容器
        private IServiceProvider _serviceProvider;

        /// <summary>
        /// 应用程序启动时执行
        /// 配置DI容器，注册所有服务和窗口，解析并显示主窗口
        /// </summary>
        /// <param name="e">启动事件参数</param>
        protected override void OnStartup(StartupEventArgs e)
        {
            //步骤1：创建服务集合容器
            var services = new ServiceCollection();
            //步骤2：配置所有依赖注入服务
            ConfigureServices(services);
            //步骤3：构建服务提供者
            _serviceProvider = services.BuildServiceProvider();

            //步骤4：从容器解析主窗口并设置DataContext
            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            mainWindow.DataContext = _serviceProvider.GetRequiredService<MainViewModel>();
            //步骤5：显示主窗口
            mainWindow.Show();
        }

        /// <summary>
        /// 配置依赖注入服务
        /// 注册所有窗口、ViewModel和业务服务到DI容器
        /// </summary>
        /// <param name="services">服务集合容器</param>
        private void ConfigureServices(IServiceCollection services)
        {
            //注册主窗口
            services.AddTransient<MainWindow>();
            //注册函数向导窗口和ViewModel
            services.AddTransient<FunctionWizardWindow>();
            services.AddTransient<FunctionWizardSecondStepWindow>();
            services.AddTransient<FunctionWizardSecondStepViewModel>();
            //注册范围规则窗口和ViewModel
            services.AddTransient<RangeRuleWindow>();
            services.AddTransient<RangeRuleViewModel>();
            services.AddTransient<FunctionWizardViewModel>();
            //注册进度窗口和ViewModel
            services.AddTransient<ProgressWindow>();
            services.AddTransient<ProgressViewModel>();
            //注册SQL设置窗口和ViewModel（来自SqlHelper项目）
            services.AddTransient<SqlHelper.Views.SqlSettingWindow>();
            services.AddTransient<SqlHelper.ViewModels.SqlSettingViewModel>();
            //注册替换Occurrence窗口和ViewModel
            services.AddTransient<ReplaceOccurrenceViewModel>();
            services.AddTransient<ReplaceOccurrenceWindow>();

            //注册主视图模型
            services.AddTransient<MainViewModel>();
            //注册创建规格窗口和ViewModel
            services.AddTransient<CreateSpecificationWindow>();
            services.AddTransient<CreateSpecificationViewModel>();
            //注册业务服务接口和实现类
            services.AddTransient<ICreateNewSpecificationService,CreateNewSpecificationService>();
            services.AddTransient<IWriteToVariableService, WriteToVariableService>();
            services.AddTransient<ILoadVariableListService, LoadVariableListService>();
            services.AddTransient<IGetFunctions, FunctionAnalysisService>();
            services.AddTransient<IAllOccurrencesLoadService, AllOccurrenceLoadService>();
            services.AddTransient<IFormulaAnalysisService, FormulaAnalysisService>();
            services.AddTransient<ICreateDimensionHighLightService, CreateDimensionHighLightService>();
            services.AddTransient<IRangeLimitAnalysisService, RangeLimitAnalysisService>();
            //注册SqlHelper项目的服务接口
            services.AddTransient<SqlHelper.Services.ISqlSettingService, SqlHelper.Services.SqlSettingService>();
            services.AddTransient<IDatabase, SqlHelper.Services.MySqlDatabase>();
            //注册规格规则分析服务
            services.AddTransient<ISpecificationRuleAnalysisService, SpecificationRuleAnalysisService>();
            services.AddTransient<IPropertyHandlerService, PropertyHandlerService>();
            services.AddTransient<IReplaceOccurrenceService, ReplaceOccurrenceService>();

            //注册单例消息服务（用于组件间通信）
            services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);
            services.AddSingleton<IRegisterMessageService, RegisterMessageService>();
           
        }
    }
}
