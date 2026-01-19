using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace VariableEditor.Services
{
    /// <summary>
    /// 范围限制分析服务实现类
    /// 负责分析和验证变量的范围限制和离散值限制
    /// </summary>
    class RangeLimitAnalysisService : IRangeLimitAnalysisService
    {
        /// <summary>
        /// 分析离散值限制是否有效
        /// </summary>
        /// <param name="input">输入值</param>
        /// <param name="unit">单位</param>
        /// <returns>有效返回true，否则false</returns>
        public bool AnalysisDiscreteLimit(string input, string unit)
        {
            try
            {
                if (string.IsNullOrEmpty(input))
                    return true;
                string processed = input.Trim();
                bool hasBraces = processed.StartsWith("{") && processed.EndsWith("}");
                if (hasBraces) processed = processed.Substring(1, processed.Length - 2).Trim();
                string inner = processed;
                if (string.IsNullOrEmpty(inner))
                    return false;
                //分割条目
                string[] values = inner.Split(';')
                                       .Select(x => x.Trim())
                                       .Where(x => !string.IsNullOrEmpty(x))
                                       .ToArray();

                return CheckValue(values, unit);
            }
            catch
            {
                return false;
            }
           
        }

        /// <summary>
        /// 范围限制分析
        /// </summary>
        /// <param name="input">输入值</param>
        /// <param name="unit">单位</param>
        /// <returns>有效返回true，否则false</returns>
        public bool AnalysisRangeLimit(string input, string unit)
        {
            try
            {
                if (string.IsNullOrEmpty(input))
                    return true;
                //验证边界符号格式
                Regex rangeRegex = new Regex(@"^([(\[])\s*([^;]*)\s*;\s*([^)\]]*)\s*([)\]])$", RegexOptions.Compiled);
                var match = rangeRegex.Match(input.Trim());
                if (!match.Success)
                    return false;
                string content = input.Substring(1, input.Length - 2).Trim();
                //分割数值对
                string[] values = content.Split(';')
                                       .Select(x => x.Trim())
                                       .Where(x => !string.IsNullOrEmpty(x))
                                       .ToArray();
                if (values.Length > 2 || values.Length < 1)
                    return false;
                return CheckValue(values, unit);
            }
            catch
            {
                return false;
            }
           
        }

        /// <summary>
        /// 检查数值格式
        /// </summary>
        /// <param name="values">数值数组</param>
        /// <param name="unit">单位</param>
        /// <returns>格式正确返回true，否则false</returns>
        private bool CheckValue(string[] values, string unit)
        {
            //验证数值格式
            foreach (var value in values)
            {
                string escapedUnit = "";
                if (!string.IsNullOrEmpty(unit))
                     escapedUnit = Regex.Escape(unit);

                //匹配正负整数、小数、科学计数法，数字与单位之间可有空格
                string pattern = @"^[+-]?(?:\d+(?:\.\d+)?|\.\d+)(?:[eE][+-]?\d+)?\s*(?:" + escapedUnit + ")?$";
                if (!Regex.IsMatch(value.Trim(), pattern, RegexOptions.IgnoreCase))
                    return false;
            }
            return true ;
        }
    }
}
