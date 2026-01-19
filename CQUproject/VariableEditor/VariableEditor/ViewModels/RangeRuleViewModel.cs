using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using VariableEditor.Models;
using VariableEditor.Services;

namespace VariableEditor.ViewModels
{
    /// <summary>
    /// 变量范围规则ViewModel类
    /// 用于配置变量的取值限制,支持两种模式:连续范围限制(区间)和离散值限制(枚举)
    /// </summary>
    class RangeRuleViewModel : WindowViewModelBase
    {
        //范围限制分析服务,用于验证和解析范围表达式
        private IRangeLimitAnalysisService _rangeLimitAnalysisService;
        //消息发送器,用于发送关闭窗口消息
        private readonly IMessenger _messenger;

        //最大值限制类型选项:大于等于、大于、无
        private List<string> maxRangeLimits = new List<string>() { "大于等于", "大于", "无" };
        //最小值限制类型选项:小于等于、小于、无
        private List<string> minRangeLimits = new List<string>() { "小于等于", "小于", "无" };
        //离散值字符串(用户输入,格式:1;2;3或{1,2,3})
        private string discreteValuesStr;
        //连续范围字符串(生成,格式:[min;max]或(min;max))
        private string range;
        //是否为离散值限制模式,默认true
        private bool discreteValuesLimit = true;
        //选中的最大值限制类型
        private string maxRangeLimit;
        //选中的最小值限制类型
        private string minRangeLimit;
        //当前编辑的变量对象
        private VariableModel variableModel;
        //最大限制值
        private string maxRangeValue;
        //最小限制值
        private string minRangeValue;
        /// <summary>
        /// 离散值字符
        /// </summary>
        public string DiscreteValuesStr { get => discreteValuesStr; set { discreteValuesStr = value; OnPropertyChanged(); } }
        /// <summary>
        /// 范围字符
        /// </summary>
        public string Range { get => range; set { range = value; OnPropertyChanged(); } }
        /// <summary>
        /// 是否为离散值限制
        /// </summary>
        public bool DiscreteValuesLimit { get => discreteValuesLimit; set { discreteValuesLimit = value; OnPropertyChanged(); } }
        /// <summary>
        /// 最大范围限制类型
        /// </summary>
        public string MaxRangeLimit { get => maxRangeLimit; set { maxRangeLimit = value; OnPropertyChanged(); } }
        /// <summary>
        /// 最小范围限制类型
        /// </summary>
        public string MinRangeLimit { get => minRangeLimit; set { minRangeLimit = value; OnPropertyChanged(); } }
        /// <summary>
        /// 最大限制值
        /// </summary>
        public string MaxRangeValue { get => maxRangeValue; set { maxRangeValue = value; OnPropertyChanged(); } }
        /// <summary>
        /// 最小限制值
        /// </summary>
        public string MinRangeValue { get => minRangeValue; set { minRangeValue = value; OnPropertyChanged(); } }
        /// <summary>
        /// 确定命令
        /// </summary>
        public RelayCommand ConfirmCommand { get; }
        /// <summary>
        /// 取消命令
        /// </summary>
        public RelayCommand CancelCommand { get; }
        /// <summary>
        /// 最大值限制类型集合
        /// </summary>
        public List<string> MaxRangeLimits { get => maxRangeLimits; set => maxRangeLimits = value; }
        /// <summary>
        /// 最小值限制类型集合
        /// </summary>
        public List<string> MinRangeLimits { get => minRangeLimits; set => minRangeLimits = value; }
        /// <summary>
        /// 变量对象
        /// </summary>
        internal VariableModel VariableModel { get => variableModel; set => variableModel = value; }

        public RangeRuleViewModel(IRangeLimitAnalysisService rangeLimitAnalysisService , IMessenger messenger)
        {
            _rangeLimitAnalysisService = rangeLimitAnalysisService;
            _messenger = messenger;
            ConfirmCommand = new RelayCommand(Confirm);
            CancelCommand = new RelayCommand(Cancel);
        }
        /// <summary>
        /// 取消设置
        /// </summary>
        public void Cancel()
        {
            _messenger.Send(new CloseWindowMessage(WindowId));
        }
        /// <summary>
        /// 确认值范围方法
        /// 根据用户选择的限制模式(离散值或连续范围),解析并生成Solid Edge识别的范围字符串
        /// </summary>
        public void Confirm()
        {
            try
            {
                //解析变量当前值
                double value = double.Parse(VariableModel.Value);
                if (discreteValuesLimit) //离散值限制模式
                {
                    if (!string.IsNullOrEmpty(DiscreteValuesStr))
                    {
                        //调用服务验证离散值表达式的语法
                        if (!_rangeLimitAnalysisService.AnalysisDiscreteLimit(DiscreteValuesStr, VariableModel.Unit))
                        {
                            MessageBox.Show($"语法错误", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                            return;
                        }
                        //使用正则表达式提取所有数值(整数或小数)
                        MatchCollection matches = Regex.Matches(DiscreteValuesStr, @"\d+\.\d+|\d+");
                        List<string> discrtetValues = new List<string>();
                        //去重收集所有离散值
                        foreach (var matchValue in matches)
                        {
                            if (!discrtetValues.Contains(matchValue.ToString()))
                                discrtetValues.Add(matchValue.ToString());
                        }
                        if (discrtetValues.Count > 0)
                        {
                            string discreteRange = "{";
                            List<double> transformValues = new List<double>();
                            //将字符串转换为double类型
                            foreach (var discrtetValue in discrtetValues)
                            {
                                double doubleValue;
                                if (double.TryParse(discrtetValue, out doubleValue))
                                {
                                    transformValues.Add(doubleValue);
                                }
                            }
                            if (transformValues.Count > 0) //包含有效离散值
                            {
                                //如果当前值不在离散值列表中,则添加进去
                                if (!transformValues.Contains(value))
                                    transformValues.Add(value);
                                //对离散值排序
                                transformValues.Sort();
                                //生成Solid Edge格式的离散值字符串
                                foreach (var transformValue in transformValues)
                                {
                                    //将显示单位的值转换为实际单位的值
                                    double trueValue = VariableModel.UnitsOfMeasure.ParseUnit((int)VariableModel.Variable.UnitsType, transformValue.ToString());
                                    //将实际值格式化为带单位的字符串
                                    string unitValue = VariableModel.UnitsOfMeasure.FormatUnit((int)VariableModel.Variable.UnitsType, trueValue);
                                    if (discreteRange == "{")
                                    {
                                        discreteRange += unitValue;
                                    }
                                    else
                                    {
                                        discreteRange += ";" + unitValue;
                                    }
                                }
                                discreteRange += "}";
                                //设置变量的离散值范围
                                VariableModel.Range = discreteRange;
                            }
                        }
                    }
                }
                else //最大最小值限制
                {
                    bool hasValue = false;
                    if (string.IsNullOrEmpty(MaxRangeLimit) || MaxRangeLimit == "无")  //最大值限制
                    {
                        range += "(";
                    }
                    else
                    {
                        switch (MaxRangeLimit)
                        {
                            case "大于等于":
                                range += "[";
                                break;
                            case "大于":
                                range += "(";
                                break;
                        }
                        double doubleValue;
                        if (double.TryParse(MaxRangeValue, out doubleValue))
                        {
                            if (doubleValue >= value)
                            {
                                range = "[";
                                doubleValue = value;
                            }
                            double trueValue = VariableModel.UnitsOfMeasure.ParseUnit((int)VariableModel.Variable.UnitsType, doubleValue.ToString());
                            string unitValue = VariableModel.UnitsOfMeasure.FormatUnit((int)VariableModel.Variable.UnitsType, trueValue);
                            range += unitValue;
                            hasValue = true;
                        }
                    }
                    range += ";";
                    if (string.IsNullOrEmpty(MinRangeLimit) || MinRangeLimit == "无") //最小值限制
                    {
                        range += ")";
                    }
                    else
                    {
                        double doubleValue;
                        if (double.TryParse(MinRangeValue, out doubleValue))
                        {
                            if (doubleValue <= value)
                            {
                                doubleValue = value;
                                MinRangeLimit = "小于等于";
                            }
                            double trueValue = VariableModel.UnitsOfMeasure.ParseUnit((int)VariableModel.Variable.UnitsType, doubleValue.ToString());
                            string unitValue = VariableModel.UnitsOfMeasure.FormatUnit((int)VariableModel.Variable.UnitsType, trueValue);
                            range += unitValue;
                            hasValue = true;
                        }
                        switch (MinRangeLimit)
                        {
                            case "小于等于":
                                range += "]";
                                break;
                            case "小于":
                                range += ")";
                                break;
                        }
                    }
                    if (hasValue)
                    {
                        VariableModel.Range = range;
                    }
                }
                _messenger.Send(new CloseWindowMessage(WindowId));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"变量范围限制错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
          
        }
    }
}
