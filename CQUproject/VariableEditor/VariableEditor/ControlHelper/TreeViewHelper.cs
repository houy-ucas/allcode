using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace VariableEditor.ControlHelper
{
    /// <summary>
    /// TreeView 控件帮助类
    /// <para>提供附加属性以支持 MVVM 模式下的 SelectedItem 双向绑定</para>
    /// </summary>
    public static class TreeViewHelper
    {
        /// <summary>
        /// 标识 SelectedItem 附加属性
        /// </summary>
        public static readonly DependencyProperty SelectedItemProperty =
            DependencyProperty.RegisterAttached(
                "SelectedItem",
                typeof(object),
                typeof(TreeViewHelper),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedItemChanged));

        /// <summary>
        /// 设置 SelectedItem 属性值
        /// </summary>
        /// <param name="element">依赖对象</param>
        /// <param name="value">选中的项</param>
        public static void SetSelectedItem(DependencyObject element, object value)
        {
            element.SetValue(SelectedItemProperty, value);
        }

        /// <summary>
        /// 获取 SelectedItem 属性值
        /// </summary>
        /// <param name="element">依赖对象</param>
        /// <returns>选中的项</returns>
        public static object GetSelectedItem(DependencyObject element)
        {
            return element.GetValue(SelectedItemProperty);
        }

        /// <summary>
        /// 当 SelectedItem 属性值发生改变时调用
        /// </summary>
        /// <param name="d">依赖对象（应为 TreeView）</param>
        /// <param name="e">事件参数</param>
        private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TreeView treeView && e.NewValue != null)
            {
                SelectTreeViewItem(treeView, e.NewValue);
            }
        }

        /// <summary>
        /// 递归查找并选中 TreeView 中的目标项
        /// </summary>
        /// <param name="parent">当前父级 ItemsControl</param>
        /// <param name="target">目标项数据对象</param>
        /// <returns>如果找到并选中则返回 true，否则返回 false</returns>
        private static bool SelectTreeViewItem(ItemsControl parent, object target)
        {
            foreach (object item in parent.Items)
            {
                TreeViewItem tvi = parent.ItemContainerGenerator.ContainerFromItem(item) as TreeViewItem;
                if (tvi != null)
                {
                    if (item == target)
                    {
                        tvi.IsSelected = true;
                        tvi.BringIntoView();
                        return true;
                    }

                    if (SelectTreeViewItem(tvi, target))
                    {
                        tvi.IsExpanded = true;
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// 标识 IsHooked 附加属性
        /// <para>用于启用 TreeView 的 SelectedItemChanged 事件监听</para>
        /// </summary>
        // 绑定 TreeView 的 SelectedItemChanged 事件
        public static readonly DependencyProperty IsHookedProperty =
            DependencyProperty.RegisterAttached(
                "IsHooked",
                typeof(bool),
                typeof(TreeViewHelper),
                new PropertyMetadata(false, OnIsHookedChanged));

        /// <summary>
        /// 获取 IsHooked 属性值
        /// </summary>
        /// <param name="obj">依赖对象</param>
        /// <returns>是否已挂钩</returns>
        public static bool GetIsHooked(DependencyObject obj)
        {
            return (bool)obj.GetValue(IsHookedProperty);
        }

        /// <summary>
        /// 设置 IsHooked 属性值
        /// </summary>
        /// <param name="obj">依赖对象</param>
        /// <param name="value">是否挂钩</param>
        public static void SetIsHooked(DependencyObject obj, bool value)
        {
            obj.SetValue(IsHookedProperty, value);
        }

        /// <summary>
        /// 当 IsHooked 属性值发生改变时调用
        /// </summary>
        /// <param name="sender">依赖对象（应为 TreeView）</param>
        /// <param name="e">事件参数</param>
        private static void OnIsHookedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        {
            if (sender is TreeView treeView)
            {
                if ((bool)e.NewValue)
                {
                    treeView.SelectedItemChanged += (s, ev) =>
                    {
                        SetSelectedItem(treeView, ev.NewValue);
                    };
                }
            }
        }

    }
}
