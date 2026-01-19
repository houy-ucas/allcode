using System.Collections.Generic;
using VariableEditor.Models;

namespace VariableEditor.Services
{
    /// <summary>
    /// 函数获取接口
    /// 用于从不同来源（XML配置、VBScript文件）加载函数定义
    /// </summary>
    interface IGetFunctions
    {
        /// <summary>
        /// 获取指定类型的函数集合
        /// 根据函数类型从对应的配置文件或脚本文件中解析函数定义
        /// </summary>
        /// <param name="functionType">函数类型（0或1：XML配置，2：VBScript文件）</param>
        /// <param name="filePath">配置文件或脚本文件的完整路径</param>
        /// <returns>解析出的函数基类对象列表</returns>
        List<FunctionBase> GetFunctions(int functionType, string filePath);
    }
}