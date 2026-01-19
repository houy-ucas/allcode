using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using VariableEditor.Models;

namespace VariableEditor.Services
{
    /// <summary>
    /// 公式解析服务实现类
    /// 支持数学运算符、函数调用、VBScript外部函数的解析和验证
    /// </summary>
    class FormulaAnalysisService : IFormulaAnalysisService
    {

        //支持的运算符列表
        readonly string[] operators = { "+", "-", "*", "/", "%", "^", "<=", ">=", "<>", "<", ">", "=" };

        //支持的内置函数名（不区分大小写）
        readonly HashSet<string> functions = new HashSet<string>(
           new[] { "sin", "cos", "tan", "abs", "acos", "asin", "atn", "degrees", "exp", "fix", "int", "log", "pi", "radians", "rnd", "sgn", "sqr", "if" },
           StringComparer.OrdinalIgnoreCase
       );

        //正则表达式：匹配数字（支持正负号和小数）
        readonly Regex numberRegex = new Regex(@"^[+-]?\d+(\.\d+)?$", RegexOptions.Compiled);
        //正则表达式：匹配变量名（字母或汉字开头，后续可包含字母数字下划线汉字）
        readonly Regex variableRegex = new Regex(@"^[A-Za-z\u4E00-\u9FFF][A-Za-z0-9_\u4E00-\u9FFF]*$", RegexOptions.Compiled);
        //正则表达式：匹配运算符
        readonly Regex operatorRegex = new Regex(@"^(<=|>=|<>|=|<|>|\+|-|\*|/|%|\^)$", RegexOptions.Compiled);
        //正则表达式：匹配函数调用（如：sin(x)）
        readonly Regex functionRegex = new Regex(@"^([A-Za-z]+)\((.*)\)$", RegexOptions.Compiled);
        //正则表达式：匹配VBScript外部函数（如：C:\path\file.fun(x)）
        readonly Regex vbScriptRegex = new Regex(@"^([A-Za-z]:\\(?:[^\\/:*?""<>|\r\n]+\\)*[^\\/:*?""<>|\r\n]+)\.([^()]+)\((.*?)\)$", RegexOptions.Compiled);

        /// <summary>
        /// 解析表达式
        /// 验证表达式语法的正确性（运算符连接、函数调用等）
        /// </summary>
        /// <param name="expr">表达式字符串</param>
        /// <returns>解析成功返回true，失败抛出异常</returns>
        private bool ParseExpression(string expr)
        {
            //将表达式分解为token列表
            var tokens = Tokenize(expr);
            //标记上一个token是否为运算符，初始为true
            bool lastTokenIsOperator = true;
            int index = 0;
            foreach (var token in tokens)
            {
                index++;
                //情况1：token是数字
                if (numberRegex.IsMatch(token))
                {
                    lastTokenIsOperator = false;
                    continue;
                }
                //情况2：token是运算符
                if (operatorRegex.IsMatch(token))
                {
                    //运算符前必须有操作数，且不是最后一个token
                    if (!lastTokenIsOperator && index < tokens.Count)
                    {
                        lastTokenIsOperator = true;
                        continue;
                    }
                    else
                        throw new Exception($"运算符连接错误");
                }
                //情况3：token是变量名
                if (variableRegex.IsMatch(token))
                {
                    //如果变量名恰好是函数名，则报错（函数必须带括号）
                    if (functions.Contains(token))
                    {
                        throw new Exception($"函数{token}不包含参数");
                    }
                    lastTokenIsOperator = false;
                    continue;
                }


                //情况4：token是函数调用
                var funcMatch = functionRegex.Match(token);
                if (funcMatch.Success)
                {
                    var funcName = funcMatch.Groups[1].Value;
                    //验证函数名是否为已知函数
                    if (!functions.Contains(funcName))
                        throw new Exception($"未知函数: {funcName}");
                    //递归解析函数参数
                    ParseParameters(funcMatch.Groups[2].Value, funcName);
                    lastTokenIsOperator = false;
                    continue;
                }

                //情况5：token是VBScript外部函数调用
                var vbMatch = vbScriptRegex.Match(token);
                if (vbMatch.Success)
                {
                    //递归解析外部函数参数
                    ParseParameters(vbMatch.Groups[3].Value, null);
                    lastTokenIsOperator = false;
                    continue;
                }

                //其他情况：无法识别的token
                throw new Exception($"{token}公式错误");
            }
            return true;
        }


        /// <summary>
        /// VB脚本函数变量名解析
        /// </summary>
        /// <param name="formula">公式</param>
        /// <param name="linkedVariables">变量名称集合</param>
        /// <returns></returns>
        private string VbScriptFuncAnalysis(string formula, HashSet<string> linkedVariables)
        {
            var pathFuncPattern = @"[A-Za-z]:\\(?:[^\\/:*?""<>|\r\n]+\\)*[^\\/:*?""<>|\r\n\.]+\.[A-Za-z_]\w*\((?>[^()]|\((?<Depth>)|\)(?<-Depth>))*(?(Depth)(?!))\)";
            var pathFuncParts = Regex.Matches(formula, pathFuncPattern)
                                  .Cast<Match>()
                                  .Select(m => m.Value);
            foreach (string pathFuncPart in pathFuncParts)
            {
                //提取参数部分中的变量
                var argsPart = Regex.Match(pathFuncPart, @"\((.*)\)").Groups[1].Value;
                argsPart = VbScriptFuncAnalysis(argsPart, linkedVariables);
                var argIds = Regex.Matches(argsPart, @"\b[a-zA-Z\u4e00-\u9fa5][a-zA-Z0-9\u4e00-\u9fa5_]*\b|")
                                  .Cast<Match>()
                                  .Select(m => m.Value);
                foreach (var v in argIds)
                {
                    if (!functions.Contains(v.ToUpper()) && !string.IsNullOrWhiteSpace(v) &&
                        Regex.IsMatch(v, @"\b[a-zA-Z\u4e00-\u9fa5][a-zA-Z0-9\u4e00-\u9fa5_]*\b|"))
                    {
                        linkedVariables.Add(v);
                    }
                }
                formula = formula.Replace(pathFuncPart, "");  //去除脚本函数匹配
            }
            return formula;

        }


        /// <summary>
        /// 按运算符分割，保留括号内结构
        /// </summary>
        /// <param name="expr">表达式</param>
        /// <returns></returns>
        List<string> Tokenize(string expr)
        {
            var tokens = new List<string>();
            string current = "";
            int depth = 0;
            int i = 0;
            //按优先长度匹配运算符
            var sortedOps = new List<string>(operators);
            sortedOps.Sort((a, b) => b.Length.CompareTo(a.Length));

            while (i < expr.Length)
            {
                //处理左括号，增加深度
                if (expr[i] == '(') { depth++; current += expr[i]; i++; continue; }
                //处理右括号，减少深度
                if (expr[i] == ')') { depth--; current += expr[i]; i++; continue; }
                bool matchedOp = false;
                //仅在不在括号内时匹配运算符
                if (depth == 0)
                {
                    foreach (var op in sortedOps)
                    {
                        if (expr.Substring(i).StartsWith(op))
                        {
                            //将之前的累积字符作为token添加
                            if (!string.IsNullOrWhiteSpace(current)) tokens.Add(current.Trim());
                            //添加运算符
                            tokens.Add(op);
                            current = "";
                            i += op.Length;
                            matchedOp = true;
                            break;
                        }
                    }
                }
                //非运算符字符，累积到current
                if (!matchedOp)
                {
                    current += expr[i];
                    i++;
                }
            }
            if (!string.IsNullOrWhiteSpace(current))
                tokens.Add(current.Trim());
            return tokens;
        }


        /// <summary>
        /// 解析参数列表，递归校验
        /// </summary>
        /// <param name="paramContent">参数内容</param>
        /// <param name="functionName">函数名</param>
        private void ParseParameters(string paramContent, string functionName)
        {
            //参数按逗号分割，但需要保持括号匹配
            var parameters = new List<string>();
            string current = "";
            int depth = 0;
            foreach (var ch in paramContent)
            {
                if (ch == '(') { depth++; current += ch; }
                else if (ch == ')') { depth--; current += ch; }
                else if (ch == ',' && depth == 0)
                {
                    parameters.Add(current.Trim());
                    current = "";
                }
                else
                {
                    current += ch;
                }
            }
            if (!string.IsNullOrWhiteSpace(current))
                parameters.Add(current.Trim());
            if (!string.IsNullOrEmpty(functionName))
            {
                switch (functionName.ToLower())
                {
                    case "pi":
                        if (parameters.Count > 0)
                            throw new Exception("PI不能包含参数");
                        break;
                    case "if":
                        if (parameters.Count != 3)
                            throw new Exception("if函数参数错误");
                        break;
                    default:
                        if (parameters.Count != 1)
                            throw new Exception($"{functionName}函数参数错误");
                        break;

                }
            }
            else
            if (parameters.Count < 1) throw new Exception("脚本参数不能为空");
            foreach (var param in parameters)
            {
                if (string.IsNullOrWhiteSpace(param))
                    throw new Exception("函数/脚本参数不能为空");
                ParseExpression(param); //递归校验参数
            }
        }
        /// <summary>
        /// 公式检查
        /// </summary>
        /// <param name="formula">公式</param>
        /// <param name="formulaName">公式名</param>
        /// <param name="allVariableNames">所有变量名</param>
        /// <param name="checkResultStr">检查结果</param>
        /// <returns></returns>
        public bool FormulaCheck(string formula, string formulaName, List<string> allVariableNames, out string checkResultStr)
        {
            checkResultStr = "";
            if (string.IsNullOrEmpty(formula))
                return true;
            bool result = true;
            try
            {
                //解析表达式
                result = ParseExpression(formula);
            }
            catch (Exception ex)
            {
                checkResultStr = ex.Message;
                return false;
            }
            if (result)
            {
                //获取公式关联的变量名
                HashSet<string> linkedVariableNames = FormulaAnalysis(formula);
                var allNames = allVariableNames?.Select((v) => v.ToUpper());
                if (linkedVariableNames?.Count > 0 &&allNames!=null)
                {
                    foreach (var linkedVariableName in linkedVariableNames)
                    {
                        //检查变量是否存在于变量列表中
                        if (!allNames.Contains(linkedVariableName.ToUpper()))
                        {
                            result = false;
                            checkResultStr = $"{formulaName}不包含变量名{linkedVariableName}";
                            break;
                        }
                    }
                }

            }
            return result;
        }

        /// <summary>
        /// 公式分析
        /// </summary>
        /// <param name="formula">公式</param>
        /// <returns></returns>
        public HashSet<string> FormulaAnalysis(string formula)
        {
            try
            {
                HashSet<string> linkedVariables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                Regex regex = new Regex(@"\b[a-zA-Z\u4e00-\u9fa5][a-zA-Z0-9\u4e00-\u9fa5_]*\b");//(@"\b[a-zA-Z][a-zA-Z0-9_]*\b");
                //处理VBScript函数
                formula = VbScriptFuncAnalysis(formula, linkedVariables);
                //匹配变量名
                MatchCollection matches = regex.Matches(formula);
                foreach (Match match in matches)
                {
                    string token = match.Value;
                    //排除内置函数
                    if (!functions.Contains(token.ToUpper()) && !string.IsNullOrWhiteSpace(token))
                    {
                        linkedVariables.Add(token);
                    }
                }
                return linkedVariables;

            }
            catch
            {
                return null;
            }

        }


    }
}
