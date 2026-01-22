using IndustrialLocationSystem.DataQuery;
using IndustrialLocationSystem.LogManager;
using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;
using IndustrialLocationSystem.UI;
using Microsoft.Extensions.DependencyInjection;
using ParamLib;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using TsLib;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : Window
    {
        private LogWindow logWindow;
        private LoadProjectWindow loadProjectWindow;

        public MainWindowUIViewModel _mainUIViewModel;
        public static MainWindow Instance { get; private set; }

        public MainWindow(MainWindowUIViewModel model)
        {
            InitializeComponent();

            Instance = this;

            this.Title = Param.ThisProduct + " " + Param.Version; //调用ParamLib库
            _mainUIViewModel = model;

            MinimizeBtn.IsChecked = _mainUIViewModel.IsMinimizeButtonVisible;

            if (_mainUIViewModel.MainControl.isLicenseChecked())
            {
                InitSubView();

                this.DataContext = _mainUIViewModel;
            }

            bool ret = _mainUIViewModel.MainControl.CheckLogFile(Param.LogMaxSize);
            if (!ret)
            {
                LogHelper.Event_LogShow("清理log文件出错！");
            }

            if (AdminWindow.IsAdminLoginFirstTime)
            {
                // 只提示一次
                AdminWindow.IsAdminLoginFirstTime = false;

                var result = MessageBox.Show("是否进入引导模式？", "提示", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == System.Windows.MessageBoxResult.Yes)
                {
                    _mainUIViewModel.BeginGuideCommand.Execute(null);
                }
            }
        }

        private void InitSubView()
        {
            ContentPresenter contentControl = new();
            ContentBoder.Child = contentControl;
            _mainUIViewModel._tabManager = new(contentControl);
            _mainUIViewModel._tabManager.AddSubView(ILSTheme.GetString("menu_zjm") ?? "主界面", new MainPage(TopMenu, SecondMenu, _mainUIViewModel));
            _mainUIViewModel._tabManager.AddSubView(ILSTheme.GetString("menu_s_jiao") ?? "示教", new TeachPage(TopMenu, SecondMenu, _mainUIViewModel));
            _mainUIViewModel._tabManager.AddSubView(ILSTheme.GetString("menu_param") ?? "参数设置", new ParamNew1UserControl(TopMenu, _mainUIViewModel));
            _mainUIViewModel._tabManager.AddSubView(ILSTheme.GetString("menu_roleManage") ?? "权限管理", new RoleUserControl(TopMenu, _mainUIViewModel));
            _mainUIViewModel._tabManager.InitSelected(ILSTheme.GetString("menu_zjm") ?? "主界面");
            _mainUIViewModel._tabManager.AddSubView(ILSTheme.GetString("menu_GunTest") ?? "电枪测试", new GunSetNewUserControl(TopMenu, _mainUIViewModel));
            _mainUIViewModel._tabManager.AddSubView(ILSTheme.GetString("menu_CameraCali") ?? "标定", new CameraCalibrationControl(TopMenu, _mainUIViewModel));
            _mainUIViewModel._tabManager.AddSubView(ILSTheme.GetString("menu_multiCameraCali") ?? "多相机标定", new MultiCamCalibUserControl());
            _mainUIViewModel._tabManager.AddSubView(ILSTheme.GetString("menu_projectManage") ?? "工程管理", new ProjectUserControl(TopMenu, _mainUIViewModel));
            _mainUIViewModel._tabManager.AddSubView(ILSTheme.GetString("menu_debug") ?? "调试", new DebugPage(TopMenu, _mainUIViewModel));
            _mainUIViewModel._tabManager.AddSubView(ILSTheme.GetString("menu_commManage") ?? "通讯管理", new CommManageControl(TopMenu, _mainUIViewModel));
            _mainUIViewModel._tabManager.AddSubView(ILSTheme.GetString("menu_SetParam") ?? "调参工具", new SetParamControl(TopMenu, _mainUIViewModel));
            _mainUIViewModel._tabManager.AddSubView("基本参数", new GuideBasicSettings());
            //_mainUIViewModel._tabManager.AddSubView(ILSTheme.GetString("menu_taskManage") ?? "任务管理", new TaskManageControl(TopMenu, _mainUIViewModel));

            TimeRefresh();
        }

        private void ChangeThemeMenu_Click(object sender, RoutedEventArgs e)
        {
            var themeType = ILSTheme.GetTheme();
            if (themeType == ThemeType.Light)
            {
                ILSTheme.SetTheme(ThemeType.Dark);
                menu_dark_light.Header = "浅色模式";
            }
            else
            {
                ILSTheme.SetTheme(ThemeType.Light);
                menu_dark_light.Header = "深色模式";
            }

            _mainUIViewModel.LogViewModel?.Refresh();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            this?.DragMove();
            e.Handled = true;
        }

        private void ChangeLanguageMenu_Click(object sender, RoutedEventArgs e)
        {
            var language = ILSTheme.GetLanguage();
            if (language == Theme.Language.ch)
            {
                ILSTheme.SetLanguage(Theme.Language.en);
            }
            else
            {
                ILSTheme.SetLanguage(Theme.Language.ch);
            }
        }

        private void MenuItem_Click(object sender, RoutedEventArgs e)
        {
            _mainUIViewModel.MenuClick(sender, e);
        }

        DataQueryWindow window;
        private void MenuItem_Click_Query(object sender, RoutedEventArgs e)
        {
            //DataQueryWindow window = App.Current.ServiceProvider.GetRequiredService<DataQueryWindow>();
            if (window == null)
            {
                window = new DataQueryWindow();
                window.Closed += (s, e) =>
                {
                    window = null;
                };
            }

            window.Show();
            window.Focus();
        }

        private void MenuItem_Click_Log(object sender, RoutedEventArgs e)
        {
            LogManagerWindow window = App.Current.ServiceProvider.GetRequiredService<LogManagerWindow>();

            LogManagerViewModel viewmodel = window.DataContext as LogManagerViewModel;
            viewmodel?.RefreshCommand?.Execute(null);

            window.Show();
            window.Focus();

            return;

            if (logWindow == null || !logWindow.IsLoaded)
            {
                logWindow = new LogWindow(_mainUIViewModel);
            }

            logWindow.Left = this.Left + this.Width / 2 - logWindow.Width / 2;
            logWindow.Top = this.Top + this.Height / 2 - logWindow.Height / 2;

            if (logWindow.WindowState == WindowState.Minimized)
            {
                logWindow.WindowState = WindowState.Normal;
            }
            logWindow.Show();
            logWindow.Focus();
        }

        private async void MenuItem_Click_Exit(object sender, RoutedEventArgs e)
        {
            bool res = await _mainUIViewModel.MainControl.Deinit();
            if (!res)//停止
            {
                LogHelper.Event_LogShow("停止出错！", LogLevel.Error);  //调用TsLib库
            }
            Environment.Exit(Environment.ExitCode);
            Application.Current.Shutdown();
        }

        public void MenuItem_Click_LoadProject()
        {
            //标定中
            if (isCalib())
            {
                return;
            }

            loadProjectWindow = new LoadProjectWindow(_mainUIViewModel);
            loadProjectWindow.Owner = this;
            loadProjectWindow.ShowDialog();
        }

        private void MenuItem_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is MenuItem menuItem)
            {
                if (String.Equals(menuItem.Tag, "ShowMore"))
                {
                    _mainUIViewModel.IsTaskManageMenuVissbility = Param.ProcessSwitch && (Param.i_Mode >= 2);
                    menuItem.IsSubmenuOpen = true;
                }
                else
                    _mainUIViewModel._tabManager?.OnMenuItemClick(sender, e);
            }
        }

        /// <summary>
        /// 是否标定中
        /// </summary>
        /// <returns></returns>
        private bool isCalib()
        {
            //标定中
            if (_mainUIViewModel.MainControl.b_Calib)
            {
                LogHelper.Event_LogShow("标定中，不可跳转到其他页面！", true, LogLevel.Warn);  //调用TsLib库
                return true;
            }
            return false;
        }

        private void MenuItem_Click_Login(object sender, RoutedEventArgs e)
        {
            if (isCalib())
            {
                return;
            }

            if (!_mainUIViewModel._tabManager.IsInMainPage)
            {
                MessageBox.Show("请切换到主界面再进行用户切换");
                return;
            }
            LoginWindow loginWindow = new LoginWindow(this, TopMenu);

            loginWindow.ShowDialog();
        }

        private void MenuItem_Click_1(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
            {
                ResizeBtn.Kind = MaterialDesignThemes.Wpf.PackIconKind.WindowMaximize;
                this.WindowState = WindowState.Normal;
                if (this.ActualWidth > 1280)
                {
                    this.Width = 1280;
                    this.Height = 720;
                }
            }
            else
            {
                ResizeBtn.Kind = MaterialDesignThemes.Wpf.PackIconKind.WindowRestore;
                this.WindowState = WindowState.Maximized;
            }
        }

        private void MenuItem_Click_2(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void MenuItem_Click_About(object sender, RoutedEventArgs e)
        {
            VersionWindow window = new VersionWindow(Param.Version, _mainUIViewModel); //调用ParamLib库
            window.Owner = this;
            window.ShowDialog();
        }


        private void SBPLC_Click_LoadProject(object sender, RoutedEventArgs e)
        {
            //_mainUIViewModel.MainControl.instanceMesNJSBD.PLCPBXH();
            //Thread.Sleep(100);
            //if (PlcYQHQ.PLCPBXHSC)
            //{
            //    inx = 1;
            //    PlcYQHQ.PLCPBXHSC = false;
            //    this.plcPBXH.Header = "开启视觉";
            //    _mainUIViewModel.MainControl.instanceMesNJSBD.PLCPBXH2();
            //    LogHelper.Event_LogShow("当前状态：启用视觉系统", IsShowInUi: true);
            //}
            //else
            //{
            //    inx = -1;
            //    PlcYQHQ.PLCPBXHSC = true;
            //    this.plcPBXH.Header = "关闭视觉";
            //    _mainUIViewModel.MainControl.instanceMesNJSBD.PLCPBXH2();
            //    LogHelper.Event_LogShow("当前状态：关闭视觉系统", IsShowInUi: true);
            //}
        }


        private void TimeRefresh()
        {
            DispatcherTimer 时间 = new DispatcherTimer();
            时间.Interval = TimeSpan.FromSeconds(100);     // 每隔1秒返回一次时间
            时间.Tick += TimeUpdate;
            时间.Start();    // Start：启用线程
        }
        int inx = 0;
        Dispatcher dispatcher = Application.Current.Dispatcher;
        private void TimeUpdate(object sender, EventArgs e)
        {
            //dispatcher.Invoke(() =>
            //{
            //    if (Param.i_Mode == 6)
            //    {
            //        if (_mainUIViewModel.MainControl.instanceMesNJSBD.b_s7_connected)
            //        {
            //            _mainUIViewModel.MainControl.instanceMesNJSBD.PLCPBXH();
            //            Thread.Sleep(200);
            //            if (PlcYQHQ.PLCPBXHSC && inx != 1)
            //            {
            //                inx = 1;
            //                this.plcPBXH.Header = "关闭视觉";
            //                LogHelper.Event_LogShow("当前状态：关闭视觉系统", IsShowInUi: true);
            //            }
            //            else if (!PlcYQHQ.PLCPBXHSC && inx != -1)
            //            {
            //                inx = -1;
            //                this.plcPBXH.Header = "开启视觉";
            //                LogHelper.Event_LogShow("当前状态：启用视觉系统", IsShowInUi: true);
            //            }
            //        }
            //        else
            //        {
            //            LogHelper.Event_LogShow("当前状态：PLC未开启", IsShowInUi: true);
            //        }
            //    }
            //});
        }
    }
}
