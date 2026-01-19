namespace VariableEditor.Services
{
    /// <summary>
    /// 规格规则字符解析服务接口
    /// 负责解析规格规则表达式（如：a>10, b<=20, c==30），提取左操作数、运算符、右操作数
    /// </summary>
    interface ISpecificationRuleAnalysisService
    {
        /// <summary>
        /// 解析输入规格规则字符串
        /// 从规则表达式中提取左值、运算符、右值三个部分
        /// </summary>
        /// <param name="input">输入的规则字符串（如："variableName > 100"）</param>
        /// <returns>返回包含三个元素的元组：left（左操作数）、op（运算符）、right（右操作数）</returns>
        (string left, string op, string right) Parse(string input);
    }
}