using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using ParametricGenerator.Models;
using ParametricGenerator.Services;
using ParametricGenerator.Views;
using SqlHelper.Models;
using SqlHelper.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using MessageBox = System.Windows.MessageBox;

namespace ParametricGenerator.ViewModels
{
    /// <summary>
    /// 参数编辑窗口视图模型类
    /// 负责加载装配体参数列表并发送HTTP请求到ParametricGenerationServer
    /// 处理变量编辑结果的显示和错误提示
    /// 实现异步HTTP通信和JSON序列化/反序列化
    /// </summary>
    class ParameterViewModel : ObservableObject
    {
        //数据库操作服务（查询装配体参数表）
        private IDatabase _database;
        //配置服务（读取/保存服务器地址）
        private IConfigSettingService _configSettingService;
        //依赖注入容器（用于创建Loading窗口）
        private IServiceProvider _serviceProvider;
        //变量编辑结果显示服务（将服务器响应同步到UI）
        private IShowVariableEditResultService _showVariableEditResultService;

        /// <summary>
        /// 服务器地址（HTTP请求目标URL）
        /// 从ServerSetting.ini加载，用户可在界面修改
        /// </summary>
        public string ServerUrl { get; set; }

        //HTTP请求数据对象（将发送到服务器）
        private RequestModel requestModel;
        
        /// <summary>
        /// 装配体类型（由MainViewModel传入）
        /// 对应数据库表名前缀，例如"TypeA"
        /// </summary>
        public string AssemblyType { get; set; }
        
        /// <summary>
        /// 装配体规格（由MainViewModel传入）
        /// 对应数据库表名后缀，例如"Spec01"
        /// </summary>
        public string Specification { get; set; }

        //参数信息集合私有字段
        private ObservableCollection<ParameterInfo> parameterInfos;
        
        /// <summary>
        /// 参数变量信息集合（绑定到DataGrid）
        /// 每行显示一个变量：部件路径、变量名、变量值、编辑结果
        /// </summary>
        public ObservableCollection<ParameterInfo> ParameterInfos { get => parameterInfos; set { parameterInfos = value; OnPropertyChanged(); } }

        /// <summary>
        /// 生成参数化装配模型命令（异步）
        /// 绑定到界面生成按钮，执行HTTP POST请求
        /// </summary>
        public AsyncRelayCommand<Window> CreateParametricAssemblyCommand { get; }

        /// <summary>
        /// 参数窗口加载命令
        /// 绑定到窗口Loaded事件，自动加载参数列表
        /// </summary>
        public RelayCommand ParameterWindowLoadedCommand { get; }

        /// <summary>
        /// 构造函数：通过依赖注入初始化服务并配置命令绑定
        /// </summary>
        /// <param name="database">数据库操作服务</param>
        /// <param name="configSettingService">配置服务</param>
        /// <param name="serviceProvider">服务提供者</param>
        /// <param name="showVariableEditResultService">结果显示服务</param>
        public ParameterViewModel(IDatabase database, IConfigSettingService configSettingService, IServiceProvider serviceProvider,
            IShowVariableEditResultService showVariableEditResultService)
        {
            _showVariableEditResultService = showVariableEditResultService;
            _serviceProvider = serviceProvider;
            _database = database;
            _configSettingService = configSettingService;
            //绑定异步命令到HTTP请求方法
            CreateParametricAssemblyCommand = new AsyncRelayCommand<Window>(CreateParametricAssembly);
            //绑定窗口加载命令
            ParameterWindowLoadedCommand = new RelayCommand(ParameterWindowLoaded);
            //加载服务器地址配置
            ServerUrl = _configSettingService.LoadServerPath();
        }

        /// <summary>
        /// 参数窗口加载事件处理
        /// 窗口显示时自动调用，加载装配体参数列表
        /// </summary>
        public void ParameterWindowLoaded()
        {
            LoadParameterInfos();
        }

        /// <summary>
        /// 从数据库加载装配体参数信息
        /// 流程：
        /// 1. 根据AssemblyType和Specification构建表名（例如"TypeA_Spec01"）
        /// 2. 查询数据库获取所有部件和变量数据
        /// 3. 构建ParameterInfos集合（绑定到DataGrid）
        /// 4. 构建requestModel对象（准备发送到服务器）
        /// </summary>
        public void LoadParameterInfos()
        {
            try
            {
                //步骤1：构建表名
                string tableName = $"{AssemblyType}_{Specification}";
                ParameterInfos = new ObservableCollection<ParameterInfo>();
                List<OccurrenceSqlModel> occurrenceSqlModels;
                string resultInfo;
                //步骤2：查询数据库表
                int result = _database.LoadAssemblyTableAndSpecificationTable(tableName, out occurrenceSqlModels, out resultInfo);
                switch (result)
                {
                    case 0:
                        //步骤3：查找顶层装配（ID=1, ParentID=null）
                        var topAssembly = occurrenceSqlModels.Where((o) => o.ID == 1 && o.ParentID == null).ToList();
                        if (topAssembly.Count == 1)
                        {
                            string topAssemblyPath = $"{AssemblyType}_{Specification}\\{topAssembly[0].OccurrenceName}";
                            //步骤4：创建requestModel对象
                            requestModel = new RequestModel() { StandardAssemblyPath = topAssemblyPath, Type = AssemblyType, Spec = Specification };
                            List<OccurrenceModel> occurrences = new List<OccurrenceModel>();
                            //步骤5：遍历所有部件，构建UI数据和请求数据
                            foreach (var occurrenceSqlModel in occurrenceSqlModels)
                            {
                                OccurrenceModel occurrenceModel = new OccurrenceModel();
                                List<VariableModel> variables = new List<VariableModel>();
                                for (int i = 0; i < occurrenceSqlModel.Variables.Count; i++)
                                {
                                    ParameterInfo parameterInfo = null;
                                    VariableModel variableModel = new VariableModel()
                                    {
                                        VariableName = occurrenceSqlModel.Variables[i].DisplayName,
                                        VariableValue = occurrenceSqlModel.Variables[i].Value
                                    };
                                    string occPath = $"{AssemblyType}_{Specification}\\{occurrenceSqlModel.OccurrenceName}";
                                    //第一行变量：包含完整部件信息（ID, ParentID, 路径等）
                                    if (i == 0)
                                    {
                                        occurrenceModel.Path = occPath;
                                        parameterInfo = new ParameterInfo()
                                        {
                                            ID = occurrenceSqlModel.ID,
                                            ParentID = occurrenceSqlModel.ParentID,
                                            OccurrenceName = occurrenceSqlModel.OccurrenceName,
                                            OccurrencePath = occPath,
                                            VariableModel = variableModel
                                        };
                                    }
                                    //其余行变量：只包含变量信息
                                    else
                                    {
                                        parameterInfo = new ParameterInfo()
                                        {
                                            OccurrencePath = occPath,
                                            VariableModel = variableModel
                                        };
                                    }
                                    variables.Add(variableModel);
                                    //添加到UI绑定集合
                                    ParameterInfos.Add(parameterInfo);
                                }
                                occurrenceModel.Variables = variables;
                                if (occurrenceModel.Variables.Count > 0)
                                    occurrences.Add(occurrenceModel);
                            }
                            //设置请求模型的部件列表
                            requestModel.Occurrences = occurrences;
                        }

                        break;
                    case -1:
                        MessageBox.Show($"{resultInfo}", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"参数信息加载错误，{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }


        }

        /// <summary>
        /// 生成参数化装配体模型（异步方法）
        /// 流程：
        /// 1. 保存服务器地址到配置文件
        /// 2. 显示Loading窗口，禁用主窗口
        /// 3. 将requestModel序列化为JSON
        /// 4. 发送HTTP POST请求到服务器
        /// 5. 解析响应JSON，更新变量编辑结果到UI
        /// 6. 关闭Loading窗口，显示成功/失败消息
        /// </summary>
        /// <param name="currentWindow">当前参数窗口</param>
        public async Task CreateParametricAssembly(Window currentWindow)
        {
            //步骤1：保存服务器地址到配置文件
            _configSettingService.SaveServerPath(ServerUrl);
            //步骤2：显示Loading窗口
            var loadingWindow = _serviceProvider.GetRequiredService<LoadingWindow>();
            currentWindow.IsEnabled = false;
            loadingWindow.Owner = currentWindow;
            loadingWindow.Show();
            //步骤3：序列化请求数据为JSON
            string jsonString = JsonConvert.SerializeObject(requestModel);
            //步骤4：发送HTTP POST请求
            using (var client = new HttpClient())
            {
                try
                {
                    //设置5分钟超时
                    client.Timeout = TimeSpan.FromMinutes(5);
                    var content = new StringContent(jsonString, Encoding.UTF8, "application/json");
                    //发送POST请求到服务器
                    HttpResponseMessage response = await client.PostAsync(ServerUrl, content);
                    //确保HTTP状态码为成功（200-299）
                    response.EnsureSuccessStatusCode();
                    //步骤5：读取响应内容
                    string result = await response.Content.ReadAsStringAsync();

                    if (loadingWindow.IsLoaded)
                        loadingWindow.Close();
                    ResponseModel responseModel = null;
                    try
                    {
                        //步骤6：反序列化JSON响应为ResponseModel对象
                        responseModel = JsonConvert.DeserializeObject<ResponseModel>(result);
                    }
                    catch (JsonException jsonEx)
                    {
                        MessageBox.Show("返回数据解析失败：" + jsonEx.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                    //步骤7：根据服务器状态显示结果
                    if (responseModel?.Status == "success")
                    {
                        //更新变量编辑结果到UI
                        _showVariableEditResultService.ShowVariableEditResult(parameterInfos, responseModel.Occurrences);
                        MessageBox.Show("修改成功");
                    }
                    else
                    {
                        MessageBox.Show($"修改失败：{responseModel?.Result ?? "未知错误"}", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (TaskCanceledException ex)
                {
                    //超时异常处理
                    if (loadingWindow.IsLoaded)
                        loadingWindow.Close();
                    MessageBox.Show($"请求超时，请稍后重试。\n详细信息:{ex.Message}", "超时", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                catch (HttpRequestException ex)
                {
                    //网络连接异常处理
                    if (loadingWindow.IsLoaded)
                        loadingWindow.Close();
                    MessageBox.Show($"无法连接到服务器，请检查网络或服务器是否启动。\n详细信息:{ex.Message}", "网络错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch (Exception ex)
                {
                    //其他异常处理
                    if (loadingWindow.IsLoaded)
                        loadingWindow.Close();
                    MessageBox.Show("请求过程中发生错误：" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            //恢复窗口可用状态
            currentWindow.IsEnabled = true;
        }

    }
}
