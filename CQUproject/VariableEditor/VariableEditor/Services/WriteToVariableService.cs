using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using VariableEditor.Models;

namespace VariableEditor.Services
{

    /// <summary>
    /// 写入变量服务实现类
    /// 负责将变量模型中的修改（公式、范围、注释）写入Solid Edge文档
    /// </summary>
    class WriteToVariableService : IWriteToVariableService
    {
        //变量对象
        private VariableModel _variableModel;
        //复制链接变量委托
        private CopyLinkedVariable _copyLinkedVariable;
        //公式分析服务
        private IFormulaAnalysisService _formulaAnalysisService;
        //范围限制分析服务
        private IRangeLimitAnalysisService _rangeLimitAnalysisService;

        /// <summary>
        /// 构造函数
        /// 初始化必要的服务依赖
        /// </summary>
        /// <param name="formulaAnalysisService">公式分析服务</param>
        /// <param name="rangeLimitAnalysisService">范围限制服务</param>
        public WriteToVariableService(IFormulaAnalysisService formulaAnalysisService, IRangeLimitAnalysisService rangeLimitAnalysisService)
        {
            this._formulaAnalysisService = formulaAnalysisService;
            this._rangeLimitAnalysisService = rangeLimitAnalysisService;
        }

        /// <summary>
        /// 编辑变量
        /// 核心方法，负责处理变量的公式、范围、注释等修改
        /// 并处理只读状态、公式校验、链接变量等复杂逻辑
        /// </summary>
        /// <param name="variableModel">待编辑的变量模型</param>
        public void EditVariable(VariableModel variableModel)
        {
            try
            {
                //初始化上下文
                _variableModel = variableModel;
                _variableModel.IsEdited = false;
                OccurrenceModel occurrenceModel = _variableModel.ParentNode.ParentNode as OccurrenceModel;
                _copyLinkedVariable = _variableModel.CopyLinkedVariableFromClipboard;
                
                //步骤1：尝试获取文档写入权限
                try
                {
                    if (!occurrenceModel.IsTopAssembly)
                        occurrenceModel.Occurrence.MakeWritable();
                }
                catch
                {
                    UpdateResult(@"..\Res\错误.ico", "该文件为只读文件");
                    return;
                }
                
                //步骤2：校验变量公式
                string checkResult;
                bool variableCheck = _formulaAnalysisService.FormulaCheck(_variableModel.Formula, "", occurrenceModel.TopOccurrenceModel.AllVariableNames, out checkResult);
                if (!variableCheck)
                {
                    UpdateResult(@"..\Res\错误.ico", "公式错误;" + checkResult);
                    return;
                }
                
                //步骤3：校验与分析变量范围限制（离散值或连续范围）
                if (!_rangeLimitAnalysisService.AnalysisDiscreteLimit(_variableModel.Range, _variableModel.Unit) && !_rangeLimitAnalysisService.AnalysisRangeLimit(_variableModel.Range, _variableModel.Unit))
                {
                    UpdateResult(@"..\Res\错误.ico", "范围限制错误:语法错误");
                    return;
                }
                
                //步骤4：应用修改到Solid Edge变量对象
                try
                {
                    //处理公式中的链接变量
                    HashSet<string> linkedVariableNames = _formulaAnalysisService.FormulaAnalysis(_variableModel.Formula);
                    if (linkedVariableNames != null)
                        AddLinkedVariableFromClipboard(linkedVariableNames);
                        
                    //更新变量公式
                    _variableModel.Variable.Formula = _variableModel.Formula;
                    
                    //更新变量注释
                    _variableModel.Variable.SetComment(_variableModel.Comment);
                    
                    //更新变量范围限制
                    WriteRange();
                    
                    //根据公式是否存在更新只读状态
                    _variableModel.IsReadOnly = !string.IsNullOrEmpty(_variableModel.Variable.Formula);
                }
                catch (Exception ex)
                {
                    UpdateResult(@"..\Res\错误.ico", ex.Message);
                    return;
                }
                
                //同步更新模型状态
                _variableModel.Formula = _variableModel.Variable.Formula;
                UpdateResult(@"..\Res\正确.ico", "");
            }
            catch (Exception ex)
            {
                //顶层异常捕获
                UpdateResult(@"..\Res\错误.ico", ex.Message);
            }
           
        }
        /// <summary>
        /// 更新变量写入结果
        /// </summary>
        /// <param name="image">图表</param>
        /// <param name="result">结果</param>
        private void UpdateResult(string image, string result)
        {
            _variableModel.ResultImage = image;
            _variableModel.Result = result;
        }

        /// <summary>
        /// 添加变量离散值限制
        /// 解析Range字符串中的数值，并设置到Solid Edge变量的离散值列表中
        /// </summary>
        private void AddVariableDiscreteLimit()
        {
            //使用正则提取所有浮点数或整数
            MatchCollection matches = Regex.Matches(_variableModel.Range, @"\d+\.\d+|\d+");
            if (matches != null)
            {
                //创建对应长度的数组
                Array discreteValues = Array.CreateInstance(typeof(double), matches.Count);
                int i = 0;
                foreach (var match in matches)
                {
                    //根据变量单位类型，将字符串数值转换为内部值
                    double trueValue = _variableModel.UnitsOfMeasure.ParseUnit((int)_variableModel.Variable.UnitsType, match.ToString());
                    discreteValues.SetValue(trueValue, i);
                    i++;
                }
                //调用API设置离散值
                _variableModel.Variable.SetValueDiscreteValues(discreteValues);
            }
        }

        /// <summary>
        /// 添加变量范围限制
        /// 解析Range字符串（如"[10;20)"），设置变量的上下限和区间类型
        /// </summary>
        private void AddVariableRangeLimit()
        {
            string input = _variableModel.Range;
            //正则匹配区间格式：左括号 + 最小值 + 分号 + 最大值 + 右括号
             Regex RangeRegex = new Regex(@"^([(\[])\s*([^;]*)\s*;\s*([^)\]]*)\s*([)\]])$", RegexOptions.Compiled);
            var match = RangeRegex.Match(input.Trim());
            if (!match.Success)
                return;
            
            //提取区间组件
            char leftBracket = match.Groups[1].Value[0];
            string minStr = match.Groups[2].Value;
            string maxStr = match.Groups[3].Value;
            char rightBracket = match.Groups[4].Value[0];
            bool leftIsNull, rightIsNull;
            
            //提取数值部分（忽略单位并转换）
            double min = ExtractNumber(minStr, out leftIsNull);
            double max = ExtractNumber(maxStr, out rightIsNull);
            
            //根据括号和是否为空确定区间类型
            IntervalType type = GetIntervalType(leftBracket, leftIsNull, rightBracket, rightIsNull);
            
            //写入到Solid Edge变量
            if (type != IntervalType.Invalid)
            {
                double trueMinValue = _variableModel.UnitsOfMeasure.ParseUnit((int)_variableModel.Variable.UnitsType, min.ToString());
                double trueMaxValue = _variableModel.UnitsOfMeasure.ParseUnit((int)_variableModel.Variable.UnitsType, max.ToString());
                _variableModel.Variable.SetValueRangeValues(trueMinValue, (int)type, trueMaxValue);
            }
                

        }
        /// <summary>
        /// 提取数字
        /// </summary>
        /// <param name="input">输入值</param>
        /// <param name="isNull">是否为空</param>
        /// <returns></returns>
        private double ExtractNumber(string input, out bool isNull)
        {
            isNull = false;
            if (string.IsNullOrWhiteSpace(input))
            {
                isNull = true;
                return 0;
            }
            //提取数字部分（包括小数点和负号）
            var numMatch = Regex.Match(input.Trim(), @"[-+]?\d*\.?\d+");
            if (!numMatch.Success)
            {
                isNull = true;
                return 0;
            }
            return double.Parse(numMatch.Value);
        }

        /// <summary>
        /// 返回范围区间类型
        /// </summary>
        /// <param name="left">左区间</param>
        /// <param name="leftIsNull">左值是否为空</param>
        /// <param name="right">右区间</param>
        /// <param name="rightIsNull">右值是否为空</param>
        /// <returns></returns>
        private IntervalType GetIntervalType(char left, bool leftIsNull, char right, bool rightIsNull)
        {
            //逻辑判断区间类型：开区间、闭区间、半开半闭区间等
            if (leftIsNull && rightIsNull) return IntervalType.Invalid;
            if (left == '(' && rightIsNull) return IntervalType.OpenInfinite;
            if (leftIsNull && right == ')') return IntervalType.InfiniteOpen;
            if (left == '[' && rightIsNull) return IntervalType.CloseInfinite;
            if (leftIsNull && right == ']') return IntervalType.InfiniteClose;
            if (left == '(' && right == ')') return IntervalType.OpenOpen;
            if (left == '(' && right == ']') return IntervalType.OpenClosed;
            if (left == '[' && right == ')') return IntervalType.ClosedOpen;
            if (left == '[' && right == ']') return IntervalType.ClosedClosed;
            return IntervalType.Invalid;
        }
        /// <summary>
        /// 写入变量范围
        /// </summary>
        private void WriteRange()
        {
            try
            {
                if (string.IsNullOrEmpty(_variableModel.Range))   //范围限制设置为空
                    _variableModel.Variable.SetValueRangeValues(0, 0, 0);
                else if (_variableModel.Range.StartsWith("{")) //离散限制
                    AddVariableDiscreteLimit();
                else
                    AddVariableRangeLimit();
            }
            catch
            {
                throw new Exception("写入变量范围限制异常");
            }

        }


        /// <summary>
        /// 添加粘贴板上链接的变量
        /// 处理跨文档变量链接复制逻辑
        /// </summary>
        /// <param name="linkedVariables">链接变量名集合</param>
        private void AddLinkedVariableFromClipboard(HashSet<string> linkedVariables)
        {
            try
            {
                OccurrenceModel occurrenceModel = _variableModel.ParentNode.ParentNode as OccurrenceModel;
                //获取当前所有子节点的变量模型，用于重名检查
                var variableModels = occurrenceModel?.ChildNodes?
                              .SelectMany(vt => vt?.ChildNodes?.OfType<VariableModel>() ?? Enumerable.Empty<VariableModel>())
                              .ToList()
                    ?? new List<VariableModel>();
                
                foreach (var variableName in linkedVariables)
                {
                    //如果当前集合不包含该变量，则尝试从剪贴板添加
                    if (variableModels?.Where((v) => variableName == v.VariableName).Count() < 1)//当前集合不包含新增变量名称
                    {
                        if (occurrenceModel.LinkedVariables.Contains(variableName)) continue;
                        string sourcePath;
                        
                        //调用委托，执行具体的复制逻辑
                        bool hasCopied = _copyLinkedVariable.Invoke(variableName, out sourcePath);
                        if (hasCopied)
                        {
                            //通过API从剪贴板添加变量
                            SolidEdgeFramework.variable linkedVariable = occurrenceModel.Variables.AddFromClipboard(variableName);
                            occurrenceModel.LinkedVariables.Add(variableName);
                            
                            //添加链接来源信息属性
                            AddAttributeInfo(linkedVariable, "LinkVariableInfo", "VariableName", linkedVariable.DisplayName);
                            AddAttributeInfo(linkedVariable, "LinkVariableInfo", "SourcePath", sourcePath);
                        }
                    }

                }
            }
            catch
            {
                throw new Exception("粘贴变量异常");
            }
        }

        /// <summary>
        /// 添加attribute属性信息
        /// 用于在Solid Edge变量对象上存储元数据（如链接来源）
        /// </summary>
        /// <param name="variable">变量对象包括variable和dim</param>
        /// <param name="attributeSetName">属性集合名称</param>
        /// <param name="attributeName">属性名称</param>
        /// <param name="attributeValue">属性值</param>
        private void AddAttributeInfo(dynamic variable, string attributeSetName, string attributeName, string attributeValue)
        {
            if (variable != null)
            {
                //获取属性集合对象
                SolidEdgeFramework.AttributeSets attributeSets = variable.AttributeSets;
                //判断属性集是否存在
                if (variable.IsAttributeSetPresent[attributeSetName])
                {
                    //获取现有属性集
                    SolidEdgeFramework.AttributeSet attributeSet = attributeSets.Item(attributeSetName);
                    //获取属性对象
                    SolidEdgeFramework.Attribute attribute = attributeSet.Item(attributeName);
                    if (attribute == null)
                    {
                        //如果属性不存在则添加
                        attribute = attributeSet.Add(attributeName, SolidEdgeFramework.AttributeTypeConstants.seStringUnicode);
                        attribute.Value = attributeValue;
                    }
                    else
                    {
                        if (string.IsNullOrEmpty(attributeValue))
                        {
                            //如果属性值为空则移除属性集
                            attributeSets.Remove(attributeSetName);
                        }
                        else
                        {
                            //更新属性值
                            attribute.Value = attributeValue;
                        }
                    }
                }
                else
                {
                    //属性集不存在则创建
                    SolidEdgeFramework.AttributeSet attributeSet = attributeSets.Add(attributeSetName);
                    //创建属性并赋值
                    SolidEdgeFramework.Attribute attribute = attributeSet.Add(attributeName, SolidEdgeFramework.AttributeTypeConstants.seStringUnicode);
                    attribute.Value = attributeValue;
                }


            }

        }
    }
}
