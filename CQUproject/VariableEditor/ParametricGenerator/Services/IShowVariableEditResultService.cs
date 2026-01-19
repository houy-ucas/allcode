using ParametricGenerator.Models;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ParametricGenerator.Services
{
    /// <summary>
    /// 变量编辑结果显示服务接口
    /// 负责将服务器返回的变量修改结果同步到UI显示的参数列表
    /// 通过匹配变量名称更新EditResult字段
    /// </summary>
    interface IShowVariableEditResultService
    {
        /// <summary>
        /// 将服务器返回的变量修改结果同步到界面参数列表
        /// 遍历服务器响应的所有部件和变量，匹配VariableName后更新EditResult
        /// </summary>
        /// <param name="parameterInfos">界面显示的参数对象集合（需要更新EditResult）</param>
        /// <param name="occurrenceModels">服务器返回的部件对象集合（含EditResult）</param>
        void ShowVariableEditResult(ObservableCollection<ParameterInfo> parameterInfos, List<OccurrenceModel> occurrenceModels);
    }
}