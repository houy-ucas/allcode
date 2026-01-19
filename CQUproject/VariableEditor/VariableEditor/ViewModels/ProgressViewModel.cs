using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace VariableEditor.ViewModels
{
    /// <summary>
    /// 进度窗口ViewModel类
    /// 显示长时间操作的进度信息(如加载装配体、写入变量等),支持取消操作
    /// </summary>
    class ProgressViewModel : ObservableObject
    {
        //当前处理的部件名称
        private string occurrenceName;
        //当前进度值
        private int value;
        //进度条最大值,默认1
        private int maxValue=1;
        //进度比例(0.0-1.0)
        private double progress;

        /// <summary>
        /// 取消令牌源
        /// 用于在窗口关闭时发送取消信号,通知后台线程停止工作
        /// </summary>
        public CancellationTokenSource Cts;

        /// <summary>
        /// 当前进度部件
        /// </summary>
        public string OccurrenceName { get => occurrenceName; set { occurrenceName = value; OnPropertyChanged(); } }
        /// <summary>
        /// 当前进度值
        /// </summary>
        public int Value { get => value; set { this.value = value; OnPropertyChanged(); } }
        /// <summary>
        /// 进度条最大值
        /// </summary>
        public int MaxValue { get => maxValue; set { maxValue = value; OnPropertyChanged(); } }
        /// <summary>
        /// 进度比例
        /// </summary>
        public double Progress { get => progress; set { progress = value; OnPropertyChanged(); } }

        /// <summary>
        /// 窗口关闭命令
        /// </summary>
        public RelayCommand WindowClosingCommand { get; }

        public ProgressViewModel()
        {
            WindowClosingCommand = new RelayCommand(WindowClosing);
        }

        /// <summary>
        /// 窗口关闭事件处理方法
        /// 当用户关闭进度窗口时,发送取消信号给后台线程,中止正在进行的操作
        /// </summary>
        public void WindowClosing()
        {
            //检查是否已经请求取消,避免重复取消
            if (!Cts.IsCancellationRequested)
                Cts.Cancel();
        }
    }
}
