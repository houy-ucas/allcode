namespace VariableEditor.Services
{
    /// <summary>
    /// 范围限制分析接口
    /// 负责分析和验证变量的范围限制和离散值限制
    /// </summary>
    interface IRangeLimitAnalysisService
    {
        /// <summary>
        /// 分析离散值限制是否有效
        /// 检查输入值是否在指定的离散值集合中（如：10,20,30）
        /// </summary>
        /// <param name="input">输入值字符串</param>
        /// <param name="unint">单位字符串（用于值转换）</param>
        /// <returns>true表示输入值在离散集合中，false表示不在</returns>
        bool AnalysisDiscreteLimit(string input, string unint);
        /// <summary>
        /// 范围限制分析
        /// 检查输入值是否在指定的范围区间内（如：[10, 100]或(0, 50)）
        /// </summary>
        /// <param name="input">输入值字符串</param>
        /// <param name="unint">单位字符串（用于值转换）</param>
        /// <returns>true表示输入值在范围内，false表示超出范围</returns>
        bool AnalysisRangeLimit(string input, string unint);
    }
}