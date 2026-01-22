using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using TsLib;  //调用TsLib库
using ParamLib;  //调用ParamLib库
using MaterialDesignThemes;
using IndustrialLocationSystem.Model;
using System.Diagnostics;
using System.IO;
using IndustrialLocationSystem.Theme;
using System.Data.SqlClient;
using MaterialDesignThemes.Wpf;
using System.Windows.Media.Animation;
using System.Data;
using Windows.UI;
using IndustrialLocationSystem.AssetsUI;
using System.Threading;
using System.Runtime.InteropServices;
using Threetone.Common.Models模型;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// LoginWindow.xaml 的交互逻辑
    /// </summary>
    public partial class LoginWindow : Window
    {
        MainWindow? mainWindow;
        MainWindowUIViewModel? MainWindowUIViewModel;
        private string? UserRole;
        LicenseManager LicenseManager; //调用TsLib库
        VersionModel VersionModel;
        DataText? dataText;
        Menu _topMenu;
        DataColour dataColour = new DataColour();
        bool IsReload = false;//重新登录标志
        bool IsDataText;
        bool checkBoxBool = true;
        bool comboBoxBool = false;
        bool closeBool = false;
        List<string[]> strsLists = new List<string[]>();

        private int selectIndex;
        public int SelectIndex 
        {
            get { return selectIndex; } 
            set {  selectIndex = value; }
        }


        public LoginWindow()
        {
            DBAddressSKQGF();

            InitializeComponent();

            dataText = new DataText();
            IsDataText = dataText.SetDataText();
            SetCheckBoxBool();
            SetCheckBoxUser();

            this.NameTextBox.Focus();

            //构造函数中添加 每次切换界面时一直获取光标
            new Thread(() => {
                Thread.Sleep(1 * 1000);
                Dispatcher.Invoke(() =>
                {
                    var comboBox = NameTextBox;
                    var textBox = (TextBox)comboBox.Template.FindName("PART_EditableTextBox", comboBox);
                    if (textBox != null)
                    {
                        textBox.Focus();
                    }
                });
            }).Start();

            //这里需要检测是否有license，需要将机器指纹发给软件所有方取得授权码
            //若注释后虽然可以往下执行，但TsLib库会再次检测license
            LicenseManager = new LicenseManager();  //调用TsLib库
            InitCallback();

            string Message = string.Empty;
            var licenseRes = LicenseManager.isLicense(); //调用TsLib库
            if (licenseRes.ret != 0)
            {
                IsLicense(licenseRes.msg);
                return;
            }

            // 自动登入，可屏蔽
            if ((bool)CheckBox2.IsChecked) 
            {
                Login();
            }
#if DEBUG   //debug下可以使用超级用户，无需验证用户
            //this.NameTextBox.Text = "root";
            //this.PassPasswordBox.Password = "1";
            //Login();
#endif
        }

        /// <summary>
        /// 重新登录
        /// </summary>
        /// <param name="main"></param>
        public LoginWindow(MainWindow main,Menu topMenu)
        {
            InitializeComponent();

            dataText = new DataText();
            IsDataText = dataText.SetDataText();
            SetCheckBoxBool();
            SetCheckBoxUser();

            closeBool = true;
            IsReload = true;
            this.NameTextBox.Focus();

            MainWindowUIViewModel = main._mainUIViewModel;
            mainWindow = main;
            _topMenu = topMenu;
        }

        private void IsLicense(string Message)
        {
            new LicenseManageWindow(LicenseManager.CreateMachineFingerprint(), LicenseManager, Message, true).Show();  //调用TsLib库
            closeBool = true;
            this.Close();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            Login();
        }

        private void SetProgressBar(bool b)
        {
            //IsIndeterminate
            //IsIndicatorVisible
            MaterialDesignThemes.Wpf.ButtonProgressAssist.SetIsIndicatorVisible(this.LoginButton, b);
        }

        private void InitCallback()
        {
            if (LicenseManager.LicenseManagerCallback == null)  //调用TsLib库
            {
                LicenseManager.LicenseManagerCallback = ((ErrorMessage, ErrorCode, Capcity, ExpiredTime, Product, CompanyName) =>
                {
                     VersionModel = new VersionModel() { ErrorMessage = ErrorMessage, ErrorCode = ErrorCode, Capcity = Capcity, ExpiredTime = ExpiredTime, Product = Product, CompanyName = CompanyName };
                });
            }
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

            if (!Param.RoleList.Contains(UserRole)) //调用ParamLib库
            {
                return -2;
            }

            if (0 == res)
            {
                //当前操作员
                Param.UserName = UserID;  //调用ParamLib库
                Param.UserRole = UserRole;  //调用ParamLib库
                if (MainWindowUIViewModel != null)
                {
                    MainWindowUIViewModel.MainPageViewModel.UserRole = Param.UserRole;  //调用ParamLib库
                    MainWindowUIViewModel.MainPageViewModel.UserName = Param.UserName;  //调用ParamLib库
                    MainWindowUIViewModel.MainPageViewModel.UserInfo = $"{Param.UserName}({Param.UserRole})"; //调用ParamLib库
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
                Param.publicData.m_StrName = UserID;  //调用ParamLib库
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

                        if (Param.UserRole.Equals(Param.RoleList[0])) //调用ParamLib库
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

        private void EnableMenuItemByIndex(int index, bool isEnable)
        {
            if (_topMenu != null && index > -1)
            {
                var menu = _topMenu.ItemContainerGenerator.ContainerFromIndex(index) as MenuItem;
                if (menu != null )
                {
                    Dispatcher.Invoke(() =>
                    {
                        menu.IsEnabled = isEnable;
                    });
                }
            }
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

        private async Task<int> DoLogin(string UserID, string UserPwd)
        {
            Task<int> t = Task.Run(() => TSLogin(UserID, UserPwd));

            return await t;
        }

        private async void Login()
        {
            if (NameTextBox.Text == "")
            {
                MessageBox.Show("请输入用户名！！");
                return;
            }
            if (EyeIcon.Kind == PackIconKind.Eye)
            {
                PassPasswordBox.Password = PasswordBoxTextBox.Text;
            }
            if (PassPasswordBox.Password == "")
            {
                MessageBox.Show("请输入密码！！");
                return;
            }
            if (NameTextBox.Text.Trim().Length == 0 || PassPasswordBox.Password.Trim().Length == 0)
            {
                MessageBox.Show("用户名或者密码不可以为空！！");
                return;
            }


            string UserID = this.NameTextBox.Text.Trim();
            string UserPwd = this.PassPasswordBox.Password.Trim();

            //判断是否已经登录
            if (Param.UserName != null && UserID.ToLower().Equals(Param.UserName.ToLower())) //调用ParamLib库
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
                    Param.publicData.b_Login = true; //调用ParamLib库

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
                    string strName = NameTextBox.Text.Trim() + "," + PassPasswordBox.Password.ToString().Trim() + "," + CheckBox1.IsChecked?.ToString().Trim();
                    dataText?.WriteText(strName);
                    closeBool = true;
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
                Param.UserName = ""; //调用ParamLib库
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
                Param.UserName = ""; //调用ParamLib库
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
                Param.UserName = ""; //调用ParamLib库
                if (MainWindowUIViewModel != null)
                {
                    MainWindowUIViewModel.MainControl.SetMonitorEvent();
                    MainWindowUIViewModel = null;
                }
                MessageBox.Show("登录失败,请检查日志信息");
            }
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
                if (type != null )
                {
                    var method = PassPasswordBox.GetType().GetMethod("Select", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    if(method!= null)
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
                PasswordBoxTextBox.Text = PassPasswordBox.Password;
            }
        }


        #region 登入界面系统
        private void RegisterUi_Click(object sender, RoutedEventArgs e)
        {
            this.DataContext = new LoginWindow();
            SelectIndex = 1;
            this.DataContext = this;
        }
        private void ChangeUi_Click(object sender, RoutedEventArgs e)
        {
            this.DataContext = new LoginWindow();
            SelectIndex = 2;
            this.DataContext = this;
        }
        #endregion

        #region 返回登入系统
        private void ReturnUi_Click(object sender, RoutedEventArgs e)
        {
            this.DataContext = new LoginWindow();
            SelectIndex = 0;
            this.DataContext = this;
        }
        private void ReturnUi12_Click(object sender, RoutedEventArgs e)
        {
            this.DataContext = new LoginWindow();
            SelectIndex = 0;
            this.DataContext = this;
        }
        #endregion

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!closeBool)  //判断是否是界面按钮关闭，或者是Colse的关闭
            {
                Environment.Exit(0);
            }
        }

        #region 注册界面系统
        private void Execute() 
        {
            DBCommand dBCommand = new DBCommand();
            bool userSqlBool = false;
            if (true)
            {
                UserSql userSql = new UserSql();
                List<UserSql> userSqls = userSql.UserList();
                for (int i = 0; i < userSqls.Count; i++)
                {
                    if (userSqls[i].Name?.Trim() == NameTextBox1.Text)
                        userSqlBool = true;
                }

                if (ComboBox1.SelectedIndex == 0)
                {
                    if (Password3.Password.ToString().Trim() != "Threetone") 
                    {
                        MessageBox.Show("注册管理员时需要激活码，请输入激活码；其它权限注册无需激活码");
                        return;
                    }
                }
                if (NameTextBox1.Text == "")
                {
                    MessageBox.Show("用户名不可以为空");
                    return;
                }
                if (Password1.Password.ToString() == "" || Password2.Password.ToString() == "")
                {
                    MessageBox.Show("密码不可以为空");
                    return;
                }
                if (Password1.Password.Contains(" ") || Password2.Password.Contains(" ") || NameTextBox1.Text.Contains(" "))
                {
                    MessageBox.Show("用户名和密码不可以有空格");
                    return;
                }
                if (Password1.Password.Length > 10 || Password2.Password.Length > 10 || NameTextBox1.Text.Length > 10)
                {
                    MessageBox.Show("用户名或密码长度不能大于10");
                    return;
                }
                if (Password1.Password != Password2.Password)
                {
                    MessageBox.Show("两次输入密码不对等！清楚些输入密码！");
                    return;
                }
                if (userSqlBool)
                {
                    MessageBox.Show("用户名(不区分大小写)不可以重复");
                    return;
                }
                if (ComboBox1.SelectedIndex == -1) 
                {
                    MessageBox.Show("请选择操作权限！");
                    return;
                }

                string sql = $"merge into Table_User t using(select '{NameTextBox1.Text}' Name )tt on (tt.Name=t.Name) when matched then update set Name='{NameTextBox1.Text}',Role='{ComboBox1.Text}',PassWD='{Password1.Password.ToString()}' when not matched then insert(Name,Role,PassWD)values('{NameTextBox1.Text}','{ComboBox1.Text}','{Password1.Password.ToString()}');";
                List<string> args = new List<string>();
                args.Add(sql);
                bool sqlBool = dBCommand.ExecuteNonQuery(args);
                if (sqlBool)
                {
                    NameTextBox1.Text = "";
                    ComboBox1.SelectedIndex = -1;
                    Password1.Password = null;
                    Password2.Password = null;
                    MessageBox.Show("注册成功！");
                    this.DataContext = new LoginWindow();
                    SelectIndex = 0;
                    this.DataContext = this;
                }
            }
        }
        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            Execute();
        }
        #endregion

        #region 修改密码界面
        private void Amend() 
        {
            DBCommand dBCommand = new DBCommand();
            bool userSqlBool = false;
            if (true)
            {
                UserSql userSql = new UserSql();
                List<UserSql> userSqls = userSql.UserList();
                int i = 0;
                for (int iSql = 0 ; iSql < userSqls.Count; iSql++)
                {
                    if (userSqls[iSql].Name?.Trim() == NameTextBox11.Text) 
                    {
                        
                        userSqlBool = true;
                        i = iSql; break;
                    }                       
                }

                if (NameTextBox11.Text == "")
                {
                    MessageBox.Show("用户名不可以为空");
                    return;
                }
                if (Password11.Password.ToString() == "" || Password12.Password.ToString() == "")
                {
                    MessageBox.Show("旧密码或新密码不可以为空");
                    return;
                }
                if (Password11.Password.Contains(" ") || Password12.Password.Contains(" ") || NameTextBox11.Text.Contains(" "))
                {
                    MessageBox.Show("用户名和密码不可以有空格");
                    return;
                }
                if (Password11.Password.Length > 10 || Password2.Password.Length > 10 || NameTextBox11.Text.Length > 10)
                {
                    MessageBox.Show("用户名或密码长度不能大于10");
                    return;
                }
                if (Password11.Password.ToString() != userSqls[i].Password?.ToString().Trim() || ComboBox11.Text != userSqls[i].Role?.ToString().Trim())
                {
                    MessageBox.Show("旧密码或用户人不正确，请重新输入！");
                    return;
                }
                if (ComboBox11.SelectedIndex == -1)
                {
                    MessageBox.Show("请选择操作人员的权限！");
                    return;
                }
                if (!userSqlBool)
                {
                    MessageBox.Show("不存在用户");
                    return;
                }


                string sql = $"merge into Table_User t using(select '{NameTextBox11.Text}' Name )tt on (tt.Name=t.Name) when matched then update set Name='{NameTextBox11.Text}',Role='{ComboBox11.Text}',PassWD='{Password12.Password.ToString()}' when not matched then insert(Name,Role,PassWD)values('{NameTextBox11.Text}','{ComboBox11.Text}','{Password12.Password.ToString()}');";
                List<string> args = new List<string>();
                args.Add(sql);
                bool sqlBool = dBCommand.ExecuteNonQuery(args);
                if (sqlBool)
                {
                    NameTextBox1.Text = "";
                    ComboBox1.SelectedIndex = -1;
                    Password1.Password = null;
                    Password2.Password = null;
                    MessageBox.Show("修改密码成功！");
                    this.DataContext = new LoginWindow();
                    SelectIndex = 0;
                    this.DataContext = this;
                }
            }
        }
        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            Amend();
        }
        #endregion

        public bool isLightColor(string str)
        {
            System.Drawing.Color color = System.Drawing.ColorTranslator.FromHtml(str);
            double darkness = 1 - (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255;
            if (darkness < 0.5)
                return true;
            else
                return false;
        }
        public void SetCheckBoxUser() 
        { 
            List<string> strList = new List<string>();
            if (!IsDataText && dataText?.dataTexts.Count > 3)
            {
                for (int i = dataText.dataTexts.Count; i > 3; i--)
                {
                    strsLists.Add(dataText.dataTexts[i-1].Split(','));
                    NameTextBox.Items.Add(strsLists[dataText.dataTexts.Count - i][0]);
                }
                NameTextBox.Text = strsLists[0][0];
                if ((bool)CheckBox1.IsChecked && strsLists[0][0] == NameTextBox.Text.Trim() && strsLists[0][2] == "True")
                {
                    PassPasswordBox.Password = strsLists[0][1];
                }
            }
        }
        public void SetCheckBoxBool() 
        {
            if (IsDataText && !((bool)CheckBox1.IsChecked==false && (bool)CheckBox2.IsChecked == true))
            {
                dataText?.AltText("#FF302D2D", 0);
                dataText?.AltText(CheckBox1.IsChecked.ToString() + "," + "1", 0);
                dataText?.AltText(CheckBox2.IsChecked.ToString() + "," + "2", 0);
                IsDataText = dataText.SetDataText();
                ILSTheme.SetTheme(ThemeType.Dark);
                MainWindowUIViewModel?.LogViewModel?.Refresh();
                dataColour.DarkColour("#FF302D2D");
                ILSTheme.SetTheme(ThemeType.Dark);

            }
            if (!IsDataText && dataText?.dataTexts.Count > 3 && checkBoxBool == true && !((bool)CheckBox1.IsChecked == false && (bool)CheckBox2.IsChecked == true))
            {
                string strColour = dataText.dataTexts[0].Trim();
                string[] checkBox1 = dataText.dataTexts[1].Split(',');
                string[] checkBox2 = dataText.dataTexts[2].Split(',');

                if (isLightColor(strColour))
                {
                    ILSTheme.SetTheme(ThemeType.Light);
                    MainWindowUIViewModel?.LogViewModel?.Refresh();
                    dataColour.LightColour(strColour);
                    ILSTheme.SetTheme(ThemeType.Light);
                }
                else
                {
                    ILSTheme.SetTheme(ThemeType.Dark);
                    MainWindowUIViewModel?.LogViewModel?.Refresh();
                    dataColour.DarkColour(strColour);
                    ILSTheme.SetTheme(ThemeType.Dark);
                }
                MainWindowUIViewModel?.LogViewModel?.Refresh();

                CheckBox1.IsChecked = Convert.ToBoolean(checkBox1[0]);
                CheckBox2.IsChecked = Convert.ToBoolean(checkBox2[0]);
            }
            if (!IsDataText && dataText?.dataTexts.Count >= 3 && checkBoxBool == false && !((bool)CheckBox1.IsChecked == false && (bool)CheckBox2.IsChecked == true))
            {
                if (CheckBox2.IsChecked == true && CheckBox1.IsChecked == true)
                {
                    dataText.AltText("True" + "," + "1", 1);
                    dataText.AltText("True" + "," + "2", 2);
                    checkBoxBool = true;
                }
                if (CheckBox2.IsChecked == false && CheckBox1.IsChecked == false)
                {
                    dataText.AltText("False" + "," + "1", 1);
                    dataText.AltText("False" + "," + "2", 2);
                    if (PassPasswordBox.Password.ToString().Trim() != "")
                    {
                        string strName = NameTextBox.Text.Trim() + "," + PassPasswordBox.Password.ToString().Trim() + "," + CheckBox1.IsChecked?.ToString().Trim();
                        dataText?.WriteText(strName);
                    }
                    checkBoxBool = true;
                }
                if (CheckBox2.IsChecked == false && CheckBox1.IsChecked == true)
                {
                    dataText?.AltText("True" + "," + "1", 1);
                    dataText?.AltText(CheckBox2.IsChecked?.ToString().Trim() + "," + "2", 2);
                    checkBoxBool = true;
                }
                if (CheckBox2.IsChecked == true && CheckBox1.IsChecked == false)
                {
                    dataText?.AltText(CheckBox1.IsChecked?.ToString().Trim() + "," + "1", 1);
                    dataText?.AltText("False" + "," + "2", 2);
                    if (PassPasswordBox.Password.ToString().Trim() != "")
                    {
                        string strName = NameTextBox.Text.Trim() + "," + PassPasswordBox.Password.ToString().Trim() + "," + CheckBox1.IsChecked?.ToString().Trim();
                        dataText?.WriteText(strName);
                    }
                    checkBoxBool = true;
                }
            }
            if(!IsDataText && dataText?.dataTexts.Count < 3 && checkBoxBool == true && !((bool)CheckBox1.IsChecked == false && (bool)CheckBox2.IsChecked == true)) 
            {
                CheckBox1.IsChecked = false;
                CheckBox2.IsChecked = false;
            }
        }
        /// <summary>
        /// 记住密码
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void CheckBox1_Click(object sender, RoutedEventArgs e)
        {
            checkBoxBool = false;
            if (!(bool)CheckBox1.IsChecked)
                CheckBox2.IsChecked = false;
            SetCheckBoxBool();
        }
        /// <summary>
        /// 自动登入
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void CheckBox2_Click(object sender, RoutedEventArgs e)
        {
            checkBoxBool = false;
            if ((bool)CheckBox2.IsChecked)
                CheckBox1.IsChecked = true;
            SetCheckBoxBool();
        }

        private void NameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (comboBoxBool)
            {
                PassPasswordBox.Password = null;
            }
            comboBoxBool = true;
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void DBAddressSKQGF() 
        {
            string configPath = System.Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + "\\TightSystem\\InputOutputIO.ini";
            if (!File.Exists(configPath)) 
            {
                StringBuilder DBINI = new StringBuilder();

                DBINI.AppendLine("[Cylinder]");
                DBINI.AppendLine("IP = 192.168.2.1");
                DBINI.AppendLine("CylinderQuantity = 1");  //气缸数量
                DBINI.AppendLine("[Cylinder1]");
                DBINI.AppendLine("InputPlace = I0.0"); 
                DBINI.AppendLine("InputBorrow = I0.1");
                DBINI.AppendLine("Output = Q0.0");
                DBINI.AppendLine("[Cylinder2]");
                DBINI.AppendLine("InputPlace = I0.2");
                DBINI.AppendLine("InputBorrow = I0.3");
                DBINI.AppendLine("Output = Q0.1");
                DBINI.AppendLine("[Robot]");
                DBINI.AppendLine("SecureLocation = I0.4");
                DBINI.AppendLine("PositionLimitation = Q0.2");

                File.WriteAllText(configPath, DBINI.ToString());
            }
        }
    }
}
