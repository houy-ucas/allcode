using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using VariableEditor.Models;
using VariableEditor.Services;

namespace VariableEditor.ViewModels
{
    /// <summary>
    /// 函数向导ViewModel类(第二步)
    /// 引导用户为解析出的函数参数赋值,支持从变量列表选择或直接输入值,最终生成完整的函数调用表达式
    /// </summary>
    class FunctionWizardSecondStepViewModel : WindowViewModelBase
    {
        //消息发送器,用于发送关闭窗口消息
        private readonly IMessenger _messenger;

        /// <summary>
        /// 数据返回事件
        /// 当用户完成参数配置时,触发此事件将生成的公式返回给调用方
        /// </summary>
        public event DataReturnedHandler DataReturned;
        //函数名称
        private string functionName;
        //返回值类型说明
        private string returnString;
        //输入参数说明
        private string inputString;
        //是否有输入限制
        private bool inputLimit;
        //输入参数的详细描述
        private string inputDescription;
        //函数参数列表
        private List<Parameter> parameters;
        //最终生成的函数公式字符串
        private string formula;

        /// <summary>
        /// 函数名称
        /// </summary>
        public string FunctionName { get => functionName; set { functionName = value; OnPropertyChanged(); } }
        /// <summary>
        /// 返回值
        /// </summary>
        public string ReturnString { get => returnString; set { returnString = value; OnPropertyChanged(); } }
        /// <summary>
        /// 输入值
        /// </summary>
        public string InputString { get => inputString; set { inputString = value; OnPropertyChanged(); } }
        /// <summary>
        /// 输入限制
        /// </summary>
        public bool InputLimit { get => inputLimit; set { inputLimit = value; OnPropertyChanged(); } }
        /// <summary>
        /// 参数集合
        /// </summary>
        public List<Parameter> Parameters { get => parameters; set { parameters = value; OnPropertyChanged(); } }
        /// <summary>
        /// 输入值描述
        /// </summary>
        public string InputDescription { get => inputDescription; set => inputDescription = value; }
        /// <summary>
        /// 公式
        /// </summary>
        public string Formula { get => formula; set => formula = value; }
        /// <summary>
        /// 完成命令
        /// </summary>
        public RelayCommand FinishCommand { get; }
        /// <summary>
        /// 上一步
        /// </summary>
        public RelayCommand LastStepCommand { get; }
        /// <summary>
        /// 取消
        /// </summary>
        public RelayCommand CancelCommand { get; }
        /// <summary>
        /// 选中的函数
        /// </summary>
        public FunctionBase SelectedFunction { get; set; }

        public FunctionWizardSecondStepViewModel(IMessenger messenger)
        {
            _messenger = messenger;
            FinishCommand = new RelayCommand(Finish);
            LastStepCommand = new RelayCommand(LastStep);
            CancelCommand = new RelayCommand(Cancel);
        }
        /// <summary>
        /// 界面初始化方法
        /// 从选中的函数对象中加载函数名称、返回值、输入说明和参数列表到界面
        /// </summary>
        public void Initialize()
        {
            if (SelectedFunction != null)
            {
                //加载函数名称
                FunctionName = SelectedFunction.FunctionName;
                //加载返回值说明
                ReturnString = SelectedFunction.ReturnString;
                //加载输入参数说明
                InputString = SelectedFunction.InputString;
                //加载输入限制描述
                InputDescription = SelectedFunction.InputDescription;
                //加载参数列表(用户需要为这些参数赋值)
                Parameters = SelectedFunction.Parameters;
            }
        }
        /// <summary>
        /// 取消操作
        /// 发送关闭窗口消息,不返回任何数据
        /// </summary>
        public void Cancel()
        {
            _messenger.Send(new CloseWindowMessage(WindowId));
        }
        /// <summary>
        /// 返回上一步
        /// 关闭当前窗口,返回到函数选择界面
        /// </summary>
        public void LastStep()
        {
            _messenger.Send(new CloseWindowMessage(WindowId));
        }

        /// <summary>
        /// 完成函数向导
        /// 生成最终的函数公式并通过事件返回,然后关闭窗口
        /// </summary>
        public void Finish()
        {
            try
            {
                //生成函数公式字符串
                GetFormula();
                //触发数据返回事件,将公式传递给调用方
                DataReturned?.Invoke(Formula);
                //发送关闭窗口消息
                _messenger.Send(new CloseWindowMessage(WindowId));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"函数错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
        /// <summary>
        /// 生成函数公式字符串
        /// 从参数列表中提取所有非空参数值,组合成函数调用表达式
        /// </summary>
        private void GetFormula()
        {
            //筛选出所有非空的参数值
            var values = parameters?.Select(p => p.Value)?.Where(val => !string.IsNullOrEmpty(val));
            //如果存在有效参数则生成函数调用字符串:函数名(参数1,参数2,...)
            if (values != null)
                Formula = $"{FunctionName}({string.Join(",", values)})";
        }

    }
}
