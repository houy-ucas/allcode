namespace ConfigSetting.Services
{
    /// <summary>
    /// 配置设置服务接口
    /// 提供配置文件的读取和保存功能
    /// </summary>
    interface IConfigSettingService
    {
        /// <summary>
        /// 加载配置路径
        /// </summary>
        /// <param name="configName">配置项名称</param>
        /// <returns>配置路径字符串</returns>
        string LoadSettingPath(string configName);

        /// <summary>
        /// 保存配置路径
        /// </summary>
        /// <param name="configName">配置项名称</param>
        /// <param name="newPath">新的路径值</param>
        void SaveSettingPath(string configName, string newPath);
    }
}