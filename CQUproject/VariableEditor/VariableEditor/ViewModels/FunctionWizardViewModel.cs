using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Xml.Linq;
using VariableEditor.Models;
using VariableEditor.Services;
using VariableEditor.Views;

namespace VariableEditor.ViewModels
{
    /// <summary>
    /// 数据返回委托
    /// 用于将生成的函数公式字符串回调给调用方
    /// </summary>
    /// <param name="function">生成的函数公式字符串</param>
    public delegate void DataReturnedHandler(string function);
    /// <summary>
    /// 函数向导ViewModel类(第一步)
    /// 引导用户选择函数类型(数学函数/IF函数/VBScript函数)和具体函数,为配置函数参数做准备
    /// </summary>
    class FunctionWizardViewModel : ObservableObject
    {
        //服务提供者,用于依赖注入
        private IServiceProvider _serviceProvider;
        //函数获取服务,用于从XML或VBScript加载函数定义
        private IGetFunctions _getFunctions;

        //函数列表集合,绑定到界面显示
        private ObservableCollection<FunctionBase> functions = new ObservableCollection<FunctionBase>();
        //当前选中的函数对象
        private FunctionBase selectedFunction;
        //函数类型索引(0:数学函数,1:IF函数,2:VBScript函数)
        private int typeSelectedIndex = -1;

        /// <summary>
        /// VBScript脚本文件过滤器
        /// 用于打开文件对话框时筛选.bas文件
        /// </summary>
        private const string scriptFileFilter = "basic Files (*.BAS)|*.bas";
        //最终生成的函数公式字符串
        private string formulaStr;
        /// <summary>
        /// 回调方法
        /// </summary>
        public event DataReturnedHandler DataReturned;
        /// <summary>
        /// 函数类型
        /// </summary>
        public int TypeSelectedIndex { get => typeSelectedIndex; set => typeSelectedIndex = value; }
        /// <summary>
        /// 选择的函数
        /// </summary>
        public FunctionBase SelectedFunction { get => selectedFunction; set => selectedFunction = value; }
        /// <summary>
        /// 函数集合
        /// </summary>
        public ObservableCollection<FunctionBase> Functions { get => functions; set => functions = value; }
        /// <summary>
        /// 选择函数切换
        /// </summary>
        public RelayCommand FunctionTypeSelectionChangedCommand { get; }
        /// <summary>
        /// 第二步
        /// </summary>
        public RelayCommand<Window> SecondStepCommand { get; }
        /// <summary>
        /// 取消
        /// </summary>
        public RelayCommand<Window> CancelCommand { get; }


        public FunctionWizardViewModel(IServiceProvider serviceProvider,
            IGetFunctions getFunctions)
        {
            _getFunctions = getFunctions;
            _serviceProvider = serviceProvider;
            FunctionTypeSelectionChangedCommand = new RelayCommand(FunctionTypeSelectionChange);
            SecondStepCommand = new RelayCommand <Window>(SecondStep);
            CancelCommand = new RelayCommand<Window>(Cancel);
        }

        /// <summary>
        /// 取消
        /// </summary>
        /// <param name="currentWindow"></param>
        public void Cancel(Window currentWindow)
        {
            if (currentWindow != null)
                currentWindow.Close();
        }

        /// <summary>
        /// 函数类型选择切换方法
        /// 根据用户选择的函数类型(数学函数/IF函数/VBScript)加载对应的函数列表
        /// </summary>
        public void FunctionTypeSelectionChange()
        {
            try
            {
                //获取可执行文件所在目录
                string exePath = Assembly.GetExecutingAssembly().Location;
                string folderPath = Path.GetDirectoryName(exePath);
                string configPath = "";
                //根据选择的类型索引确定配置文件路径
                switch (TypeSelectedIndex)
                {
                    case 0://数学函数:从MathFunctions.xml加载
                        configPath = Path.Combine(folderPath, "MathFunctions.xml");
                        break;
                    case 1://IF函数:从IFFunction.xml加载
                        configPath = Path.Combine(folderPath, "IFFunction.xml");
                        break;
                    case 2://VBScript函数:弹出文件选择对话框
                        configPath = SelectScriptPath();
                        break;
                }
                //验证配置文件是否存在
                if (File.Exists(configPath))
                {
                    //调用函数获取服务加载函数列表
                    var functions = _getFunctions.GetFunctions(typeSelectedIndex, configPath);
                    //清空并重新填充函数集合
                    Functions.Clear();
                    foreach (var function in functions)
                    {
                        Functions.Add(function);
                    }
                }
                //如果不是VBScript类型且文件不存在则提示错误
                else if(TypeSelectedIndex!=2)
                    MessageBox.Show($"函数解析错误，函数配置文件{configPath}不存在", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"函数解析错误，{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            
        }

        /// <summary>
        /// 选择VBScript脚本文件路径
        /// 弹出文件选择对话框,让用户选择.bas脚本文件
        /// </summary>
        /// <returns>选中的脚本文件完整路径,取消则返回空字符串</returns>
        private string SelectScriptPath()
        {
            string scriptFilePath = "";
            //创建打开文件对话框
            var openFileDialog = new OpenFileDialog
            {
                Filter = scriptFileFilter,
                Multiselect = false
            };
            //如果用户点击确定则获取文件路径
            if (openFileDialog.ShowDialog() == true)
            {
                scriptFilePath = openFileDialog.FileName;
            }
            return scriptFilePath;
        }
        /// <summary>
        /// 进入函数向导第二步
        /// 验证选中函数的参数类型,打开第二步窗口配置参数值
        /// </summary>
        /// <param name="currentWindow">当前窗口对象,用于设置第二步窗口的Owner</param>
        public void SecondStep(Window currentWindow)
        {
            try
            {
                if (selectedFunction != null)
                {
                    //验证函数所有参数必须为Double类型
                    if (selectedFunction.Parameters.Where((p) => p.ParameterType != "Double").Count() > 0)
                    {
                        MessageBox.Show("函数参数类型存在不为Double类型，请重新选择", "提示", MessageBoxButton.OK, MessageBoxImage.Stop);
                        return;
                    }
                    //通过DI获取第二步ViewModel实例
                    var _functionWizardSecondStepViewModel = _serviceProvider.GetRequiredService<FunctionWizardSecondStepViewModel>();
                    //传递选中的函数对象
                    _functionWizardSecondStepViewModel.SelectedFunction = selectedFunction;
                    //订阅数据返回事件,当第二步完成时接收生成的公式
                    _functionWizardSecondStepViewModel.DataReturned += (formula) =>
                    {
                        formulaStr = formula;
                        //触发自己的数据返回事件,将公式传递给调用方
                        DataReturned?.Invoke(formulaStr);
                    };
                    //初始化第二步ViewModel的界面数据
                    _functionWizardSecondStepViewModel.Initialize();
                    //通过DI获取第二步窗口实例
                    var _functionWizardSecondStepWindow = _serviceProvider.GetRequiredService<FunctionWizardSecondStepWindow>();
                    //设置窗口的DataContext
                    _functionWizardSecondStepWindow.DataContext = _functionWizardSecondStepViewModel;
                    //设置父窗口
                    _functionWizardSecondStepWindow.Owner = currentWindow;
                    //居中显示在父窗口上方
                    _functionWizardSecondStepWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    //模态显示第二步窗口
                    _functionWizardSecondStepWindow.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"下一步错误，{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
      
    }
}
