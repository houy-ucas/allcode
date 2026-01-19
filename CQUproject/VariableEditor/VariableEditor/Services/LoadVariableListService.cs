using SqlHelper.Services;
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
    /// 加载变量列表服务实现类
    /// 从Solid Edge文档中读取6类变量：材料变量、物理属性、仿真变量、用户变量、PMI变量、尺寸变量
    /// 并构建树形结构的VariableModel集合
    /// </summary>
    class LoadVariableListService : ILoadVariableListService
    {
        //变量类型节点在子节点列表中的插入位置索引
        private int index;
        //数据库接口，用于查询关键变量
        private IDatabase _database;

        /// <summary>
        /// 构造函数
        /// 通过依赖注入初始化数据库服务
        /// </summary>
        /// <param name="database">数据库操作接口</param>
        public LoadVariableListService(IDatabase database)
        {
            _database = database;
        }
        /// <summary>
        /// 加载部件的所有变量
        /// 按顺序加载6类变量并构建树形结构
        /// </summary>
        public void LoadVariables(OccurrenceModel occurrenceModel)
        {
            try
            {
                //步骤1：获取Solid Edge文档对象和变量集合
                SolidEdgeFramework.SolidEdgeDocument solidEdgeDocument = occurrenceModel.Document as SolidEdgeFramework.SolidEdgeDocument;
                SolidEdgeFramework.Variables vars = solidEdgeDocument.Variables;
                occurrenceModel.Variables = vars;
                //用于存储材料相关变量名称，避免重复加载
                List<string> materialVariables = new List<string>();
                //重置插入索引
                index = 0;
                //步骤2：按顺序加载6类变量
                LoadVariableList(vars, occurrenceModel, solidEdgeDocument, SolidEdgeConstants.VariableVarType.SeVariableVarMaterialProperties, "材料变量", null);
                LoadVariableList(vars, occurrenceModel, solidEdgeDocument, SolidEdgeConstants.VariableVarType.SeVariableVarPhysicalProperties, "物理属性", materialVariables);
                LoadVariableList(vars, occurrenceModel, solidEdgeDocument, SolidEdgeConstants.VariableVarType.SeVariableVarSimulationVariable, "仿真变量", null);
                LoadVariableList(vars, occurrenceModel, solidEdgeDocument, SolidEdgeConstants.VariableVarType.SeVariableVarTypeVariable, "用户变量", materialVariables);
                LoadVariableList(vars, occurrenceModel, solidEdgeDocument, SolidEdgeConstants.VariableVarType.SeVariableVarTypePMIDimension, "PMI变量", null);
                LoadVariableList(vars, occurrenceModel, solidEdgeDocument, SolidEdgeConstants.VariableVarType.SeVariableVarTypeDimension, "尺寸变量", null);
            }
            catch
            {
                //加载失败时抛出异常
                throw new Exception("变量表加载错误");
            }
            
        }


        /// <summary>
        /// 加载变量表
        /// 根据指定的变量类型加载变量列表，并构建树节点
        /// </summary>
        /// <param name="vars">模型变量集合</param>
        /// <param name="occurrenceModel">模型对象</param>
        /// <param name="solidEdgeDocument">模型文档</param>
        /// <param name="varType">变量类型枚举</param>
        /// <param name="varTypeName">变量类型名称（如"尺寸变量"）</param>
        /// <param name="materialVariables">材料表变量集合（用于去重）</param>
        private void LoadVariableList(SolidEdgeFramework.Variables vars, OccurrenceModel occurrenceModel,
            SolidEdgeFramework.SolidEdgeDocument solidEdgeDocument, SolidEdgeConstants.VariableVarType varType, string varTypeName, List<string> materialVariables)
        {
            //查询条件设置
            string pFindCriterium = "*";
            object namedBy = SolidEdgeConstants.VariableNameBy.seVariableNameByBoth;
            object caseInsensitive = false;
            
            //创建类型节点并插入
            VariableTypeModel variableTypeModel = new VariableTypeModel() { HasChildNodes = true, Name = varTypeName };
            occurrenceModel.ChildNodes.Insert(index, variableTypeModel);
            index++; //更新插入位置
            
            //查询Solid Edge变量
            SolidEdgeFramework.VariableList variableList = (SolidEdgeFramework.VariableList)vars.Query(pFindCriterium, namedBy, varType, caseInsensitive);
            List<VariableModel> variableModels = new List<VariableModel>();
            for (int i = 1; i <= variableList.Count; i++)
            {
                var item = variableList.Item(i);
                var itemType = item.GetType();
                var objectType = (SolidEdgeFramework.ObjectType)itemType.InvokeMember("Type", System.Reflection.BindingFlags.GetProperty, null, item, null);
                SolidEdgeFramework.UnitsOfMeasure unitsOfMeasure = occurrenceModel.Document.UnitsOfMeasure;
                switch (objectType)
                {
                    case SolidEdgeFramework.ObjectType.igDimension:
                        //处理尺寸对象
                        var dimension = (SolidEdgeFrameworkSupport.Dimension)item;
                        VariableModel dimModel = new VariableModel()
                        {
                            Type = "Dim",
                            Variable = dimension,
                            UnitsOfMeasure = unitsOfMeasure,
                            CopyLinkedVariableFromClipboard = occurrenceModel.CopyLinkedVariableFromClipboard,
                            Document = solidEdgeDocument,
                            VariableType = variableTypeModel.Name,
                            IsEdited = false,
                            IsLoading = true
                        };
                        LoadVariable(dimModel);
                        variableModels.Add(dimModel);
                        dimModel.IsLoading = false;

                        break;
                    case SolidEdgeFramework.ObjectType.igVariable:
                        //处理变量对象
                        var variable = (SolidEdgeFramework.variable)item;
                        if (variable.IsSuppressVariable)
                            continue;
                        //检查是否为链接变量
                        if (GetLinkedVariable(variable))
                        {
                            if (!occurrenceModel.LinkedVariables.Contains(variable.DisplayName))
                                occurrenceModel.LinkedVariables.Add(variable.DisplayName);
                            continue;
                        }
                        VariableModel variableModel = new VariableModel()
                        {
                            Type = "Var",
                            Variable = variable,
                            UnitsOfMeasure = unitsOfMeasure,
                            CopyLinkedVariableFromClipboard = occurrenceModel.CopyLinkedVariableFromClipboard,
                            Document = solidEdgeDocument,
                            VariableType = variableTypeModel.Name,
                            IsEdited = false,
                            IsLoading = true
                        };
                        LoadVariable(variableModel);
                        variableModels.Add(variableModel);
                        variableModel.IsLoading = false;

                        break;
                }
            }
            var models = variableModels.OrderBy((v) => v.VariableName); //根据变量名称进行排序
            foreach (var model in models)
            {
                //去除用户变量中重复的物理属性变量
                if (materialVariables != null && varTypeName == "物理属性")
                    materialVariables.Add(model.VariableName);
                else if (materialVariables != null && varTypeName == "用户变量")
                {
                    if (materialVariables.Contains(model.VariableName))
                        continue;
                }
                variableTypeModel.ChildNodes.Add(model);
            }
        }

        /// <summary>
        /// 加载关键变量
        /// 遍历变量列表，识别关键变量并在数据库中进行验证
        /// 处理重名变量的情况
        /// </summary>
        /// <param name="variableModels">待处理的变量模型集合</param>
        public void LoadKeyVariables(IEnumerable<VariableModel> variableModels)
        {
            if (variableModels!=null)
            {
                foreach (var model in variableModels)
                {
                    //获取父节点所在的OccurrenceModel
                    OccurrenceModel occurrenceModel = model.ParentNode.ParentNode as OccurrenceModel;
                    //查找同名的其他变量
                    var sameVariableModels = variableModels.Where((v) => v.VariableName == model.VariableName).ToList();
                    
                    //情况1：变量名唯一，或者是特定的系统变量类型（物理属性、材料、仿真等）
                    if (sameVariableModels.Count == 1
                        || model.VariableType == "物理属性" || model.VariableType == "材料变量" || model.VariableType == "仿真变量"
                       || model.VariableName == "PhysicalProperties_Density" || model.VariableName == "PhysicalProperties_Accuracy")
                    {
                        //将其添加到顶层Occurrence的所有变量名列表中
                        if (!occurrenceModel.TopOccurrenceModel.AllVariableNames.Contains(model.VariableName))
                            occurrenceModel.TopOccurrenceModel.AllVariableNames.Add(model.VariableName);
                        
                        //设置显示名称为变量名，并标记为有效
                        model.DisplayName = model.VariableName;
                        model.VariableDisplayNameValid = true;
                        
                        //如果存在数据库表，且变量非只读，则检查是否为关键变量
                        if (occurrenceModel.TopOccurrenceModel.ExistTable)
                        {
                            if (!model.IsReadOnly)
                                model.IsKeyVariable = _database.CheckIsKeyVariable(occurrenceModel.TopOccurrenceModel.TableName,
                                    Path.Combine(occurrenceModel.TopOccurrenceModel.TableName, occurrenceModel.SqlModel.OccurrenceName), model.DisplayName);
                        }
                        
                        //更新SqlModel中的变量集合
                        var vars = occurrenceModel.SqlModel.Variables.Where((v) => ((dynamic)v).VariableName == model.VariableName).ToList();
                        if (model.IsKeyVariable)
                        {
                            //如果是关键变量但列表中没有，则添加
                            if (vars.Count() < 1)
                                occurrenceModel.SqlModel.Variables.Add(model);
                        }
                        else
                        {
                            //如果不是关键变量但列表中有，则移除
                            if (vars.Count() == 1)
                                occurrenceModel.SqlModel.Variables.Remove(model);
                        }
                    }
                    else if (sameVariableModels.Count > 1)  //情况2：存在重名变量
                    {
                        //从所有变量名列表中移除
                        if (occurrenceModel.TopOccurrenceModel.AllVariableNames.Contains(model.VariableName))
                            occurrenceModel.TopOccurrenceModel.AllVariableNames.Remove(model.VariableName);
                        
                        //将所有同名变量标记为无效，并从SqlModel中移除
                        foreach (VariableModel sameVariableModel in sameVariableModels)
                        {
                            sameVariableModel.IsLoading = true;
                            sameVariableModel.DisplayName = "";
                            sameVariableModel.VariableDisplayNameValid = false;
                            sameVariableModel.IsKeyVariable = false;
                            OccurrenceModel sameOccurrence = sameVariableModel.ParentNode.ParentNode as OccurrenceModel;
                            if (sameOccurrence.SqlModel.Variables.Contains(sameVariableModel))
                                sameOccurrence.SqlModel.Variables.Remove(sameVariableModel);
                            sameVariableModel.IsLoading = false;
                        }

                    }

                }
            }
          
        }
        /// <summary>
        /// 获取所有的变量表对象
        /// 递归遍历树形结构获取所有VariableModel节点
        /// </summary>
        /// <param name="collection">树形节点集合</param>
        /// <returns>变量模型集合</returns>
        private IEnumerable<VariableModel> GetAllVariables(IEnumerable<TreeGridNode> collection)
        {
            return collection.SelectMany(item =>
            {
                if (item is VariableModel varItem) return new[] { varItem };
                else if (item is OccurrenceModel occItem) return GetAllVariables(occItem.ChildNodes);
                else
                {
                    VariableTypeModel varTypeItem = item as VariableTypeModel;
                    return GetAllVariables(varTypeItem.ChildNodes);
                }
            });
        }

        /// <summary>
        /// 加载单个变量的详细信息
        /// </summary>
        /// <param name="variableModel">变量对象模型</param>
        private void LoadVariable(VariableModel variableModel)
        {
            //设置基本属性
            variableModel.VariableName = variableModel.Variable.DisplayName;
            variableModel.Formula = variableModel.Variable.Formula;
            variableModel.IsReadOnly = variableModel.Variable.IsReadOnly;
            variableModel.Comment = variableModel.Variable.GetComment();
            
            //解析单位值和限制范围
            GetUnitValue(variableModel);
            GetValueRangeLimit(variableModel);
            
            //根据公式和范围限制更新只读状态
            variableModel.FormalAndRangeReadOnly = variableModel.IsReadOnly;
            if (!string.IsNullOrEmpty(variableModel.Formula) || !string.IsNullOrEmpty(variableModel.Range))
                variableModel.FormalAndRangeReadOnly = false;
        }


        /// <summary>
        /// 获取变量带单位的值
        /// 解析FormattedUnit，分离数值和单位
        /// </summary>
        private void GetUnitValue(VariableModel variableModel)
        {
            double value = 0;
            //如果值不是NaN，则获取具体数值
            if (!double.IsNaN(variableModel.Variable.Value))
                value = variableModel.Variable.Value;
            
            //格式化单位字符串 (例如 "10.5 mm")
            string unitValue = variableModel.UnitsOfMeasure.FormatUnit((int)variableModel.Variable.UnitsType, value);
            
            //分割数值和单位
            string[] valueInfos = unitValue.Split(' ');
            if (valueInfos.Length > 0)
            {
                if (!double.IsNaN(variableModel.Variable.Value))
                    variableModel.Value = valueInfos[0];
            }
            if (valueInfos.Length > 1)
                variableModel.Unit = valueInfos[1];
        }
        /// <summary>
        /// 获取值范围限制
        /// 支持离散值集合和连续数值范围
        /// </summary>
        private void GetValueRangeLimit(VariableModel variableModel)
        {
            Array outputDiscreteValues = Array.CreateInstance(typeof(double), 0);
            int discreteValueNum;
            
            //获取离散值列表
            if (variableModel.Variable is SolidEdgeFramework.variable)
                variableModel.Variable.GetDiscreteValues(out outputDiscreteValues);
            else
                variableModel.Variable.GetDiscreteValues(out discreteValueNum, out outputDiscreteValues);
            
            if (outputDiscreteValues?.Length > 0)   //离散值限制
            {
                variableModel.LimitType = RangeLimitType.Discrete;
                variableModel.Range = "{";
                for (int i = 0; i < outputDiscreteValues.Length; i++)
                {
                    if (i != 0)
                        variableModel.Range += ";";
                    string unitValue = variableModel.UnitsOfMeasure.FormatUnit((int)variableModel.Variable.UnitsType, (double)outputDiscreteValues.GetValue(i));
                    variableModel.Range += unitValue;
                }
                variableModel.Range += "}";
            }
            else  //范围限制
            {
                variableModel.LimitType = RangeLimitType.Range;
                double highValue = 0;
                double lowValue = 0;
                int condition = 0;
                //获取数值范围及条件类型
                variableModel.Variable.GetValueRangeValues(out lowValue, out condition, out highValue);
                string high = variableModel.UnitsOfMeasure.FormatUnit((int)variableModel.Variable.UnitsType, highValue);
                string low = variableModel.UnitsOfMeasure.FormatUnit((int)variableModel.Variable.UnitsType, lowValue);
                
                //根据condition值构造范围字符串
                switch (condition)
                {
                    case 7:
                    case 39:
                    case 71:
                    case 103:
                        variableModel.Range = $"[{low};{high})";
                        break;
                    case 15:
                    case 47:
                    case 79:
                    case 111:
                        variableModel.Range = $"[{low};{high}]";
                        break;
                    case 3:
                    case 35:
                        variableModel.Range = $"[{low};)";
                        break;
                    case 1:
                    case 33:
                        variableModel.Range = $"({low};)";
                        break;
                    case 5:
                    case 37:
                    case 69:
                    case 101:
                        variableModel.Range = $"({low};{high})";
                        break;
                    case 13:
                    case 45:
                    case 77:
                    case 109:
                        variableModel.Range = $"({low};{high}]";
                        break;
                    case 12:
                    case 108:
                        variableModel.Range = $"(;{high}]";
                        break;
                    case 4:
                    case 100:
                        variableModel.Range = $"(;{high})";
                        break;
                }

            }
        }

        /// <summary>
        /// 判断是否为链接的变量
        /// 检查变量是否包含LinkVariableInfo属性集
        /// </summary>
        /// <param name="variable">变量对象</param>
        /// <returns>如果是链接变量返回true，否则返回false</returns>
        private bool GetLinkedVariable(SolidEdgeFramework.variable variable)
        {
            try
            {
                if (variable != null)
                {
                    //检查是否存在LinkVariableInfo属性集
                    SolidEdgeFramework.AttributeSets attributeSets = variable.AttributeSets;
                    if (variable.IsAttributeSetPresent["LinkVariableInfo"])
                        return true;
                    else
                        return false;
                }
                else
                    return false;
            }
            catch
            {
                //发生异常时默认为非链接变量
                return false;
            }
        }


    }
}
