using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;
using MaterialDesignThemes.Wpf;
using ParamLib;
using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TsLib;
using TsLib.DB.Sqlite.Entitys;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// AdminWindow.xaml 的交互逻辑
    /// </summary>
    public partial class AdminWindow : Window
    {
        MainWindow? mainWindow;
        MainWindowUIViewModel? MainWindowUIViewModel;
        private string? UserRole;
        LicenseManager LicenseManager;
        VersionModel VersionModel;
        Menu _topMenu;
        bool IsReload = false;//重新登录标志
        string LoginName;
        bool exitApp = true;

        // 是否为首次创建管理员账户后登录，用于在进入主界面后提示用户是否直接进入引导模式
        public static bool IsAdminLoginFirstTime { get; set; } = false;

        public AdminWindow()
        {
            InitializeComponent();
            //这里需要检测是否有license，需要将机器指纹发给软件所有方取得授权码

            //若注释后虽然可以往下执行，但TsLib库会再次检测license
            LicenseManager = new LicenseManager();
            InitCallback();

            string Message = string.Empty;
            var licenseRes = LicenseManager.isLicense();
            if (licenseRes.ret != 0)
            {
                IsLicense(licenseRes.msg);
                return;
            }
        }

        private void InitCallback()
        {
            if (LicenseManager.LicenseManagerCallback == null)
            {
                LicenseManager.LicenseManagerCallback = ((ErrorMessage, ErrorCode, Capcity, ExpiredTime, Product, CompanyName) =>
                {
                    VersionModel = new VersionModel() { ErrorMessage = ErrorMessage, ErrorCode = ErrorCode, Capcity = Capcity, ExpiredTime = ExpiredTime, Product = Product, CompanyName = CompanyName };
                });
            }
        }

        private void IsLicense(string Message)
        {
            new LicenseManageWindow(LicenseManager.CreateMachineFingerprint(), LicenseManager, Message, false).Show();
            exitApp = false;
            this.Close();
        }

        private bool CheckForm()
        {
            if (NameTextBox.Text == "")
            {
                MessageBox.Show("请输入用户名！", "提示");
                return false;
            }
            if (EyeIcon.Kind == PackIconKind.Eye)
            {
                PassPasswordBox.Password = PasswordBoxTextBox.Text;
            }
            if (PassPasswordBox.Password == "")
            {
                MessageBox.Show("请输入密码！", "提示");
                return false;
            }
            if (NameTextBox.Text.Contains(' ') || PassPasswordBox.Password.Contains(' '))
            {
                MessageBox.Show("用户名和密码不可以有空格！", "提示");
                return false;
            }
            if (NameTextBox.Text.Length == 0 || PassPasswordBox.Password.Length == 0)
            {
                MessageBox.Show("用户名或者密码不可以为空！", "提示");
                return false;
            }
            if (NameTextBox.Text.Length > 10 || PassPasswordBox.Password.Length > 10)
            {
                MessageBox.Show("用户名或密码长度不能大于10！", "提示");
                return false;
            }

            return true;
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (CheckForm())
                {
                    // 设置管理员

                    Table_User data = new Table_User
                    {
                        Name = NameTextBox.Text,
                        PassWD = PassPasswordBox.Password,
                        Role = "管理员"
                    };

                    var ret = App.DbClient?.client?.Insertable(data).ExecuteCommand();

                    if (ret > 0)
                    {
                        IsAdminLoginFirstTime = true;
                        // 自动登录
                        Login();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private async void Login()
        {
            string UserID = this.NameTextBox.Text.Trim();
            string UserPwd = this.PassPasswordBox.Password.Trim();

            //判断是否已经登录
            if (Param.UserName != null && UserID.ToLower().Equals(Param.UserName.ToLower()))
            {
                MessageBox.Show($"用户[{UserID}]已登录");
                return;
            }

            try
            {
                SetProgressBar(true);
                this.LoginButton.IsEnabled = false;
                int ret = await DoLogin(UserID, UserPwd);
                if (0 == ret)
                {
                    Param.publicData.b_Login = true;

                    if (mainWindow == null)
                    {
                        mainWindow = new MainWindow(MainWindowUIViewModel);
                    }


                    if (IsReload)
                    {
                        MainWindowUIViewModel._tabManager?.OnMenuItemClick(new MenuItem() { Header = ILSTheme.GetString("menu_zjm") }, null);
                    }

                    mainWindow.Show();
                    mainWindow.Focus();
                    //Param.LogName = this.NameTextBox.Text;
                    SettingsWriter.AddOrUpdateAppSetting("LogName", this.NameTextBox.Text);
                    //Param.ini.IniWriteValue("Login", "logName", this.NameTextBox.Text);
                    exitApp = false;
                    this.Close();
                }
                else if (-1 == ret)
                {
                    this.LoginButton.IsEnabled = true;
                    MessageBox.Show("登录失败,请检查账号密码和权限设置");
                }
                else if (-2 == ret)
                {
                    this.LoginButton.IsEnabled = true;
                    MessageBox.Show("登录失败,请检查用户权限设置");
                }
                else
                {
                    this.LoginButton.IsEnabled = true;
                    MessageBox.Show("登录失败");
                }

                SetProgressBar(false);

            }
            catch (DllNotFoundException dllEx)
            {
                SetProgressBar(false);
                this.LoginButton.IsEnabled = true;
                Param.UserName = "";
                if (MainWindowUIViewModel != null)
                {
                    MainWindowUIViewModel.MainControl.SetMonitorEvent();
                    MainWindowUIViewModel = null;
                }
                if (dllEx.Message.Contains("找不到指定的模块"))
                {
                    MessageBox.Show("缺少DLL引用或者环境异常，请检查DLL或者VC++2013是否正确安装");
                }
                else
                {
                    MessageBox.Show(dllEx.Message);
                }

            }
            catch (SqlException sqlEx)
            {
                SetProgressBar(false);
                this.LoginButton.IsEnabled = true;
                Param.UserName = "";
                if (MainWindowUIViewModel != null)
                {
                    MainWindowUIViewModel.MainControl.SetMonitorEvent();
                    MainWindowUIViewModel = null;
                }

                if (sqlEx.Message.Contains("error: 40"))
                {
                    MessageBox.Show("登录失败,请检查SQLserver数据库是否正确安装");
                }
                else
                {
                    MessageBox.Show(sqlEx.Message);
                }

            }
            catch (Exception ex)
            {
                SetProgressBar(false);
                this.LoginButton.IsEnabled = true;
                Param.UserName = "";
                if (MainWindowUIViewModel != null)
                {
                    MainWindowUIViewModel.MainControl.SetMonitorEvent();
                    MainWindowUIViewModel = null;
                }
                MessageBox.Show("登录失败,请检查日志信息");
            }
        }

        private async Task<int> DoLogin(string UserID, string UserPwd)
        {
            Task<int> t = Task.Run(() => TSLogin(UserID, UserPwd));

            return await t;
        }

        private int TSLogin(string UserID, string UserPwd)
        {

            int res = 0;
            TsLib.Login login = new TsLib.Login();

#if DEBUG

            if (UserID == "root" && UserPwd == "1")
            {
                UserRole = "管理员";
            }
            else
            {
                login.Init();
                login.Checking(UserID, UserPwd);
                UserRole = login.GetRole();
                if (UserRole == null || UserRole.Length == 0)
                {
                    return -1;
                }


            }
#else
            login.Init();
            login.Checking(UserID, UserPwd);
            UserRole = login.GetRole();
            if (UserRole == null || UserRole.Length == 0)
            {
                return -1;
            }
#endif

            if (!Param.RoleList.Contains(UserRole))
            {
                return -2;
            }

            if (0 == res)
            {
                //当前操作员
                Param.UserName = UserID;
                Param.UserRole = UserRole;
                if (MainWindowUIViewModel != null)
                {
                    MainWindowUIViewModel.MainPageViewModel.UserRole = Param.UserRole;
                    MainWindowUIViewModel.MainPageViewModel.UserName = Param.UserName;
                    MainWindowUIViewModel.MainPageViewModel.UserInfo = $"{Param.UserName}({Param.UserRole})";
                }

                //
                if (MainWindowUIViewModel == null)
                {
                    MainWindowUIViewModel = new MainWindowUIViewModel();
                    MainWindowUIViewModel.Init();

                    if (VersionModel != null)
                    {
                        MainWindowUIViewModel.VersionModel = VersionModel;
                    }
                }

                //设置权限
                //MainWindowUIViewModel.SetRole("管理员"); // "管理员" UserRole
                Param.publicData.m_StrName = UserID;
                MainWindowUIViewModel.SetRole(UserRole);

                //用户管理页面是否激活
                if (MainWindowUIViewModel.UserRoleViewModel != null && MainWindowUIViewModel.UserRoleViewModel.IsInUserRoleManage)
                {
                    this.Dispatcher.Invoke(() =>
                    {
                        //重新加载用户列表
                        MainWindowUIViewModel.UserRoleViewModel.GetUserList();
                        //清空修改列表
                        MainWindowUIViewModel.UserRoleViewModel.NewUserInfoList.Clear();
                        //判断权限

                        if (Param.UserRole.Equals(Param.RoleList[0]))
                        {
                            EnableMunuItemByName(ILSTheme.GetString("menu_roleAdd"), true);
                            EnableMunuItemByName(ILSTheme.GetString("menu_roleSave"), true);
                        }
                        else
                        {
                            EnableMunuItemByName(ILSTheme.GetString("menu_roleAdd"), false);
                            EnableMunuItemByName(ILSTheme.GetString("menu_roleSave"), false);
                        }
                    });

                }
            }

            return res;
        }

        private void EnableMunuItemByName(string? name, bool isEnable)
        {
            if (!String.IsNullOrEmpty(name))
            {
                var index = MainWindowUIViewModel?.UserRoleViewModel?.GetMenuIndex(name);
                if (index != null)
                    EnableMenuItemByIndex((int)index, isEnable);
            }

        }
        private void EnableMenuItemByIndex(int index, bool isEnable)
        {
            if (_topMenu != null && index > -1)
            {
                var menu = _topMenu.ItemContainerGenerator.ContainerFromIndex(index) as MenuItem;
                if (menu != null)
                {
                    Dispatcher.Invoke(() =>
                    {
                        menu.IsEnabled = isEnable;
                    });
                }
            }
        }

        private void SetProgressBar(bool b)
        {
            //IsIndeterminate
            //IsIndicatorVisible
            MaterialDesignThemes.Wpf.ButtonProgressAssist.SetIsIndicatorVisible(this.LoginButton, b);
        }

        private void PackIcon_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (EyeIcon.Kind == PackIconKind.Eye)
            {
                EyeIcon.Kind = PackIconKind.EyeOffOutline;
                PasswordBoxTextBox.Visibility = Visibility.Collapsed;
                PassPasswordBox.Visibility = Visibility.Visible;
                PassPasswordBox.Password = PasswordBoxTextBox.Text;
                var type = PassPasswordBox.GetType();
                if (type != null)
                {
                    var method = PassPasswordBox.GetType().GetMethod("Select", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if (method != null)
                    {
                        method.Invoke(PassPasswordBox, new object[] { PassPasswordBox.Password.Length, 0 });
                    }
                }


            }
            else
            {
                EyeIcon.Kind = PackIconKind.Eye;
                PasswordBoxTextBox.Visibility = Visibility.Visible;
                PassPasswordBox.Visibility = Visibility.Collapsed;
                PasswordBoxTextBox.Foreground = Brushes.Black;
                PasswordBoxTextBox.Text = PassPasswordBox.Password;
            }
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            if (exitApp)
            {
                Environment.Exit(Environment.ExitCode);
                Application.Current.Shutdown();
            }
        }
    }
}
