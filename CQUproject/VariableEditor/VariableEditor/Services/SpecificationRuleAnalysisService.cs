using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace VariableEditor.Services
{
    /// <summary>
    /// 规格规则字符解析服务实现类
    /// </summary>
    class SpecificationRuleAnalysisService : ISpecificationRuleAnalysisService
    {
        //解析正则表达式
        private readonly Regex pattern = new Regex(
       @"^\((.*?)\)\s*(>=|<=|>|<|=)\s*\((.*?)\)$",
       RegexOptions.Compiled);

        /// <summary>
        /// 解析规则字符串
        /// </summary>
        /// <param name="input">输入规则字符串</param>
        /// <returns>返回(左值, 操作符, 右值)</returns>
        public (string left, string op, string right) Parse(string input)
        {
            try
            {
                //执行正则匹配
                var match = pattern.Match(input);
                if (!match.Success)
                    return ("", "", "");
                //返回提取的左值、操作符和右值
                return (
                    match.Groups[1].Value,
                    match.Groups[2].Value,
                    match.Groups[3].Value
                );
            }
            catch
            {
                //解析异常返回空元组
                return ("", "", "");
            }
            
        }
    }
}
