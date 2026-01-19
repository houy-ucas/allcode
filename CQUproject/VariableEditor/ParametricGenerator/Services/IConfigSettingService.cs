namespace ParametricGenerator.Services
{
    /// <summary>
    /// 配置设置服务接口
    /// 负责读取和保存ServerSetting.ini配置文件中的服务器地址
    /// 供HTTP客户端使用，连接到ParametricGenerationServer
    /// </summary>
    interface IConfigSettingService
    {
        /// <summary>
        /// 从ServerSetting.ini加载服务器路径
        /// </summary>
        /// <returns>服务器完整URL地址（例如：http://localhost:5000）</returns>
        string LoadServerPath();
        
        /// <summary>
        /// 保存服务器路径到ServerSetting.ini
        /// </summary>
        /// <param name="serverPath">服务器完整URL地址</param>
        void SaveServerPath(string serverPath);
    }
}