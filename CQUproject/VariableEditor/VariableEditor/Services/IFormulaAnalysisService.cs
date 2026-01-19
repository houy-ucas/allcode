using System.Collections.Generic;
using VariableEditor.Models;

namespace VariableEditor.Services
{
    /// <summary>
    /// 公式解析接口
    /// 负责解析和校验变量公式表达式的合法性
    /// </summary>
    interface IFormulaAnalysisService
    {
        /// <summary>
        /// 公式解析
        /// 从公式字符串中提取所有变量名称
        /// </summary>
        /// <param name="formula">公式字符串（如：a+b*sin(c)）</param>
        /// <returns>公式中包含的所有变量名称集合（去重）</returns>
        HashSet<string> FormulaAnalysis(string formula);

        /// <summary>
        /// 公式校验
        /// 验证公式语法是否正确，是否包含未定义的变量
        /// </summary>
        /// <param name="formula">待校验的公式字符串</param>
        /// <param name="formulaName">公式名称（用于错误提示）</param>
        /// <param name="allVariableNames">所有已定义的变量名称列表</param>
        /// <param name="checkResultStr">输出参数，校验失败时返回错误信息</param>
        /// <returns>true表示公式合法，false表示不合法</returns>
        bool FormulaCheck(string formula, string formulaName, List<string> allVariableNames ,  out string checkResultStr);
    }
}