using SqlHelper.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AdvancedWpfTreeGrid;
using VariableEditor.Models;

namespace VariableEditor.Services
{
    /// <summary>
    /// 装配体所有部件加载服务实现类
    /// 负责递归遍历Solid Edge总装的所有子装配和零件，构建完整的树形结构
    /// </summary>
    class AllOccurrenceLoadService : IAllOccurrencesLoadService
    {
        //加载变量列表服务接口，用于为每个部件加载变量
        private ILoadVariableListService _loadVariableListService;
        /// <summary>
        /// 构造函数
        /// 通过依赖注入初始化加载变量服务
        /// </summary>
        /// <param name="loadVariableListService">加载变量服务接口</param>
        public AllOccurrenceLoadService(ILoadVariableListService loadVariableListService)
        {
            _loadVariableListService = loadVariableListService;
        }
        /// <summary>
        /// 递归加载所有部件
        /// 遍历部件集合，为每个部件创建OccurrenceModel和OccurrenceSqlModel，并加载其变量
        /// </summary>
        public void LoadOccurrences(SolidEdgeAssembly.Occurrences occurrences, OccurrenceModel rootElement, OccurrenceModel parentElement, List<string> addedOccurrences ,OccurrenceSqlModel parentOccurrenceSqlModel,
            CopyLinkedVariable CopyLinkedVariable,int parentID ,ref int id)
        {
            //如果部件集合不为空，则开始遍历
            if (occurrences != null)
            {
                foreach (SolidEdgeAssembly.Occurrence occurrence in occurrences)
                {
                    try
                    {
                        //检查部件文件名是否已添加，避免重复加载
                        if (addedOccurrences.Contains(occurrence.OccurrenceFileName))
                            continue;
                        else
                            addedOccurrences.Add(occurrence.OccurrenceFileName);
                        //递增ID分配
                        id++;
                        //创建SQL模型对象，用于数据库存储
                        OccurrenceSqlModel occurrenceSqlModel = new OccurrenceSqlModel()
                        {
                            OccurrenceName = Path.GetFileName(occurrence.OccurrenceFileName),
                            ID = id,
                            ParentID = parentID,
                            ImageExtension = Path.GetExtension(occurrence.OccurrenceFileName),
                        };
                        //创建部件模型对象，用于UI显示
                        OccurrenceModel occurrenceModel = new OccurrenceModel()
                        {
                            Name = Path.GetFileName(occurrence.OccurrenceFileName),
                            Document = occurrence.OccurrenceDocument,
                            CopyLinkedVariableFromClipboard = CopyLinkedVariable,
                            HasChildNodes = true,
                            Occurrence = occurrence,
                            ImageExtension = Path.GetExtension(occurrence.OccurrenceFileName),
                            TopOccurrenceModel = rootElement,
                            IsTopAssembly = false,
                            SqlModel = occurrenceSqlModel
                        };
                        //将SQL模型添加到父节点的子集合
                        parentOccurrenceSqlModel.Children.Add(occurrenceSqlModel);
                        //加载该部件的所有变量
                        _loadVariableListService.LoadVariables(occurrenceModel);
                        //将部件模型添加到父节点的子集合
                        parentElement.ChildNodes.Add(occurrenceModel);
                        //如果是子装配，递归加载其下级部件
                        if (occurrence.Subassembly)
                        {
                            SolidEdgeAssembly.Occurrences subOccurrences = occurrence.OccurrenceDocument.Occurrences;
                            LoadOccurrences(subOccurrences, rootElement, occurrenceModel, addedOccurrences, occurrenceSqlModel, CopyLinkedVariable, id, ref id);
                        }
                    }
                    catch
                    {
                        //忽略单个部件加载失败，继续加载下一个
                    }
                    

                }
            }
        }
 
    }
}
