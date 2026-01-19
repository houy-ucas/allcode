using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi.Models;
using ParametricGenerationServer.Services;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

//服务注入配置

namespace ParametricGenerationServer
{
    /// <summary>
    /// ASP.NET Core启动配置类
    /// 配置依赖注入、日志记录和HTTP请求管道
    /// </summary>
    public class Startup
    {
        /// <summary>
        /// 构造函数：初始化配置对象
        /// </summary>
        /// <param name="configuration">应用程序配置接口</param>
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }
     
        /// <summary>
        /// 应用程序配置属性
        /// </summary>
        public IConfiguration Configuration { get; }

        /// <summary>
        /// 配置服务容器
        /// 注册依赖注入服务和日志提供程序
        /// 运行时自动调用此方法
        /// </summary>
        /// <param name="services">服务集合</param>
        public void ConfigureServices(IServiceCollection services)
        {
            //配置日志：清除默认提供程序，使用Serilog
            services.AddLogging(loggingBuilder =>
            {
                loggingBuilder.ClearProviders();
                loggingBuilder.AddSerilog(Log.Logger);
            });
            //注册业务服务：配置文件读取服务
            services.AddTransient<IConfigSettingService, ConfigSettingService>();
            //注册业务服务：总装模型创建服务
            services.AddTransient<ICreateAssemblyService, CreateAssemblyService>();
            //注册业务服务：部件保存服务
            services.AddTransient<ISaveChangePartsService, SaveChangePartsService>();
            //注册MVC控制器
            services.AddControllers();
        }

        /// <summary>
        /// 配置HTTP请求处理管道
        /// 设置中间件和路由
        /// 运行时自动调用此方法
        /// </summary>
        /// <param name="app">应用程序构建器</param>
        /// <param name="env">Web宿主环境</param>
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                //开发环境：显示详细错误页面
                app.UseDeveloperExceptionPage();
            }

            //启用路由中间件
            app.UseRouting();

            //配置端点路由：映射控制器
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }
    }
}
