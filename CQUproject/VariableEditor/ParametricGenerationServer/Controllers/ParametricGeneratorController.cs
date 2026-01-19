using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using ParametricGenerationServer.Models;
using ParametricGenerationServer.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGenerationServer.Controllers
{
    /// <summary>
    /// 参数化模型生成控制器
    /// 提供REST API接口接收HTTP请求并调用CAD服务生成参数化装配模型
    /// 路由：POST /api/ParametricGenerator
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ParametricGeneratorController : ControllerBase
    {
        //配置服务：读取INI配置文件
        private IConfigSettingService _configSettingService;
        //总装创建服务：执行CAD操作生成模型
        private ICreateAssemblyService _createAssemblyService;
        //日志记录器：记录请求和操作日志
        private ILogger<ParametricGeneratorController> _logger;
        
        /// <summary>
        /// 线程同步锁对象
        /// 确保同一时刻只处理一个模型生成请求，避免CAD操作冲突
        /// </summary>
        private static readonly object _lockObj = new object();

        /// <summary>
        /// 构造函数：通过依赖注入初始化服务
        /// </summary>
        /// <param name="configSettingService">配置服务接口</param>
        /// <param name="createAssemblyService">总装创建服务接口</param>
        /// <param name="logger">日志记录器，泛型参数指定日志所属控制器</param>
        public ParametricGeneratorController(IConfigSettingService configSettingService,ICreateAssemblyService createAssemblyService,
            ILogger<ParametricGeneratorController> logger)
        {
            _logger = logger; 
            _configSettingService = configSettingService; 
            _createAssemblyService = createAssemblyService;
        }


        /// <summary>
        /// 创建参数化总装模型API接口
        /// 接收JSON格式的请求数据，生成参数化CAD模型和STEP文件
        /// 请求方法：POST
        /// 请求路径：/api/ParametricGenerator
        /// </summary>
        /// <param name="requestData">请求体JSON对象，包含型号规格、部件路径、变量修改信息</param>
        /// <returns>IActionResult响应对象，包含生成状态和结果信息</returns>
        [HttpPost]
        public IActionResult CreateParametricAssemblyModel([FromBody] object requestData)
        {
            lock (_lockObj) //加锁：多个请求排队处理，防止并发CAD操作冲突
            {
                try
                {
                    //将JSON对象反序列化为RequestModel
                    var requestModel = JsonConvert.DeserializeObject<RequestModel>(requestData.ToString());
                    if (requestModel != null)
                    {
                        _logger.LogInformation($"接收到{requestModel.Type}_{requestModel.Spec}模型生成请求");
                        string resultInfo;
                        //加载保存路径：根据型号规格创建保存文件夹
                        string savePath = _configSettingService.LoadSavePath($"{requestModel.Type}_{requestModel.Spec}");
                        //加载标准模型库路径
                        string standardAssemblyPath = _configSettingService.LoadStandardAssemblyPath();
                        //验证路径是否有效
                        if (!Directory.Exists(standardAssemblyPath)|| !Directory.Exists(savePath))
                        {
                            _logger.LogError ($"{requestModel.Type}_{requestModel.Spec}标准模型放置路径不存在或总装文件保存路径不合法存在");
                            return Ok(new ResponseModel
                            {
                                Status = "error",
                                Result = "标准模型放置路径不存在或总装文件保存路径不合法存在。",
                                Occurrences = null
                            });
                        }

                        _logger.LogInformation($"开始生成{requestModel.Type}_{requestModel.Spec}模型");
                        //调用CAD服务：生成参数化模型
                        //参数：部件变量集合、标准模型完整路径、保存路径、结果信息
                        int result = _createAssemblyService.CreateAssemblyModel(requestModel.Occurrences,Path.Combine (standardAssemblyPath, requestModel.StandardAssemblyPath), savePath, out resultInfo);
                        
                        //构建响应对象
                        ResponseModel responseModel = new ResponseModel() { Occurrences = requestModel.Occurrences, Result = resultInfo, Status = result == 0 ? "success" : "error" };
                        return Ok(responseModel);//将响应对象转为JSON并返回给客户端
                    }
                    else
                    {
                        _logger.LogError($"{requestModel.Type}_{requestModel.Spec}请求对象格式错误");
                        return Ok(new ResponseModel
                        {
                            Status = "error",
                            Result = "请求对象格式错误。",
                            Occurrences = null
                        });
                    }

                }
                catch (Exception ex)
                {
                    //捕获异常并记录日志
                    _logger.LogError($"{ex.Message}");
                    return Ok(new ResponseModel
                    {
                        Status = "error",
                        Result = ex.Message,
                        Occurrences = null
                    });
                }
            }
          
        }

      
    }
}
