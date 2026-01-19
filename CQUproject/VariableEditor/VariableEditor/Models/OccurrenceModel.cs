using SqlHelper.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using AdvancedWpfTreeGrid;

namespace VariableEditor.Models
{
    /// <summary>
    /// 复制链接变量的委托函数
    /// 用于从Solid Edge文档中复制链接变量和源路径
    /// </summary>
    /// <param name="linkedVariable">链接变量名称</param>
    /// <param name="sourcePath">输出参数，源文件的完整路径</param>
    /// <returns>复制是否成功</returns>
    public delegate bool CopyLinkedVariable(string linkedVariable , out string sourcePath);
    /// <summary>
    /// 部件模型类
    /// 表示Solid Edge总装中的一个Occurrence（部件实例）
    /// 实现TreeGridNode接口用于树形网格显示，包含变量集合、文档引用、规格规则等
    /// </summary>
    class OccurrenceModel : TreeGridNode, INotifyPropertyChanged
    {
        //属性变更事件，用于WPF数据绑定
        public event PropertyChangedEventHandler PropertyChanged;

        //部件名称私有字段
        //部件名称私有字段
        private string name;
       
        /// <summary>
        /// 文件类型后缀图标（用于界面显示）
        /// </summary>
        public string ImageExtension { get; set; }
        /// <summary>
        /// Solid Edge变量集合对象
        /// 包含部件文档中的所有变量（尺寸、自定义变量等）
        /// </summary>
        public SolidEdgeFramework.Variables Variables { get; set; }
        /// <summary>
        /// Solid Edge模型文档对象（动态类型）
        /// 可能是零件文档或总装文档
        /// </summary>
        public dynamic Document { get; set; }
        /// <summary>
        /// 复制链接变量的回调委托
        /// 用于从剪贴板复制外部链接变量
        /// </summary>
        public CopyLinkedVariable CopyLinkedVariableFromClipboard { get ; set ; }

        /// <summary>
        /// 外部链接变量名称集合
        /// 存储该部件中引用的所有外部变量
        /// </summary>
        public List<string> LinkedVariables { get; set; } = new List<string>();

        /// <summary>
        /// Solid Edge Occurrence对象
        /// 表示总装中的部件实例
        /// </summary>
        public SolidEdgeAssembly.Occurrence Occurrence { get; set; }

        /// <summary>
        /// 顶层总装模型对象引用
        /// 用于从子部件访问最顶层的总装
        /// </summary>
        public OccurrenceModel TopOccurrenceModel { get; set; }

        /// <summary>
        /// 所有变量名称的集合
        /// 用于检查变量名称是否重复
        /// </summary>
        public List<string> AllVariableNames { get; set; }

        /// <summary>
        /// 规格规则字符串
        /// 定义该部件的规格限制条件
        /// </summary>
        public string SpecificationRule { get; set; }

        /// <summary>
        /// 是否为顶层总装模型
        /// true表示是根节点，false表示是子部件
        /// </summary>
        public bool IsTopAssembly { get; set; }
        /// <summary>
        /// 该部件是否只读
        /// 默认为true，只读部件无法修改变量
        /// </summary>
        public bool IsReadOnly { get; } = true;
        /// <summary>
        /// 数据库对象模型
        /// 与数据库中的Occurrence表记录对应
        /// </summary>
        public OccurrenceSqlModel SqlModel { get; set; }
        /// <summary>
        /// 是否存在对应的数据表
        /// 用于判断是否可以从数据库加载数据
        /// </summary>
        public bool ExistTable { get; set; }
        /// <summary>
        /// 对应的数据表名称
        /// 用于查询和保存变量数据
        /// </summary>
        public string TableName { get; set; }
        /// <summary>
        /// 部件名称属性
        /// 支持属性变更通知
        /// </summary>
        public string Name { get => name; set { name = value; 
                OnPropertyChanged(); } }
        /// <summary>
        /// 公式和范围是否只读
        /// 默认为true，部件层级不允许编辑公式和范围
        /// </summary>
        public bool FormalAndRangeReadOnly { get; } = true;

        /// <summary>
        /// 触发属性变更通知事件
        /// 用于WPF数据绑定的自动更新
        /// </summary>
        /// <param name="propertyName">变更的属性名称，自动填充）</param>
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
       => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    }
}
