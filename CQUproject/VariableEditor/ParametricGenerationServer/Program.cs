using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

//参数化生成服务器入口
namespace ParametricGenerationServer
{
    /// <summary>
    /// ASP.NET Core应用程序入口类
    /// 配置和启动Web Host，集成Serilog日志记录
    /// </summary>
    public class Program
    {
        /// <summary>
        /// 应用程序主入口方法
        /// 配置Serilog日志并启动Web服务器
        /// </summary>
        /// <param name="args">命令行参数</param>
        public static void Main(string[] args)
        {
            //配置日志：每天滚动生成新的日志文件
            Log.Logger = new LoggerConfiguration()
           .MinimumLevel.Information()
           .WriteTo.File("parametricGenerationServerLog.txt", rollingInterval: RollingInterval.Day)
           .CreateLogger();
            //构建并运行Web Host
            CreateHostBuilder(args).Build().Run();
        }

        /// <summary>
        /// 创建Web Host构建器
        /// 配置默认设置和Startup类
        /// </summary>
        /// <param name="args">命令行参数</param>
        /// <returns>IHostBuilder实例</returns>
        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
            .UseSerilog() //使用Serilog替换默认日志
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>(); //指定Startup配置类
                });
    }
}
