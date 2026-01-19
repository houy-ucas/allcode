using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ParametricGenerator.Models
{
    /// <summary>
    /// 数据库对象信息类
    /// 用于存储从数据库查询的装配体类型和规格信息
    /// 支持数据绑定和动态更新规格列表
    /// </summary>
    class DatabaseInfo
    {
        /// <summary>
        /// 装配体类型名称
        /// 示例："Type A"、"Type B"
        /// </summary>
        public string Type { get; set; }
        
        /// <summary>
        /// 规格集合（可观察集合）
        /// 包含该类型下的所有可用规格
        /// 使用ObservableCollection实现UI自动更新
        /// </summary>
        public ObservableCollection<string> Specifications { get; set; } = new ObservableCollection<string>();
    }
}
