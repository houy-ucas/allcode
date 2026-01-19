using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VariableEditor.Models;

namespace VariableEditor.Services
{
    /// <summary>
    /// 尺寸变量高亮显示服务实现类
    /// 负责在Solid Edge中高亮显示选中的尺寸变量，并在视图中选择关联的特征
    /// </summary>
    class CreateDimensionHighLightService : ICreateDimensionHighLightService
    {
        /// <summary>
        /// 创建尺寸高亮显示
        /// 在总装视图中高亮显示选中的尺寸变量，并选择其关联的特征
        /// </summary>
        /// <param name="selectedVariable">选中的尺寸变量模型对象</param>
        /// <param name="lastSelectedDim">上一次选中的尺寸对象引用，用于清除高亮</param>
        public void CreateDimensionHighLight(VariableModel selectedVariable, ref SolidEdgeFrameworkSupport.Dimension lastSelectedDim)
        {
            //获取部件模型对象
            OccurrenceModel occurrenceModel = selectedVariable.ParentNode.ParentNode as OccurrenceModel;
            if (occurrenceModel != null)
            {
                //获取顶层总装文档
                SolidEdgeAssembly.AssemblyDocument assemblyDocument = occurrenceModel.TopOccurrenceModel.Document;
                //获取高亮集合对象
                SolidEdgeFramework.HighlightSets highlightSets = assemblyDocument.HighlightSets;
                //清除上一次选中的尺寸高亮
                if (lastSelectedDim != null)
                {
                    lastSelectedDim.HidePMI = true;
                    lastSelectedDim = null;
                }
                //删除所有现有的高亮集合
                while (highlightSets.Count > 0)
                {
                    highlightSets.Item(1).Delete();
                }
                //将变量转换为尺寸对象
                SolidEdgeFrameworkSupport.Dimension dimension = selectedVariable.Variable as SolidEdgeFrameworkSupport.Dimension;
                if (dimension == null) return;
                //显示尺寸PMI标注
                if (dimension.HidePMI)
                {
                    dimension.HidePMI = false;
                    lastSelectedDim = dimension;
                }
                //创建新的高亮集合并添加尺寸
                SolidEdgeFramework.HighlightSet highlightSet = highlightSets.Add();
                highlightSet.AddItem(selectedVariable.Variable);
                highlightSet.Draw();
                //如果不是顶层总装，需要设置坐标变换矩阵
                if (!occurrenceModel.IsTopAssembly)
                {
                    Array transform = GetOccurrenceMatrix(occurrenceModel);
                    highlightSet.SetTransform(ref transform);
                    highlightSet.Draw();
                }
                //创建特征选择
                CreateFeatureSelect(assemblyDocument, occurrenceModel, dimension);
            }

        }
        /// <summary>
        /// 创建尺寸链接特征选择
        /// </summary>
        /// <param name="assemblyDocument">总装文档</param>
        /// <param name="occurrenceModel">尺寸所在部件模型对象</param>
        /// <param name="dimension">尺寸对象</param>
        private void CreateFeatureSelect(SolidEdgeAssembly.AssemblyDocument assemblyDocument, OccurrenceModel occurrenceModel, SolidEdgeFrameworkSupport.Dimension dimension)
        {
            try
            {
                //清除当前选择集
                assemblyDocument.SelectSet.RemoveAll();
                SolidEdgeFramework.SolidEdgeDocument document = null;
                //获取当前部件对应的文档对象
                if (occurrenceModel.IsTopAssembly)
                    document = occurrenceModel.Document;
                else
                    document = occurrenceModel.Occurrence.OccurrenceDocument;
                if (document == null) return;
                //获取尺寸链接的特征
                dynamic linkedFeature = GetDimensionLinkedFeature(dimension, document);
                if (linkedFeature == null) return;

                try
                {
                    OccurrenceModel currentModel = occurrenceModel;
                    //向上遍历父节点，建立特征引用链
                    while (currentModel.ParentNode != null)
                    {
                        OccurrenceModel parentOccurrenceModel = currentModel.ParentNode as OccurrenceModel;

                        SolidEdgeAssembly.AssemblyDocument parentDocument = null;
                        if (parentOccurrenceModel.IsTopAssembly)
                            parentDocument = assemblyDocument;
                        else
                            parentDocument = parentOccurrenceModel.Occurrence.OccurrenceDocument;
                        //在父级装配中创建对当前特征的引用
                        linkedFeature = parentDocument.CreateReference2(currentModel.Occurrence, linkedFeature);
                        currentModel = parentOccurrenceModel;
                    }
                    //将最终的特征引用添加到选择集
                    assemblyDocument.SelectSet.Add(linkedFeature);
                }
                catch
                {
                    //如果引用创建失败，尝试创建所有面引用
                    CreateAllFaceReferences(assemblyDocument, occurrenceModel, dimension, document);
                }
            }
            catch
            {

            }

        }
        /// <summary>
        /// 创建特征所有面的引用显示
        /// </summary>
        /// <param name="assemblyDocument">总装文档</param>
        /// <param name="occurrenceModel">选中部件模型</param>
        /// <param name="dimension">尺寸对象</param>
        /// <param name="document">部件文档</param>
        private void CreateAllFaceReferences(SolidEdgeAssembly.AssemblyDocument assemblyDocument, OccurrenceModel occurrenceModel, SolidEdgeFrameworkSupport.Dimension dimension, SolidEdgeFramework.SolidEdgeDocument document)
        {
            //获取尺寸链接的特征
            dynamic linkedFeature = GetDimensionLinkedFeature(dimension, document);
            //获取特征的所有面
            SolidEdgeGeometry.Faces faces = ((dynamic)linkedFeature).Faces[SolidEdgeGeometry.FeatureTopologyQueryTypeConstants.igQueryAll];
            List<object> faceReferences = new List<object>();
            foreach (var face in faces)
            {
                faceReferences.Add(face);
            }
            OccurrenceModel currentModel = occurrenceModel;
            //向上遍历父节点，为每个面建立引用链
            while (currentModel.ParentNode != null)
            {
                OccurrenceModel parentOccurrenceModel = currentModel.ParentNode as OccurrenceModel;

                SolidEdgeAssembly.AssemblyDocument parentDocument = null;
                if (parentOccurrenceModel.IsTopAssembly)
                    parentDocument = assemblyDocument;
                else
                    parentDocument = parentOccurrenceModel.Occurrence.OccurrenceDocument;
                //更新所有面的引用
                for (int i = 0; i < faceReferences.Count; i++)
                {
                    faceReferences[i] = parentDocument.CreateReference2(currentModel.Occurrence, faceReferences[i]);
                }

                currentModel = parentOccurrenceModel;
            }
            //将所有面引用添加到选择集
            foreach (var faceReference in faceReferences)
            {
                assemblyDocument.SelectSet.Add(faceReference);
            }
        }

        /// <summary>
        /// 获取尺寸链接特征对象
        /// </summary>
        /// <param name="dimension">尺寸对象</param>
        /// <param name="document">尺寸所在部件文档</param>
        /// <returns></returns>
        private object GetDimensionLinkedFeature(SolidEdgeFrameworkSupport.Dimension dimension, dynamic document)
        {
            object linkedFeature = null;
            try
            {
                //判断文档类型
                if (document is SolidEdgeAssembly.AssemblyDocument)
                {
                    //处理装配体文档
                    SolidEdgePart.Model model = document.AssemblyModel;
                    linkedFeature = GetModelLinkedFeature(model, dimension);
                }
                else if (document is SolidEdgePart.PartDocument || document is SolidEdgePart.SheetMetalDocument)
                {
                    //处理零件或钣金文档，遍历所有模型
                    foreach (SolidEdgePart.Model model in document.Models)
                    {
                        linkedFeature = GetModelLinkedFeature(model, dimension);
                        if (linkedFeature != null)
                            break;
                    }
                }
            }
            catch
            {

            }

            return linkedFeature;
        }
        /// <summary>
        /// 获取部件model所链接的Feature
        /// </summary>
        /// <param name="model">实体模型</param>
        /// <param name="dimension">尺寸对象</param>
        /// <returns></returns>
        private object GetModelLinkedFeature(SolidEdgePart.Model model, SolidEdgeFrameworkSupport.Dimension dimension)
        {
            object linkedFeature = null;
            try
            {
                //获取模型的所有特征
                SolidEdgePart.Features features = model.Features;
                foreach (dynamic feature in features)
                {
                    //检查特征是否与尺寸关联
                    linkedFeature = GetLinkedFeature(feature, dimension);
                    if (linkedFeature != null) break;
                }
            }
            catch
            {

            }
            return linkedFeature;
        }
        /// <summary>
        /// 获取链接的特征
        /// </summary>
        /// <param name="feature">特征</param>
        /// <param name="dimension">尺寸对象</param>
        /// <returns>尺寸链接的特征</returns>
        private object GetLinkedFeature(dynamic feature, SolidEdgeFrameworkSupport.Dimension dimension)
        {
            object linkedFeature = null;
            try
            {
                //尝试直接从特征获取尺寸
                try
                {
                    Array dimensions = Array.CreateInstance(typeof(SolidEdgeFrameworkSupport.Dimension), 0);
                    int count;
                    feature.GetDimensions(out count, ref dimensions); //获取特征的所有尺寸对象
                    foreach (var dim in dimensions)
                    {
                        if (dim == dimension)
                        {
                            linkedFeature = feature;
                            break;
                        }
                    }
                }
                catch
                {

                }
                //尝试从特征轮廓获取尺寸
                SolidEdgePart.Profile profile = feature.Profile;
                var dims = profile.Dimensions;
                //获取特征轮廓的所有尺寸对象
                foreach (var dim in dims)
                {
                    if (dim == dimension)
                    {
                        linkedFeature = feature;
                        break;
                    }
                }

            }
            catch
            {

            }
            try
            {
                //尝试处理自定义阵列特征
                if (feature is SolidEdgePart.UserDefinedPattern userDefinedPattern) //特征为自定义阵列部件
                {
                    var inputFeatures = Array.CreateInstance(typeof(object), 0);
                    userDefinedPattern.GetInputFeatures(ref inputFeatures);

                    foreach (dynamic inputFeature in inputFeatures)
                    {
                        linkedFeature = GetLinkedFeature(inputFeature, dimension);
                        if (linkedFeature != null) break;
                    }
                }
            }
            catch
            {

            }
            return linkedFeature;
        }
        /// <summary>
        /// 清除尺寸高亮
        /// </summary>
        /// <param name="assemblyDocument">总装文档</param>
        /// <param name="lastSelectedDim">上次选择的尺寸</param>
        public void ClearDimensionHighLight(SolidEdgeAssembly.AssemblyDocument assemblyDocument, SolidEdgeFrameworkSupport.Dimension lastSelectedDim)
        {
            try
            {
                if (assemblyDocument != null)
                {
                    //获取高亮集合
                    SolidEdgeFramework.HighlightSets highlightSets = assemblyDocument.HighlightSets;
                    //清空所有高亮显示
                    while (highlightSets.Count > 0)
                    {
                        highlightSets.Item(1).Delete();
                    }
                    //隐藏尺寸PMI
                    if (lastSelectedDim != null)
                    {
                        lastSelectedDim.HidePMI = true;
                        lastSelectedDim = null;

                    }
                    //清空选择集
                    assemblyDocument.SelectSet.RemoveAll();
                }
            }
            catch
            {

            }

        }

        /// <summary>
        /// 获取矩阵变化矩阵
        /// </summary>
        /// <param name="occurrenceModel">部件模型</param>
        /// <returns>变化矩阵</returns>
        private Array GetOccurrenceMatrix(OccurrenceModel occurrenceModel)
        {
            //初始化单位矩阵
            Array transform = Array.CreateInstance(typeof(double), 0);
            occurrenceModel.Occurrence.GetMatrix(ref transform);
            //向上遍历父部件，累乘变换矩阵
            while (occurrenceModel.ParentNode != null && (!((OccurrenceModel)occurrenceModel.ParentNode).IsTopAssembly))
            {
                occurrenceModel = (OccurrenceModel)occurrenceModel.ParentNode;
                Array parentTransform = Array.CreateInstance(typeof(double), 0);
                //获取父部件矩阵
                occurrenceModel.Occurrence.GetMatrix(ref parentTransform);
                //矩阵相乘
                transform = MultiplyMatrix(transform, parentTransform);
            }
            return transform;
        }

        /// <summary>
        /// 计算矩阵
        /// </summary>
        /// <param name="matrixA">矩阵A</param>
        /// <param name="matrixB">矩阵B</param>
        /// <returns></returns>
        private Array MultiplyMatrix(Array matrixA, Array matrixB)
        {
            //矩阵维度检查
            if (matrixA == null || matrixB == null || matrixA.Length != 16 || matrixB.Length != 16) return null;
            double[] a = new double[16];
            double[] b = new double[16];
            //转换为数组便于计算
            for (int i = 0; i < 16; i++)
            {
                a[i] = (double)matrixA.GetValue(i);
                b[i] = (double)matrixB.GetValue(i);
            }
            double[] c = new double[16];
            //4x4矩阵乘法计算
            for (int r = 0; r < 4; r++)
            {
                int rowOffset = r * 4;
                for (int col = 0; col < 4; col++)
                {
                    double sum = 0.0;
                    for (int k = 0; k < 4; k++)
                    {
                        sum += a[rowOffset + k] * b[k * 4 + col];
                    }
                    c[rowOffset + col] = sum;
                }
            }
            //构建结果数组
            Array result = Array.CreateInstance(typeof(double), 16);
            for (int i = 0; i < 16; i++) result.SetValue(c[i], i);
            return result;
        }


    }
}
