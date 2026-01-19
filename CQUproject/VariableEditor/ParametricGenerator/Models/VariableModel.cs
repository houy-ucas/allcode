using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace ParametricGenerator.Models
{
    /// <summary>
    /// 变量模型类（支持双向数据绑定）
    /// 表示CAD模型中的单个变量及其值
    /// 继承ObservableObject实现属性变更通知，支持MVVM模式
    /// </summary>
    public class VariableModel :ObservableObject
    {
        //变量值私有字段
        private string variableValue;
        //编辑结果私有字段
        private string editResult;
        
        /// <summary>
        /// 变量名称
        /// 对应Solid Edge模型中的变量标识符
        /// 示例："Length"、"Diameter"、"Thickness"
        /// </summary>
        public string VariableName { get; set; }
        
        /// <summary>
        /// 变量值（带输入验证）
        /// Setter：验证输入是否为有效数字格式
        /// 非数字输入将弹出提示框并拒绝修改
        /// Getter：返回当前变量值字符串
        /// </summary>
        public string VariableValue { get => variableValue; set {
                double newValue;
                //验证输入是否为有效数字
                if(!double.TryParse(value ,out newValue))
                {
                    MessageBox.Show($"请输入正确的数字格式", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                //更新值并通知UI刷新
                variableValue = value;
                
                OnPropertyChanged(); } }
        
        /// <summary>
        /// 编辑结果状态信息
        /// 由服务器返回，表示变量修改的结果
        /// "Success"表示成功，其他值为错误描述
        /// 属性变更时自动通知UI更新
        /// </summary>
        public string EditResult { get => editResult; set { editResult = value; OnPropertyChanged(); } }
    }
}
