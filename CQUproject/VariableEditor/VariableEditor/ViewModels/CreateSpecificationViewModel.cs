using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using VariableEditor.Models;
using VariableEditor.Services;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace VariableEditor.ViewModels
{
    /// <summary>
    /// 创建新规格ViewModel类
    /// 用于创建新的装配体规格变体,支持规格规则的配置(左表达式、比较运算符、右表达式)
    /// </summary>
    class CreateSpecificationViewModel : WindowViewModelBase
    {
        //创建新规格服务,用于通过DesignManager复制装配体
        private ICreateNewSpecificationService _createNewSpecificationService;
        //公式分析服务,用于验证规则表达式的正确性
        private IFormulaAnalysisService _formulaAnalysisService;
        //服务提供者,用于依赖注入
        private IServiceProvider _serviceProvider;
        //消息发送器,用于发送关闭窗口消息
        private readonly IMessenger _messenger;
        /// <summary>
        /// 比较运算符数组
        /// 支持的运算符包括:大于、大于等于、等于、小于、小于等于
        /// </summary>
        public  string[] Operations { get; } = { ">", ">=", "=", "<", "<=" };

        //新规格装配体文件的完整路径
        private string newSpecificationPath;
        //新规格的名称
        private string newSpecificationName;
        //规格规则的左侧表达式
        private string leftSpecificationRule;
        //规格规则的右侧表达式
        private string rightSpecificationRule;
        //装配体的新名称(包含.asm扩展名)
        private string assemblyNewName;
        //选中的比较运算符,默认为大于号
        private string selectedOperation= ">";
        //装配体的类型
        private string assemblyType;

        /// <summary>
        /// 规格规则
        /// </summary>
        public string SpecificationRule { get; private set; }
        /// <summary>
        /// 是否新建成功
        /// </summary>
        public bool Success { get;private set; }
  
     
        /// <summary>
        /// 取消命令
        /// </summary>
        public RelayCommand CancelCommand { get; }
        /// <summary>
        /// 新规格路径
        /// </summary>
        public string NewSpecificationPath { get => newSpecificationPath; }
        /// <summary>
        /// 新规格名称
        /// </summary>
        public string NewSpecificationName { get => newSpecificationName; set { newSpecificationName = value; OnPropertyChanged(); } }
        /// <summary>
        /// 左规则
        /// </summary>
        public string LeftSpecificationRule { get => leftSpecificationRule; set { leftSpecificationRule = value; OnPropertyChanged(); } }

        /// <summary>
        /// 创建新规格
        /// </summary>
        public RelayCommand CreateNewSpecifiactionCommand { get; }

        /// <summary>
        /// 总装所有变量名称集合
        /// </summary>
        public List<string> AllVariableNames { get; set; }

        /// <summary>
        /// 旧规格总装文件路径
        /// </summary>
        public string AssemblyOldFullName { get; set; }


        /// <summary>
        /// 总装新名称
        /// </summary>
        public string AssemblyNewName { get => assemblyNewName; set { assemblyNewName = value; OnPropertyChanged(); } }
        /// <summary>
        /// 右规格规则
        /// </summary>
        public string RightSpecificationRule { get => rightSpecificationRule; set { rightSpecificationRule = value; OnPropertyChanged(); } }
        /// <summary>
        /// 选择的比较符号
        /// </summary>
        public string SelectedOperation { get => selectedOperation; set { 
                selectedOperation = value; 
                
                OnPropertyChanged(); } }
        /// <summary>
        /// 总装类型
        /// </summary>
        public string AssemblyType { get => assemblyType; set { assemblyType = value; OnPropertyChanged(); } }

        public CreateSpecificationViewModel(ICreateNewSpecificationService createNewSpecificationService, 
            IFormulaAnalysisService formulaAnalysisService,IServiceProvider serviceProvider , IMessenger messenger)
        {
            _messenger = messenger;
            _serviceProvider = serviceProvider;
            _createNewSpecificationService = createNewSpecificationService;
            _formulaAnalysisService = formulaAnalysisService;
            CreateNewSpecifiactionCommand = new RelayCommand(CreateNewSpecification);
            CancelCommand = new RelayCommand(CancelWindow);
        }
        /// <summary>
        /// 关闭窗口
        /// </summary>
        public void CancelWindow()
        {
            _messenger.Send(new CloseWindowMessage(WindowId));
        }
        /// <summary>
        /// 公式校验方法
        /// 验证规则表达式的语法正确性和变量名有效性
        /// </summary>
        /// <param name="formula">待校验的公式字符串</param>
        /// <param name="formulaName">公式名称(用于错误提示中标识是左公式还是右公式)</param>
        /// <returns>校验通过返回true,否则返回false并弹出错误提示</returns>
        private bool FormulaCheck(string formula, string formulaName)
        {
            bool checkResult = true;
            string result;
            //调用公式分析服务验证公式,传入所有变量名用于检查变量是否存在
            checkResult = _formulaAnalysisService.FormulaCheck(formula,formulaName, AllVariableNames, out result);
            //如果校验失败则弹出错误消息框
            if(!checkResult)
            MessageBox.Show(result, "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            return checkResult;
        }

        /// <summary>
        /// 新建规格方法
        /// 验证输入参数,校验规则表达式,调用DesignManager服务创建新装配体文件
        /// </summary>
        public void CreateNewSpecification()
        {
            try
            {
                //验证规格名称是否为空
                if (string.IsNullOrEmpty(NewSpecificationName))
                {
                    MessageBox.Show("规格名称不存在，请修改", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                //验证新装配体名称:必须是.asm文件且不能与原文件名相同
                else if (Path.GetExtension(assemblyNewName).ToLower()!=".asm"||
                    Path.GetFileNameWithoutExtension(AssemblyOldFullName).Equals (Path.GetFileNameWithoutExtension(assemblyNewName), StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("规格名称错误或重复，请修改", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                //验证左右规则表达式是否为空
                if (string.IsNullOrEmpty(LeftSpecificationRule) || string.IsNullOrEmpty(LeftSpecificationRule))
                {
                    MessageBox.Show("规则不存在，请修改", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                //校验左侧公式的语法和变量名
                if (!FormulaCheck(LeftSpecificationRule, "左公式"))
                    return;
                //校验右侧公式的语法和变量名
                if (!FormulaCheck(RightSpecificationRule, "右公式"))
                    return;
                //组合完整的规格规则字符串:(左表达式) 运算符 (右表达式)
                SpecificationRule = $"({LeftSpecificationRule}) {SelectedOperation} ({RightSpecificationRule})";
                //调用DesignManager服务创建新规格装配体文件
                newSpecificationPath = _createNewSpecificationService.CreateNewSpecification(AssemblyOldFullName,assemblyNewName);
                //验证新文件是否创建成功
                if (File.Exists(NewSpecificationPath))
                {
                    //设置成功标志并发送关闭窗口消息
                    Success = true;
                    _messenger.Send(new CloseWindowMessage(WindowId));
                }
                else
                {
                    MessageBox.Show($"新规格创建错误", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                   
            }
            catch (Exception ex)
            {
                MessageBox.Show($"新规格创建错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
           

        }
       
    }
}
