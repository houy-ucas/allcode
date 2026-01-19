namespace ParametricGenerationServer.Services
{
    /// <summary>
    /// 配置文件服务接口
    /// 定义从INI配置文件读取标准模型路径和保存路径的操作
    /// </summary>
    public interface IConfigSettingService
    {
        /// <summary>
        /// 加载生成模型的保存路径
        /// 从SaveSetting.ini读取基础保存路径并创建规格子文件夹
        /// 自动为文件夹添加递增序号以避免覆盖已有文件
        /// </summary>
        /// <param name="dirName">型号规格文件夹名称，格式如"类型_规格"</param>
        /// <returns>完整的保存路径，包含递增序号</returns>
        string LoadSavePath(string dirName);

        /// <summary>
        /// 加载标准装配模型的存放路径
        /// 从SaveSetting.ini读取标准模型库的根目录
        /// </summary>
        /// <returns>标准装配模型文件夹路径</returns>
        string LoadStandardAssemblyPath();
    }
}