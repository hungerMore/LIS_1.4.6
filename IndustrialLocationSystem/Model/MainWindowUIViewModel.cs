using System;
using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;
using IndustrialLocationSystem.Theme;
using IndustrialLocationSystem.UI;
using IndustrialLocationSystem.UI.Base;
using ParamLib;
using TsLib;

namespace IndustrialLocationSystem.Model
{
    public partial class MainWindowUIViewModel : ObservableObject
    {
        public TabManager? _tabManager { get; set; }
        public MainPageViewModel? MainPageViewModel { get; set; }
        public TechPageViewModel? TechPageViewModel { get; set; }
        public CalibrationViewModel? CalibrationViewModel { get; set; }
        public DebugViewModel? DebugViewModel { get; set; }
        public GunTestViewModel? GunTestViewModel { get; set; }
        public ProjectViewModel? ProjectViewModel { get; set; }
        public UserRoleViewModel? UserRoleViewModel { get; set; }
        public CommViewModel? CommViewModel { get; set; }
        public LogViewModel? LogViewModel { get; set; }

        public MainControl MainControl { get; private set; } = MainControl.Instance;

        public static MainWindowUIViewModel Instance { get; private set; }

        public VersionModel VersionModel;

        public MainWindowUIViewModel()
        {
            Param.OnShowMessageBoxCallBack ??= ((msg) =>
            {
                if (!string.IsNullOrEmpty(msg))
                {
                    MessageBox.Show(msg);
                }
            });
            Param.OnCamNumChanged ??= num => IsMultiCamCalibVisible = num > 1;
            Instance ??= this;
        }

        public void Init()
        {
            //刷新配置信息
            if (!Param.ReNew()) //调用ParamLib库
            {
                MessageBox.Show("INI 文件读取失败，请检查日志。程序即将退出。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                Environment.Exit(1);
            }

            LogViewModel = new();
            MainPageViewModel = new();
            MainPageViewModel.Init();
            TechPageViewModel = new();
            GunTestViewModel = new();

            MainControl.Init(); //调用TsLib库

            CalibrationViewModel = new();
            DebugViewModel = new();
            ProjectViewModel = new();
            UserRoleViewModel = new();
            VersionModel = new();
            CommViewModel = new();
            //TaskViewModel = new();
        }

        public void SetAllRole(bool enable)
        {
            IsMainMenuEnable = enable; //主页面
            IsGuideButtonEnabled = enable; //引导模式
            IsLoadFileMenuEnable = enable; //加载工程
            IsRoleManageMenuEnable = enable; //权限管理
            IsProjectManageMenuEnable = enable; //工程管理
            IsTechMenuEnable = enable; //示教
            IsGunTestMenuEnable = enable; //电枪测试
            IsCameraCaliMenuEnable = enable; //标定
            IsParamSetMenuEnable = enable; //参数设置
            IsSetParamMenuEnable = enable; //调参工具
            IsLoginMenuEnable = enable; //登录
            IsDebugMenuEnable = enable; //调试界面
            IsCommManageMenuEnable = enable;
            //IsExitMenuEnable = enable;

            _tabManager?.DisableCurrentTabMenu();
        }

        public void SetRole(string role)
        {
            IsMainMenuEnable = true; //主页面
            IsLoginMenuEnable = true; //登录
            IsMinimizeButtonVisible = Param.ShowMinimizeBtn;

            Param.publicData.m_StrRole = role; //调用ParamLib库

            if (role.Equals("操作员"))
            {
                IsGuideButtonEnabled = false; //引导模式
                IsLoadFileMenuEnable = false; //加载工程
                IsRoleManageMenuEnable = false; //权限管理
                IsProjectManageMenuEnable = false; //工程管理
                IsCommManageMenuEnable = false; //通讯管理
                IsTaskManageMenuEnable = false; //任务管理
                IsTechMenuEnable = false; //示教
                IsGunTestMenuEnable = false; //电枪测试
                IsCameraCaliMenuEnable = false; //标定
                IsParamSetMenuEnable = false; //参数设置
                IsSetParamMenuEnable = false; //调参工具
                IsExitMenuEnable = false; //退出选项
                IsDebugMenuEnable = false; //调试界面
                if (MainPageViewModel != null && MainPageViewModel.MenuListViewModel != null)
                {
                    MainPageViewModel.SetButtonEnable(ILSTheme.GetString("menu_gbdwms"), false);
                    MainControl?.EnableMunuItemByNameCallBack?.Invoke(ILSTheme.GetString("menu_tgdqd"), false);
                    MainControl?.EnableMunuItemByNameCallBack?.Invoke(ILSTheme.GetString("menu_gbdwms"), false);
                }
            }
            else if (role.Equals("维护员"))
            {
                IsGuideButtonEnabled = false; //引导模式
                IsLoadFileMenuEnable = true; //加载工程
                IsRoleManageMenuEnable = false; //权限管理
                IsProjectManageMenuEnable = true; //工程管理
                IsCommManageMenuEnable = false; //通讯管理
                IsTaskManageMenuEnable = false; //任务管理
                IsTechMenuEnable = !MainControl.preoffline; //示教
                IsGunTestMenuEnable = false; //电枪测试
                IsCameraCaliMenuEnable = false; //标定
                IsParamSetMenuEnable = true; //参数设置
                IsSetParamMenuEnable = true; //调参工具
                IsExitMenuEnable = true; //退出选项
                IsDebugMenuEnable = false; //调试界面
                if (MainPageViewModel != null && MainPageViewModel.MenuListViewModel != null)
                {
                    MainPageViewModel.SetButtonEnable(ILSTheme.GetString("menu_gbdwms"), true);
                    MainControl?.EnableMunuItemByNameCallBack?.Invoke(ILSTheme.GetString("menu_tgdqd"), false);
                    MainControl?.EnableMunuItemByNameCallBack?.Invoke(ILSTheme.GetString("menu_gbdwms"), false);
                }
            }
            else if (role.Equals("管理员"))
            {
                IsGuideButtonEnabled = true; //引导模式
                IsLoadFileMenuEnable = true; //加载工程
                IsRoleManageMenuEnable = true; //权限管理
                IsProjectManageMenuEnable = true; //工程管理
                IsCommManageMenuEnable = true; //通讯管理
                IsTaskManageMenuEnable = true; //任务管理
                IsTechMenuEnable = !MainControl.preoffline; //示教
                bool value = (Param.triggerMode == TriggerMode.通讯控枪跳点.ToString()) || (Param.triggerMode == TriggerMode.通讯控枪不跳点.ToString());
                IsGunTestMenuEnable = !Param.NoGunMode&&(!value); //电枪测试
                IsCameraCaliMenuEnable = !MainControl.preoffline; //标定
                IsParamSetMenuEnable = true; //参数设置
                IsSetParamMenuEnable = true; //调参工具
                IsExitMenuEnable = true; //退出选项
                IsDebugMenuEnable = true; //调试界面
                if (MainPageViewModel != null && MainPageViewModel.MenuListViewModel != null)
                {
                    MainPageViewModel.SetButtonEnable(ILSTheme.GetString("menu_gbdwms"), true);
                    MainPageViewModel.SetButtonEnable(ILSTheme.GetString("menu_debug"), true);
                    MainControl?.EnableMunuItemByNameCallBack?.Invoke(ILSTheme.GetString("menu_tgdqd"), true);
                    MainControl?.EnableMunuItemByNameCallBack?.Invoke(ILSTheme.GetString("menu_server_status"), true);
                    MainControl?.EnableMunuItemByNameCallBack?.Invoke(ILSTheme.GetString("menu_gbdwms"), true);
                }
            }
            else
            {
                IsGuideButtonEnabled = false; //引导模式
                IsLoadFileMenuEnable = false; //加载工程
                IsRoleManageMenuEnable = false; //权限管理
                IsProjectManageMenuEnable = false; //工程管理
                IsCommManageMenuEnable = false; //通讯管理
                IsTaskManageMenuEnable = false; //任务管理
                IsTechMenuEnable = false; //示教
                IsGunTestMenuEnable = false; //电枪测试
                IsCameraCaliMenuEnable = false; //标定
                IsParamSetMenuEnable = false; //参数设置
                IsSetParamMenuEnable = false; //调参工具

                if (MainPageViewModel != null && MainPageViewModel.MenuListViewModel != null)
                {
                    MainPageViewModel.SetButtonEnable(ILSTheme.GetString("menu_gbdwms"), false);
                    MainPageViewModel.SetButtonEnable(ILSTheme.GetString("menu_debug"), false);
                    MainControl?.EnableMunuItemByNameCallBack?.Invoke(ILSTheme.GetString("menu_tgdqd"), false);
                    MainControl?.EnableMunuItemByNameCallBack?.Invoke(ILSTheme.GetString("menu_server_status"), false);
                    MainControl?.EnableMunuItemByNameCallBack?.Invoke(ILSTheme.GetString("menu_gbdwms"), false);
                }
            }

            _tabManager?.DisableCurrentTabMenu();

            // 当 IsTechMenuEnable 发生变化时，将潜在的相机状态变化发送给需要该信息的界面
            WeakReferenceMessenger.Default.Send(new ValueChangedMessage<bool>(IsTechMenuEnable), "camera-status");
        }

        private bool isCalib()
        {
            //标定中
            if (this.MainControl.b_Calib)
            {
                LogHelper.Event_LogShow("标定中，不可跳转到其他页面！", true, LogLevel.Warn); //调用TsLib库
                return true;
            }

            return false;
        }

        public void MenuClick(object sender, RoutedEventArgs e)
        {
            //标定中
            if (isCalib())
            {
                return;
            }

            this._tabManager?.OnMenuItemClick(sender, e);
        }

        #region 菜单项是否可用或可见

        /// <summary>
        /// 登录
        /// </summary>
        [ObservableProperty]
        private bool isLoginMenuEnable;

        /// <summary>
        /// 主界面
        /// </summary>
        [ObservableProperty]
        private bool isMainMenuEnable;

        /// <summary>
        /// 示教
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsGuideLocationButtonEnabled), nameof(IsGuideDeviationButtonEnabled), nameof(IsGuideCalibButtonEnabled))]
        private bool isTechMenuEnable = true;

        /// <summary>
        /// 参数设置
        /// </summary>
        [ObservableProperty]
        private bool isParamSetMenuEnable = true;

        /// <summary>
        /// 调参工具
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsGuideLocationButtonEnabled), nameof(IsGuideDeviationButtonEnabled))]
        private bool isSetParamMenuEnable = true;

        /// <summary>
        /// 加载工程
        /// </summary>
        [ObservableProperty]
        private bool isLoadFileMenuEnable = true;

        /// <summary>
        /// 电枪测试
        /// </summary>
        [ObservableProperty]
        private bool isGunTestMenuEnable = true;

        /// <summary>
        /// 标定
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsGuideCalibButtonEnabled))]
        private bool isCameraCaliMenuEnable = true;

        /// <summary>
        /// 工程管理
        /// </summary>
        [ObservableProperty]
        private bool isProjectManageMenuEnable = true;

        /// <summary>
        /// 权限管理
        /// </summary>
        [ObservableProperty]
        private bool isRoleManageMenuEnable = true;

        /// <summary>
        /// 退出
        /// </summary>
        [ObservableProperty]
        private bool isExitMenuEnable = true;

        /// <summary>
        /// 调试
        /// </summary>
        [ObservableProperty]
        private bool isDebugMenuEnable = true;

        [ObservableProperty]
        private bool isDebugMenuVibility;

        /// <summary>
        /// 通讯管理
        /// </summary>
        [ObservableProperty]
        private bool isCommManageMenuEnable = true;

        /// <summary>
        /// 任务管理（弃用）
        /// </summary>
        [ObservableProperty]
        private bool isTaskManageMenuEnable = true;

        [ObservableProperty]
        private bool isTaskManageMenuVissbility = true;

        [ObservableProperty]
        private bool isMinimizeButtonVisible = true;

        [ObservableProperty]
        private bool isMultiCamCalibVisible = false;

        #endregion

        #region 引导模式

        /// <summary>
        /// 主界面中引导模式的红色圆形按钮是否可见
        /// </summary>
        [ObservableProperty]
        private bool isGuideButtonVisible = false;

        /// <summary>
        /// 导航菜单中的引导模式按钮是否可用
        /// </summary>
        [ObservableProperty]
        private bool isGuideButtonEnabled = true;

        /// <summary>
        /// 是否处于引导模式
        /// </summary>
        [ObservableProperty]
        private bool isGuideModeOn = false;

        /// <summary>
        /// 基本参数按钮是否可用
        /// </summary>
        [ObservableProperty]
        private bool isBasicSettingsButtonEnabled = false;

        /// <summary>
        /// 电枪测试按钮是否可见
        /// </summary>
        [ObservableProperty]
        private bool isGunSetButtonVisible = false;

        /// <summary>
        /// 定位参数按钮是否可用
        /// </summary>
        public bool IsGuideLocationButtonEnabled
        {
            get
            {
                // 当调参工具按钮不可用时，引导界面中的定位参数及偏差参数按钮也不可用
                if (!IsSetParamMenuEnable)
                {
                    // 此时还需要不处于调参工具的定位模式
                    if (IsInDeviationPage.HasValue && !IsInDeviationPage.Value)
                        return false;
                }
                // 当目前不处于示教界面，且示教按钮不可用时（通常意味着相机连接失败），引导界面中的定位参数及偏差参数按钮也不可用
                if (_tabManager != null && _tabManager.PreviousTab is not TeachPage && !IsTechMenuEnable)
                    return false;
                return true;
            }
        }

        /// <summary>
        /// 偏差参数按钮是否可用
        /// </summary>
        public bool IsGuideDeviationButtonEnabled
        {
            get
            {
                // 当调参工具按钮不可用时，引导界面中的定位参数及偏差参数按钮也不可用
                if (!IsSetParamMenuEnable)
                {
                    // 此时还需要不处于调参工具的偏差模式
                    if (IsInDeviationPage.HasValue && IsInDeviationPage.Value)
                        return false;
                }
                // 当目前不处于示教界面，且示教按钮不可用时（通常意味着相机连接失败），引导界面中的定位参数及偏差参数按钮也不可用
                if (_tabManager != null && _tabManager.PreviousTab is not TeachPage && !IsTechMenuEnable)
                    return false;
                return true;
            }
        }

        /// <summary>
        /// 引导界面中的标定按钮是否可用
        /// </summary>
        public bool IsGuideCalibButtonEnabled
        {
            get
            {
                if (!IsCameraCaliMenuEnable)
                    return false;
                // 当目前不处于示教界面，且示教按钮不可用时（通常意味着相机连接失败），引导界面中的标定按钮也不可用
                if (_tabManager != null && _tabManager.PreviousTab is not TeachPage && !IsTechMenuEnable)
                    return false;
                return true;
            }
        }

        /// <summary>
        /// 导航到一般界面
        /// </summary>
        [RelayCommand]
        private void NavigateTo(string pageName)
        {
            if (isCalib())
                return;

            IsInDeviationPage = null;

            _tabManager!.OnMenuItemClick(new MenuItem { Header = pageName }, null!);
        }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsGuideLocationButtonEnabled), nameof(IsGuideDeviationButtonEnabled))]
        private bool? _isInDeviationPage = null;

        /// <summary>
        /// 导航到调参界面（需要为该界面添加额外的回调）
        /// </summary>
        [RelayCommand]
        private void NavigateToSetParam(string? llpc)
        {
            if (!bool.TryParse(llpc, out var flag))
                return;

            IsInDeviationPage = flag;

            if (((ContentPresenter)MainWindow.Instance.ContentBoder.Child).Content is SetParamControl control)
            {
                if (flag)
                    control.ChangeDevationPage();
                else
                    control.ChangeLocatePage();
                return;
            }

            _tabManager!.OnMenuItemClickWithCallback(new MenuItem { Header = ILSTheme.GetString("menu_SetParam") }, wnd =>
            {
                if (wnd is not SetParamControl control)
                    return;

                control.Loaded += SetParamControlLoadedHandler;

                void SetParamControlLoadedHandler(object sender, RoutedEventArgs e)
                {
                    if (flag)
                        control.ChangeDevationPage();
                    else
                        control.ChangeLocatePage();
                    control.Loaded -= SetParamControlLoadedHandler;
                }
            });
        }

        [RelayCommand]
        private void BeginGuide()
        {
            IsGuideButtonVisible = true;
            //IsGuideModeOn = true; // 改为在引导模式的基本参数界面加载后进行设置
            NavigateTo("基本参数");
            MainWindow.Instance.mainMenuButton.Visibility = Visibility.Collapsed;
        }

        [RelayCommand]
        private void StopGuideMode()
        {
            if (this.MainControl.b_SetRoi)
            {
                this.MainControl.b_SetRoi = false;
                this.MainControl?.SetRoiFlag(false);

                this.MainControl.ChangeCameraMode(true, false);
            }

            IsGuideButtonVisible = false;
            IsGuideModeOn = false;
            NavigateTo("主界面");
            MainWindow.Instance.mainMenuButton.Visibility = Visibility.Visible;
        }

        #endregion
    }
}
