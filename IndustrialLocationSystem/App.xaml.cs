using IndustrialLocationSystem.DataQuery;
using IndustrialLocationSystem.Dialogs;
using IndustrialLocationSystem.LogManager;
using IndustrialLocationSystem.Theme;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParamLib;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Windows;
using TsLib;
using TsLib.DB;
using TsLib.DB.Sqlite.Entitys;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        /// <summary>
        /// 数据库客户端
        /// </summary>
        public static DBClient? DbClient;

        /// <summary>
        /// 获取当前 App 实例
        /// </summary>
        public new static App Current => (App)Application.Current;
        /// <summary>
        /// 获取存放应用服务的容器
        /// </summary>
        public IServiceProvider ServiceProvider { get; }

        public IConfigurationRoot Configuration { get; private set; }

        Mutex mutex;

        public App()
        {
            ServiceProvider = ConfigureServices();
            InitializeComponent();
        }

        private void Application_Exit(object sender, ExitEventArgs e)
        {
            Application.Current.Shutdown();
            Environment.Exit(0);
        }

        // public static MainWindow mainWindow;
        protected override void OnStartup(StartupEventArgs e)
        {
            ILSTheme.SetLanguage(Language.ch);
            ILSTheme.SetTheme(ThemeType.Light);
            CheckProcess();

            string localVersion = string.Empty;
            bool ret = IniVersionCheck(ref localVersion);
            if (!ret)
            {
                var message = "Setup.ini版本不匹配，" + "当前版本: " + localVersion + ", 需要版本: " + Param.IniVersion;

                var dialog = App.Current.ServiceProvider.GetRequiredService<IniVersionDialog>();
                dialog.Initialize(localVersion);
                dialog.Show(message);
            }
            LogHelper.Event_LogShow("启动软件", logLevel: LogLevel.Fatal);
            Configuration = Param.Configuration;

            if (!CheckDDrive())
            {
                LogHelper.Event_LogShow("当前设备没有D盘，程序无法运行。", LogLevel.Fatal);
                MessageBox.Show("当前设备找不到D盘，无法运行。程序即将退出。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                Environment.Exit(1);
            }

            if (DbClient == null)
            {
                DbClient = DBClient.GetInstance();
            }

            bool hasUser = CheckDBHasData();

            if (hasUser)
            {
                StartupUri = new Uri("/LoginWindow.xaml", UriKind.Relative);
            }
            else
            {
                StartupUri = new Uri("/AdminWindow.xaml", UriKind.Relative);
            }
        }

        private static bool CheckDDrive()
        {
            var drives = DriveInfo.GetDrives();
            return drives.Any(d => d.Name.StartsWith("D:"));
        }

        public bool CheckDBHasData()
        {

            var list = DbClient?.client?.Queryable<Table_User>().ToList();

            if (list.Count > 0)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public bool IniVersionCheck(ref string localVersion)
        {
            string major_version = Param.ini.IniReadValue("Version", "major").Trim();
            string minor_version = Param.ini.IniReadValue("Version", "minor").Trim();
            string patch_version = Param.ini.IniReadValue("Version", "patch").Trim();
            localVersion = major_version + "." + minor_version + "." + patch_version;

            if (localVersion == "..")
            {
                string curIniPath = Param.configPath + "\\Vision_Configs\\" + Param.project + "\\Setup.ini";
                string backupIniPath = Param.configPath + "\\Setup_Backup.ini";

                if (File.Exists(backupIniPath))
                {
                    if (!CompareFileMD5(curIniPath, backupIniPath))
                    {
                        File.Copy(backupIniPath, curIniPath, true);
                        File.Copy(backupIniPath, Param.configPath + "\\Setup.ini", true);
                    }
                }

                major_version = Param.ini.IniReadValue("Version", "major").Trim();
                minor_version = Param.ini.IniReadValue("Version", "minor").Trim();
                patch_version = Param.ini.IniReadValue("Version", "patch").Trim();
                localVersion = major_version + "." + minor_version + "." + patch_version;
            }

            if ((major_version == "" && minor_version == "" && patch_version == "") || (localVersion != Param.IniVersion))
            {
                return false;
            }

            return true;
        }

        private void CheckProcess()
        {
            try
            {
                bool ret;
                mutex = new System.Threading.Mutex(true, "IndustrialLocationSystem", out ret);
                if (!ret)
                {
                    string strProcessName = Process.GetCurrentProcess().ProcessName;
                    Process[] processes = Process.GetProcessesByName(strProcessName);

                    if (processes.Length > 1)
                    {
                        //IntPtr hWndPtr = FindWindow(null, "MainWindow");
                        //ShowWindow(hWndPtr, SW_SHOWMAXIMIZED);
                        //SetForegroundWindow(hWndPtr);
                        MessageBox.Show("已经运行了该软件");
                        Environment.Exit(0);
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow("启动异常：" + ex, LogLevel.Error); //调用TsLib库
            }
        }

        private bool SlowEquals(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
                return false;

            var diff = a.Length ^ b.Length;
            for (var i = 0; i < a.Length; i++)
            {
                diff |= (a[i] ^ b[i]);
            }

            return diff == 0;
        }

        public bool CompareFileMD5(string filePath1, string filePath2)
        {
            using (var md5 = MD5.Create())
            {
                using (var stream1 = File.OpenRead(filePath1))
                {
                    byte[] hash1 = md5.ComputeHash(stream1);
                    using (var stream2 = File.OpenRead(filePath2))
                    {
                        byte[] hash2 = md5.ComputeHash(stream2);

                        return SlowEquals(hash1, hash2);
                    }
                }
            }
        }

        /// <summary>
        /// 配置应用的服务
        /// </summary>
        private static IServiceProvider ConfigureServices()
        {
            var serviceCollection = new ServiceCollection()
                .AddSingleton<LogManagerViewModel>()
                .AddSingleton<LogManagerWindow>()
                .AddSingleton<AdminWindow>()
                .AddSingleton<LoginWindow>()
                //.AddSingleton<DataQueryWindow>()
                .AddSingleton<DataQueryViewModel>()
                .AddSingleton<IniVersionDialog>();
            return serviceCollection.BuildServiceProvider();
        }

        #region Windows API

        public const int SW_SHOWMAXIMIZED = 3;

        [DllImport("USER32.DLL", SetLastError = true, CharSet = CharSet.Auto)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);


        [DllImport("USER32.DLL")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);


        [DllImport("USER32.DLL")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        #endregion

    }
}
