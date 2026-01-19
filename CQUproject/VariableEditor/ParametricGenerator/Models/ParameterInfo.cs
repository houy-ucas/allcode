using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace ParametricGenerator.Models
{
    /// <summary>
    /// 参数信息类（支持属性变更通知）
    /// 用于在界面中显示和编辑装配体部件的参数信息
    /// 继承ObservableObject实现MVVM数据绑定
    /// </summary>
    class ParameterInfo : ObservableObject
    {
        /// <summary>
        /// 部件ID（数据库主键）
        /// 用于唯一标识数据库中的部件记录
        /// 可空类型表示新创建的部件可能没有ID
        /// </summary>
        public long? ID { get; set; }

        /// <summary>
        /// 父部件ID（外键）
        /// 指向装配树中的上级部件
        /// null表示顶层部件
        /// </summary>
        public long? ParentID { get; set; }

        /// <summary>
        /// 部件名称
        /// 显示在界面中的部件标识
        /// 示例："Bolt M10"、"Frame Base"
        /// </summary>
        public string OccurrenceName { get; set; }

        /// <summary>
        /// 部件的相对路径
        /// 从装配体根节点到当前部件的路径
        /// 格式与OccurrenceModel.Path一致
        /// </summary>
        public string OccurrencePath { get; set; }

        /// <summary>
        /// 关联的变量对象
        /// 存储该部件需要修改的单个变量信息
        /// </summary>
        public VariableModel VariableModel { get; set; }

    }
}
