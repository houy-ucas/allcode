using SqlHelper.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using VariableEditor.Models;
using AdvancedWpfTreeGrid;

namespace VariableEditor.Services
{

    /// <summary>
    /// 新建规格服务实现类
    /// 使用DesignManager API复制和重命名装配体文件以创建新规格
    /// </summary>
    class CreateNewSpecificationService : ICreateNewSpecificationService
    {
        //加载变量服务接口，用于新规格创建后加载变量
        ILoadVariableListService _loadVariableListService;
        /// <summary>
        /// 构造函数
        /// 通过依赖注入初始化加载变量服务
        /// </summary>
        /// <param name="loadVariableListService">加载变量服务接口</param>
        public CreateNewSpecificationService(ILoadVariableListService loadVariableListService)
        {
            _loadVariableListService = loadVariableListService;
        }

   
        /// <summary>
        /// 创建新规格
        /// 步骤：1.打开原始文档 2.另存为到新目录 3.重命名顶层文件
        /// </summary>
        public string CreateNewSpecification( string topDocumentFileName, string newTopDocumentName)
        {

            DesignManager.Application dmApplication = null;
            try
            {
                //步骤1：创建DesignManager应用程序实例
                dmApplication = new DesignManager.Application(); 
                dmApplication.DisplayAlerts =0;
                dmApplication.Visible =0;
                //步骤2：打开原始总装文档
                DesignManager.Document document = dmApplication.OpenFileInDesignManager(topDocumentFileName);
                //步骤3：生成不重复的保存路径
                string savePath = GetIncrementedFolderPath( Path.Combine(Path.GetDirectoryName(topDocumentFileName), Path.GetFileNameWithoutExtension(newTopDocumentName)));
                //步骤4：设置另存为操作到新目录
                dmApplication.SetActionForAllFiles(DesignManager.DesignManagerAction.SaveAsAllAction, savePath);
                //步骤5：执行另存为操作
                if (dmApplication.PerformAction() == 0)
                {
                    document.Close();
                    //步骤6：构建旧文件名和新文件名路径
                    string oldTopDocumentFileName = Path.Combine(savePath, Path.GetFileName(topDocumentFileName));
                    string newTopDocumentFileName = Path.Combine(savePath, newTopDocumentName);
                    //步骤7：重新打开已保存的文档准备重命名
                    dmApplication.OpenFileInDesignManager(oldTopDocumentFileName);
                    object[] inputFileNames = new object[1] { oldTopDocumentFileName };
                    object[] inputActions = new object[1] { DesignManager.DesignManagerAction.RenameAction };
                    object[] listOfNewFileNames = new object[1] { newTopDocumentFileName };
                    //步骤8：设置重命名操作
                    dmApplication.SetAction(1, inputFileNames, inputActions, listOfNewFileNames);
                    //步骤9：执行重命名操作
                    if (dmApplication.PerformAction() == 0)
                    {
                        //步骤10：验证新文件是否存在
                        if (File.Exists(newTopDocumentFileName))
                            return newTopDocumentFileName;
                    }
                }

            }
            catch (Exception ex)
            {
                //捕获异常但不处理，返回空字符串表示失败
            }
            finally
            {
                //确保DesignManager应用程序被关闭
                if (dmApplication != null) dmApplication.Quit();
            }
            return "";
        }

        /// <summary>
        /// 获取递增的保存路径
        /// 如果目录已存在，在路径后添加数字后缀（_1, _2, _3...）直到找到不存在的路径
        /// </summary>
        /// <param name="basePath">基础路径</param>
        /// <returns>唯一的不重复目录路径</returns>
        private string GetIncrementedFolderPath(string basePath)
        {
            //如果基础路径不存在，直接返回
            if (!Directory.Exists(basePath)) return basePath;
            int counter = 1;
            string newPath;
            //循环查找不存在的路径
            do
            {
                newPath = $"{basePath}_{counter}";
                counter++;
            } while (Directory.Exists(newPath));
            return newPath;
        }

        


    }
}
