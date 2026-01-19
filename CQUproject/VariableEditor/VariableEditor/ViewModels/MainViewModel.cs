using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using SqlHelper.Models;
using SqlHelper.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using VariableEditor.Models;
using VariableEditor.Services;
using VariableEditor.Views;
using AdvancedWpfTreeGrid;

namespace VariableEditor.ViewModels
{
    /// <summary>
    /// 主窗口ViewModel类
    /// 管理Solid Edge装配体的加载、变量编辑、规格创建、部件替换等核心功能,是整个应用程序的主要业务逻辑控制器
    /// </summary>
    class MainViewModel : ObservableObject
    {
        //装配体部件加载服务,用于递归加载装配体结构树
        private IAllOccurrencesLoadService _allOccurrencesLoadService;
        //变量列表加载服务,用于从Solid Edge加载6种类型的变量
        private ILoadVariableListService _loadVariableListService;
        //变量写入服务,用于将编辑后的变量写回Solid Edge
        private IWriteToVariableService _writeToVariableService;
        //公式分析服务,用于验证变量公式的正确性
        private IFormulaAnalysisService _formulaAnalysisService;
        //尺寸高亮服务,用于在CAD界面中高亮显示选中的变量
        private ICreateDimensionHighLightService _createDimensionHighLightService;
        //范围限制分析服务,用于验证和生成变量范围限制
        private IRangeLimitAnalysisService _rangeLimitAnalysisService;
        //服务提供者,用于依赖注入
        private IServiceProvider _serviceProvider;
        //SQL设置服务,用于配置数据库连接
        private ISqlSettingService _sqlSettingService;
        //数据库访问接口,用于保存和加载装配体变量数据
        private IDatabase _database;
        //规格规则分析服务,用于解析和验证规格规则表达式
        private ISpecificationRuleAnalysisService _specificationRuleAnalysisService;
        //属性处理服务,用于读写Solid Edge自定义属性
        private IPropertyHandlerService _propertyHandlerService;
        /// <summary>
        /// 当前打开的Solid Edge装配体文档对象
        /// </summary>
        private SolidEdgeAssembly.AssemblyDocument assemblyDocument;
        //装配体树结构视图模型集合,用于显示部件层级关系
        private ObservableCollection<OccurrenceSqlModel> treeViewModel = new ObservableCollection<OccurrenceSqlModel>();
        //是否在选中变量时在CAD界面高亮显示该变量
        private bool isHighLightVariable;
        //装配体类型(从自定义属性读取)
        private string assemblyType;
        //装配体规格名称(从自定义属性读取)
        private string assemblySpecification;
        //装配体规格规则表达式(从自定义属性读取)
        private string assemblySpecificationRule;
        //树结构中当前选中的节点
        private OccurrenceSqlModel selectedNode;
        //关键变量集合,显示在右侧DataGrid中
        private ObservableCollection<dynamic> keyVariables = new ObservableCollection<dynamic>();
        //规格规则的左侧表达式
        private string leftSpecificationRule;
        //规格规则的右侧表达式
        private string rightSpecificationRule;
        //规格规则的比较运算符
        private string selectedOperation;
        /// <summary>
        /// DataGrid中当前选中的变量对象
        /// 可能是OccurrenceModel、VariableTypeModel或VariableModel
        /// </summary>
        private object selectedModel;
        //树形表格的根数据模型
        TreeGridDataModel rootModel;
        //树形表格的扁平化数据存储
        private TreeGridFlatStore flatModel;

        public TreeGridDataModel RootModel { get => rootModel; set => rootModel = value; }
        public TreeGridFlatStore FlatModel { get => flatModel; set { flatModel = value; OnPropertyChanged(); } }
        /// <summary>
        /// 加载命令
        /// </summary>
        public RelayCommand LoadVariableTableCommand { get; }
        /// <summary>
        /// 保存到数据库命令
        /// </summary>
        public RelayCommand SaveToSqlCommand { get; }

        /// <summary>
        /// 替换部件命令
        /// </summary>
        public RelayCommand<Window> ReplaceSelectedOccurrenceCommand { get; }

        /// <summary>
        /// DataGrid中当前选中的对象
        /// 当选中不同层级的节点时,自动提取对应的变量集合显示在KeyVariables中,并触发高亮显示
        /// </summary>
        public object SelectedModel
        {
            get => selectedModel; set
            {
                selectedModel = value;
                if (selectedModel != null)
                {
                    //如果选中的是部件节点,直接获取其SqlModel的变量集合
                    if (selectedModel is OccurrenceModel)
                        KeyVariables = ((OccurrenceModel)selectedModel).SqlModel.Variables;
                    //如果选中的是变量类型节点,获取父节点(部件)的变量集合
                    else if (selectedModel is VariableTypeModel)
                        KeyVariables = ((OccurrenceModel)((dynamic)selectedModel).ParentNode).SqlModel.Variables;
                    //如果选中的是具体变量,获取祖父节点(部件)的变量集合
                    else
                        KeyVariables = ((OccurrenceModel)((dynamic)selectedModel).ParentNode.ParentNode).SqlModel.Variables;
                }
                //如果启用了高亮功能,则高亮显示选中的变量
                if (isHighLightVariable)
                    HighLightDimensionVariable();
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 数据库设置命令
        /// </summary>
        public RelayCommand<Window> SqlSettingCommand { get; }


        /// <summary>
        /// 函数向导命令
        /// </summary>
        public RelayCommand<Window> FunctionWizardCommand { get; }
        /// <summary>
        /// 写入变量命令
        /// </summary>
        public AsyncRelayCommand<Window> WriteToVariableListCommand { get; }
        /// <summary>
        /// 变量范围设置命令
        /// </summary>
        public RelayCommand<Window> VariableRangeSettingCommand { get; }
        /// <summary>
        /// 新建规格命令
        /// </summary>
        public RelayCommand<Window> CreateSpecificationCommand { get; }
        /// <summary>
        /// 变量校验命令
        /// </summary>
        public RelayCommand VariableCheckCommand { get; }

        /// <summary>
        /// 是否选中时高亮变量
        /// </summary>
        public bool IsHighLightVariable
        {
            get => isHighLightVariable; set
            {
                isHighLightVariable = value;
                if (!isHighLightVariable)
                    _createDimensionHighLightService.ClearDimensionHighLight(assemblyDocument, lastSelectedDim);
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 树结构模型
        /// </summary>
        public ObservableCollection<OccurrenceSqlModel> TreeViewModel { get => treeViewModel; set { treeViewModel = value; OnPropertyChanged(); } }
        /// <summary>
        /// 总装类型
        /// </summary>
        public string AssemblyType { get => assemblyType; set { assemblyType = value; OnPropertyChanged(); } }
        /// <summary>
        /// 总装规格
        /// </summary>
        public string AssemblySpecification { get => assemblySpecification; set { assemblySpecification = value; OnPropertyChanged(); } }
        /// <summary>
        /// 总装规格规则
        /// </summary>
        public string AssemblySpecificationRule { get => assemblySpecificationRule; set { assemblySpecificationRule = value; OnPropertyChanged(); } }
        /// <summary>
        /// 选中的数据库对象
        /// </summary>
        public OccurrenceSqlModel SelectedNode
        {
            get => selectedNode; set
            {
                selectedNode = value;
                if (selectedNode != null)
                    KeyVariables = (dynamic)selectedNode.Variables;
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 运算符
        /// </summary>
        public string[] Operations { get; } = { "", ">", ">=", "=", "<", "<=" };
        /// <summary>
        /// 关键变量集合
        /// </summary>
        public ObservableCollection<dynamic> KeyVariables { get => keyVariables; set { keyVariables = value; OnPropertyChanged(); } }
        /// <summary>
        /// 右侧规格规则
        /// </summary>
        public string RightSpecificationRule { get => rightSpecificationRule; set { rightSpecificationRule = value; OnPropertyChanged(); } }
        /// <summary>
        /// 左侧规格规则
        /// </summary>
        public string LeftSpecificationRule { get => leftSpecificationRule; set { leftSpecificationRule = value; OnPropertyChanged(); } }
        /// <summary>
        /// 选择的运算符
        /// </summary>
        public string SelectedOperation { get => selectedOperation; set { selectedOperation = value; OnPropertyChanged(); } }

        public MainViewModel(IAllOccurrencesLoadService allOccurrencesLoadService, ILoadVariableListService loadVariableListService,
            IWriteToVariableService writeToVariableService, IServiceProvider serviceProvider, IFormulaAnalysisService formulaAnalysisService,
            ICreateDimensionHighLightService createDimensionHighLightService, IRangeLimitAnalysisService rangeLimitAnalysisService,
            ISqlSettingService sqlSettingService, IDatabase mysqlDatabase, ISpecificationRuleAnalysisService specificationRuleAnalysisService,
            IPropertyHandlerService propertyHandlerService
            )
        {
            _propertyHandlerService = propertyHandlerService;
            _specificationRuleAnalysisService = specificationRuleAnalysisService;
            _database = mysqlDatabase;
            _sqlSettingService = sqlSettingService;
            _rangeLimitAnalysisService = rangeLimitAnalysisService;
            _createDimensionHighLightService = createDimensionHighLightService;
            _formulaAnalysisService = formulaAnalysisService;
            _allOccurrencesLoadService = allOccurrencesLoadService;
            _loadVariableListService = loadVariableListService;
            _writeToVariableService = writeToVariableService;
            _serviceProvider = serviceProvider;
            CreateSpecificationCommand = new RelayCommand<Window>(CreateSpecification);
            LoadVariableTableCommand = new RelayCommand(LoadVariableTable);
            FunctionWizardCommand = new RelayCommand<Window>(FunctionWizard);
            WriteToVariableListCommand = new AsyncRelayCommand<Window>(WriteToVariableList);
            VariableRangeSettingCommand = new RelayCommand<Window>(VariableRangeSetting);
            VariableCheckCommand = new RelayCommand(VariableCheck);
            SaveToSqlCommand = new RelayCommand(SaveToSql);
            SqlSettingCommand = new RelayCommand<Window>(SqlSetting);
            ReplaceSelectedOccurrenceCommand = new RelayCommand<Window>(ReplaceSelectedOccurrence);
            string server, port, database, userName, password;
            _sqlSettingService.LoadSqlSetting(out server, out port, out database, out userName, out password);
            DbConfig.ConnectionString = $"Server={server};Port={port};Database={database};" +
             $"User={userName};Password={password};";
        }

        //上一次选中并高亮的尺寸对象,用于清除旧的高亮
        private SolidEdgeFrameworkSupport.Dimension lastSelectedDim = null;

        /// <summary>
        /// 保存到数据库方法
        /// 验证规格规则表达式,将装配体结构和变量数据保存到MySQL数据库,并更新Solid Edge自定义属性
        /// </summary>
        public void SaveToSql()
        {
            try
            {
                if (!string.IsNullOrEmpty(selectedOperation)) //运算符不为空,需要验证规则表达式
                {
                    //校验左侧公式的语法和变量名
                    if (!RuleFormulaCheck(LeftSpecificationRule, "左公式"))
                        return;
                    //校验右侧公式的语法和变量名
                    if (!RuleFormulaCheck(RightSpecificationRule, "右公式"))
                        return;
                    //组合完整的规格规则表达式
                    AssemblySpecificationRule = $"({LeftSpecificationRule}) {SelectedOperation} ({RightSpecificationRule})";
                }
                else if (string.IsNullOrEmpty(LeftSpecificationRule) && string.IsNullOrEmpty(RightSpecificationRule)) //公式全为空
                {
                    //清空规格规则
                    AssemblySpecificationRule = "";
                }
                else
                {
                    MessageBox.Show($"未指定规则比较条件", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                if (treeViewModel?.Count > 0)
                {
                    //验证机床类型是否已设置
                    if (string.IsNullOrEmpty(assemblyType))
                    {
                        MessageBox.Show($"未指定机床类型", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    //验证机床规格是否已设置
                    if (string.IsNullOrEmpty(assemblySpecification))
                    {
                        MessageBox.Show($"未指定机床规格", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    string connectResult;
                    //测试数据库连接
                    if (_database.SqlConnectCheck(DbConfig.ConnectionString, out connectResult))
                    {
                        string resultInfo;
                        //调用数据库服务创建装配体表并保存数据
                        int result = _database.CreateAssemblyTable(treeViewModel[0], AssemblyType, AssemblySpecification, AssemblySpecificationRule, out resultInfo);
                        switch (result)
                        {
                            case 0://保存成功
                                //将机床类型和规格写入Solid Edge自定义属性
                                _propertyHandlerService.SetPropertyValue(assemblyDocument, "AssemblyType", AssemblyType);
                                _propertyHandlerService.SetPropertyValue(assemblyDocument, "AssemblySpec", AssemblySpecification);
                                MessageBox.Show($"保存成功", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                                break;
                            case -1://保存失败
                                MessageBox.Show($"{resultInfo}", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                                break;
                        }
                    }
                    else
                    {
                        MessageBox.Show($"数据库连接失败：{connectResult}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                else
                {
                    MessageBox.Show($"请先加载总装模型", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }

            }

            catch (Exception ex)
            {
                MessageBox.Show($"保存到数据库错误：{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }

        /// <summary>
        /// 在CAD界面高亮显示尺寸变量
        /// 当选中一个变量时,在Solid Edge界面中高亮显示对应的尺寸标注
        /// </summary>
        private void HighLightDimensionVariable()
        {
            try
            {
                //如果选中的是变量对象,则高亮显示
                if (selectedModel != null && selectedModel is VariableModel variableModel)
                {
                    //调用高亮服务创建高亮效果
                    _createDimensionHighLightService.CreateDimensionHighLight(variableModel, ref lastSelectedDim);
                }
                else
                {
                    //清除上一次的高亮显示
                    _createDimensionHighLightService.ClearDimensionHighLight(assemblyDocument, lastSelectedDim);
                }
            }
            catch
            {

            }

        }


        /// <summary>
        /// 变量校验方法
        /// 校验选中变量的公式语法和范围限制是否正确
        /// </summary>
        public void VariableCheck()
        {
            try
            {
                //将选中对象转换为变量模型
                VariableModel variableModel = selectedModel as VariableModel;
                bool checkResult = false;
                if (variableModel != null)
                {
                    //获取变量所属的部件对象
                    OccurrenceModel occurrenceModel = variableModel.ParentNode.ParentNode as OccurrenceModel;
                    string result;
                    //校验公式语法和变量名有效性
                    checkResult = _formulaAnalysisService.FormulaCheck(variableModel.Formula, "", occurrenceModel.TopOccurrenceModel.AllVariableNames, out result);
                    if (!checkResult)
                    {
                        MessageBox.Show(result, "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    //校验范围限制的语法(支持离散值和连续范围两种格式)
                    if (!_rangeLimitAnalysisService.AnalysisDiscreteLimit(variableModel.Range, variableModel.Unit) && !_rangeLimitAnalysisService.AnalysisRangeLimit(variableModel.Range, variableModel.Unit))
                    {
                        MessageBox.Show($"范围设置：语法错误", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    checkResult = true;
                }
                if (checkResult)
                    MessageBox.Show($"校验成功", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"校验错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }

        }
        /// <summary>
        /// 规则公式校验方法
        /// 验证规格规则表达式的语法和变量名有效性
        /// </summary>
        /// <param name="formula">待校验的规则公式字符串</param>
        /// <param name="formulaName">公式名称(用于错误提示中标识是左公式还是右公式)</param>
        /// <returns>校验通过返回true,否则返回false并显示错误信息</returns>
        private bool RuleFormulaCheck(string formula, string formulaName)
        {
            bool checkResult = true;
            string result;
            //验证公式是否为空
            if (string.IsNullOrEmpty(formula))
            {
                MessageBox.Show($"{formulaName}为空", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            //如果装配体树已加载,则校验公式
            if (flatModel.Count > 0)
            {
                //调用公式分析服务验证公式,传入所有变量名用于检查
                checkResult = _formulaAnalysisService.FormulaCheck(formula, formulaName, ((dynamic)flatModel[0]).AllVariableNames, out result);
                //如果有错误信息则显示
                if (!string.IsNullOrEmpty(result))
                    MessageBox.Show(result, "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            else
            {
                checkResult = false;
                MessageBox.Show($"总装模型不存在", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return checkResult;
        }
        /// <summary>
        /// 创建新规格方法
        /// 保存当前装配体,收集关键变量,打开创建规格窗口,创建成功后加载新规格装配体并恢复关键变量标记
        /// </summary>
        /// <param name="currentWindow">主窗口对象,用于设置对话框的Owner</param>
        public void CreateSpecification(Window currentWindow)
        {
            try
            {
                //保存当前装配体的完整路径
                string currentAssemblyFullName = assemblyDocument.FullName;
                //验证机床类型是否已设置
                if (string.IsNullOrEmpty(AssemblyType)) //该型号不存在
                {
                    MessageBox.Show($"模型型号未设置，请先设置模型型号", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                //检查装配体是否有未保存的修改
                if (assemblyDocument.Dirty)
                {
                    //提示用户保存
                    if (MessageBox.Show($"新增规格前需要先保存当前模型，是否进行保存？", "提示", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
                        assemblyDocument.Save();
                    else
                        return;
                }
                List<string> allKeyVariables = new List<string>();
                GetAllKeyVariables(flatModel[0].ChildNodes, allKeyVariables);
                TreeViewModel.Clear();
                var _createSpecificationViewModel = _serviceProvider.GetRequiredService<CreateSpecificationViewModel>();
                _createSpecificationViewModel.AssemblyOldFullName = currentAssemblyFullName;
                _createSpecificationViewModel.AllVariableNames = (RootModel[0] as OccurrenceModel)?.AllVariableNames;
                _createSpecificationViewModel.AssemblyNewName = Path.GetFileName(currentAssemblyFullName);
                _createSpecificationViewModel.AssemblyType = AssemblyType;
                var _createSpecificationWindow = _serviceProvider.GetRequiredService<CreateSpecificationWindow>();
                _createSpecificationWindow.DataContext = _createSpecificationViewModel;
                _createSpecificationWindow.Owner = currentWindow;
                _createSpecificationWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                _createSpecificationWindow.ShowDialog();
                if (_createSpecificationViewModel.Success)  //新建规格成功
                {
                    string newSpecificationFileName = _createSpecificationViewModel.NewSpecificationPath;
                    assemblyDocument = assemblyDocument.Application.Documents.Open(newSpecificationFileName);
                    AssemblySpecification = _createSpecificationViewModel.NewSpecificationName;
                    AssemblyType = _createSpecificationViewModel.AssemblyType;
                    _propertyHandlerService.SetPropertyValue(assemblyDocument, "AssemblyType", AssemblyType);
                    _propertyHandlerService.SetPropertyValue(assemblyDocument, "AssemblySpec", AssemblySpecification);
                    LoadVariableTable();
                    AssemblySpecification = _createSpecificationViewModel.NewSpecificationName;
                    AssemblyType = _createSpecificationViewModel.AssemblyType;
                    LeftSpecificationRule = _createSpecificationViewModel.LeftSpecificationRule;
                    RightSpecificationRule = _createSpecificationViewModel.RightSpecificationRule;
                    SelectedOperation = _createSpecificationViewModel.SelectedOperation;
                    AddKeyVariables((OccurrenceModel)flatModel[0], flatModel[0].ChildNodes, allKeyVariables);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"新建规格错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 递归获取所有关键变量方法
        /// 遍历装配体树的所有节点,收集标记为关键变量的变量名称(用于新建规格时保留关键变量标记)
        /// </summary>
        /// <param name="childNodes">当前层级的子节点集合</param>
        /// <param name="allKeyVariables">用于存储所有关键变量名称的列表</param>
        private void GetAllKeyVariables(ObservableCollection<TreeGridNode> childNodes, List<string> allKeyVariables)
        {
            foreach (var childNode in childNodes)
            {
                //如果是变量类型节点,检查其下的变量
                if (childNode is VariableTypeModel variableType)
                {
                    if (variableType.ChildNodes?.Count > 0)
                    {
                        foreach (var variable in variableType.ChildNodes)
                        {
                            VariableModel variableModel = variable as VariableModel;
                            //如果变量被标记为关键变量且尚未添加到列表中,则添加
                            if (variableModel.IsKeyVariable && !allKeyVariables.Contains(variableModel.DisplayName))
                                allKeyVariables.Add(variableModel.DisplayName);
                        }
                    }
                }
                else
                {
                    //如果是部件节点,递归处理其子节点
                    OccurrenceModel occurrenceModel = childNode as OccurrenceModel;
                    if (occurrenceModel != null)
                    {
                        GetAllKeyVariables(occurrenceModel.ChildNodes, allKeyVariables);
                    }
                }
            }
        }
        /// <summary>
        /// 递归添加关键变量标记方法
        /// 根据关键变量名称列表,在新加载的装配体树中恢复变量的关键变量标记(用于新建规格后恢复关键变量状态)
        /// </summary>
        /// <param name="parentOccurrence">父部件对象</param>
        /// <param name="childNodes">当前层级的子节点集合</param>
        /// <param name="allKeyVariables">包含所有关键变量名称的列表</param>
        private void AddKeyVariables(OccurrenceModel parentOccurrence, ObservableCollection<TreeGridNode> childNodes, List<string> allKeyVariables)
        {

            foreach (var childNode in childNodes)
            {
                //如果是变量类型节点,检查其下的变量
                if (childNode is VariableTypeModel variableType)
                {
                    if (variableType.ChildNodes?.Count > 0)
                    {
                        foreach (var variable in variableType.ChildNodes)
                        {
                            VariableModel variableModel = variable as VariableModel;
                            //如果变量名在关键变量列表中,则标记为关键变量
                            if (allKeyVariables.Contains(variableModel.DisplayName))
                                variableModel.IsKeyVariable = true;

                        }
                    }
                }
                else
                {
                    //如果是部件节点,递归处理其子节点
                    OccurrenceModel occurrenceModel = childNode as OccurrenceModel;
                    if (occurrenceModel != null)
                    {
                        AddKeyVariables(occurrenceModel, occurrenceModel.ChildNodes, allKeyVariables);
                    }
                }
            }
        }

        /// <summary>
        /// 替换选中的部件方法
        /// 打开部件替换窗口,允许用户选择新的零件或装配体文件替换当前选中的部件
        /// </summary>
        /// <param name="currentWindow">主窗口对象,用于设置对话框的Owner</param>
        public void ReplaceSelectedOccurrence(Window currentWindow)
        {
            try
            {
                //将选中对象转换为部件模型
                OccurrenceModel occurrenceModel = selectedModel as OccurrenceModel;
                //验证选中的是部件且不是顶层装配体(顶层装配体不能被替换)
                if (occurrenceModel != null && !occurrenceModel.IsTopAssembly)
                {
                    //创建替换部件ViewModel实例
                    var _replaceOccurrenceViewModel = _serviceProvider.GetRequiredService<ReplaceOccurrenceViewModel>();
                    var _replaceOccurrenceWindow = _serviceProvider.GetRequiredService<ReplaceOccurrenceWindow>();
                    //设置待替换的部件名称和对象
                    _replaceOccurrenceViewModel.ToReplaceModelName = occurrenceModel.Name;
                    _replaceOccurrenceViewModel.SelectedOccurrenceModel = occurrenceModel;

                    //打开替换部件窗口
                    _replaceOccurrenceWindow.Owner = currentWindow;
                    _replaceOccurrenceWindow.DataContext = _replaceOccurrenceViewModel;
                    _replaceOccurrenceWindow.ShowDialog();
                }
                else
                {
                    MessageBox.Show($"请选择正确的替换部件", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"替换模型错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
           
        }

        /// <summary>
        /// 设置变量范围限制方法
        /// 打开范围规则窗口,允许用户为选中的变量设置取值范围(连续区间或离散值)
        /// </summary>
        /// <param name="currentWindow">主窗口对象,用于设置对话框的Owner</param>
        public void VariableRangeSetting(Window currentWindow)
        {
            try
            {
                //验证选中的是变量对象
                if (SelectedModel != null && SelectedModel is VariableModel)
                {
                    VariableModel selectedVariable = SelectedModel as VariableModel;
                    //检查变量是否为只读(只读变量不能设置范围)
                    if (selectedVariable.FormalAndRangeReadOnly)
                    {
                        MessageBox.Show($"该变量为只读变量，无法设置变量范围", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    //创建范围规则ViewModel实例
                    var rangeRuleViewModel = _serviceProvider.GetRequiredService<RangeRuleViewModel>();
                    rangeRuleViewModel.VariableModel = selectedVariable;
                    //打开范围规则设置窗口
                    var rangeRuleWindow = _serviceProvider.GetRequiredService<RangeRuleWindow>();
                    rangeRuleWindow.DataContext = rangeRuleViewModel;
                    rangeRuleWindow.Owner = currentWindow;
                    rangeRuleWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    rangeRuleWindow.ShowDialog();
                }
                else
                    MessageBox.Show($"请选择变量对象", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"变量范围限制错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }

        /// <summary>
        /// 加载变量表方法
        /// 连接Solid Edge,获取当前活动装配体文档,递归加载装配体结构和变量信息,并从数据库加载已保存的配置
        /// </summary>
        public void LoadVariableTable()
        {
            try
            {
                //初始化属性为空
                AssemblyType = "";
                AssemblySpecification = "";
                LeftSpecificationRule = "";
                RightSpecificationRule = "";
                SelectedOperation = "";
                //获取当前运行的Solid Edge应用程序实例
                SolidEdgeFramework.Application application = Marshal.GetActiveObject("SolidEdge.Application") as SolidEdgeFramework.Application;
                if (application != null)
                {
                    //初始化树形网格数据模型
                    RootModel = new TreeGridDataModel();
                    TreeViewModel.Clear();
                    if (application.Documents.Count > 0)
                    {
                        //获取当前活动文档并转换为装配体文档
                        assemblyDocument = application.ActiveDocument as SolidEdgeAssembly.AssemblyDocument;
                        if (assemblyDocument != null)
                        {
                            //从文档属性中读取装配体类型和规格
                            string tempType = _propertyHandlerService.GetPropertyValue(assemblyDocument, "AssemblyType");
                            string tempSpec = _propertyHandlerService.GetPropertyValue(assemblyDocument, "AssemblySpec");
                            List<string> addedOccurrences = new List<string>();
                            addedOccurrences.Add(assemblyDocument.FullName);
                            int id = 1;

                            //创建根节点的SQL模型(用于数据库存储)
                            OccurrenceSqlModel rootOccurrenceSqlModel = new OccurrenceSqlModel()
                            {
                                OccurrenceName = Path.GetFileName(assemblyDocument.FullName),
                                ID = id,
                                ImageExtension = Path.GetExtension(assemblyDocument.FullName),
                            };

                            //创建根节点的UI模型(用于显示和操作)
                            OccurrenceModel rootOccurrenceModel = new OccurrenceModel()
                            {
                                Name = assemblyDocument.Name,
                                Document = assemblyDocument,
                                CopyLinkedVariableFromClipboard = CopyLinkedVariableToClipboard,
                                HasChildNodes = true,
                                ImageExtension = Path.GetExtension(assemblyDocument.FullName),
                                AllVariableNames = new List<string>(),
                                IsTopAssembly = true,
                                SqlModel = rootOccurrenceSqlModel
                            };
                            rootOccurrenceModel.TopOccurrenceModel = rootOccurrenceModel;
                            
                            //加载根节点的变量列表
                            _loadVariableListService.LoadVariables(rootOccurrenceModel);
                            RootModel.Add(rootOccurrenceModel);
                            
                            //递归加载所有子部件
                            _allOccurrencesLoadService.LoadOccurrences(assemblyDocument.Occurrences, rootOccurrenceModel, rootOccurrenceModel, addedOccurrences, rootOccurrenceSqlModel, CopyLinkedVariableToClipboard, 1, ref id);
                            
                            //设置扁平化模型,方便后续查找
                            FlatModel = rootModel.FlatNodeStore;
                            TreeViewModel.Add(rootOccurrenceSqlModel);
                            
                            //尝试从数据库加载已保存的信息
                            string assemblyType, assemblySpecification, rule;
                            string connectResult;
                            if (_database.SqlConnectCheck(DbConfig.ConnectionString, out connectResult))
                            {
                                //如果文档中有类型和规格属性,尝试自动匹配数据库记录
                                if (!string.IsNullOrEmpty(tempType) && !string.IsNullOrEmpty(tempSpec))
                                {
                                    string checkPath = $"{tempType}_{tempSpec}\\{rootOccurrenceSqlModel.OccurrenceName}";
                                    bool chekcResult = _database.GetStandardAssemblyInfo(checkPath, out assemblyType, out assemblySpecification, out rule);
                                    if (chekcResult)
                                    {
                                        //如果从数据库找到匹配记录,则填充UI属性
                                        AssemblyType = assemblyType;
                                        AssemblySpecification = assemblySpecification;
                                        //解析规格规则表达式
                                        var (leftRule, op, rightRule) = _specificationRuleAnalysisService.Parse(rule);
                                        LeftSpecificationRule = leftRule;
                                        SelectedOperation = op;
                                        RightSpecificationRule = rightRule;
                                        rootOccurrenceModel.ExistTable = chekcResult;
                                        rootOccurrenceModel.TableName = $"{assemblyType}_{assemblySpecification}";
                                    }
                                }
                            }
                            
                            //提取所有变量并在DataGrid中标记关键变量
                            var variableModles = Tools.GetAllVariables(flatModel);
                            _loadVariableListService.LoadKeyVariables(variableModles);
                        }
                        else
                        {
                            MessageBox.Show($"请在装配环境下运行", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                    else
                    {
                        MessageBox.Show($"请在装配环境下运行", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                else
                {
                    MessageBox.Show($"请在装配环境下运行", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
        /// <summary>
        /// 复制链接变量到剪贴板方法
        /// 在装配体树中查找指定名称的变量,将其复制到系统剪贴板(用于在Solid Edge中粘贴链接)
        /// </summary>
        /// <param name="variableName">要复制的变量名称</param>
        /// <param name="sourcePath">输出参数,返回变量所在文档的完整路径</param>
        /// <returns>如果找到并成功复制返回true,否则返回false</returns>
        private bool CopyLinkedVariableToClipboard(string variableName, out string sourcePath)
        {
            bool hasCopyToClipboard = false;
            //获取装配体树中的所有变量
            var variableModles = Tools.GetAllVariables(flatModel);
            //筛选出名称匹配的变量
            var linkedModels = variableModles.Where((v) => ((VariableModel)v).VariableName == variableName);
            sourcePath = "";
            foreach (VariableModel variable in linkedModels)
            {
                //获取变量所在的文档
                SolidEdgeFramework.SolidEdgeDocument document = variable.Document;
                SolidEdgeFramework.Variables vars = document.Variables;
                //调用Solid Edge API将变量复制到剪贴板
                vars.CopyToClipboard(variableName);
                hasCopyToClipboard = true;
                //记录源文档路径
                sourcePath = document.FullName;
                break;
            }
            return hasCopyToClipboard;
        }
        /// <summary>
        /// 写入变量表方法(异步)
        /// 将所有编辑过的变量值写回Solid Edge模型,并更新装配体
        /// </summary>
        /// <param name="currentWindow">主窗口对象,用于在写入期间禁用窗口操作</param>
        public async Task WriteToVariableList(Window currentWindow)
        {
            if (assemblyDocument == null)
                return;
            //创建取消令牌源,用于支持取消操作
            using (CancellationTokenSource cts = new CancellationTokenSource())
            {
                //初始化进度条ViewModel
                var _progressViewModel = _serviceProvider.GetRequiredService<ProgressViewModel>();
                _progressViewModel.Cts = cts;
                var _progressWindow = _serviceProvider.GetRequiredService<ProgressWindow>();
                try
                {
                    //显示进度条窗口
                    _progressWindow.DataContext = _progressViewModel;
                    _progressWindow.Owner = currentWindow;
                    _progressWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    currentWindow.IsEnabled = false; //禁用主窗口
                    _progressWindow.Show();
                    
                    //获取所有变量模型
                    var variableModles = Tools.GetAllVariables(flatModel);
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        _progressViewModel.MaxValue = variableModles.Count();
                    });
                    
                    //后台任务执行写入操作
                    await Task.Run(() =>
                    {
                        try
                        {
                            //关闭Solid Edge的消息提示,提高写入速度
                            assemblyDocument.Application.DisplayAlerts = false;
                            foreach (VariableModel variableModel in variableModles)
                            {
                                //更新进度条显示的当前部件名称
                                Application.Current.Dispatcher.Invoke(new Action(() =>
                                {
                                    _progressViewModel.OccurrenceName = ((dynamic)variableModel.ParentNode.ParentNode).Name;
                                }));
                                
                                //如果变量未编辑,则跳过并更新进度
                                if (!variableModel.IsEdited)
                                {

                                    Application.Current.Dispatcher.Invoke(() =>
                                    {
                                        if (_progressViewModel.Value < _progressViewModel.MaxValue) { }
                                        _progressViewModel.Value++;
                                        _progressViewModel.Progress = Math.Round(((double)_progressViewModel.Value) / ((double)_progressViewModel.MaxValue) * 100, 1);
                                    });
                                    continue;
                                }
                                
                                if (cts.Token.IsCancellationRequested) //检查是否取消写入
                                    break;
                                    
                                //写入变量值到Solid Edge
                                _writeToVariableService.EditVariable(variableModel);
                                variableModel.IsEdited = false; //重置编辑状态
                                
                                //更新进度
                                Application.Current.Dispatcher.Invoke(() =>
                                {
                                    if (_progressViewModel.Value < _progressViewModel.MaxValue) { }
                                    _progressViewModel.Value++;
                                    _progressViewModel.Progress = Math.Round(((double)_progressViewModel.Value) / ((double)_progressViewModel.MaxValue) * 100, 1);
                                });
                            }
                            
                            assemblyDocument.UpdateAll(); //更新总装模型
                            
                            //重新加载所有的变量值(检查是否有由模型更新引起的联动变化)
                            foreach (VariableModel variableModel in variableModles) 
                            {
                                if (double.TryParse(variableModel.Value, out double oldValue))
                                {
                                    double trueValue = variableModel.UnitsOfMeasure.ParseUnit((int)variableModel.Variable.UnitsType, oldValue.ToString());
                                    //如果当前值与模型中的实际值不一致,则重新获取带单位的值
                                    if (trueValue != variableModel.Variable.Value)
                                        GetUnitValue(variableModel);
                                }
                            }
                        }
                        catch (Exception ex)
                        {

                        }
                        finally
                        {
                            //恢复Solid Edge的消息提示
                            assemblyDocument.Application.DisplayAlerts = true;
                        }
                    });
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"变量表写入错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    if (_progressWindow.IsLoaded)
                        _progressWindow.Close();
                    currentWindow.IsEnabled = true; //恢复主窗口
                }

            }
        }
        /// <summary>
        /// 获取带单位的变量值方法
        /// 将Solid Edge变量的原始值转换为带单位的显示字符串,并分离数值和单位
        /// </summary>
        /// <param name="variableModel">要处理的变量模型对象</param>
        private void GetUnitValue(VariableModel variableModel)
        {
            //调用Solid Edge API将原始值格式化为带单位的字符串(e.g. "100 mm")
            string unitValue = variableModel.UnitsOfMeasure.FormatUnit((int)variableModel.Variable.UnitsType, variableModel.Variable.Value);
            //按空格分割字符串
            string[] valueInfos = unitValue.Split(' ');
            if (valueInfos.Length > 0)
            {
                //临时允许编辑以设置数值部分
                variableModel.CanEditValue = true;
                variableModel.Value = valueInfos[0];//设置数值部分
                variableModel.CanEditValue = false;//恢复为不可编辑
            }
            //如果存在单位部分,则设置单位
            if (valueInfos.Length > 1)
                variableModel.Unit = unitValue.Split(' ')[1];
        }

        /// <summary>
        /// 打开函数向导窗口方法
        /// 引导用户选择数学函数/IF函数/VBScript函数,并为参数赋值,生成完整的函数表达式
        /// </summary>
        /// <param name="currentWindow">主窗口对象,用于设置对话框的Owner</param>
        public void FunctionWizard(Window currentWindow)
        {
            try
            {
                //验证选中的是变量对象
                if (SelectedModel != null && SelectedModel is VariableModel selectedVariable)
                {
                    //检查变量是否为只读(只读变量不能设置函数)
                    if (selectedVariable.FormalAndRangeReadOnly)
                    {
                        MessageBox.Show($"该变量为只读变量，无法设置函数向导", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    //创建函数向导ViewModel实例
                    var _functionWizardViewModel = _serviceProvider.GetRequiredService<FunctionWizardViewModel>();
                    //订阅数据返回事件,当用户完成函数配置时接收生成的公式
                    _functionWizardViewModel.DataReturned += (formula) =>
                    {
                        //将生成的公式赋值给选中的变量
                        selectedVariable.Formula = formula;
                    };
                    //打开函数向导窗口
                    var _functionWizardWindow = _serviceProvider.GetRequiredService<FunctionWizardWindow>();
                    _functionWizardWindow.DataContext = _functionWizardViewModel;
                    _functionWizardWindow.Owner = currentWindow;
                    _functionWizardWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    _functionWizardWindow.ShowDialog();
                }
                else
                {
                    MessageBox.Show($"请选择变量对象!", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show($"函数向导:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
        /// <summary>
        /// 打开数据库设置窗口方法
        /// 允许用户配置MySQL数据库的连接信息(服务器地址、端口、数据库名、用户名、密码)
        /// </summary>
        /// <param name="currentWindow">主窗口对象,用于设置对话框的Owner</param>
        public void SqlSetting(Window currentWindow)
        {
            try
            {
                //创建SQL设置ViewModel实例(来自SqlHelper项目)
                var _sqlSettingViewModel = _serviceProvider.GetRequiredService<SqlHelper.ViewModels.SqlSettingViewModel>();
                var _sqlSettingWindow = _serviceProvider.GetRequiredService<SqlHelper.Views.SqlSettingWindow>();
                //打开SQL设置窗口
                _sqlSettingWindow.DataContext = _sqlSettingViewModel;
                _sqlSettingWindow.Owner = currentWindow;
                _sqlSettingWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                _sqlSettingWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"数据库设置错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
    }
}
