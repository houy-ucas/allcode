using ParametricGenerationServer.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGenerationServer.Services
{
    /// <summary>
    /// 总装模型创建服务实现类
    /// 负责参数化模型生成的核心流程：打包标准模型、修改变量、追踪部件变化、保存STEP文件
    /// 使用Solid Edge COM API进行CAD操作
    /// </summary>
    public class CreateAssemblyService : ICreateAssemblyService
    {
        //保存修改部件服务：负责STEP导出和JSON记录
        private ISaveChangePartsService _saveChangePartsService;
        //日志记录器
        private ILogger<CreateAssemblyService> _logger;

        /// <summary>
        /// 构造函数：通过依赖注入初始化服务
        /// </summary>
        /// <param name="saveChangePartsService">部件保存服务接口</param>
        /// <param name="logger">日志记录器</param>
        public CreateAssemblyService(ISaveChangePartsService saveChangePartsService, ILogger<CreateAssemblyService> logger)
        {
            _saveChangePartsService = saveChangePartsService;
            _logger = logger;
        }

        /// <summary>
        /// 创建参数化总装模型
        /// 完整流程：打包标准模型→启动Solid Edge→修改变量→追踪变化→保存STEP文件
        /// </summary>
        /// <param name="occurrenceModels">包含变量修改信息的部件对象集合</param>
        /// <param name="standardAssemblyPath">标准装配模型完整路径</param>
        /// <param name="savePath">新生成模型保存路径</param>
        /// <param name="resultInfo">输出参数：生成结果信息</param>
        /// <returns>0表示成功，-1表示失败</returns>
        public int CreateAssemblyModel(List<OccurrenceModel> occurrenceModels, string standardAssemblyPath, string savePath, out string resultInfo)
        {
            resultInfo = "";
            //步骤1：使用DesignManager打包标准模型到新目录
            string topAssemblyPath = ExportStandardAssemblyModel(standardAssemblyPath, savePath, out resultInfo);
            if (File.Exists(topAssemblyPath))
            {
                _logger.LogInformation($"{topAssemblyPath}模型文件生成完成");
                _logger.LogInformation($"3D软件启动");
                //步骤2：启动Solid Edge应用程序
                Type type = Type.GetTypeFromProgID("SolidEdge.Application");
                SolidEdgeFramework.Application application = (SolidEdgeFramework.Application)Activator.CreateInstance(type);
                if (application != null)
                {
                    try
                    {
                        //设置Solid Edge为静默模式（不显示弹窗和界面）
                        application.DisplayAlerts = false;
                        application.Visible = false;
                        _logger.LogInformation($"{topAssemblyPath}模型文件打开");
                        //步骤3：打开总装文档
                        SolidEdgeAssembly.AssemblyDocument topAssemblyDocument = application.Documents.Open(topAssemblyPath);
                        List<SuppressModel> suppressModels = new List<SuppressModel>();
                        List<string> changeParts = new List<string>();
                        List<OccurrenceEditInfoModel> addedOccurrenceInfoModels = new List<OccurrenceEditInfoModel>();
                        if (topAssemblyDocument != null)
                        {
                            _logger.LogInformation($"{topAssemblyPath}模型文件打开完成,获取所有部件原有位置信息");
                            List<OccurrenceEditInfoModel> allOccurrenceInfos = new List<OccurrenceEditInfoModel>();
                            bool existEdit;
                            //步骤4：第一次遍历-记录所有部件的原始位置矩阵
                            GetEditedOccurrenceInfos(topAssemblyDocument, topAssemblyDocument.Occurrences, null, allOccurrenceInfos, true, suppressModels, changeParts, out existEdit);
                            _logger.LogInformation($"开始修改变量信息");
                            bool existEditVariable;
                            //步骤5：修改顶层文档的变量
                            EditVariable(topAssemblyDocument, occurrenceModels, savePath, true, out existEditVariable);
                            bool existEditedOccurrence;
                            //步骤6：递归修改所有部件的变量
                            EditOccurrenceVariables(topAssemblyDocument.Occurrences, occurrenceModels, savePath,
                                topAssemblyDocument, out existEditedOccurrence, allOccurrenceInfos, addedOccurrenceInfoModels);
                            _logger.LogInformation($"修改变量信息完成");
                            //步骤7：更新模型以应用变量修改
                            topAssemblyDocument.UpdateAll();
                            _logger.LogInformation($"获取所有部件变量更新后位置信息");
                            //步骤8：第二次遍历-记录修改后的位置矩阵，识别变化的部件
                            GetEditedOccurrenceInfos(topAssemblyDocument, topAssemblyDocument.Occurrences, null, allOccurrenceInfos, false, suppressModels, changeParts, out existEdit);
                            topAssemblyDocument.Save();
                            _logger.LogInformation($"模型保存完成");
                            string saveInfo;
                            _logger.LogInformation($"开始保存修改部件Step文件");
                            //步骤9：导出STEP文件（完整版和仅修改部件版）
                            _saveChangePartsService.SaveChangeParts(topAssemblyDocument, topAssemblyPath, suppressModels, out saveInfo);
                            if (!string.IsNullOrEmpty(saveInfo))
                                resultInfo += saveInfo;
                            //步骤10：保存修改部件列表为JSON
                            _saveChangePartsService.SaveChangePartsJson(changeParts, topAssemblyPath, out saveInfo);
                            if (!string.IsNullOrEmpty(saveInfo))
                            {
                                if (!string.IsNullOrEmpty(resultInfo))
                                    resultInfo += "," + saveInfo;
                            }
                            try
                            {
                                //关闭文档（不保存，因为已经手动保存过了）
                                topAssemblyDocument.Close(false);
                            }
                            catch
                            {

                            }
                            if (!string.IsNullOrEmpty(resultInfo))
                                return -1;
                        }
                        else
                        {
                            _logger.LogError($"{topAssemblyPath}模型文件打开失败");
                            resultInfo = $"修改标准模型编辑错误，模型文件打开失败。";
                            return -1;

                        }
                    }
                    catch (Exception ex)
                    {
                        resultInfo = $"修改标准模型编辑错误，{ex.Message}。";
                        return -1;
                    }
                    finally
                    {
                        //确保Solid Edge退出
                        if (application != null)
                        {
                            application.Quit();
                        }
                        _logger.LogInformation($"3D软件退出");
                    }
                }
                else
                {
                    _logger.LogError($"3D软件启动失败");
                    resultInfo = "服务器3D软件启动失败";
                    return -1;
                }
            }
            else
            {
                _logger.LogError($"{topAssemblyPath}模型文件未能生成");
                resultInfo = $"标准模型打包错误，{resultInfo}";
                return -1;
            }
            _logger.LogInformation($"生成成功");
            resultInfo = "生成成功";
            return 0;
        }

        /// <summary>
        /// 递归获取部件编辑信息
        /// 遍历装配树，记录所有部件的位置矩阵和编辑状态
        /// 对比前后矩阵识别变化的部件，未变化部件加入抑制列表
        /// </summary>
        /// <param name="parentDocument">父文档对象</param>
        /// <param name="occurrences">当前层级的部件集合</param>
        /// <param name="parentMatrix">父部件的累积变换矩阵</param>
        /// <param name="occurrenceInfoModels">总装所有部件信息集合</param>
        /// <param name="addOldMatrix">是否添加旧位置矩阵（true=第一次遍历，false=第二次遍历）</param>
        /// <param name="suppressModels">需要抑制的部件集合</param>
        /// <param name="changeParts">存在修改的部件名称集合</param>
        /// <param name="isExistEdit">输出参数：当前层级是否存在修改</param>
        private void GetEditedOccurrenceInfos(dynamic parentDocument, SolidEdgeAssembly.Occurrences occurrences, Array parentMatrix, List<OccurrenceEditInfoModel> occurrenceInfoModels, bool addOldMatrix, List<SuppressModel> suppressModels
            , List<string> changeParts, out bool isExistEdit)
        {
            isExistEdit = false;
            if (occurrences?.Count > 0)
            {

                foreach (SolidEdgeAssembly.Occurrence occ in occurrences)
                {
                    try
                    {
                        //在已记录列表中查找相同ID和名称的部件
                        var sameOccurrence = occurrenceInfoModels.Where(o => o.Occurrence.OccurrenceFileName == occ.OccurrenceFileName && o.Occurrence.Name == occ.Name
                     && o.Occurrence.OccurrenceID == occ.OccurrenceID).FirstOrDefault();
                        if (sameOccurrence != null && !addOldMatrix)
                        {
                            //第二次遍历：记录新矩阵并对比变化
                            Array transform = Array.CreateInstance(typeof(double), 0);
                            occ.GetMatrix(ref transform);
                            //如果有父矩阵，进行矩阵左乘获取全局变换
                            if (parentMatrix != null)
                                transform = MultiplyLeft(transform, parentMatrix);
                            sameOccurrence.NewMatrix = transform;
                            //对比新旧矩阵判断位置是否变化
                            bool existPositionChange = !transform.Cast<double>().SequenceEqual(sameOccurrence.OldMatrix.Cast<double>());
                            bool currenceOccExistEdit = false;
                            if (sameOccurrence.IsExistEdit || existPositionChange)
                            {
                                currenceOccExistEdit = true;
                                isExistEdit = true;
                            }
                            if (occ.Subassembly) //子装配：递归处理
                            {
                                SolidEdgeAssembly.Occurrences subOccurrences = occ.OccurrenceDocument.Occurrences;

                                bool subExistEdit;
                                GetEditedOccurrenceInfos(occ.OccurrenceDocument, subOccurrences, transform, occurrenceInfoModels, addOldMatrix, suppressModels, changeParts, out subExistEdit);
                                if (!currenceOccExistEdit && !subExistEdit)  //当前部件不存在修改，子部件也不存在修改
                                {
                                    //加入抑制列表
                                    SuppressModel suppressModel = new SuppressModel() { ParentDocument = parentDocument };
                                    suppressModel.suppressOccurrence = occ;
                                    suppressModels.Add(suppressModel);
                                }
                                else
                                {
                                    //记录变更部件名称
                                    if (!changeParts.Contains(Path.GetFileNameWithoutExtension(sameOccurrence.Occurrence.OccurrenceFileName)))
                                        changeParts.Add(Path.GetFileNameWithoutExtension(sameOccurrence.Occurrence.OccurrenceFileName));
                                    isExistEdit = true;
                                }
                            }
                            else
                            {
                                //非子装配：判断是否抑制
                                if (!currenceOccExistEdit)
                                {
                                    SuppressModel suppressModel = new SuppressModel() { ParentDocument = parentDocument };
                                    suppressModel.suppressOccurrence = occ;
                                    suppressModels.Add(suppressModel);
                                }
                                else
                                     if (!changeParts.Contains(Path.GetFileNameWithoutExtension(sameOccurrence.Occurrence.OccurrenceFileName)))
                                    changeParts.Add(Path.GetFileNameWithoutExtension(sameOccurrence.Occurrence.OccurrenceFileName));
                            }
                        }
                        else if (addOldMatrix)//第一次遍历：记录旧矩阵
                        {
                            OccurrenceEditInfoModel occurrenceInfoModel = new OccurrenceEditInfoModel() { Occurrence = occ };

                            Array transform = Array.CreateInstance(typeof(double), 0);
                            occ.GetMatrix(ref transform);
                            if (parentMatrix != null)
                                transform = MultiplyLeft(transform, parentMatrix);
                            occurrenceInfoModel.OldMatrix = transform;
                            occurrenceInfoModels.Add(occurrenceInfoModel);
                            if (occ.Subassembly)
                            {
                                //递归处理子装配
                                SolidEdgeAssembly.Occurrences subOccurrences = occ.OccurrenceDocument.Occurrences;
                                bool subExistEdit;
                                GetEditedOccurrenceInfos(occ.OccurrenceDocument, subOccurrences, transform, occurrenceInfoModels, addOldMatrix, suppressModels, changeParts, out subExistEdit);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        if (addOldMatrix)
                            _logger.LogError($"{occ.Name}第一次模型信息获取错误，{ex.Message}");
                        else
                            _logger.LogError($"{occ.Name}第二次模型信息获取错误，{ex.Message}");

                    }
                }
            }
        }


        /// <summary>
        /// 使用DesignManager打包标准模型到新目录
        /// 将标准装配及其所有引用文件复制到保存路径
        /// </summary>
        /// <param name="standardAssemblyPath">标准模型文件完整路径</param>
        /// <param name="savePath">目标保存目录</param>
        /// <param name="resultStr">输出参数：打包结果信息</param>
        /// <returns>新模型的完整路径</returns>

        private string ExportStandardAssemblyModel(string standardAssemblyPath, string savePath, out string resultStr)
        {
            string topAssemblyPath = "";
            resultStr = "";
            DesignManager.Application application = null;
            if (File.Exists(standardAssemblyPath))
            {
                try
                {
                    _logger.LogInformation($"设计管理器启动");
                    Type type = Type.GetTypeFromProgID("DesignManager.Application");
                    application = new DesignManager.Application();
                    //设置为静默模式
                    application.DisplayAlerts = 0;
                    application.Visible = 0;
                    _logger.LogInformation($"设计管理器打开{standardAssemblyPath}标准模型");
                    DesignManager.Document document = application.OpenFileInDesignManager(standardAssemblyPath);
                    //设置SaveAsAll动作，将所有文件复制到新路径
                    application.SetActionForAllFiles(DesignManager.DesignManagerAction.SaveAsAllAction, savePath);
                    _logger.LogInformation($"设计管理器执行打包命令");
                    if (application.PerformAction() == 0)
                    {
                        //打包成功：构建新文件路径
                        topAssemblyPath = Path.Combine(savePath, Path.GetFileName(standardAssemblyPath));
                        _logger.LogInformation($"设计管理器打包成功");
                    }
                    else
                        _logger.LogError($"设计管理器打包失败");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"设计管理器错误{ex.Message}");
                    resultStr = ex.Message;
                }
                finally
                {
                    if (application != null)
                        application.Quit();
                    _logger.LogInformation($"设计管理器关闭");
                }

            }
            else
            {
                _logger.LogError($"标准模型文件不存在");
                resultStr = "标准模型文件不存在";
            }
            return topAssemblyPath;
        }

        /// <summary>
        /// 递归修改装配树中所有部件的变量
        /// 遍历部件集合，查找匹配的变量修改请求并执行修改
        /// 递归处理子装配，追踪哪些部件发生了变更
        /// </summary>
        /// <param name="occurrences">当前层级的部件集合</param>
        /// <param name="occurrenceModels">包含变量修改信息的部件对象集合</param>
        /// <param name="savePath">模型保存路径</param>
        /// <param name="parentDocument">父文档对象</param>
        /// <param name="existEditedOccurrence">输出参数：当前层级是否存在变量修改</param>
        /// <param name="allOccurrenceInfos">总装所有部件信息集合</param>
        /// <param name="addedOccurrenceInfoModels">已处理过的部件集合（避免重复处理）</param>
        private void EditOccurrenceVariables(SolidEdgeAssembly.Occurrences occurrences, List<OccurrenceModel> occurrenceModels,
            string savePath, dynamic parentDocument, out bool existEditedOccurrence, List<OccurrenceEditInfoModel> allOccurrenceInfos, List<OccurrenceEditInfoModel> addedOccurrenceInfoModels)
        {
            existEditedOccurrence = false;
            foreach (SolidEdgeAssembly.Occurrence occurrence in occurrences)
            {
                try
                {
                    //在总装信息列表中查找对应的部件
                    var sameOcc = allOccurrenceInfos.Where(o => o.Occurrence.OccurrenceID == occurrence.OccurrenceID && o.Occurrence.Name == occurrence.Name).FirstOrDefault();
                    if (sameOcc == null)
                        continue;
                    //检查是否已处理过
                    var addedOccurrenceInfo = addedOccurrenceInfoModels.Where(o => o.Occurrence.OccurrenceID == occurrence.OccurrenceID && o.Occurrence.Name == occurrence.Name).FirstOrDefault();
                    if (addedOccurrenceInfo != null)
                    {
                        //已处理：直接使用缓存的编辑状态
                        sameOcc.IsExistEdit = addedOccurrenceInfo.IsExistEdit;
                        continue;
                    }
                    else
                    {
                        //加入已处理列表
                        addedOccurrenceInfoModels.Add(sameOcc);
                    }

                    bool isWritable = true;
                    try
                    {
                        //设置部件为可编辑状态（解除只读锁定）
                        occurrence.MakeWritable();
                    }
                    catch
                    {
                        isWritable = false;
                    }
                    bool existEditVariable;
                    //修改当前部件的变量
                    EditVariable(occurrence.OccurrenceDocument, occurrenceModels, savePath, isWritable, out existEditVariable);
                    if (existEditVariable)
                        existEditedOccurrence = true;
                    string partName = Path.GetFileNameWithoutExtension(occurrence.OccurrenceFileName);
                    if (occurrence.Subassembly)  //是子装配：递归处理
                    {
                        SolidEdgeAssembly.Occurrences subOccurrences = occurrence.OccurrenceDocument.Occurrences;
                        bool subExistEditedOccurrence;
                        EditOccurrenceVariables(subOccurrences, occurrenceModels, savePath, occurrence.OccurrenceDocument,
                            out subExistEditedOccurrence, allOccurrenceInfos, addedOccurrenceInfoModels);
                        if (subExistEditedOccurrence || existEditVariable)
                        {
                            //子装配或当前部件存在修改
                            sameOcc.IsExistEdit = true;
                            existEditedOccurrence = true;
                        }
                    }
                    else if (existEditVariable) //非子装配，但存在变量修改
                    {
                        sameOcc.IsExistEdit = true;
                    }
                }
                catch (Exception ex)
                {
                    //发生异常：记录修改失败
                    string fullPath = occurrence.OccurrenceFileName;
                    var sameOccurrenceModel = occurrenceModels?.Where((o) => Path.GetFileName(o.Path) == Path.GetFileName(occurrence.OccurrenceFileName)).FirstOrDefault();
                    if (sameOccurrenceModel?.Variables != null)
                    {
                        foreach (var editedVariable in sameOccurrenceModel.Variables)
                        {
                            editedVariable.EditResult = $"修改失败:{ex.Message}";
                        }
                    }
                }

            }
        }

        /// <summary>
        /// 修改单个部件文档的变量值
        /// 查找匹配的变量修改请求，解析单位并应用新值
        /// 记录每个变量的修改结果（成功/失败及原因）
        /// </summary>
        /// <param name="document">CAD文档对象（可以是装配或零件）</param>
        /// <param name="occurrenceModels">包含变量修改信息的部件对象集合</param>
        /// <param name="savePath">模型保存路径</param>
        /// <param name="isWritable">文件是否可写（false表示只读锁定）</param>
        /// <param name="existEditVariable">输出参数：是否存在变量被实际修改</param>
        private void EditVariable(dynamic document, List<OccurrenceModel> occurrenceModels, string savePath, bool isWritable, out bool existEditVariable)
        {
            existEditVariable = false;
            string fullPath = document.FullName;
            List<VariableModel> variableModels = new List<VariableModel>();
            //根据文件路径查找对应的变量修改请求
            var sameOccurrenceModel = occurrenceModels?.Where((o) => Path.Combine(savePath, Path.GetFileName(o.Path)) == fullPath).FirstOrDefault();
            if (sameOccurrenceModel != null)
                variableModels = sameOccurrenceModel.Variables;
            if (variableModels?.Count > 0)
            {
                _logger.LogInformation($"修改模型{fullPath}变量");
                if (!isWritable) //文件只读无法修改
                {
                    _logger.LogError($"该文件为只读,修改失败");
                    foreach (var editedVariable in variableModels)
                    {
                        editedVariable.EditResult = "该文件为只读,修改失败";
                    }
                    return;
                }
                try
                {
                    //获取文档的变量集合和单位系统
                    SolidEdgeFramework.Variables variables = (SolidEdgeFramework.Variables)document.Variables;
                    SolidEdgeFramework.UnitsOfMeasure unitsOfMeasure = document.UnitsOfMeasure;
                    //查询所有变量
                    string pFindCriterium = "*";
                    object namedBy = SolidEdgeConstants.VariableNameBy.seVariableNameByBoth;
                    object varType = SolidEdgeConstants.VariableVarType.SeVariableVarTypeBoth;
                    object caseInsensitive = false;
                    SolidEdgeFramework.VariableList variableList = (SolidEdgeFramework.VariableList)variables.Query(pFindCriterium, namedBy, varType, caseInsensitive);
                    //遍历每个待修改的变量
                    foreach (var editedVariable in variableModels)
                    {

                        try
                        {
                            //在变量列表中查找对应变量
                            var variable = variableList.Item(editedVariable.VariableName);
                            if (!string.IsNullOrEmpty(editedVariable.VariableValue))
                            {
                                double value;
                                if (double.TryParse(editedVariable.VariableValue, out value))
                                {
                                    //记录旧值
                                    dynamic oldValue = variable.Value;
                                    //解析单位：将字符串值转换为CAD内部单位
                                    dynamic unitValue = unitsOfMeasure.ParseUnit((int)variable.UnitsType, editedVariable.VariableValue);
                                    //应用新值
                                    variable.Value = unitValue;
                                    //验证是否成功设置
                                    if ((double)variable.Value == unitValue)
                                    {
                                        _logger.LogInformation($"修改变量{editedVariable.VariableName}成功");
                                        editedVariable.EditResult = "修改成功";
                                    }
                                    else
                                    {
                                        _logger.LogInformation($"修改变量{editedVariable.VariableName}失败");
                                        editedVariable.EditResult = "修改失败";
                                    }
                                    //对比旧值，判断是否实际发生变化（保留7位小数精度）
                                    if (Math.Round((double)variable.Value, 7) != Math.Round((double)oldValue, 7)) existEditVariable = true;
                                }
                                else
                                {
                                    _logger.LogInformation($"修改变量{editedVariable.VariableName}失败，不是正确的数字格式");
                                    editedVariable.EditResult = "修改失败，不是正确的数字格式";
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogInformation($"修改变量{editedVariable.VariableName}失败，{ex.Message}");
                            editedVariable.EditResult = $"修改失败:{ex.Message}";
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogInformation($"修改模型{fullPath}变量失败，{ex.Message}");
                    foreach (var editedVariable in variableModels)
                    {
                        editedVariable.EditResult = $"修改失败:{ex.Message}";
                    }
                }
            }
        }


        /// <summary>
        /// 4×4矩阵左乘运算（a × b）
        /// 用于计算部件的全局变换矩阵（累积父子变换）
        /// </summary>
        /// <param name="a">左矩阵（4×4，Array长度16）</param>
        /// <param name="b">右矩阵（4×4，Array长度16）</param>
        /// <returns>乘积矩阵（4×4，Array长度16）</returns>
        private Array MultiplyLeft(Array a, Array b)
        {
            if (a.Length != 16 || b.Length != 16)
                throw new ArgumentException("矩阵必须是4×4（长度16）");

            Array result = Array.CreateInstance(typeof(double), 16);
            //矩阵乘法：result[row][col] = sum(a[row][k] * b[k][col])
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    double sum = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        sum += (double)a.GetValue(row * 4 + k) * (double)b.GetValue(k * 4 + col);
                    }
                    result.SetValue(sum, row * 4 + col);
                }
            }

            return result;
        }
    }
}
