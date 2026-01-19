using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using VariableEditor.Models;
using VariableEditor.Services;
using MessageBox = System.Windows.MessageBox;

namespace VariableEditor.ViewModels
{
    /// <summary>
    /// 替换部件ViewModel类
    /// 用于在装配体中替换指定的部件引用,支持.par和.asm等Solid Edge文件类型
    /// </summary>
    class ReplaceOccurrenceViewModel : WindowViewModelBase
    {
        //部件替换服务,用于执行实际的替换操作
        private IReplaceOccurrenceService _replaceOccurrenceService;
        //消息发送器,用于发送关闭窗口消息
        private IMessenger _messenger;

        //用户选择的替换模型文件完整路径
        private string selectedReplaceModelPath;
        //待替换的原始模型文件名
        private string toReplaceModelName;

        /// <summary>
        /// 选择的替换模型路径
        /// </summary>
        public string SelectedReplaceModelPath { get => selectedReplaceModelPath; set { selectedReplaceModelPath = value; OnPropertyChanged(); } }
        /// <summary>
        /// 要替换的模型名称
        /// </summary>
        public string ToReplaceModelName { get => toReplaceModelName; set => toReplaceModelName = value; }

        /// <summary>
        /// 要替换的部件对象
        /// </summary>
        public OccurrenceModel SelectedOccurrenceModel { get; set; }
        /// <summary>
        /// 替换命令
        /// </summary>
        public RelayCommand ReplaceSelectedOccurrenceCommand { get; }
        /// <summary>
        /// 选择替换模型命令
        /// </summary>
        public RelayCommand SelectReplaceModelPathCommand { get; }
        /// <summary>
        /// 取消命令
        /// </summary>
        public RelayCommand CancelCommand { get; }

        public ReplaceOccurrenceViewModel(IReplaceOccurrenceService replaceOccurrenceService, IMessenger messenger)
        {
            _replaceOccurrenceService = replaceOccurrenceService;
            _messenger = messenger;
            ReplaceSelectedOccurrenceCommand = new RelayCommand(ReplaceOccurrence);
            SelectReplaceModelPathCommand = new RelayCommand(SelectReplaceModelPath);
            CancelCommand = new RelayCommand(Cancel);
        }
        /// <summary>
        /// 取消
        /// </summary>
        public void Cancel()
        {
            _messenger.Send(new CloseWindowMessage(WindowId));
        }

        /// <summary>
        /// 选择替换模型方法
        /// 弹出文件选择对话框,根据原模型的文件类型过滤可选文件
        /// </summary>
        public void SelectReplaceModelPath()
        {
            try
            {
                //提取原模型文件的扩展名(移除点号)
                string extension = Path.GetExtension(ToReplaceModelName).Remove(0, 1);
                //创建文件选择对话框
                var openFileDialog = new System.Windows.Forms.OpenFileDialog();
                //设置文件过滤器,只显示相同类型的文件
                openFileDialog.Filter = $"{extension.ToUpper()} files|*.{extension.ToLower()}";
                //如果用户点击确定则保存选中的文件路径
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    SelectedReplaceModelPath = openFileDialog.FileName;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"选择替换模型错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
        /// <summary>
        /// 替换部件方法
        /// 验证替换模型文件的有效性和类型匹配,调用服务执行实际替换操作
        /// </summary>
        public void ReplaceOccurrence()
        {
            try
            {
                //验证替换模型文件是否存在
                if (!File.Exists(selectedReplaceModelPath))
                {
                    MessageBox.Show("替换模型不存在，请重新选择", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                //验证文件类型匹配:如果原模型或替换模型为.asm,则两者必须类型相同
                if ((Path.GetExtension(ToReplaceModelName).ToLower() == ".asm" || Path.GetExtension(SelectedReplaceModelPath).ToLower() == ".asm")
                    && (Path.GetExtension(ToReplaceModelName).ToLower() != Path.GetExtension(SelectedReplaceModelPath).ToLower()))
                {
                    MessageBox.Show("请选择对应类型的替换模型", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                //调用替换服务执行替换操作
                bool success = _replaceOccurrenceService.ReplaceNewOccurrence(SelectedReplaceModelPath, SelectedOccurrenceModel);
                //如果替换成功则关闭窗口,否则显示错误信息
                if (success)
                    _messenger.Send(new CloseWindowMessage(WindowId));
                else
                    MessageBox.Show($"替换模型错误", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"替换模型错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
    }
}
