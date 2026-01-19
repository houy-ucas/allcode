using ParametricGenerator.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ParametricGenerator.Services
{
    /// <summary>
    /// 变量编辑结果显示服务实现类
    /// 解析HTTP响应中的变量修改结果，更新到UI数据源
    /// 通过LINQ查询匹配变量名称实现数据同步
    /// </summary>
    class ShowVariableEditResultService : IShowVariableEditResultService
    {
        /// <summary>
        /// 将服务器返回的变量修改结果同步到界面参数列表
        /// 算法流程：
        /// 1. 遍历服务器返回的所有部件（occurrenceModels）
        /// 2. 对每个部件的变量列表进行遍历
        /// 3. 在界面参数列表中查找同名变量（LINQ Where匹配VariableName）
        /// 4. 更新界面参数的EditResult字段（触发UI刷新）
        /// </summary>
        /// <param name="parameterInfos">界面显示的参数对象集合（ObservableCollection实现自动UI更新）</param>
        /// <param name="occurrenceModels">服务器返回的部件对象集合（含变量修改结果）</param>
        public void ShowVariableEditResult(ObservableCollection<ParameterInfo> parameterInfos, List<OccurrenceModel> occurrenceModels)
        {
            //检查服务器响应数据是否有效
            if (occurrenceModels!=null)
            {
                //遍历响应中的每个部件
                foreach (OccurrenceModel occurrenceModel in occurrenceModels)
                {
                    //检查部件的变量集合是否有效
                    if (occurrenceModel?.Variables != null)
                    {
                        //遍历部件的每个变量
                        foreach (VariableModel variableModel in occurrenceModel.Variables)
                        {
                            //通过LINQ查询在界面参数列表中查找同名变量
                            var sameVaribaleModel = parameterInfos.Where((p) => p.VariableModel.VariableName == variableModel.VariableName).Select(p => p.VariableModel).ToList();
                            //如果找到匹配的变量，更新其EditResult字段
                            if (sameVaribaleModel.Count > 0)
                                sameVaribaleModel[0].EditResult = variableModel.EditResult;
                        }
                    }
                  
                }
            }

        }
    }
}
