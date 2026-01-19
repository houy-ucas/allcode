using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SqlHelper.Models
{
    /// <summary>
    /// 数据库部件对象模型
    /// 用于表示装配体中的部件及其在数据库中的存储结构
    /// 支持树形结构，每个部件可以包含子部件和变量集合
    /// 实现MVVM模式的属性变更通知
    /// </summary>
   public class OccurrenceSqlModel :ObservableObject

    {
        //部件名称私有字段
        private string occurrenceName;

        /// <summary>
        /// 部件唯一标识ID
        /// 在数据库中作为主键使用
        /// </summary>
        public long ID { get; set; }

        /// <summary>
        /// 父部件ID
        /// 可为空，空值表示根节点（顶层装配体）
        /// 用于构建部件的树形层级关系
        /// </summary>
        public long? ParentID { get; set; }

        /// <summary>
        /// 子部件集合
        /// 存储当前部件下的所有子部件对象
        /// 用于构建完整的装配体树形结构
        /// </summary>
        public ObservableCollection<OccurrenceSqlModel> Children { get; set; } = new ObservableCollection<OccurrenceSqlModel>();

        /// <summary>
        /// 变量集合
        /// 存储部件的所有参数变量（如尺寸、公式等）
        /// 使用动态类型以支持不同类型的变量数据
        /// </summary>
        public ObservableCollection<dynamic> Variables { get; set; } = new ObservableCollection<dynamic>();

        /// <summary>
        /// 文件扩展名图标
        /// 用于在界面上显示部件类型对应的图标
        /// 如.asm表示装配体，.par表示零件
        /// </summary>
        public string ImageExtension { get; set; }

        /// <summary>
        /// 部件名称属性
        /// 绑定到界面显示部件的名称
        /// 支持属性变更通知以实现界面自动更新
        /// </summary>
        public string OccurrenceName { get => occurrenceName; set { occurrenceName = value; OnPropertyChanged(); } }
    }
}
