using ParamLib;
using System;
using System.IO;
using System.Windows;

namespace IndustrialLocationSystem.Dialogs
{
    /// <summary>
    /// IniVersionDialog.xaml 的交互逻辑
    /// </summary>
    public partial class IniVersionDialog : Window
    {
        private string actualVersion = "";

        public IniVersionDialog()
        {
            InitializeComponent();
        }

        public void Initialize(string version)
        {
            actualVersion = version;
        }

        public void Show(string message)
        {
            TB_Context.Text = message;

            this.ShowDialog();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {

        }

        private void Yes_Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!Directory.Exists(Param.configPath))
                    return;

                if (File.Exists(Param.iniFileSrc) && CompareVersions(actualVersion))
                {
                    BackupConfigFolder(1, true);

                    //IniSysToolWrapper newini = new(Param.iniFileSrc);
                    var iniFiles = Directory.GetFiles(Param.configPath, "Setup.ini", SearchOption.AllDirectories);
                    foreach (var iniFilePath in iniFiles)
                    {
                        var result = Param.ini.UpdateProjectIniFile(iniFilePath, Param.IniVersion);
                        if (result is null)
                            continue;
                        MessageBox.Show($"项目 {result.ProjectName}：\n{result.UpdateInfo}",
                            $"更新提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    this.Hide();
                    return;
                }

                BackupConfigFolder();
                this.Hide();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                Environment.Exit(0);
            }
        }

        /// <summary>
        /// 备份配置文件夹
        /// </summary>
        /// <param name="mode">
        /// <para>
        /// 备份模式
        /// 0. 将整个配置文件夹中的内容迁移到备份文件夹中，并将 appsetting 及 license 文件复制到新的配置文件夹中
        /// 1. 将整个配置文件夹中的内容拷贝到备份文件夹中
        /// </para>
        /// </param>
        static void BackupConfigFolder(int mode = 0, bool showMessage = false)
        {
            var sourceFolderPath = Param.configPath;
            var backupFolderName = $"TightSystem_Backup{DateTime.Now:yyyyMMddHHmmss}";
            var backupFolderPath = $"{Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)}\\{backupFolderName}";

            if (mode == 0)
            {
                Directory.Move(sourceFolderPath, backupFolderPath);

                var oldLicenseFilePath = $"{backupFolderPath}\\{Param.LicenseFileName}";

                Param.ReNew();

                File.Copy(oldLicenseFilePath, Param.LicenseFilePath);
                File.Copy($"{backupFolderPath}\\appsetting.json", $"{Param.configPath}\\appsetting.json");
            }
            else if (mode == 1)
            {
                CopyDirectory(sourceFolderPath, backupFolderPath);
                if (showMessage)
                    MessageBox.Show("配置文件夹已备份至：" + backupFolderPath, "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        /// <summary>
        /// 复制文件夹
        /// </summary>
        static void CopyDirectory(string sourceFolderPath, string targetFolderPath)
        {
            Directory.CreateDirectory(targetFolderPath);

            foreach (string filePath in Directory.GetFiles(sourceFolderPath))
            {
                string fileName = Path.GetFileName(filePath);
                string destinationPath = Path.Combine(targetFolderPath, fileName);
                File.Copy(filePath, destinationPath, true);
            }

            foreach (string directoryPath in Directory.GetDirectories(sourceFolderPath))
            {
                string directoryName = Path.GetFileName(directoryPath);
                string destinationPath = Path.Combine(targetFolderPath, directoryName);
                CopyDirectory(directoryPath, destinationPath);
            }
        }

        /// <summary>
        /// 比较版本号，如果当前版本号大于等于支持的最小目标版本号，则返回 true
        /// </summary>
        public static bool CompareVersions(string version)
        {
            try
            {
                var currentVersion = new Version(version);
                var targetVersion = new Version(Param.IniMinVersion);

                int comparisonResult = currentVersion.CompareTo(targetVersion);

                return comparisonResult >= 0;
            }
            catch
            {
                return false;
            }
        }

        private void No_Button_Click(object sender, RoutedEventArgs e)
        {
            Environment.Exit(0);
        }
    }
}
