using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using VariableEditor.Models;
using VariableEditor.Services;

namespace VariableEditor.Services
{
    /// <summary>
    /// 函数解析服务实现类
    /// 负责从XML配置文件或VBScript文件中解析函数定义
    /// </summary>
    class FunctionAnalysisService : IGetFunctions
    {
        /// <summary>
        /// 获取函数集合
        /// 根据函数类型调用对应的解析方法
        /// </summary>
        public List<FunctionBase> GetFunctions(int functionType, string filePath)
        {
            List<FunctionBase> functions = new List<FunctionBase>();
            switch (functionType)
            {
                case 0:
                case 1:
                    //类型0和1：从XML文件解析
                    functions = ParseXmlFile(filePath);
                    break;
                case 2:
                    //类型2：从VBScript文件解析
                    functions = ParseFile(filePath);
                    break;
            }
            return functions;
        }

        /// <summary>
        /// 解析VBScript文件
        /// 从.vbs文件中提取Function定义及其参数信息
        /// </summary>
        /// <param name="filePath">VBScript文件完整路径</param>
        /// <returns>解析出的函数列表</returns>
        private List<FunctionBase> ParseFile(string filePath)
        {
            var functions = new List<FunctionBase>();
            //逐行读取文件内容
            var lines = File.ReadAllLines(filePath);
            var currentFunction = new FunctionBase();
            bool inFunction = false;
            foreach (var line in lines)
            {
                string trimmed = line.Trim();

                //检测Function关键字（忽略大小写）
                if (trimmed.StartsWith("Function ", StringComparison.OrdinalIgnoreCase))
                {
                    inFunction = true;
                    currentFunction = new FunctionBase();

                    //使用正则表达式解析函数声明：Function 函数名(参数) As 返回类型
                    var match = Regex.Match(trimmed,
                        @"Function\s+([^\s(]+)\s*(\(([^)]*)\))?\s*(As\s+([^\s]+))?",
                        RegexOptions.IgnoreCase);

                    if (match.Success)
                    {
                        //构建完整的函数名（文件路径.函数名）
                        string fullPathWithoutExtension = Path.Combine(Path.GetDirectoryName(filePath), Path.GetFileNameWithoutExtension(filePath));
                        currentFunction.FunctionName = fullPathWithoutExtension + "." + match.Groups[1].Value;
                        currentFunction.Description = "本地定义的函数 - 查看本地文档";
                        currentFunction.ReturnString = "函数摘要";
                        currentFunction.InputLimit = false;
                        currentFunction.InputDescription = "参见文件或本地文档以获取参数列表。";
                        //解析函数参数
                        currentFunction.Parameters = ParseParameters(match.Groups[3].Value);
                        currentFunction.InputString = "参数列表";
                        //解析返回类型，默认为Variant
                        currentFunction.ReturnString = match.Groups[5].Success ?
                            match.Groups[5].Value : "Variant";
                    }
                }
                //检测End Function关键字
                else if (inFunction && trimmed.StartsWith("End Function", StringComparison.OrdinalIgnoreCase))
                {
                    //函数定义结束，添加到列表
                    functions.Add(currentFunction);
                    inFunction = false;
                }
            }
            return functions;
        }

        /// <summary>
        /// 解析XML配置文件
        /// 从MathFunctions.xml或IFFunction.xml中读取函数定义
        /// </summary>
        /// <param name="xmlFilePath">XML配置文件完整路径</param>
        /// <returns>解析出的函数列表</returns>
        private List<FunctionBase> ParseXmlFile(string xmlFilePath)
        {
            //加载XML文档
            XDocument doc = XDocument.Load(xmlFilePath);
            //解析Function元素并构建函数对象
            var functions = doc.Element("Functions")?
                .Elements("Function")
                .Select(f => new FunctionBase
                {
                    FunctionName = (string)f.Element("FunctionName"),
                    Description = (string)f.Element("Description"),
                    ReturnString = (string)f.Element("ReturnString"),
                    InputString = (string)f.Element("InputString"),
                    InputDescription = (string)f.Element("InputDescription"),
                    InputLimit = bool.TryParse((string)f.Element("InputLimit"), out bool result) && result,
                    //解析Parameter子元素
                    Parameters = f.Element("Parameters")?
                        .Elements("Parameter")
                        .Where(p => p.Attribute("name") != null)
                         .Select(e => new Parameter
                         {
                             Name = e.Attribute("name").Value,
                             Value = "" ,
                             ParameterType="Double"
                         }).ToList()
                }).ToList();

            return functions;

        }
        /// <summary>
        /// 解析函数参数
        /// </summary>
        /// <param name="paramText">参数文本</param>
        /// <returns></returns>
        private List<Parameter> ParseParameters(string paramText)
        {
            var parameters = new List<Parameter>();
            if (string.IsNullOrWhiteSpace(paramText)) return parameters;

            foreach (var param in paramText.Split(','))
            {
                var parts = param.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 2)
                    parameters.Add(new Parameter() { Name = parts[0], Value = "" , ParameterType= parts[2]});
            }

            return parameters;
        }
    }
}
