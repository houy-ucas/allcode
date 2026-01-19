namespace SqlHelper.Services
{
    /// <summary>
    /// SQL数据库配置服务接口
    /// 定义数据库连接配置的加载和保存操作
    /// 通过INI配置文件管理MySQL连接参数
    /// </summary>
  public  interface ISqlSettingService
    {
        /// <summary>
        /// 从INI配置文件加载数据库连接设置
        /// 读取服务器地址、端口、数据库名、用户名和密码
        /// </summary>
        /// <param name="serverPath">服务器地址（如localhost或IP地址）</param>
        /// <param name="port">端口号（MySQL默认3306）</param>
        /// <param name="database">数据库名称</param>
        /// <param name="userName">MySQL用户名</param>
        /// <param name="password">MySQL用户密码</param>
        void LoadSqlSetting(out string serverPath, out string port, out string database, out string userName, out string password);
        
        /// <summary>
        /// 将数据库连接设置保存到INI配置文件
        /// 持久化存储服务器地址、端口、数据库名、用户名和密码
        /// </summary>
        /// <param name="serverPath">服务器地址（如localhost或IP地址）</param>
        /// <param name="port">端口号（MySQL默认3306）</param>
        /// <param name="database">数据库名称</param>
        /// <param name="userName">MySQL用户名</param>
        /// <param name="password">MySQL用户密码</param>
        void SaveSqlSetting(string serverPath, string port, string database, string userName, string password);
      

     
    }
}