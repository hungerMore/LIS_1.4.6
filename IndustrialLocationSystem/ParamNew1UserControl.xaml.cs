using CommunityToolkit.Mvvm.ComponentModel;
using IndustrialLocationSystem.DataTemplates.ViewModels;
using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;
using IndustrialLocationSystem.UI.Base;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using TsLib;
using TsLib.DataTemplates.ViewModels;

namespace IndustrialLocationSystem
{
    public partial class ParamNew1UserControl : BaseSubView
    {
        Menu _topMenu;
        List<string> _menuList;

        bool isInit = false;
        MainWindowUIViewModel _viewModel;
        List<string> List_Cam = new List<string>();//刷新相机列表

        bool isReadyToSaveData = true;
        paramTighteningImageDeleteWindowViewModel _tighteningImageDeleteWindowViewModel;

        public ParamNew1UserControl(Menu topMenu, MainWindowUIViewModel model)
        {
            InitializeComponent();

            _viewModel = model;
            _topMenu = topMenu;
            Init();
        }

        private void ParamNew1UserControl_Unloaded(object sender, RoutedEventArgs e)
        {
            Param.ReNew();
            _tighteningImageDeleteWindowViewModel = null;
        }

        private void ReadyToSaveParam(bool isReady)
        {
            isReadyToSaveData = isReady;
        }

        private void ParamNewUserControl_Loaded(object sender, RoutedEventArgs e)
        {
            GetAllCameraSN();
            _topMenu?.Items?.Clear();
            foreach (var name in _menuList)
            {
                MenuItem item = new();
                item.Header = name;
                item.Click += Item_Click;
                _topMenu?.Items.Add(item);
            }
            menu_ListBox.ItemsSource = ConvertToMenuViewModel(Param.MainPageMenuList);
            gunStateShow_ListBox.ItemsSource = ConvertToGunStateShowModel(Param.GunStateShowList);
            param_sys_logLevel_combobox.ItemsSource = Param.LogLevelList;

            Param.ReNew();
            Load(0);
            param_camera_colorExptime_TextBox.IsEnabled = !Param.CamList[0].Color_Auto_Exp;
            param_camera_colorAnaloggain_TextBox.IsEnabled = !Param.CamList[0].Color_Auto_Exp;
            param_sys_debug_checker.IsChecked = Param.DebugItem;
            param_showMinimizeBtn_checker.IsChecked = Param.ShowMinimizeBtn;
            param_debugOption_noGun_checker.IsChecked = Param.NoGunMode;
            param_debugOption_noControlGun_checker.IsChecked = Param.NoControlGun;
            param_debugOption_outputGunLog_checker.IsChecked = Param.OutputGunLog;
            param_debugOption_techDoubleCheck_checker.IsChecked = Param.TechDoubleCheck;
            param_debugOption_AutoTeachByGun_checker.IsChecked = Param.AutoTeachMode;
            param_debugOption_AutoSaveMark_checker.IsChecked = Param.AutoSaveMark;
            param_debugOption_outputGunControlLog_checker.IsChecked = Param.OutputGunControlLog;
            param_debugOption_AutoTeachByGun_checker.IsEnabled = !Param.NoGunMode;
            param_camera_reNewList_ListBox.SelectedItem = null;
            if (Param.LockMode == "0")
            {
                param_sys_lockMode2_threshold_Label.IsEnabled = false;
                param_sys_lockMode2_threshold_TextBox.IsEnabled = false;
            }

            SetAdvancedConfigItemsStatus();
            SetGunRelItemsStatus();

            _viewModel.MainControl.InitParam();
        }

        private void UpdateGunInfo()
        {
            //Task.Run(() =>
            //{
            for (int i = 0; i < Param.GunCommList.Count; i++)
            {
                Param.GunCommList[i].Open(Param.OutputGunLog);
                Param.publicData.list_GunResult[i].b_Rev = true;
                if (!Param.GunCommList[i].GetStatus())
                {
                    LogHelper.Event_LogShow("电枪连接出错", LogLevel.Error);
                }
                else
                {
                    while (!Param.GunCommList[i].GetPsetStatus())
                    {
                        Thread.Sleep(10);
                    }
                }

                Param.GunCommList[i].Close();
                Param.publicData.list_GunResult[i].b_Rev = false;
            }

            //Dispatcher.Invoke(new Action(() =>
            //{
            //    param_gun_psetnu_ComboBox.ItemsSource = Param.GetPsetListByID(param_gun_gunno_ComboBox.SelectedIndex);
            //}));
            //});
        }

        private void SetGunRelItemsStatus()
        {
            bool value = (Param.triggerMode == TriggerMode.通讯控枪跳点.ToString()) || (Param.triggerMode == TriggerMode.通讯控枪不跳点.ToString());

            param_debugOption_noGun_checker.IsEnabled = !value;
            param_debugOption_noControlGun_checker.IsEnabled = !value;
            param_debugOption_outputGunLog_checker.IsEnabled = !value;
            param_debugOption_outputGunControlLog_checker.IsEnabled = !value;

            param_debugOption_noGun_label.IsEnabled = !value;
            param_debugOption_noControlGun_label.IsEnabled = !value;
            param_debugOption_outputGunLog_label.IsEnabled = !value;
            param_debugOption_outputGunControlLog_label.IsEnabled = !value;

            param_gun_type_combobox.IsEnabled = !value;
            param_gun_commumethod_combobox.IsEnabled = !value;
            param_gun_type_label.IsEnabled = !value;
            param_gun_commumethod_label.IsEnabled = !value;

            if (param_gun_commumethod_combobox.SelectedIndex == 0)
            {
                param_gun_ip_textbox.IsEnabled = !value;
                param_gun_port_textbox.IsEnabled = !value;
                param_gun_trigger_checker.IsEnabled = !value;

                param_gun_ip_label.IsEnabled = !value;
                param_gun_port_label.IsEnabled = !value;
                param_gun_trigger_label.IsEnabled = !value;
            }
            else
            {
                param_gun_serial_combobox.IsEnabled = !value;
                param_gun_baudrate_combobox.IsEnabled = !value;

                param_gun_serial_label.IsEnabled = !value;
                param_gun_baudrate_label.IsEnabled = !value;
            }

            menu_gun_doset_groupbox.IsEnabled = !value;
            menu_gun_ioset_groupbox.IsEnabled = !value;

            param_debugOption_AutoTeachByGun_label.IsEnabled = !value;
            param_debugOption_AutoTeachByGun_checker.IsEnabled = !value;
            _viewModel.IsGunTestMenuEnable = !value;
        }

        private void SetAdvancedConfigItemsStatus()
        {
            param_board_demarcateX_Label.IsEnabled = Param.advancedConfig;
            param_board_demarcateY_Label.IsEnabled = Param.advancedConfig;
            param_board_demarcateZ_Label.IsEnabled = Param.advancedConfig;
            param_board_demarcateX_TextBox.IsEnabled = Param.advancedConfig;
            param_board_demarcateY_TextBox.IsEnabled = Param.advancedConfig;
            param_board_demarcateZ_TextBox.IsEnabled = Param.advancedConfig;

            param_deviation_maxHeight_TextBox.IsEnabled = Param.advancedConfig;
            param_deviation_minHeight_TextBox.IsEnabled = Param.advancedConfig;

            param_camera_colorAutoExptime_label.IsEnabled = Param.advancedConfig;
            param_camera_colorAutoExptime_combobox.IsEnabled = Param.advancedConfig;
            param_camera_colorExptime_label.IsEnabled = Param.advancedConfig;
            param_camera_colorExptime_TextBox.IsEnabled = Param.advancedConfig;
            param_camera_colorAnaloggain_label.IsEnabled = Param.advancedConfig;
            param_camera_colorAnaloggain_TextBox.IsEnabled = Param.advancedConfig;
        }

        private bool CheckMenuList()
        {
            if (menu_ListBox.ItemsSource is not List<MenuConfigModel> list)
                return false;

            for (int i = 0; i < list.Count; i++)
            {
                //Param.ModifyListAdd("MainPageMenu", $"menu{i}", list[i].Key ?? "");
                Param.ModifyListAdd("MainPageMenu", $"menu{i}ShowFlag", list[i].IsChecked.ToString());
            }

            return true;
        }

        private bool CheckGunStateShowList()
        {
            var list = gunStateShow_ListBox.ItemsSource as List<GunStateShowModel>;
            if (list != null)
            {
                if (list.Any((x => x.IsCheckedStateChanged = true)))
                {
                    int count = 0;
                    for (int i = 0; i < list.Count; i++)
                    {
                        Param.ModifyListAdd("GunStateShow", $"state{i}", list[i].Key ?? "");
                        Param.ModifyListAdd("GunStateShow", $"state{i}ShowFlag", list[i].IsChecked.ToString());
                        if (list[i].IsChecked)
                            count++;
                    }
                    Param.ModifyListAdd("Config", "GunStateShowNum", count.ToString());

                    return true;
                }
            }
            return false;
        }

        private void CheckParamTemplate()
        {
            var isUseLocateTemplate = param_locateSet_checker.IsChecked.Value;



            if (isUseLocateTemplate)
            {
                var calibParamIndex = tabLocateTemplate.SelectedIndex;

                Param.IniWrite("ParamTemplate", "CalibParamIndex", calibParamIndex.ToString());

                var manager = tabLocateTemplate.DataContext as TemplateManagerViewModel;

                foreach (var template in manager.TemplateList)
                {
                    if (template.Name != "+")
                    {
                        var path = TemplateCalibPramViewModel.GetPath() + template.Name + ".xml";

                        TemplateViewModel.SaveTemplateXML(path, template);
                    }
                }

                ReadyToSaveParam(true);

                var selectedItem = manager.TemplateList[calibParamIndex];

                TemplateCalibPramViewModel.Save(selectedItem.CalibParam);

                string DesPath = TemplateCalibPramViewModel.GetPath();
                var files = Directory.GetFiles(DesPath);
                List<string> excludeNames = manager.TemplateList.Select(obj => DesPath + obj.Name + ".xml").ToList();
                List<string> resultList = files.Except(excludeNames).ToList();
                foreach (var path in resultList)
                {
                    if (File.Exists(path))
                        File.Delete(path);
                }
            }

            var isUseDevationTemplate = param_deviationSet_checker.IsChecked.Value;



            if (isUseDevationTemplate)
            {
                var deviationParamIndex = tabDevationTemplate.SelectedIndex;


                Param.IniWrite("ParamTemplate", "DeviationParamIndex", deviationParamIndex.ToString());

                var manager = tabDevationTemplate.DataContext as TemplateManagerViewModel;

                foreach (var template in manager.DeviationTemplateList)
                {
                    if (template.Name != "+")
                    {
                        var path = TemplateDeviationViewModel.GetPath() + template.Name + ".xml";

                        TemplateViewModel.SaveTemplateXML(path, template);
                    }
                }

                ReadyToSaveParam(true);

                var selectedItem = manager.DeviationTemplateList[deviationParamIndex];

                TemplateDeviationViewModel.Save(selectedItem.Deviation);
                string DesPath = TemplateDeviationViewModel.GetPath();
                var files = Directory.GetFiles(DesPath);
                List<string> excludeNames = manager.DeviationTemplateList.Select(obj => DesPath + obj.Name + ".xml").ToList();
                List<string> resultList = files.Except(excludeNames).ToList();
                foreach (var path in resultList)
                {
                    if (File.Exists(path))
                        File.Delete(path);
                }
            }
        }

        private void Item_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                set_ScrollViewer.Focus();
                if (!isReadyToSaveData)
                {
                    ReadyToSaveParam(true);
                    return;
                }
                var menu = sender as MenuItem;

                if (menu.Header == ILSTheme.GetString("menu_param_save"))
                {
                    CheckParamTemplate();

                    bool menuListHasChanged = CheckMenuList();
                    CheckGunStateShowList();

                    if (Param.Save())
                    {
                        if (menuListHasChanged)
                        {
                            if (_viewModel != null && _viewModel.MainPageViewModel != null)
                            {
                                _viewModel.MainPageViewModel.UpdateMenuList();
                            }
                        }

                        //修改电枪总数后判断电枪结果是否跟电枪数量一致
                        if (Param.GunNum > Param.publicData.list_GunResult.Count)
                        {
                            for (int i = 0; i < Param.GunNum - Param.publicData.list_GunResult.Count; i++)
                            {
                                Param.publicData.list_GunResult.Add(new Gun_Result() { Gun_ID = Param.publicData.list_GunResult.Count + i, b_Result = false, b_Rev = false, b_StartWork = false, d_angle = 0, d_toruqe = 0, P_set = 0, str_Result = null });
                            }

                        }
                        else if (Param.GunNum < Param.publicData.list_GunResult.Count)//小于 
                        {
                            for (int i = 0; i < Param.publicData.list_GunResult.Count - Param.GunNum; i++)
                            {
                                Param.publicData.list_GunResult.RemoveAt(Param.publicData.list_GunResult.Count - i - 1);
                            }
                        }

                        MessageBox.Show("已保存");
                    }
                    else
                    {
                        MessageBox.Show("保存出错");
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void Init()
        {
            _menuList = new();
            _menuList.Add(ILSTheme.GetString("menu_param_save") ?? "");

            #region combobox数据初始化
            //标记板类型
            markBoardTypeChangeForControl();

            //判定标准
            this.param_board_demarcate_combobox.ItemsSource = Param.LimitList;
            //电枪型号
            this.param_gun_type_combobox.ItemsSource = GlobalData.GunTypeList;
            //电枪通讯方式
            this.param_gun_commumethod_combobox.ItemsSource = Param.CommuMethodList;
            //电枪串口号
            this.param_gun_serial_combobox.ItemsSource = Param.SerialPortList;
            //波特率
            this.param_gun_baudrate_combobox.ItemsSource = Param.BaudRateList;
            //扫码枪串口号
            this.param_BarcodeGun_serial_combobox.ItemsSource = Param.SerialPortList;
            //扫码枪波特率
            this.param_BarcodeGun_baudRate_combobox.ItemsSource = Param.BaudRateList;
            //扫码枪通讯方式
            this.param_BarcodeGun_commumethod_combobox.ItemsSource = Param.BarcodeGunCommuMethodList;
            //电枪状态列表字体
            this.param_GunStateListFontSize_combobox.ItemsSource = Param.GunStateListFontSizeList;
            //电枪状态颜色
            this.param_gun_colorbox_ComboBox.ItemsSource = Param.GunStateColorList;
            //触发模式
            this.param_sys_triggerMode_combobox.ItemsSource = Param.TriggerModeList;
            //标记板类型
            this.param_sys_boardType_combobox.ItemsSource = Param.BoardTypeList;
            //来料偏差模式
            this.param_deviation_deviationMode_combobox.ItemsSource = Param.DeviationModeList;
            var view = (CollectionView)CollectionViewSource.GetDefaultView(this.param_deviation_deviationMode_combobox.ItemsSource);
            view.Filter = item => ((DeviationMode)item != DeviationMode.动态_点云_彩色图) && ((DeviationMode)item != DeviationMode.动态_点云_标记板);
            //点云 来料偏差模式 匹配方式
            this.param_deviation_first_method_ComboBox.ItemsSource = Param.FirstMethodList;
            //点云 匹配评估方式
            this.param_deviation_icp_estimation_method_ComboBox.ItemsSource = Param.EstimationMethodList;

            #endregion

            #region 读取配置-初始化数据

            Load(0);
            #endregion

            param_sys_debug_checker.IsChecked = Param.DebugItem;
            param_debugOption_noGun_checker.IsChecked = Param.NoGunMode;
            param_debugOption_noControlGun_checker.IsChecked = Param.NoControlGun;
            param_debugOption_outputGunLog_checker.IsChecked = Param.OutputGunLog;
            param_debugOption_techDoubleCheck_checker.IsChecked = Param.TechDoubleCheck;
            param_debugOption_AutoTeachByGun_checker.IsChecked = Param.AutoTeachMode;
            param_debugOption_AutoSaveMark_checker.IsChecked = Param.AutoSaveMark;
            param_debugOption_outputGunControlLog_checker.IsChecked = Param.OutputGunControlLog;
            param_showMinimizeBtn_checker.IsChecked = Param.ShowMinimizeBtn;
            panel_locateSet.Visibility = Param.markBoardType == 0 ? Visibility.Visible : Visibility.Collapsed;
            param_debugOption_TimeJump_checker.IsChecked = Param.BoolTime;
            param_PositionBox_TextBox.Text = Param.IntTime.ToString();

            //歪斜检测
            param_sys_tilt_detect_checker.IsChecked = Param.TiltDetect;
            param_sys_tilt_threshold_textbox.Text = Param.TiltThreshold.ToString();

            param_camera_status_filter_checker.IsChecked = Param.IsShowCameraStatus;

            if (Param.LockMode == "0")
            {
                param_sys_lockMode2_threshold_Label.IsEnabled = false;
                param_sys_lockMode2_threshold_TextBox.IsEnabled = false;
            }

            isInit = true;

            LogHelper.Event_LogShow("读取配置参数完成!!!", true);
        }

        private List<MenuConfigModel>? ConvertToMenuViewModel(List<MenuInfo>? list)
        {
            if (list == null || list.Count == 0)
                return null;

            return list.Select(i => new MenuConfigModel(i.Key, i.isChecked)).ToList();
        }

        private List<GunStateShowModel>? ConvertToGunStateShowModel(List<GunStateShow>? list)
        {
            if (list == null || list.Count == 0)
                return null;

            return list.Select(i => new GunStateShowModel(i.Key, i.isChecked)).ToList();
        }

        private void Load(int i)
        {
            SysInit();//系统参数初始化
            CalibInit(i);//标记板初始化
            CamInit(i + 1);//相机初始化
            GunInit(i);//电枪初始化
            LocateSetInit();//定位识别参数初始化
            BarcodeGunInit();//扫码枪串口初始化
            DeviationSetInit();//来料偏差初始化
            ServiceParamIint();//服务器初始化
            LayoutInit();//布局初始化

            //扫码枪
            BarcodeGunEnable(Param.IsBarcodeGun);
            //来料偏差
            DeviationEnable(Param.IsDeviation);
            if (Param.deviation.DeviationMode > 2)
            {
                DeviationPointEnable(false);
            }
            else if (Param.IsDeviation)
            {
                DeviationPointEnable(true);
            }
            param_maxHeight_TextBox_check = false;
            this.param_deviation_maxHeight_TextBox.Text = Param.deviation.MaxHeight.ToString();//最大高度 
            this.param_deviation_minHeight_TextBox.Text = Param.deviation.MinHeight.ToString();//最小高度 


            ParamTemplateInit();//参数模板初始化
            if (Param.markBoardType == 0)
            {
                //param_deviationSet_checker.IsEnabled = false;
                //param_locateSet_checker.IsEnabled = false;
            }
        }
        bool param_maxHeight_TextBox_check = true;

        private void ParamTemplateInit()
        {
            TemplateViewModel.CheckOrCreateParamTemplate();

            //var useLocateParam = bool.Parse(App.Current.Configuration.GetSection("UseLocateParamTemplate").Value);

            param_locateSet_checker.IsChecked = Param.UseLocateParamTemplate;

            //var useDeviationParam = bool.Parse(App.Current.Configuration.GetSection("UseDeviationParamTemplate").Value);

            param_deviationSet_checker.IsChecked = Param.UseDeviationParamTemplate;

            var calibParamTemplateViewModel = TemplateManagerViewModel.GetCalibTemplateViewModel();

            tabLocateTemplate.DataContext = calibParamTemplateViewModel;

            calibParamTemplateViewModel.CalibParamTabControl = tabLocateTemplate;


            var deviationParamTemplateViewModel = TemplateManagerViewModel.GetDevationTemplateViewModel();

            tabDevationTemplate.DataContext = deviationParamTemplateViewModel;

            deviationParamTemplateViewModel.DeviationParamTabControl = tabDevationTemplate;

            //刷新控件
            deviationParamTemplateViewModel.DeviationParamTabControl.ItemsSource = deviationParamTemplateViewModel.DeviationTemplateList;
            deviationParamTemplateViewModel.DeviationTemplateIndex = Param.DeviationParamIndex;
            calibParamTemplateViewModel.CalibParamTabControl.ItemsSource = calibParamTemplateViewModel.TemplateList;
            calibParamTemplateViewModel.TemplateIndex = Param.CalibParamIndex;


        }

        private void ServiceParamIint()
        {
            try
            {
                this.param_server_IP_TextBox.Text = Param.serviceParam.IP;
                this.param_server_port_TextBox.Text = Param.serviceParam.Port;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //来料偏差初始化
        private void DeviationSetInit()
        {
            try
            {
                this.param_sys_deviation_combobox.SelectedIndex = Param.IsDeviation ? 0 : 1;
                this.param_deviation_downsample_param_TextBox.Text = Param.deviation.DeviationSet.ToString();//来料参数 
                //this.param_deviation_pointCloud_ComboBox.SelectedIndex = Param.deviation.IsPointCloud ? 0 : 1;//点云图 
                this.param_deviation_maxHeight_TextBox.Text = Param.deviation.MaxHeight.ToString();//最大高度 
                this.param_deviation_minHeight_TextBox.Text = Param.deviation.MinHeight.ToString();//最小高度 
                this.param_deviation_ckllpc_param_ComboBox.SelectedIndex = Param.deviation.IsDownSampleShow ? 0 : 1;
                this.param_deviation_deviationMode_combobox.SelectedItem = (object)Enum.Parse(typeof(DeviationMode), Param.DeviationMode);//初始化来料偏差模式
                this.param_deviation_remove_number_TextBox.Text = Param.deviation.RemoveNum.ToString(); //初始化异常过滤点数
                this.param_deviation_first_method_ComboBox.SelectedIndex = (int)Enum.Parse(typeof(FirstMethod), Param.FirstMethod);
                this.param_deviation_icp_dist_first_TextBox.Text = Param.deviation.ICPDistFirst.ToString();
                this.param_deviation_icp_dist_second_TextBox.Text = Param.deviation.ICPDistSecond.ToString();
                this.param_deviation_icp_estimation_method_ComboBox.SelectedIndex = (int)Enum.Parse(typeof(EstimationMethod), Param.EstimationMethod);
                this.param_deviation_icp_relative_rmse_TextBox.Text = Param.deviation.ICPRmse.ToString();
                this.param_deviation_icp_relative_fitness_TextBox.Text = Param.deviation.ICPFitness.ToString();
                this.param_deviation_icp_max_iteration_TextBox.Text = Param.deviation.ICPMaxIter.ToString();

                List<int> camNumList = new List<int>();
                for (int j = 0; j < Param.CamNum; j++)
                {
                    camNumList.Add(j + 1);
                }
                this.param_deviation_camera_id_ComboBox.ItemsSource = camNumList;
                this.param_deviation_camera_id_ComboBox.SelectedIndex = Param.deviation.DeviationCamID;

                this.param_deviation_icp_number_ComboBox.SelectedIndex = Param.deviation.ICPNumber - 1;
                this.param_deviation_cluster_ComboBox.SelectedIndex = Param.deviation.IsCluster ? 0 : 1;
                this.param_deviation_epsilon_TextBox.Text = Param.deviation.Epsilon.ToString();
                this.param_deviation_minpts_TextBox.Text = Param.deviation.Minpts.ToString();

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //扫码枪串口初始化
        private void BarcodeGunInit()
        {
            try
            {
                this.param_BarcodeGun_commumethod_combobox.SelectedIndex = Param.BarcodeGunCommuMethodList.IndexOf(Param.barcodeGunCommuMethod);

                this.param_BarcodeGun_serial_combobox.SelectedIndex = Param.SerialPortList.IndexOf(Param.gunSerial.Serial);//扫码枪串口 
                this.param_BarcodeGun_baudRate_combobox.SelectedIndex = Param.BaudRateList.IndexOf(Param.gunSerial.BaudRate.ToString());//扫码枪波特率
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //定位识别参数
        private void LocateSetInit()
        {
            try
            {
                this.param_locate_hthreshold_min_TextBox.Text = Param.calib_Pram.ThreshValue_H_MIN.ToString();//最小轮廓阈值
                this.param_locate_hthreshold_coef_TextBox.Text = Param.calib_Pram.ThreshValue_H.ToString();//轮廓阈值系数
                this.param_locate_lthreshold_TextBox.Text = Param.calib_Pram.ThreshValue_L.ToString();//低阈值
                this.param_locate_roundness_TextBox.Text = Param.calib_Pram.Round.ToString();//圆度
                this.param_locate_fitDeviation_TextBox.Text = Param.calib_Pram.Radius.ToString();//拟合误差
                this.param_locate_selectDeviation_TextBox.Text = Param.calib_Pram.Find.ToString();//查询误差
                this.param_locate_grayScaleDeviation_TextBox.Text = Param.calib_Pram.Delta.ToString();//灰度差值
                this.param_locate_contourArea_TextBox.Text = Param.calib_Pram.Area.ToString();//轮廓面积
                this.param_locate_querySocpe_TextBox.Text = Param.calib_Pram.Value.ToString();//查询范围

                this.param_locate_cornerYDis_TextBox.Text = Param.calib_Pram.CornerYDis.ToString();
                this.param_locate_filterFarthest3DPointDis_TextBox.Text = Param.calib_Pram.FilterFarthest3DPointDis.ToString();
                this.param_locate_filterClosest3DPointDis_TextBox.Text = Param.calib_Pram.FilterClosest3DPointDis.ToString();
                this.param_locate_cluster3DPointDis_TextBox.Text = Param.calib_Pram.Cluster3DPointDis.ToString();
                this.param_locate_thetaMin_TextBox.Text = Param.calib_Pram.ThetaMin.ToString();
                this.param_locate_thetaMax_TextBox.Text = Param.calib_Pram.ThetaMax.ToString();
                this.param_locate_filter3DCulsterDis_TextBox.Text = Param.calib_Pram.Filter3DCulsterDis.ToString();

                this.param_locate_height_TextBox.Text = Param.markBoardHeight.ToString();
                this.param_locate_depth_field_TextBox.Text = Param.markBoardDepthField.ToString();
                //this.param_locate_median_filter_checker.IsChecked = Param.locationMedianFilter;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //电枪
        private void GunInit(int i)
        {
            try
            {
                this.param_gun_total_TextBox.Text = Param.GunNum.ToString();//电枪总数 
                //电枪ID
                this.param_gun_gunno_ComboBox.ItemsSource = Param.GunList.Select(s => s.GunID + 1).ToList();
                this.param_gun_gunno_ComboBox.SelectedIndex = i;
                this.param_gun_type_combobox.SelectedIndex = GlobalData.GunTypeList.IndexOf(Param.GunList[i].Type);//电枪型号
                this.param_GunDoOffset_WrapPanel.Visibility = GunInstance.IsSupportGunOffset(Param.GunList[i].Type) ? Visibility.Visible : Visibility.Collapsed;
                this.param_gun_commumethod_combobox.SelectedIndex = Param.CommuMethodList.IndexOf(Param.GunList[i].Mode);//通讯方式
                this.param_gun_colorbox_ComboBox.SelectedIndex = Param.GunStateColorList.IndexOf(Param.GunList[i].Color_box);


                this.menu_Gun_open_ComboBox.ItemsSource = Param.DOList;
                this.menu_Gun_close_ComboBox.ItemsSource = Param.DOList;
                this.menu_Gun_open_value_ComboBox.ItemsSource = Param.DOValueList;
                this.menu_Gun_close_value_ComboBox.ItemsSource = Param.DOValueList;
                this.menu_Gun_OKMessage_ComboBox.ItemsSource = Param.IOList;
                this.menu_Gun_OKMessage_value_ComboBox.ItemsSource = Param.IOValueList;
                this.menu_Gun_NGMessage_ComboBox.ItemsSource = Param.IOList;
                this.menu_Gun_NGMessage_value_ComboBox.ItemsSource = Param.IOValueList;

                menu_Gun_open_ComboBox.SelectedIndex = Param.publicData.i_enable;
                int ib = menu_Gun_open_value_ComboBox.Items.IndexOf(Convert.ToBoolean(Param.publicData.b_enable));
                if (ib >= 0)
                {
                    menu_Gun_open_value_ComboBox.SelectedIndex = ib;
                }

                menu_Gun_close_ComboBox.SelectedIndex = Param.publicData.i_unable;
                int ibu = menu_Gun_close_value_ComboBox.Items.IndexOf(Param.publicData.b_unable);

                if (ibu >= 0)
                {
                    menu_Gun_close_value_ComboBox.SelectedIndex = ibu;
                }


                menu_Gun_OKMessage_ComboBox.SelectedIndex = Param.publicData.i_OK;
                int iOK = menu_Gun_OKMessage_value_ComboBox.Items.IndexOf(Convert.ToBoolean(Param.publicData.b_OK));
                if (iOK >= 0)
                {
                    menu_Gun_OKMessage_value_ComboBox.SelectedIndex = iOK;
                }

                menu_Gun_NGMessage_ComboBox.SelectedIndex = Param.publicData.i_NG;
                int iNG = this.menu_Gun_NGMessage_value_ComboBox.Items.IndexOf(Convert.ToBoolean(Param.publicData.b_NG));
                if (iNG >= 0)
                {
                    menu_Gun_NGMessage_value_ComboBox.SelectedIndex = iNG;
                }
                GunCommChange(Param.GunList[i].b_Com, i);

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }

        }

        //相机初始化
        private void CamInit(int i)
        {
            try
            {
                this.param_camera_total_TextBox.Text = Param.CamNum.ToString();//相机总数 
                this.param_camera_total_ComboBox.SelectedIndex = Param.CamNum - 1;
                //this.param_camera_total_TextBox.IsEnabled = false;//

                List<int> camNumList = new List<int>();
                for (int j = 0; j < Param.CamNum; j++)
                {
                    camNumList.Add(j + 1);
                }
                i = i - 1;
                this.param_camera_no_ComboBox.ItemsSource = camNumList;//相机编号ComboBox
                this.param_camera_no_ComboBox.SelectedIndex = i;

                this.param_camera_SN_TextBox.Text = Param.CamList[i].CamSn;//相机SN 
                this.param_camera_status_filter_checker.IsChecked = Param.IsShowCameraStatus;

                //定位识别模式
                this.param_camera_locateExptime_TextBox.Text = Param.CamList[i].Exposure.ToString();//曝光时间 
                this.param_camera_locategain_TextBox.Text = Param.CamList[i].GainValue.ToString();//增益
                this.param_camera_locateAnaloggain_TextBox.Text = Param.CamList[i].AlogGain.ToString();//模拟增益

                //来料偏差模式
                this.param_camera_devExptime_TextBox.Text = Param.CamList[i].Depth_Exp.ToString();//曝光时间 
                this.param_camera_devgain_TextBox.Text = Param.CamList[i].Depth_Gain.ToString();//增益
                this.param_camera_devAnaloggain_TextBox.Text = Param.CamList[i].Depth_AlogGain.ToString();//模拟增益

                //Color图像
                this.param_camera_colorAutoExptime_combobox.SelectedIndex = Param.CamList[i].Color_Auto_Exp ? 0 : 1;//曝光时间
                this.param_camera_colorExptime_TextBox.Text = Param.CamList[i].Color_Exp.ToString();//曝光时间 
                this.param_camera_colorRGain_TextBox.Text = Param.CamList[i].Color_R_Gain.ToString();//R增益
                this.param_camera_colorGGain_TextBox.Text = Param.CamList[i].Color_G_Gain.ToString();//R增益
                this.param_camera_colorBGain_TextBox.Text = Param.CamList[i].Color_B_Gain.ToString();//R增益
                this.param_camera_colorAnaloggain_TextBox.Text = Param.CamList[i].Color_AlogGain.ToString();//模拟增益
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //标记板初始化
        private void CalibInit(int i)
        {
            try
            {
                //标记板 默认显示第一个
                this.param_board_total_TextBox.Text = Param.CalibNum.ToString();//标记板总数  
                //this.param_board_lamptotal_TextBox.Text = Param.CalibList[i].led.LedNum.ToString();//灯珠总数
                //this.param_board_lampspacing1_TextBox.Text = Param.CalibList[i].led.List_Space[0].ToString();//间距1
                //this.param_board_lampspacing2_TextBox.Text = Param.CalibList[i].led.List_Space[1].ToString();//间距2
                //this.param_board_lampspacing3_TextBox.Text = Param.CalibList[i].led.List_Space[2].ToString();//间距3
                //this.param_board_lampspacing4_TextBox.Text = Param.CalibList[i].led.List_Space[3].ToString();//间距4
                //this.param_board_lampspacing5_TextBox.Text = Param.CalibList[i].led.List_Space[4].ToString();//间距5

                this.param_board_no_ComboBox.ItemsSource = GetCalibIDList();
                //标记板编号
                List<int> calib_idList = Param.CalibList.Select(x => x.Calib_ID).ToList();
                if (calib_idList.Count > 0)
                {
                    //this.param_board_no_ComboBox.ItemsSource = calib_idList;
                    this.param_board_no_ComboBox.SelectedIndex = i;
                }

                //电枪编号
                List<int> gunidList = Param.GunList.Select(x => x.GunID + 1).ToList();
                if (gunidList.Count > 0)
                {
                    int gunid = Param.CalibList[i].GunID;

                    gunid = Param.GetCalibGunNo(i, gunid);

                    this.param_board_gunno_ComboBox.ItemsSource = gunidList;
                    this.param_board_gunno_ComboBox.SelectedIndex = gunid;
                }

                this.param_board_pose_id_combobox.ItemsSource = _viewModel.MainControl.GetPoseIDList(i);
                markBoardTypeChangeForControl();
                //this.param_board_markspacing_combox.SelectedIndex = 0;
                //this.param_board_color_combox.SelectedIndex = (int)Param.CalibList[i].color;//标记板颜色  
                //this.param_board_demarcateX_TextBox.Text = Param.CalibList[i].PoseX.ToString("F3");//标定X
                //this.param_board_demarcateY_TextBox.Text = Param.CalibList[i].PoseY.ToString("F3");//标定Y
                //this.param_board_demarcateZ_TextBox.Text = Param.CalibList[i].PoseZ.ToString("F3");//标定Z
                //this.param_board_demarcate_combobox.SelectedIndex = (int)Param.CalibList[i].limit;//判定标准

                this.param_board_markspacing_combox.SelectedIndex = Param.markBoardType;

                int idx = 0;
                if (Param.markBoardType == 0)
                {
                    if (Param.CalibList.Count > 0)
                    {
                        if (Param.CalibList[i].color < 3000)
                        {
                            idx = Param.CalibBoardTypeList.IndexOf(Enum.Parse<CalibColor>(Enum.GetName(typeof(CalibColor), Param.CalibList[i].color)));
                        }
                    }

                }
                else if (Param.markBoardType == 1)
                {
                    if (Param.CalibList.Count > 0)
                    {
                        if (Param.CalibList[i].color > 3000)
                        {
                            idx = Param.CalibBoardType_3_4_List.IndexOf(Enum.Parse<CalibBoardType_3_4>(Enum.GetName(typeof(CalibBoardType_3_4), Param.CalibList[i].color)));
                        }
                    }

                }
                this.param_board_color_combox.SelectedIndex = idx;           //标记板标记点形态

                this.param_board_pose_num_TextBox.Text = Param.CalibList[i].poseInfo.poseNum.ToString();
                this.param_board_pose_id_combobox.SelectedIndex = 0;
                this.param_board_demarcateX_TextBox.Text = Param.CalibList[i].poseInfo.poseDatas[0].x.ToString("F3");
                this.param_board_demarcateY_TextBox.Text = Param.CalibList[i].poseInfo.poseDatas[0].y.ToString("F3");
                this.param_board_demarcateZ_TextBox.Text = Param.CalibList[i].poseInfo.poseDatas[0].z.ToString("F3");
                this.param_board_demarcate_combobox.SelectedIndex = (int)Param.CalibList[i].limit;//判定标准
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //系统参数初始化
        private void SysInit()
        {
            try
            {
                this.param_sys_stationName_TextBox.Text = Param.Station;

                this.param_sys_saveLog_checker.IsChecked = Param.IsSaveLog;
                this.param_sys_logLevel_label.IsEnabled = Param.IsSaveLog;
                this.param_sys_logLevel_combobox.IsEnabled = Param.IsSaveLog;

                //this.param_sys_BarcodeGun_combobox.SelectedIndex = Param.IsBarcodeGun ? 0 : 1;
                this.param_sys_barcodeGun_checker.IsChecked = Param.IsBarcodeGun;

                this.param_sys_projector_combobox.SelectedIndex = Param.IsProjector ? 0 : 1;
                this.param_sys_triggerMode_combobox.SelectedIndex = Array.IndexOf(Param.TriggerModeList.Select(f => f.ToString()).ToArray(), Param.triggerMode);
                HandleBarcodeGunPanelVisibility(Param.triggerMode);

                if (Param.IsDisorderMode)
                    this.param_sys_preventErrorMode.SelectedIndex = 1;
                else if (Param.IsMultiGunLockMode)
                    this.param_sys_preventErrorMode.SelectedIndex = 2;
                else
                    this.param_sys_preventErrorMode.SelectedIndex = 0;
                this.param_prework_checker.IsChecked = Param.IsPreWorkModeActive;

                this.param_sys_logLevel_combobox.SelectedIndex = Convert.ToInt32(Param.LogLevel);
                this.param_sys_lockMode_combobox.SelectedIndex = Convert.ToInt32(Param.LockMode);
                this.param_sys_lockMode2_threshold_TextBox.Text = Param.LockModeThreshold.ToString();
                this.param_sys_boardType_combobox.SelectedIndex = (int)Enum.Parse(typeof(BoardType), Param.boardType);
                this.param_GunStateListFontSize_combobox.SelectedIndex = Param.GunStateListFontSizeList.IndexOf(Param.gunStateListFontSize.ToString());

                this.param_sys_continue_checker.IsChecked = Param.interruptContinue;
                this.param_sys_csvSave_checker.IsChecked = Param.interruptContinue;
                this.param_sys_csvSave_checker.IsEnabled = !Param.interruptContinue;
                this.param_sys_csvSave_label.IsEnabled = !Param.interruptContinue;
                //this.param_sys_CsvSave_combobox.IsEnabled = !Param.interruptContinue;
                //this.param_sys_CsvSave_combobox.SelectedIndex = Param.CsvSave || (Param.interruptContinue) ? 0 : 1;
                //this.param_sys_Continue_combobox.SelectedIndex = Param.interruptContinue ? 0 : 1;
                //this.param_sys_CsvSave_combobox.SelectedIndex = Param.CsvSave ? 0 : 1;         
                //this.param_sys_ShowNGList_combobox.SelectedIndex = Param.ShowNGList ? 0 : 1;

                this.param_sys_showNG_checker.IsChecked = Param.ShowNGList;

                this.MainPageColorPicAngle_combobox.SelectedIndex = Param.MainPageColorAngle;
                this.param_sys_runningMode_combobox.SelectedIndex = Param.ProcessSwitch ? 0 : 1;
                this.param_sys_runningMode_combobox.IsEnabled = !Param.CommTemplateSwitch;
                this.param_sys_triggerMode_combobox.IsEnabled = !Param.CommTemplateSwitch;
                this.param_sysGlobal_commTemplate_checker.IsEnabled = Param.ProcessSwitch;
                this.param_sysGlobal_commTemplate_checker.IsChecked = Param.CommTemplateSwitch;
                this.param_sysGlobal_script_checker.IsEnabled = Param.ProcessSwitch && (!Param.CommTemplateSwitch);
                this.param_sysGlobal_script_checker.IsChecked = Param.ScriptInputSwitch;
                this.param_sys_onPositionGradientBackground_checker.IsChecked = Param.isOnPositonGradient ? true : false;

                this.param_locateSet_checker.IsChecked = Param.UseLocateParamTemplate;
                this.param_locateSet_checker.IsEnabled = Param.markBoardType == 1 ? false : true;
                this.param_deviationSet_checker.IsChecked = Param.UseDeviationParamTemplate;
                this.param_gun_trigger_checker.IsChecked = Param.IsGunDoOffset;
                this.param_SaveTighteningImage_checker.IsChecked = Param.IsSaveTighteningImage;
                this.param_PositionBox_checker.IsChecked = Param.IsImagePositionBox;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void LayoutInit()
        {
            try
            {
                this.param_freeLayout_checker.IsChecked = Param.IsFreeLayout;
                this.param_GunStateListFontSize_combobox.SelectedIndex = Param.GunStateListFontSizeList.IndexOf(Param.gunStateListFontSize.ToString());
            }
            catch (Exception ex)
            {


                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void markBoardTypeChangeForControl()
        {
            if (Param.markBoardType == 0)
            {
                this.param_board_color_combox.ItemsSource = Param.CalibBoardTypeList;
                materialDesignBoardOne.Visibility = Visibility.Visible;
                materialDesignBoardTwo.Visibility = Visibility.Collapsed;

                try
                {
                    expanderOne.Style = App.Current.Resources["ParamExpander1"] as Style;
                }
                catch
                {

                }

                if (param_locateSet_checker.IsChecked == true)
                {
                    locateGrid.Visibility = Visibility.Collapsed;
                    locateTemplateGrid.Visibility = Visibility.Visible;
                }
                else
                {
                    locateGrid.Visibility = Visibility.Visible;
                    locateParamTitle.Visibility = Visibility.Visible;
                    locate_ListViewItem.Visibility = Visibility.Visible;
                    locateTemplateGrid.Visibility = Visibility.Collapsed;
                }
                param_locateSet_checker.IsEnabled = true;
            }
            else if (Param.markBoardType == 1)
            {
                this.param_board_color_combox.ItemsSource = Param.CalibBoardType_3_4_List;

                materialDesignBoardOne.Visibility = Visibility.Collapsed;
                materialDesignBoardTwo.Visibility = Visibility.Visible;

                locateGrid.Visibility = Visibility.Collapsed;
                locateParamTitle.Visibility = Visibility.Collapsed;
                locate_ListViewItem.Visibility = Visibility.Collapsed;
                locateTemplateGrid.Visibility = Visibility.Collapsed;
                param_locateSet_checker.IsEnabled = false;
            }

            if (param_deviationSet_checker.IsChecked == true)
            {
                param_sys_deviation_card.Visibility = Visibility.Collapsed;

                devationTemplateGrid.Visibility = Visibility.Visible;
            }
            else
            {
                param_sys_deviation_card.Visibility = Visibility.Visible;

                devationTemplateGrid.Visibility = Visibility.Collapsed;
            }
        }

        private void SetScroll(object sender)
        {
            //当前位置
            var currentScrollViewerPosition = this.set_ScrollViewer.VerticalOffset;

            var point = new Point(0, currentScrollViewerPosition);

            Point p = ((TextBlock)sender).TransformToVisual(this.set_ScrollViewer).Transform(point);

            this.set_ScrollViewer.ScrollToVerticalOffset(p.Y);
            scrollListView.SelectedItem = null;
        }

        private void ListViewItem_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            SetScroll(((Control)sender).Tag);
        }

        private bool RenewCameraList()
        {
            bool res = true;
            try
            {
                byte[] SNs = new byte[1200];
                int[] count = new int[1];
                int[] camStatus = new int[100];
                int result=-1;
                lock (_viewModel.MainControl.searchCameraLock)
                {
                    result = Param.searchDeviceList(SNs, count, Param.IsShowCameraStatus, camStatus); 
                }
                if (result == 0)
                {
                    for (int i = 0; i < count[0]; i++)
                    {
                        byte[] sn = new byte[12];
                        for (int n = 0; n < 12; n++)
                        {
                            sn[n] = SNs[i * 12 + n];
                        }

                        string str = System.Text.Encoding.ASCII.GetString(sn);

                        if (camStatus[i] != 0)
                        {
                            for (int j = 0; j < Param.CamNum; j++)
                            {
                                if (Param.CamList[j].CamSn != System.Text.Encoding.ASCII.GetString(sn))
                                {
                                    str = System.Text.Encoding.ASCII.GetString(sn) + "(" + camStatus[i].ToString() + ")";
                                }
                            }
                        }

                        List_Cam.Add(str);
                    }
                }
            }
            catch (Exception ex)
            {
                res = false;
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }

            return res;
        }

        private async void GetAllCameraSN()
        {
            List_Cam.Clear();
            param_camera_reNewList_ListBox.Items.Clear();
            param_camera_reNewList_Button.IsEnabled = false;
            param_camera_reNewList_Button.Content = ILSTheme.GetString("param_camera_reNewing");
            MaterialDesignThemes.Wpf.ButtonProgressAssist.SetIsIndicatorVisible(this.param_camera_reNewList_Button, true);
            if (await Task.Run(RenewCameraList))
            {
                if (List_Cam.Count > 0)
                {
                    for (int i = 0; i < List_Cam.Count; i++)
                    {
                        param_camera_reNewList_ListBox.Items.Add(List_Cam[i]);
                    }
                }
                //else
                //{
                //    param_camera_reNewList_ListBox.Items.Add("无相机SN");
                //}

            }
            param_camera_reNewList_Button.IsEnabled = true;
            param_camera_reNewList_Button.Content = ILSTheme.GetString("param_camera_reNewList");
            MaterialDesignThemes.Wpf.ButtonProgressAssist.SetIsIndicatorVisible(this.param_camera_reNewList_Button, false);
        }

        //刷新相机列表
        private async void Button_Click_reNewCamreaList(object sender, RoutedEventArgs e)
        {
            GetAllCameraSN();
        }

        private List<string> GetCalibIDList()
        {
            List<string> list = new List<string>();
            for (int i = 0; i < Param.CalibNum; i++)
            {
                list.Add((i + 1).ToString());
            }

            return list;
        }

        private void param_board_total_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (isInit && this.param_board_total_TextBox.Text != "")
                {
                    string title = "标记板总数";
                    string calibNumNew = param_board_total_TextBox.Text;
                    //判断合法性
                    if (Param.Estimate("int", ref title, calibNumNew, 1, 8))
                    {
                        param_board_total_TextBox.Text = int.Parse(calibNumNew).ToString();

                        ReadyToSaveParam(true);
                        if (Param.CalibNum.ToString() != calibNumNew)
                        {
                            //Param.CalibNum = Convert.ToInt32(calibNumNew); 
                            //增加修改列表

                            var r = MessageBox.Show("确定更改标记板数量？更改标记板数量后必须重新配置标记板和电枪对应关系、标记板图案和类型", "提示", MessageBoxButton.OKCancel);
                            if (r == System.Windows.MessageBoxResult.OK)
                            {
                                Param.CalibList.Clear();
                                Param.LoadCalibList(Convert.ToInt32(calibNumNew));
                                Param.ModifyListAdd("Config", "CalibNum", calibNumNew);
                            }
                            else
                            {
                                param_board_total_TextBox.Text = Param.CalibNum.ToString();
                                return;
                            }
                            //写入文件
                            // Param.IniWrite("Config", "CalibNum", calibNumNew);

                            Param.CalibNum = Convert.ToInt32(calibNumNew);
                            if (Param.CalibNum != 0)
                            {
                                //标记板编号combobox
                                param_board_no_ComboBox.ItemsSource = GetCalibIDList();

                                if (param_board_no_ComboBox.Items.Count > 0)
                                    param_board_no_ComboBox.SelectedIndex = 0;
                            }
                        }
                    }
                    else
                    {
                        ReadyToSaveParam(false);
                        this.param_board_total_TextBox.Text = Param.CalibNum.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_board_pose_num_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (isInit && this.param_board_pose_num_TextBox.Text != "")
                {
                    string title = "标定数据总数";

                    int calibBoardIndex = param_board_no_ComboBox.SelectedIndex;
                    string poseNumNew = param_board_pose_num_TextBox.Text;
                    //判断合法性
                    if (Param.Estimate("int", ref title, poseNumNew, 1, 8))
                    {
                        //param_board_total_TextBox.Text = int.Parse(poseNumNew).ToString();

                        ReadyToSaveParam(true);

                        if (Param.CalibList[calibBoardIndex].poseInfo.poseNum.ToString() != poseNumNew)
                        {
                            Calib_Info calib_Info = Param.CalibList[calibBoardIndex];

                            calib_Info.poseInfo.poseNum = int.Parse(poseNumNew);

                            int oldNum = calib_Info.poseInfo.poseDatas.Count();
                            int addNum = calib_Info.poseInfo.poseNum - oldNum;
                            if (calib_Info.poseInfo.poseDatas.Count() < calib_Info.poseInfo.poseNum)
                            {
                                for (int i = 0; i < addNum; i++)
                                {
                                    PoseData data = new PoseData();
                                    data.x = data.y = data.z = 0;
                                    calib_Info.poseInfo.poseDatas.Add(data);

                                    Param.ModifyListAdd($"Calib{calibBoardIndex}", $"Pose{i + oldNum}_X", data.x.ToString());
                                    Param.ModifyListAdd($"Calib{calibBoardIndex}", $"Pose{i + oldNum}_Y", data.y.ToString());
                                    Param.ModifyListAdd($"Calib{calibBoardIndex}", $"Pose{i + oldNum}_Z", data.z.ToString());
                                }
                            }

                            Param.CalibList[calibBoardIndex] = calib_Info;
                            int test = Param.CalibList[calibBoardIndex].poseInfo.poseNum;
                            //增加修改列表
                            Param.ModifyListAdd($"Calib{calibBoardIndex}", "PoseNum", poseNumNew);

                            param_board_pose_id_combobox.ItemsSource = _viewModel.MainControl?.GetPoseIDList(calibBoardIndex);
                            param_board_pose_id_combobox.SelectedIndex = 0;
                        }
                    }
                    else
                    {
                        ReadyToSaveParam(false);
                        this.param_board_pose_num_TextBox.Text = Param.CalibList[calibBoardIndex].poseInfo.poseNum.ToString();
                        //this.param_board_total_TextBox.Text = Param.CalibList[calibBoardIndex].poseInfo.poseNum.ToString(); 
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        /*
        private void param_board_lamptotal_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (isInit && this.param_board_lamptotal_TextBox.Text != "")
                {
                    string lamptotalNew = this.param_board_lamptotal_TextBox.Text;
                    string title = "Led个数参数";
                    if (Param.Estimate("int", ref title, lamptotalNew, 3, 10)) 
                    {
                        ReadyToSaveParam(true);
                        if (param_board_no_ComboBox.SelectedItem != null)
                        {
                            param_board_lamptotal_TextBox.Text = int.Parse(lamptotalNew).ToString();

                            int boardNum = param_board_no_ComboBox.SelectedIndex;
                            Calib_Info ci = Param.CalibList[boardNum]; 
                            ci.led.LedNum = Convert.ToInt32(lamptotalNew);
                            Param.CalibList[boardNum] = ci; 
                            //增加修改列表
                            Param.ModifyListAdd($"Calib{boardNum}", "Lednum", lamptotalNew); 


                            //string param = $"Calib{param_board_no_ComboBox.SelectedIndex}";
                            //Param.IniWrite(param, "Lednum", lamptotalNew);
                        }
                        else
                        {
                            MessageBox.Show("请选择标记板ID号，再进行设置！！");
                        }
                    }
                    else
                    {
                        ReadyToSaveParam(false);
                        if (param_board_no_ComboBox != null && param_board_no_ComboBox.SelectedIndex > -1)
                        {
                            this.param_board_lamptotal_TextBox.Text = Param.CalibList[param_board_no_ComboBox.SelectedIndex].led.LedNum.ToString(); 
                        }
                    }

                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  
            }
        }

        private void param_board_lampspacing1_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (isInit && this.param_board_lampspacing1_TextBox.Text != "")
                {
                    string lampsapace1New = this.param_board_lampspacing1_TextBox.Text;
                    string title = "灯珠间距1参数";

                    if (Param.Estimate("int", ref title, lampsapace1New, 0, 150)) 
                    {
                        param_board_lampspacing1_TextBox.Text = int.Parse(lampsapace1New).ToString();

                        ReadyToSaveParam(true);

                        if (param_board_no_ComboBox.SelectedItem != null)
                        {
                            int boardNum = param_board_no_ComboBox.SelectedIndex;
                            Calib_Info ci = Param.CalibList[boardNum]; 
                            ci.led.List_Space[0] = Convert.ToInt32(lampsapace1New);
                            Param.CalibList[boardNum] = ci;
                            //增加修改列表
                            Param.ModifyListAdd($"Calib{boardNum}", "Space0", lampsapace1New);

                            //string param = $"Calib{param_board_no_ComboBox.SelectedIndex.ToString()}" ;
                            //Param.IniWrite(param, "Space0", lampsapace1New);
                        }
                        else
                        {
                            //MessageBox.Show("请选择标定板ID号，再进行设置！！", "注意", MessageBoxButtons.OK);
                            MessageBox.Show("请选择标记板ID号，再进行设置！！");
                        }
                    }
                    else
                    {
                        ReadyToSaveParam(false);

                        if (param_board_no_ComboBox != null && param_board_no_ComboBox.SelectedIndex > -1)
                        {
                            param_board_lampspacing1_TextBox.Text = Param.CalibList[param_board_no_ComboBox.SelectedIndex].led.List_Space[0].ToString();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  
            }
        }

        private void param_board_lampspacing2_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (isInit && this.param_board_lampspacing2_TextBox.Text != "")
                {
                    string lampsapace2New = this.param_board_lampspacing2_TextBox.Text;
                    string title = "灯珠间距2参数";

                    if (Param.Estimate("int", ref title, lampsapace2New, 0, 150)) 
                    {
                        param_board_lampspacing2_TextBox.Text = int.Parse(lampsapace2New).ToString();

                        ReadyToSaveParam(true);

                        if (param_board_no_ComboBox.SelectedItem != null)
                        {
                            int boardNum = param_board_no_ComboBox.SelectedIndex;
                            Calib_Info ci = Param.CalibList[boardNum]; 
                            ci.led.List_Space[1] = Convert.ToInt32(lampsapace2New);
                            Param.CalibList[boardNum] = ci;
                            //增加修改列表
                            Param.ModifyListAdd($"Calib{boardNum}", "Space1", lampsapace2New);

                            //string param = $"Calib{param_board_no_ComboBox.SelectedIndex.ToString()}";
                            //Param.IniWrite(param, "Space1", lampsapace2New);
                        }
                        else
                        {
                            //MessageBox.Show("请选择标定板ID号，再进行设置！！", "注意", MessageBoxButtons.OK);
                            MessageBox.Show("请选择标记板ID号，再进行设置！！");
                        }
                    }
                    else
                    {
                        ReadyToSaveParam(false);

                        if (param_board_no_ComboBox != null && param_board_no_ComboBox.SelectedIndex > -1)
                        {
                            param_board_lampspacing2_TextBox.Text = Param.CalibList[param_board_no_ComboBox.SelectedIndex].led.List_Space[1].ToString(); 
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  
            }
        }

        private void param_board_lampspacing3_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (isInit && this.param_board_lampspacing3_TextBox.Text != "")
                {
                    string lampsapace3New = this.param_board_lampspacing3_TextBox.Text;
                    string title = "灯珠间距3参数";

                    if (Param.Estimate("int", ref title, lampsapace3New, 0, 150)) 
                    {
                        param_board_lampspacing3_TextBox.Text = int.Parse(lampsapace3New).ToString();

                        ReadyToSaveParam(true);

                        if (param_board_no_ComboBox.SelectedItem != null)
                        {
                            int boardNum = param_board_no_ComboBox.SelectedIndex;
                            Calib_Info ci = Param.CalibList[boardNum]; 
                            ci.led.List_Space[2] = Convert.ToInt32(lampsapace3New);
                            Param.CalibList[boardNum] = ci;
                            //增加修改列表
                            Param.ModifyListAdd($"Calib{boardNum}", "Space2", lampsapace3New);

                            //string param = $"Calib{param_board_no_ComboBox.SelectedIndex.ToString()}";
                            //Param.IniWrite(param, "Space2", lampsapace3New);
                        }
                        else
                        {
                            //MessageBox.Show("请选择标定板ID号，再进行设置！！", "注意", MessageBoxButtons.OK);
                            MessageBox.Show("请选择标记板ID号，再进行设置！！");
                        }
                    }
                    else
                    {
                        ReadyToSaveParam(false);

                        if (param_board_no_ComboBox != null && param_board_no_ComboBox.SelectedIndex > -1)
                        {
                            param_board_lampspacing3_TextBox.Text = Param.CalibList[param_board_no_ComboBox.SelectedIndex].led.List_Space[2].ToString(); 
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  
            }
        }

        private void param_board_lampspacing4_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (isInit && this.param_board_lampspacing4_TextBox.Text != "")
                {
                    string lampsapace4New = this.param_board_lampspacing4_TextBox.Text;
                    string title = "灯珠间距4参数";

                    if (Param.Estimate("int", ref title, lampsapace4New, 0, 150)) 
                    {
                        param_board_lampspacing4_TextBox.Text = int.Parse(lampsapace4New).ToString();

                        ReadyToSaveParam(true);

                        if (param_board_no_ComboBox.SelectedItem != null)
                        {
                            int boardNum = param_board_no_ComboBox.SelectedIndex;
                            Calib_Info ci = Param.CalibList[boardNum]; 
                            ci.led.List_Space[3] = Convert.ToInt32(lampsapace4New);
                            Param.CalibList[boardNum] = ci;
                            //增加修改列表
                            Param.ModifyListAdd($"Calib{boardNum}", "Space3", lampsapace4New);

                            //string param = $"Calib{param_board_no_ComboBox.SelectedIndex.ToString()}";
                            //Param.IniWrite(param, "Space3", lampsapace4New);
                        }
                        else
                        {
                            //MessageBox.Show("请选择标定板ID号，再进行设置！！", "注意", MessageBoxButtons.OK);
                            MessageBox.Show("请选择标记板ID号，再进行设置！！");
                        }
                    }
                    else
                    {
                        ReadyToSaveParam(false);

                        if (param_board_no_ComboBox != null && param_board_no_ComboBox.SelectedIndex > -1)
                        {
                            param_board_lampspacing4_TextBox.Text = Param.CalibList[param_board_no_ComboBox.SelectedIndex].led.List_Space[3].ToString(); 
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  
            }
        }

        private void param_board_lampspacing5_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (isInit && this.param_board_lampspacing5_TextBox.Text != "")
                {
                    string lampsapace5New = this.param_board_lampspacing5_TextBox.Text;
                    string title = "灯珠间距5参数";

                    if (Param.Estimate("int", ref title, lampsapace5New, 0, 150)) 
                    {
                        param_board_lampspacing5_TextBox.Text = int.Parse(lampsapace5New).ToString();

                        ReadyToSaveParam(true);

                        if (param_board_no_ComboBox.SelectedItem != null)
                        {
                            int boardNum = param_board_no_ComboBox.SelectedIndex;
                            Calib_Info ci = Param.CalibList[boardNum]; 
                            ci.led.List_Space[4] = Convert.ToInt32(lampsapace5New);
                            Param.CalibList[boardNum] = ci;
                            //增加修改列表
                            Param.ModifyListAdd($"Calib{boardNum}", "Space4", lampsapace5New);

                            //string param = $"Calib{param_board_no_ComboBox.SelectedIndex.ToString()}";
                            //Param.IniWrite(param, "Space4", lampsapace5New);
                        }
                        else
                        {
                            //MessageBox.Show("请选择标定板ID号，再进行设置！！", "注意", MessageBoxButtons.OK);
                            MessageBox.Show("请选择标记板ID号，再进行设置！！");
                        }
                    }
                    else
                    {
                        ReadyToSaveParam(false);

                        if (param_board_no_ComboBox != null && param_board_no_ComboBox.SelectedIndex > -1)
                        {
                            param_board_lampspacing5_TextBox.Text = Param.CalibList[param_board_no_ComboBox.SelectedIndex].led.List_Space[4].ToString(); 
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  
            }

        }
        */

        private void param_board_no_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_board_no_ComboBox.SelectedIndex < 0)
                {
                    return;
                }

                int boardNum = this.param_board_no_ComboBox.SelectedIndex;

                //读取标记版
                CalibInit(boardNum);

                //如果配置文件中电枪总数大于电枪编号 报错
                if (Param.CalibList[boardNum].GunID > Param.GunNum)
                {
                    this.param_board_gunno_ComboBox.ItemsSource = null;
                    MessageBox.Show("原设定电枪ID超出电枪总数设置值，请重新设置");
                    // MessageBox.Show("原设定电枪ID超出电枪总数设置值，请重新设置", "注意", MessageBoxButtons.OK);
                }


            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_board_pose_id_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!isInit || this.param_board_pose_id_combobox.SelectedIndex < 0)
            {
                return;
            }

            int boardID = this.param_board_no_ComboBox.SelectedIndex;
            int poseID = this.param_board_pose_id_combobox.SelectedIndex;

            this.param_board_demarcateX_TextBox.Text = Param.CalibList[boardID].poseInfo.poseDatas[poseID].x.ToString("F3");
            this.param_board_demarcateY_TextBox.Text = Param.CalibList[boardID].poseInfo.poseDatas[poseID].y.ToString("F3");
            this.param_board_demarcateZ_TextBox.Text = Param.CalibList[boardID].poseInfo.poseDatas[poseID].z.ToString("F3");
        }

        private void param_board_gunno_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_board_gunno_ComboBox.SelectedIndex < 0)
                {
                    return;
                }

                int gunno = this.param_board_gunno_ComboBox.SelectedIndex;
                int boardNum = param_board_no_ComboBox.SelectedIndex;

                if (gunno == Param.CalibList[boardNum].GunID)
                {
                    return;
                }

                if (param_board_no_ComboBox.SelectedItem != null)
                {
                    if (board_gunno_showmessagebox == false)
                    {
                        Calib_Info ci = Param.CalibList[boardNum];
                        ci.GunID = gunno;
                        Param.CalibList[boardNum] = ci;
                        //增加修改列表
                        Param.ModifyListAdd($"Calib{boardNum}", "GunID", gunno.ToString());
                        board_gunno_showmessagebox = true;
                        return;
                    }

                    if (MessageBox.Show($"您确定将标记板ID:{boardNum + 1}所对应的电枪ID更改为:{gunno + 1}?", "提示", MessageBoxButton.OKCancel) == System.Windows.MessageBoxResult.OK)
                    {
                        Calib_Info ci = Param.CalibList[boardNum];
                        ci.GunID = gunno;
                        Param.CalibList[boardNum] = ci;
                        //增加修改列表
                        Param.ModifyListAdd($"Calib{boardNum}", "GunID", gunno.ToString());

                        //Param.IniWrite($"Calib{boardNum}", "GunID", gunno.ToString());
                    }
                    else
                    {
                        this.param_board_gunno_ComboBox.SelectedIndex = Param.CalibList[boardNum].GunID;
                    }

                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_board_color_combox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_board_color_combox.SelectedIndex < 0)
                {
                    return;
                }

                if (param_board_no_ComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请先选择标记板ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    return;
                }

                int boardNum = param_board_no_ComboBox.SelectedIndex;
                int colorNum = this.param_board_color_combox.SelectedIndex;

                for (int i = 0; i < Param.CalibNum; i++)
                {
                    if (i != boardNum)
                    {
                        int _temp = (int)Param.CalibList[i].color;
                        if (_temp == Convert.ToInt32(Param.CalibBoardType_3_4_List[colorNum]))
                        {
                            MessageBox.Show($"选择的标记板图案与标记板ID{i + 1}相同，请进行检查后再进行设置。", "注意", MessageBoxButton.OK);
                            int idx = 0;
                            if (Param.markBoardType == 0)
                            {
                                if (Param.CalibList.Count > 0)
                                {
                                    if (Param.CalibList[boardNum].color < 3000)
                                    {
                                        idx = Param.CalibBoardTypeList.IndexOf(Enum.Parse<CalibColor>(Enum.GetName(typeof(CalibColor), Param.CalibList[boardNum].color)));
                                    }
                                }

                            }
                            else if (Param.markBoardType == 1)
                            {
                                if (Param.CalibList.Count > 0)
                                {
                                    if (Param.CalibList[boardNum].color > 3000)
                                    {
                                        idx = Param.CalibBoardType_3_4_List.IndexOf(Enum.Parse<CalibBoardType_3_4>(Enum.GetName(typeof(CalibBoardType_3_4), Param.CalibList[boardNum].color)));
                                    }
                                }

                            }
                            this.param_board_color_combox.SelectedIndex = idx;
                            return;
                        }
                    }
                }

                Calib_Info ci = Param.CalibList[boardNum];
                markBoardTypeChangeForControl();
                if (Param.markBoardType == 0)
                {
                    if (!ci.color.Equals(Param.CalibColorList[colorNum]))
                    {
                        ci.color = Convert.ToInt32(Param.CalibColorList[colorNum]);
                    }

                }
                else if (Param.markBoardType == 1)
                {
                    if (!ci.color.Equals(Param.CalibBoardType_3_4_List[colorNum]))
                    {
                        ci.color = Convert.ToInt32(Param.CalibBoardType_3_4_List[colorNum]);
                    }

                }

                Param.CalibList[boardNum] = ci;
                //增加修改列表
                Param.ModifyListAdd($"Calib{boardNum}", "Color", ci.color.ToString());

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_board_markspacing_combox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_board_markspacing_combox.SelectedItem == null)
                {
                    return;
                }
                int markBoardID = param_board_markspacing_combox.SelectedIndex;
                Param.markBoardType = markBoardID;

                //增加修改列表
                Param.ModifyListAdd($"Config", "markBoardType", markBoardID.ToString());

                if (markBoardID == 0)
                {
                    param_board_color_combox.ItemsSource = Param.CalibBoardTypeList;
                }
                else if (markBoardID == 1)
                {
                    param_board_color_combox.ItemsSource = Param.CalibBoardType_3_4_List;
                }

                panel_locateSet.Visibility = markBoardID == 0 ? Visibility.Visible : Visibility.Collapsed;

                param_board_no_ComboBox_SelectionChanged(null, null);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_board_demarcateX_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_board_demarcateX_TextBox.Text == "")
                {
                    return;
                }
                if (param_board_no_ComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请先选择标记板ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    return;
                }
                int boardNum = param_board_no_ComboBox.SelectedIndex;
                int poseID = param_board_pose_id_combobox.SelectedIndex;
                string demarcateX = this.param_board_demarcateX_TextBox.Text;
                string demarcateY = this.param_board_demarcateY_TextBox.Text;
                string demarcateZ = this.param_board_demarcateZ_TextBox.Text;
                string title = "标定X参数";

                if (Param.Estimate("float", ref title, demarcateX, -1000, 1000))
                {
                    ReadyToSaveParam(true);

                    Calib_Info ci = Param.CalibList[boardNum];

                    PoseData temp = new PoseData();
                    temp.x = Convert.ToDouble(demarcateX);
                    temp.y = Convert.ToDouble(demarcateY);
                    temp.z = Convert.ToDouble(demarcateZ);

                    ci.poseInfo.poseDatas[poseID] = temp;

                    Param.CalibList[boardNum] = ci;
                    //增加修改列表
                    Param.ModifyListAdd($"Calib{boardNum}", $"Pose{poseID}_X", demarcateX);
                    param_board_demarcateX_TextBox.Text = Param.CalibList[param_board_no_ComboBox.SelectedIndex].poseInfo.poseDatas[poseID].x.ToString();

                    //Param.IniWrite($"Calib{boardNum}", "Pose_X", demarcateX);
                }
                else
                {
                    ReadyToSaveParam(false);

                    if (param_board_no_ComboBox != null && param_board_no_ComboBox.SelectedIndex > -1)
                    {
                        param_board_demarcateX_TextBox.Text = Param.CalibList[param_board_no_ComboBox.SelectedIndex].poseInfo.poseDatas[poseID].x.ToString("F3");
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }
        private void param_board_demarcateY_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_board_demarcateY_TextBox.Text == "")
                {
                    return;
                }
                if (param_board_no_ComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请先选择标记板ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    return;
                }
                int boardNum = param_board_no_ComboBox.SelectedIndex;
                int poseID = param_board_pose_id_combobox.SelectedIndex;
                string demarcateX = this.param_board_demarcateX_TextBox.Text;
                string demarcateY = this.param_board_demarcateY_TextBox.Text;
                string demarcateZ = this.param_board_demarcateZ_TextBox.Text;
                string title = "标定Y参数";

                if (Param.Estimate("float", ref title, demarcateY, -1000, 1000))
                {
                    ReadyToSaveParam(true);

                    Calib_Info ci = Param.CalibList[boardNum];

                    PoseData temp = new PoseData();
                    temp.x = Convert.ToDouble(demarcateX);
                    temp.y = Convert.ToDouble(demarcateY);
                    temp.z = Convert.ToDouble(demarcateZ);

                    ci.poseInfo.poseDatas[poseID] = temp;

                    //ci.PoseY = Convert.ToDouble(demarcateY);
                    Param.CalibList[boardNum] = ci;
                    //增加修改列表
                    Param.ModifyListAdd($"Calib{boardNum}", $"Pose{poseID}_Y", demarcateY);
                    param_board_demarcateY_TextBox.Text = Param.CalibList[param_board_no_ComboBox.SelectedIndex].poseInfo.poseDatas[poseID].y.ToString();

                    //Param.IniWrite($"Calib{boardNum}", "Pose_Y", demarcateY);
                }
                else
                {
                    ReadyToSaveParam(false);

                    if (param_board_no_ComboBox != null && param_board_no_ComboBox.SelectedIndex > -1)
                    {
                        param_board_demarcateY_TextBox.Text = Param.CalibList[param_board_no_ComboBox.SelectedIndex].poseInfo.poseDatas[poseID].y.ToString("F3");
                    }
                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }
        private void param_board_demarcateZ_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_board_demarcateZ_TextBox.Text == "")
                {
                    return;
                }
                if (param_board_no_ComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请先选择标记板ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    return;
                }
                int boardNum = param_board_no_ComboBox.SelectedIndex;
                int poseID = param_board_pose_id_combobox.SelectedIndex;
                string demarcateX = this.param_board_demarcateX_TextBox.Text;
                string demarcateY = this.param_board_demarcateY_TextBox.Text;
                string demarcateZ = this.param_board_demarcateZ_TextBox.Text;
                string title = "标定Z参数";

                if (Param.Estimate("float", ref title, demarcateZ, -2000, 2000))
                {
                    ReadyToSaveParam(true);

                    Calib_Info ci = Param.CalibList[boardNum];

                    PoseData temp = new PoseData();
                    temp.x = Convert.ToDouble(demarcateX);
                    temp.y = Convert.ToDouble(demarcateY);
                    temp.z = Convert.ToDouble(demarcateZ);

                    ci.poseInfo.poseDatas[poseID] = temp;

                    //ci.PoseZ = Convert.ToDouble(demarcateZ);
                    Param.CalibList[boardNum] = ci;
                    //增加修改列表
                    Param.ModifyListAdd($"Calib{boardNum}", $"Pose{poseID}_Z", demarcateZ);
                    param_board_demarcateZ_TextBox.Text = Param.CalibList[param_board_no_ComboBox.SelectedIndex].poseInfo.poseDatas[poseID].z.ToString();

                    //Param.IniWrite($"Calib{boardNum}", "Pose_Z", demarcateZ);
                }
                else
                {
                    ReadyToSaveParam(false);

                    if (param_board_no_ComboBox != null && param_board_no_ComboBox.SelectedIndex > -1)
                    {
                        param_board_demarcateZ_TextBox.Text = Param.CalibList[param_board_no_ComboBox.SelectedIndex].poseInfo.poseDatas[poseID].z.ToString("F3");
                    }
                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_board_demarcate_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_board_demarcate_combobox.SelectedItem == null)
                {
                    return;
                }
                int boardNum = param_board_no_ComboBox.SelectedIndex;
                int demarcateNum = this.param_board_demarcate_combobox.SelectedIndex;

                Calib_Info ci = Param.CalibList[boardNum];
                ci.limit = Param.LimitList[demarcateNum];
                Param.CalibList[boardNum] = ci;
                //增加修改列表
                Param.ModifyListAdd($"Calib{boardNum}", "b_Jude", demarcateNum.ToString());

                //Param.IniWrite($"Calib{boardNum}", "b_Jude", this.param_board_demarcate_combobox.SelectedIndex.ToString());

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_total_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit)
                {
                    return;
                }

                ReadyToSaveParam(true);
                var cameraNum = Convert.ToInt32(param_camera_total_ComboBox.SelectedItem);
                Param.CamNum = cameraNum;
                //增加修改列表
                Param.ModifyListAdd("Config", "CamNum", cameraNum.ToString());

                int Cam_Num = Convert.ToInt32(cameraNum);
                if (Cam_Num > 0)
                {
                    Param.CamList.Clear();
                    Param.LoadCameraList(Cam_Num);
                    List<int> Cam_List = new List<int>();
                    for (int i = 0; i < Cam_Num; i++)
                    {
                        Cam_List.Add(i);
                    }

                    this.param_camera_no_ComboBox.ItemsSource = Cam_List;
                    this.param_camera_no_ComboBox.SelectedIndex = 0;
                    List<int> camNumList = new List<int>();
                    for (int j = 0; j < Param.CamNum; j++)
                    {
                        camNumList.Add((j + 1));
                    }
                    this.param_deviation_camera_id_ComboBox.ItemsSource = camNumList;
                    this.param_deviation_camera_id_ComboBox.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_total_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_total_TextBox.Text == null)
                {
                    return;
                }
                string cameraNum = param_camera_total_TextBox.Text;

                string title = "相机总数";

                if (Param.Estimate("int", ref title, cameraNum, 1, 4))
                {
                    param_camera_total_TextBox.Text = int.Parse(cameraNum).ToString();

                    ReadyToSaveParam(true);

                    Param.CamNum = Convert.ToInt32(cameraNum);
                    //增加修改列表
                    Param.ModifyListAdd("Config", "CamNum", cameraNum);

                    //Param.IniWrite("Config", "CamNum", cameraNum);

                    int Cam_Num = Convert.ToInt32(cameraNum);
                    if (Cam_Num > 0)
                    {
                        Param.CamList.Clear();
                        Param.LoadCameraList(Cam_Num);
                        List<int> Cam_List = new List<int>();
                        for (int i = 0; i < Cam_Num; i++)
                        {
                            Cam_List.Add(i);
                        }

                        this.param_camera_no_ComboBox.ItemsSource = Cam_List;
                        this.param_camera_no_ComboBox.SelectedIndex = 0;
                        List<int> camNumList = new List<int>();
                        for (int j = 0; j < Param.CamNum; j++)
                        {
                            camNumList.Add((j + 1));
                        }
                        this.param_deviation_camera_id_ComboBox.ItemsSource = camNumList;
                        this.param_deviation_camera_id_ComboBox.SelectedIndex = 0;
                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_camera_total_TextBox.Text = Param.CamNum.ToString();

                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_no_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_no_ComboBox.SelectedItem == null)
                {
                    return;
                }

                CamInit(this.param_camera_no_ComboBox.SelectedIndex + 1);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_deviation_camera_id_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_camera_id_ComboBox.SelectedItem == null)
                {
                    return;
                }

                Param.DeviationCamID = param_deviation_camera_id_ComboBox.SelectedIndex.ToString();

                Param.ModifyListAdd("Limit", "cameraID", Param.DeviationCamID);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_SN_TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_SN_TextBox.Text == null)
                {
                    return;
                }

                if (this.param_camera_no_ComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请先选择相机ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    return;
                }

                bool isValid = true;
                int renewListBoxCount = param_camera_reNewList_ListBox.Items.Count;
                int selectedCameraNo = param_camera_no_ComboBox.SelectedIndex;

                // 当相机SN与其他的重复时，拒绝修改
                if (Param.CamList.Where((_, i) => i != selectedCameraNo).Any(c => c.CamSn == param_camera_SN_TextBox.Text))
                {
                    MessageBox.Show("相机SN与其他相机重复，请重新输入！", "注意", MessageBoxButton.OK);
                    this.param_camera_SN_TextBox.Text = Param.CamList[selectedCameraNo].CamSn;
                    return;
                }

                // 当相机列表已刷新，且不包含当前选择的SN时，认为当前SN无效
                if (renewListBoxCount > 0)
                {
                    isValid = param_camera_reNewList_ListBox.Items.Contains(param_camera_SN_TextBox.Text);
                }

                if (isValid)
                {
                    if (Param.CamList[this.param_camera_no_ComboBox.SelectedIndex].CamSn != param_camera_SN_TextBox.Text)
                    {
                        string sn = param_camera_SN_TextBox.Text;
                        CamInfo ci = Param.CamList[selectedCameraNo];
                        ci.CamSn = sn;
                        Param.CamList[selectedCameraNo] = ci;

                        //增加修改列表
                        Param.ModifyListAdd($"Cam{selectedCameraNo}", "camera", sn);
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_locateExptime_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_locateExptime_TextBox.Text == null)
                {
                    return;
                }
                string locateExptime = this.param_camera_locateExptime_TextBox.Text;
                string title = "定位识别模式曝光时间";

                if (Param.Estimate("int", ref title, locateExptime, 70, 1088))
                {
                    ReadyToSaveParam(true);

                    if (this.param_camera_no_ComboBox.SelectedItem != null)
                    {
                        //查找选中的相机
                        int seletNum = this.param_camera_no_ComboBox.SelectedIndex;
                        CamInfo ci = Param.CamList[seletNum];
                        ci.Exposure = Convert.ToInt32(locateExptime);
                        Param.CamList[seletNum] = ci;
                        //增加修改列表
                        Param.ModifyListAdd($"Cam{seletNum}", "Exposure", locateExptime);
                        param_camera_locateExptime_TextBox.Text = int.Parse(locateExptime).ToString();
                        //Param.IniWrite($"Cam{param_camera_no_ComboBox.SelectedIndex}", "Exposure", locateExptime);
                    }
                    else
                    {
                        MessageBox.Show("请先选择相机ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    if (param_camera_no_ComboBox != null && param_camera_no_ComboBox.SelectedIndex > -1)
                    {
                        param_camera_locateExptime_TextBox.Text = Param.CamList[param_camera_no_ComboBox.SelectedIndex].Exposure.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_locategain_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_locategain_TextBox.Text == null)
                {
                    return;
                }

                string gain = this.param_camera_locategain_TextBox.Text;
                string title = "定位识别模式增益";

                if (Param.Estimate("int", ref title, gain, -1, 255))
                {
                    ReadyToSaveParam(true);

                    if (this.param_camera_no_ComboBox.SelectedItem != null)
                    {
                        //查找选中的相机
                        int seletNum = this.param_camera_no_ComboBox.SelectedIndex;
                        CamInfo ci = Param.CamList[seletNum];
                        ci.GainValue = Convert.ToInt32(gain);
                        Param.CamList[seletNum] = ci;
                        //增加修改列表
                        Param.ModifyListAdd($"Cam{seletNum}", "GainValue", gain);
                        param_camera_locategain_TextBox.Text = int.Parse(gain).ToString();
                        //Param.IniWrite($"Cam{param_camera_no_ComboBox.SelectedIndex}", "GainValue", gain);
                    }
                    else
                    {
                        MessageBox.Show("请先选择相机ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    if (param_camera_no_ComboBox != null && param_camera_no_ComboBox.SelectedIndex > -1)
                    {
                        param_camera_locategain_TextBox.Text = Param.CamList[param_camera_no_ComboBox.SelectedIndex].GainValue.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_locateAnaloggain_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_locateAnaloggain_TextBox.Text == null)
                {
                    return;
                }
                string analoggain = this.param_camera_locateAnaloggain_TextBox.Text;
                string title = "定位识别模式模拟增益";

                if (Param.Estimate("int", ref title, analoggain, -1, 3))
                {
                    ReadyToSaveParam(true);

                    if (this.param_camera_no_ComboBox.SelectedItem != null)
                    {
                        //查找选中的相机
                        int seletNum = this.param_camera_no_ComboBox.SelectedIndex;
                        CamInfo ci = Param.CamList[seletNum];
                        ci.AlogGain = Convert.ToInt32(analoggain);
                        Param.CamList[seletNum] = ci;
                        //增加修改列表
                        Param.ModifyListAdd($"Cam{seletNum}", "AlogGain", analoggain);
                        param_camera_locateAnaloggain_TextBox.Text = int.Parse(analoggain).ToString();
                        //Param.IniWrite($"Cam{param_camera_no_ComboBox.SelectedIndex}", "AlogGain", analoggain);
                    }
                    else
                    {
                        MessageBox.Show("请先选择相机ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    if (param_camera_no_ComboBox != null && param_camera_no_ComboBox.SelectedIndex > -1)
                    {
                        param_camera_locateAnaloggain_TextBox.Text = Param.CamList[param_camera_no_ComboBox.SelectedIndex].AlogGain.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_TextBox_MouseDoubleClick(object sender, RoutedEventArgs e)
        {
            TextBox? box = sender as TextBox;
            box.Focus();
            box.Select(box.Text.Length, 0);
        }
        private void param_camera_devExptime_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_devExptime_TextBox.Text == null)
                {
                    return;
                }
                string devExptime = this.param_camera_devExptime_TextBox.Text;
                string title = "来料偏差模式曝光时间";

                if (Param.Estimate("int", ref title, devExptime, 70, 1088))
                {
                    ReadyToSaveParam(true);

                    if (this.param_camera_no_ComboBox.SelectedItem != null)
                    {
                        //查找选中的相机
                        int seletNum = this.param_camera_no_ComboBox.SelectedIndex;
                        CamInfo ci = Param.CamList[seletNum];
                        ci.Depth_Exp = Convert.ToInt32(devExptime);
                        Param.CamList[seletNum] = ci;
                        //增加修改列表
                        Param.ModifyListAdd($"Cam{seletNum}", "Depth_Exp", devExptime);
                        param_camera_devExptime_TextBox.Text = int.Parse(devExptime).ToString();
                        //Param.IniWrite($"Cam{param_camera_no_ComboBox.SelectedIndex}", "Depth_Exp", devExptime);
                    }
                    else
                    {
                        MessageBox.Show("请先选择相机ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    if (param_camera_no_ComboBox != null && param_camera_no_ComboBox.SelectedIndex > -1)
                    {
                        param_camera_devExptime_TextBox.Text = Param.CamList[param_camera_no_ComboBox.SelectedIndex].Depth_Exp.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_devgain_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_devgain_TextBox.Text == null)
                {
                    return;
                }
                string devgain = this.param_camera_devgain_TextBox.Text;
                string title = "来料偏差模式增益";

                if (Param.Estimate("int", ref title, devgain, -1, 255))
                {
                    ReadyToSaveParam(true);

                    if (this.param_camera_no_ComboBox.SelectedItem != null)
                    {
                        //Param.IniWrite($"Cam{param_camera_no_ComboBox.SelectedIndex}", "Depth_Gain", devgain);
                        //查找
                        int seletNum = this.param_camera_no_ComboBox.SelectedIndex;
                        CamInfo ci = Param.CamList[seletNum];
                        ci.Depth_Gain = Convert.ToInt32(devgain);
                        Param.CamList[seletNum] = ci;
                        //增加修改列表
                        Param.ModifyListAdd($"Cam{seletNum}", "Depth_Gain", devgain);
                        param_camera_devgain_TextBox.Text = int.Parse(devgain).ToString();

                    }
                    else
                    {
                        MessageBox.Show("请先选择相机ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    if (param_camera_no_ComboBox != null && param_camera_no_ComboBox.SelectedIndex > -1)
                    {
                        param_camera_devgain_TextBox.Text = Param.CamList[param_camera_no_ComboBox.SelectedIndex].Depth_Gain.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_devAnaloggain_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_devAnaloggain_TextBox.Text == null)
                {
                    return;
                }

                string devAnaloggain = this.param_camera_devAnaloggain_TextBox.Text;
                string title = "来料偏差模式模拟增益";

                if (Param.Estimate("int", ref title, devAnaloggain, -1, 3))
                {
                    ReadyToSaveParam(true);

                    if (this.param_camera_no_ComboBox.SelectedItem != null)
                    {
                        //Param.IniWrite($"Cam{param_camera_no_ComboBox.SelectedIndex}", "Depth_Gain", devgain);
                        //查找
                        int seletNum = this.param_camera_no_ComboBox.SelectedIndex;
                        CamInfo ci = Param.CamList[seletNum];
                        ci.Depth_AlogGain = Convert.ToInt32(devAnaloggain);
                        Param.CamList[seletNum] = ci;
                        //增加修改列表
                        Param.ModifyListAdd($"Cam{seletNum}", "Depth_AlogGain", devAnaloggain);
                        param_camera_devAnaloggain_TextBox.Text = int.Parse(devAnaloggain).ToString();

                    }
                    else
                    {
                        MessageBox.Show("请先选择相机ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    if (param_camera_no_ComboBox != null && param_camera_no_ComboBox.SelectedIndex > -1)
                    {
                        param_camera_devAnaloggain_TextBox.Text = Param.CamList[param_camera_no_ComboBox.SelectedIndex].Depth_AlogGain.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_colorExptime_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_colorExptime_TextBox.Text == null)
                {
                    return;
                }
                string colorExptime = this.param_camera_colorExptime_TextBox.Text;
                string title = "Color曝光时间";

                if (Param.Estimate("int", ref title, colorExptime, 0, 66600))
                {
                    ReadyToSaveParam(true);

                    if (this.param_camera_no_ComboBox.SelectedItem != null)
                    {
                        //查找选中的相机
                        int seletNum = this.param_camera_no_ComboBox.SelectedIndex;
                        CamInfo ci = Param.CamList[seletNum];
                        ci.Color_Exp = Convert.ToInt32(colorExptime);
                        Param.CamList[seletNum] = ci;
                        //增加修改列表
                        Param.ModifyListAdd($"Cam{seletNum}", "Color_Exp", colorExptime);
                        param_camera_colorExptime_TextBox.Text = int.Parse(colorExptime).ToString();
                    }
                    else
                    {
                        MessageBox.Show("请先选择相机ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    if (param_camera_no_ComboBox != null && param_camera_no_ComboBox.SelectedIndex > -1)
                    {
                        param_camera_colorExptime_TextBox.Text = Param.CamList[param_camera_no_ComboBox.SelectedIndex].Color_Exp.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_colorRGain_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_colorRGain_TextBox.Text == null)
                {
                    return;
                }
                string colorRgain = this.param_camera_colorRGain_TextBox.Text;
                string title = "Color图像R增益";

                if (Param.Estimate("int", ref title, colorRgain, -1, 255))
                {
                    ReadyToSaveParam(true);

                    if (this.param_camera_no_ComboBox.SelectedItem != null)
                    {
                        //查找
                        int seletNum = this.param_camera_no_ComboBox.SelectedIndex;
                        CamInfo ci = Param.CamList[seletNum];
                        ci.Color_R_Gain = Convert.ToInt32(colorRgain);
                        Param.CamList[seletNum] = ci;
                        //增加修改列表
                        Param.ModifyListAdd($"Cam{seletNum}", "Color_R_Gain", colorRgain);
                        param_camera_colorRGain_TextBox.Text = int.Parse(colorRgain).ToString();

                    }
                    else
                    {
                        MessageBox.Show("请先选择相机ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    if (param_camera_no_ComboBox != null && param_camera_no_ComboBox.SelectedIndex > -1)
                    {
                        param_camera_colorRGain_TextBox.Text = Param.CamList[param_camera_no_ComboBox.SelectedIndex].Color_R_Gain.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_colorGGain_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_colorGGain_TextBox.Text == null)
                {
                    return;
                }
                string colorGgain = this.param_camera_colorGGain_TextBox.Text;
                string title = "Color图像G增益";

                if (Param.Estimate("int", ref title, colorGgain, -1, 255))
                {
                    ReadyToSaveParam(true);

                    if (this.param_camera_no_ComboBox.SelectedItem != null)
                    {
                        //查找
                        int seletNum = this.param_camera_no_ComboBox.SelectedIndex;
                        CamInfo ci = Param.CamList[seletNum];
                        ci.Color_G_Gain = Convert.ToInt32(colorGgain);
                        Param.CamList[seletNum] = ci;
                        //增加修改列表
                        Param.ModifyListAdd($"Cam{seletNum}", "Color_G_Gain", colorGgain);
                        param_camera_colorGGain_TextBox.Text = int.Parse(colorGgain).ToString();

                    }
                    else
                    {
                        MessageBox.Show("请先选择相机ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    if (param_camera_no_ComboBox != null && param_camera_no_ComboBox.SelectedIndex > -1)
                    {
                        param_camera_colorGGain_TextBox.Text = Param.CamList[param_camera_no_ComboBox.SelectedIndex].Color_G_Gain.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_colorBGain_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_colorBGain_TextBox.Text == null)
                {
                    return;
                }
                string colorBgain = this.param_camera_colorBGain_TextBox.Text;
                string title = "Color图像B增益";

                if (Param.Estimate("int", ref title, colorBgain, -1, 255))
                {
                    ReadyToSaveParam(true);

                    if (this.param_camera_no_ComboBox.SelectedItem != null)
                    {
                        //查找
                        int seletNum = this.param_camera_no_ComboBox.SelectedIndex;
                        CamInfo ci = Param.CamList[seletNum];
                        ci.Color_B_Gain = Convert.ToInt32(colorBgain);
                        Param.CamList[seletNum] = ci;
                        //增加修改列表
                        Param.ModifyListAdd($"Cam{seletNum}", "Color_B_Gain", colorBgain);
                        param_camera_colorBGain_TextBox.Text = int.Parse(colorBgain).ToString();

                    }
                    else
                    {
                        MessageBox.Show("请先选择相机ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    if (param_camera_no_ComboBox != null && param_camera_no_ComboBox.SelectedIndex > -1)
                    {
                        param_camera_colorBGain_TextBox.Text = Param.CamList[param_camera_no_ComboBox.SelectedIndex].Color_B_Gain.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_colorAnaloggain_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_colorAnaloggain_TextBox.Text == null)
                {
                    return;
                }

                string colorAnaloggain = this.param_camera_colorAnaloggain_TextBox.Text;
                string title = "Color图像模拟增益";

                if (Param.Estimate("int", ref title, colorAnaloggain, -1, 65535))
                {
                    ReadyToSaveParam(true);

                    if (this.param_camera_no_ComboBox.SelectedItem != null)
                    {
                        //查找
                        int seletNum = this.param_camera_no_ComboBox.SelectedIndex;
                        CamInfo ci = Param.CamList[seletNum];
                        ci.Color_AlogGain = Convert.ToInt32(colorAnaloggain);
                        Param.CamList[seletNum] = ci;
                        //增加修改列表
                        Param.ModifyListAdd($"Cam{seletNum}", "Color_AlogGain", colorAnaloggain);
                        param_camera_colorAnaloggain_TextBox.Text = int.Parse(colorAnaloggain).ToString();
                    }
                    else
                    {
                        MessageBox.Show("请先选择相机ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    if (param_camera_no_ComboBox != null && param_camera_no_ComboBox.SelectedIndex > -1)
                    {
                        param_camera_colorAnaloggain_TextBox.Text = Param.CamList[param_camera_no_ComboBox.SelectedIndex].Color_AlogGain.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        bool board_gunno_showmessagebox = true;
        //电枪总数
        private void param_gun_total_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_gun_total_TextBox.Text == null)
                {
                    return;
                }
                string gunNum = this.param_gun_total_TextBox.Text;
                string title = "电枪总数";

                if (Param.Estimate("int", ref title, gunNum, 1, 4))
                {
                    ReadyToSaveParam(true);
                    param_gun_total_TextBox.Text = int.Parse(gunNum).ToString();

                    if (Param.GunNum.ToString() != gunNum)
                    {
                        //
                        //if (Param.GunNum < Convert.ToInt32(gunNum))
                        {
                            Param.ReLoadGunList(Convert.ToInt32(gunNum));

                            Param.GunCommList.Clear();
                            for (int i = 0; i < Param.GunList.Count; i++)
                            {
                                Param.GunCommList.Add(new GunInstance(Param.GunList[i]));
                            }
                        }

                        Param.GunNum = Convert.ToInt32(gunNum);
                        Param.ModifyListAdd("Config", "GunNum", gunNum);

                        //当前选中的电枪号
                        int seletedGunNum = param_gun_gunno_ComboBox.SelectedIndex;

                        if (Param.GunNum != 0)
                        {
                            List<int> list = new List<int>();
                            for (int i = 0; i < Param.GunNum; i++)
                            {
                                list.Add(i + 1);
                            }
                            param_gun_gunno_ComboBox.ItemsSource = list;

                            //如果修改之前选中的电枪号大于现在的电枪总数
                            if (param_gun_gunno_ComboBox.Items.Count > 0 && seletedGunNum >= Param.GunNum)
                            {
                                param_gun_gunno_ComboBox.SelectedIndex = 0;
                            }

                            //标记版电枪comboBox
                            int boardSelectGunNum = param_board_gunno_ComboBox.SelectedIndex;
                            param_board_gunno_ComboBox.ItemsSource = list;
                            //如果修改之前选中的电枪号大于现在的电枪总数
                            if (param_board_gunno_ComboBox.Items.Count > 0 && boardSelectGunNum >= Param.GunNum)
                            {
                                board_gunno_showmessagebox = false;
                                param_board_gunno_ComboBox.SelectedIndex = 0;
                                //增加修改记录
                                Param.ModifyListAdd($"Calib{param_board_no_ComboBox.SelectedIndex}", "GunID", "0");
                            }
                            for (int i = 0; i < Param.CalibList.Count; i++)
                            {
                                if (Param.CalibList[i].GunID >= Param.GunNum)
                                {
                                    Calib_Info ci = Param.CalibList[i];
                                    ci.GunID = 0;
                                    Param.CalibList[i] = ci;
                                    Param.ModifyListAdd($"Calib{i}", "GunID", "0");
                                }
                            }
                        }
                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_gun_total_TextBox.Text = Param.GunNum.ToString();

                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //电枪选择
        private void param_gun_gunno_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_gun_gunno_ComboBox.SelectedValue == null)
                {
                    return;
                }

                int gunSelect = this.param_gun_gunno_ComboBox.SelectedIndex;

                this.param_gun_type_combobox.SelectedIndex = GlobalData.GunTypeList.IndexOf(Param.GunList[gunSelect].Type);
                this.param_gun_commumethod_combobox.SelectedIndex = Param.CommuMethodList.IndexOf(Param.GunList[gunSelect].Mode);
                this.param_gun_port_textbox.Text = Param.GunList[gunSelect].Port.ToString();
                this.param_gun_serial_combobox.SelectedIndex = Param.SerialPortList.IndexOf(Param.GunList[gunSelect].Str_Com);
                this.param_gun_baudrate_combobox.SelectedIndex = Param.BaudRateList.IndexOf(Param.GunList[gunSelect].Str_Baud);
                this.param_gun_ip_textbox.Text = Param.GunList[gunSelect].Str_IP;
                //this.param_gun_psetnu_TextBox.Text = Param.GunList[gunSelect].P_Set.ToString();
                //this.param_gun_psetnu_ComboBox.SelectedItem = Param.GunList[gunSelect].P_Set.ToString();
                this.param_gun_colorbox_ComboBox.SelectedItem = Param.GunList[gunSelect].Color_box.ToString();

                SetGunRelItemsStatus();
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //电枪型号
        private void param_gun_type_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_gun_type_combobox.SelectedValue == null)
                {
                    return;
                }

                if (this.param_gun_gunno_ComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请先选择电枪ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    return;
                }


                //电枪ID
                int gunSelect = this.param_gun_gunno_ComboBox.SelectedIndex;
                //电枪型号ID
                int gunTypeId = this.param_gun_type_combobox.SelectedIndex;

                string param = $"Gun{gunSelect}";
                TsLib.Gun_Info g = Param.GunList[gunSelect];
                g.Type = GlobalData.GunTypeList[gunTypeId];
                Param.GunList[gunSelect] = g;
                this.param_GunDoOffset_WrapPanel.Visibility = GunInstance.IsSupportGunOffset(Param.GunList[gunSelect].Type) ? Visibility.Visible : Visibility.Collapsed;
                //修改记录
                Param.ModifyListAdd(param, "Gun", GlobalData.GunTypeList[gunTypeId]);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_gun_colorbox_TextBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_gun_colorbox_ComboBox.SelectedItem == null)
                {
                    return;
                }

                int gunSelect = this.param_gun_gunno_ComboBox.SelectedIndex;
                int i = param_gun_colorbox_ComboBox.SelectedIndex;
                Param.gunStateColor = Param.GunStateColorList[i];
                string param = $"Gun{gunSelect}";

                Param.ModifyListAdd(param, "GunColorbox", Param.gunStateColor);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void GunCommChange(bool com, int i)
        {
            try
            {
                string param = $"Gun{i}";
                if (Param.GunList.Count > 0)
                {
                    try
                    {
                        this.param_gun_serial_combobox.SelectedIndex = Param.SerialPortList.IndexOf(Param.GunList[i].Str_Com);//串口号
                        this.param_gun_baudrate_combobox.SelectedIndex = Param.BaudRateList.IndexOf(Param.GunList[i].Str_Baud);//波特率

                        //this.param_gun_psetnu_ComboBox.ItemsSource = Param.GetPsetListByID(i);
                        //this.param_gun_psetnu_ComboBox.SelectedItem = Param.GunList[i].P_Set == 0 ? "" : Param.GunList[i].P_Set.ToString();//PSetNum

                        this.param_gun_ip_textbox.Text = Param.GunList[i].Str_IP;//IP  
                        this.param_gun_port_textbox.Text = Param.GunList[i].Port == 0 ? "" : Param.GunList[i].Port.ToString();//端口号
                    }
                    catch
                    {
                        LogHelper.Event_LogShow("INI电枪数据有误", LogLevel.Error);
                    }

                }
                if (com)
                {
                    this.param_gun_serial_combobox.IsEnabled = true;
                    this.param_gun_baudrate_combobox.IsEnabled = true;
                    param_gun_comIOPoint.Visibility = Visibility.Visible;
                    //this.param_gun_psetnu_comboBox.Text = "";
                    //修改记录
                    //Param.ModifyListAdd(param, "P_Set", "");  
                    //this.param_gun_psetnu_ComboBox.IsEnabled = false;
                    //this.param_gun_IP_TextBox.Text = "";
                    //修改记录
                    //Param.ModifyListAdd(param, "IP", "");
                    this.param_gun_ip_textbox.IsEnabled = false;
                    //this.param_gun_port_TextBox.Text = "";
                    //修改记录
                    //Param.ModifyListAdd(param, "Port", "");
                    this.param_gun_port_textbox.IsEnabled = false;
                    this.param_gun_trigger_checker.IsEnabled = false;

                    //this.param_gun_serial_combobox.SelectedIndex = Param.SerialPortList.IndexOf(Param.GunList[i].Str_Com);//串口号
                    //this.param_gun_baudrate_combobox.SelectedIndex = Param.BaudRateList.IndexOf(Param.GunList[i].Str_Baud);//波特率
                }
                else
                {
                    this.param_gun_ip_textbox.IsEnabled = true;
                    //this.param_gun_psetnu_ComboBox.IsEnabled = true;
                    this.param_gun_port_textbox.IsEnabled = true;
                    this.param_gun_trigger_checker.IsEnabled = true;

                    // this.param_gun_psetnu_ComboBox.ItemsSource = Param.GetPsetListByID(i);
                    //if (Param.GunCommList[i].GetPsetList().Count() != 0)
                    //{
                    //    this.param_gun_psetnu_ComboBox.ItemsSource = Param.GunCommList[i].GetPsetList();
                    //}
                    //else
                    //{
                    //    if (Param.GunList[i].P_Set != 0)
                    //    {
                    //        this.param_gun_psetnu_ComboBox.Items.Clear();

                    //        for (int n = 0; n < Param.GunList[i].P_Set; n++)
                    //        {
                    //           this.param_gun_psetnu_ComboBox.Items.Add((n + 1).ToString());
                    //           //_viewModel.TechPageViewModel.TechParamsViewModel.ModelList?.Add((n + 1).ToString());
                    //        }

                    //        this.param_gun_psetnu_ComboBox.Text = this.param_gun_psetnu_ComboBox.Items.Count.ToString();
                    //    }
                    //}
                    //this.param_gun_psetnu_ComboBox.SelectedItem = Param.GunList[i].P_Set == 0 ? "" : Param.GunList[i].P_Set.ToString();//PSetNum

                    //this.param_gun_IP_TextBox.Text = Param.GunList[i].Str_IP;//IP  
                    //this.param_gun_port_TextBox.Text = Param.GunList[i].Port == 0 ? "" : Param.GunList[i].Port.ToString();//端口号
                    //this.param_gun_serial_combobox.Text = "";
                    this.param_gun_serial_label.IsEnabled = false;
                    this.param_gun_serial_combobox.IsEnabled = false;
                    //Param.ModifyListAdd(param, "Com", "");

                    // this.param_gun_baudrate_combobox.Text = "";
                    this.param_gun_baudrate_label.IsEnabled = false;
                    this.param_gun_baudrate_combobox.IsEnabled = false;
                    //Param.ModifyListAdd(param, "Baud", "");
                    param_gun_comIOPoint.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }

        }

        //电枪通讯方式
        private void param_gun_commumethod_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_gun_commumethod_combobox.SelectedValue == null)
                {
                    return;
                }

                if (this.param_gun_gunno_ComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请先选择电枪ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    return;
                }


                //电枪ID
                int gunSelect = this.param_gun_gunno_ComboBox.SelectedIndex;
                //通讯方式ID
                int commId = this.param_gun_commumethod_combobox.SelectedIndex;
                //
                GunCommChange(commId == 1 ? true : false, gunSelect);

                string comMethod = Param.CommuMethodList[commId];

                string param = $"Gun{gunSelect}";
                TsLib.Gun_Info g = Param.GunList[gunSelect];
                g.Mode = comMethod;

                Param.GunList[gunSelect] = g;

                //修改记录
                Param.ModifyListAdd(param, "Mode", comMethod);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_gun_port_TextBox_TextChanged(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_gun_port_textbox.Text == "")
                {
                    return;
                }

                if (this.param_gun_gunno_ComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请先选择电枪ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    return;
                }

                //电枪ID
                int gunSelect = this.param_gun_gunno_ComboBox.SelectedIndex;
                //端口号
                string port = param_gun_port_textbox.Text;
                string msg = "电枪端口号";

                if (!Param.Estimate("int", ref msg, port, 0, 65535))
                {
                    ReadyToSaveParam(false);
                    param_gun_port_textbox.Text = Param.GunList[gunSelect].Port.ToString();
                    return;
                }

                if (!Param.EstimateInt(ref msg, port))
                {
                    ReadyToSaveParam(false);
                    param_gun_port_textbox.Text = Param.GunList[gunSelect].Port.ToString();
                    return;
                }

                string param = $"Gun{gunSelect}";
                TsLib.Gun_Info g = Param.GunList[gunSelect];
                g.Port = Convert.ToInt32(port);
                Param.GunList[gunSelect] = g;

                //修改记录
                Param.ModifyListAdd(param, "Port", port);
                ReadyToSaveParam(true);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //串口号
        private void param_gun_serial_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_gun_serial_combobox.SelectedItem == null)
                {
                    return;
                }

                if (this.param_gun_gunno_ComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请先选择电枪ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    return;
                }

                //电枪ID
                int gunSelect = this.param_gun_gunno_ComboBox.SelectedIndex;
                //串口号
                int sericalNum = param_gun_serial_combobox.SelectedIndex;
                string sericalName = Param.SerialPortList[sericalNum];


                string param = $"Gun{gunSelect}";
                TsLib.Gun_Info g = Param.GunList[gunSelect];
                g.Str_Com = sericalName;
                Param.GunList[gunSelect] = g;

                //修改记录
                Param.ModifyListAdd(param, "Com", sericalName);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //波特率
        private void param_gun_baudrate_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_gun_serial_combobox.SelectedItem == null)
                {
                    return;
                }

                if (this.param_gun_gunno_ComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请先选择电枪ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    return;
                }

                //电枪ID
                int gunSelect = this.param_gun_gunno_ComboBox.SelectedIndex;
                //波特率
                int baudrate = param_gun_baudrate_combobox.SelectedIndex;
                string baudrateName = Param.BaudRateList[baudrate];

                string param = $"Gun{gunSelect}";
                TsLib.Gun_Info g = Param.GunList[gunSelect];
                g.Str_Baud = baudrateName;
                Param.GunList[gunSelect] = g;

                //修改记录
                Param.ModifyListAdd(param, "Baud", baudrateName);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //IP
        private void param_gun_IP_TextBox_TextChanged(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_gun_ip_textbox.Text == "")
                {
                    return;
                }

                if (this.param_gun_gunno_ComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请先选择电枪ID号，再进行设置！", "注意", MessageBoxButton.OK);
                    return;
                }

                //电枪ID
                int gunSelect = this.param_gun_gunno_ComboBox.SelectedIndex;
                //ip
                string ip = param_gun_ip_textbox.Text;
                IPAddress address;
                if (IPAddress.TryParse(ip, out address))
                {
                    string param = $"Gun{gunSelect}";
                    TsLib.Gun_Info g = Param.GunList[gunSelect];
                    g.Str_IP = ip;
                    Param.GunList[gunSelect] = g;

                    //修改记录
                    Param.ModifyListAdd(param, "IP", ip);
                    ReadyToSaveParam(true);
                }
                else
                {
                    MessageBox.Show("电枪IP:非法输入，请重新输入");
                    ReadyToSaveParam(false);
                    this.param_gun_ip_textbox.Text = Param.GunList[gunSelect].Str_IP;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //轮廓阈值系数
        private void param_locate_hthreshold_coef_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_hthreshold_coef_TextBox.Text == "")
                {
                    return;
                }
                //轮廓阈值系数
                string hthreshold = param_locate_hthreshold_coef_TextBox.Text;

                string title = "轮廓阈值系数";

                if (Param.Estimate("float", ref title, hthreshold, 0, 1))
                {
                    ReadyToSaveParam(true);

                    Param.calib_Pram.ThreshValue_H = float.Parse(hthreshold);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "threshValue_H", hthreshold);
                    param_locate_hthreshold_coef_TextBox.Text = Param.calib_Pram.ThreshValue_H.ToString();

                }
                else
                {
                    ReadyToSaveParam(false);
                    param_locate_hthreshold_coef_TextBox.Text = Param.calib_Pram.ThreshValue_H.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //最小轮廓阈值
        private void param_locate_hthreshold_min_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_hthreshold_min_TextBox.Text == "")
                {
                    return;
                }

                //最小轮廓阈值
                string hthreshold_min = param_locate_hthreshold_min_TextBox.Text;
                string title = "最小轮廓阈值";

                if (Param.Estimate("int", ref title, hthreshold_min, 0, 255))
                {
                    ReadyToSaveParam(true);

                    Param.calib_Pram.ThreshValue_H_MIN = Convert.ToInt32(hthreshold_min);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "threshValue_H_MIN", hthreshold_min);
                    param_locate_hthreshold_min_TextBox.Text = Param.calib_Pram.ThreshValue_H_MIN.ToString();
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_locate_hthreshold_min_TextBox.Text = Param.calib_Pram.ThreshValue_H_MIN.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //低阈值参数
        private void param_locate_lthreshold_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_lthreshold_TextBox.Text == "")
                {
                    return;
                }
                //低阈值参数
                string lthreshold = param_locate_lthreshold_TextBox.Text;

                string title = "点分割阈值";

                if (Param.Estimate("int", ref title, lthreshold, 0, 255))
                {
                    param_locate_lthreshold_TextBox.Text = int.Parse(lthreshold).ToString();

                    ReadyToSaveParam(true);

                    Param.calib_Pram.ThreshValue_L = Convert.ToInt32(lthreshold);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "threshValue_L", lthreshold);
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_locate_lthreshold_TextBox.Text = Param.calib_Pram.ThreshValue_L.ToString();

                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //圆度参数
        private void param_locate_roundness_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_roundness_TextBox.Text == "")
                {
                    return;
                }
                //圆度参数                
                string roundness = param_locate_roundness_TextBox.Text;

                string title = "圆度参数";

                if (Param.Estimate("float", ref title, roundness, 0, 1))
                {
                    ReadyToSaveParam(true);

                    Param.calib_Pram.Round = float.Parse(roundness);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "Round", roundness);
                    param_locate_roundness_TextBox.Text = Param.calib_Pram.Round.ToString();
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_locate_roundness_TextBox.Text = Param.calib_Pram.Round.ToString();

                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }

        }

        //拟合误差参数
        private void param_locate_fitDeviation_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_fitDeviation_TextBox.Text == "")
                {
                    return;
                }
                //拟合误差参数
                string fitDeviation = param_locate_fitDeviation_TextBox.Text;

                string title = "拟合误差参数";

                if (Param.Estimate("float", ref title, fitDeviation, 1, 10))
                {
                    ReadyToSaveParam(true);

                    Param.calib_Pram.Radius = float.Parse(fitDeviation);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "Radius", fitDeviation);
                    param_locate_fitDeviation_TextBox.Text = Param.calib_Pram.Radius.ToString();
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_locate_fitDeviation_TextBox.Text = Param.calib_Pram.Radius.ToString();

                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //查询误差参数
        private void param_locate_selectDeviation_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_selectDeviation_TextBox.Text == "")
                {
                    return;
                }
                //查询误差参数
                string selectDeviation = param_locate_selectDeviation_TextBox.Text;

                string title = "点排序误差";

                if (Param.Estimate("int", ref title, selectDeviation, 1, 10))
                {
                    param_locate_selectDeviation_TextBox.Text = int.Parse(selectDeviation).ToString();

                    ReadyToSaveParam(true);

                    Param.calib_Pram.Find = Convert.ToInt32(selectDeviation);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "Find", selectDeviation);
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_locate_selectDeviation_TextBox.Text = Param.calib_Pram.Find.ToString();

                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //Delta值
        private void param_locate_grayScaleDeviation_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_grayScaleDeviation_TextBox.Text == "")
                {
                    return;
                }
                //Delta值
                string grayScaleDeviation = param_locate_grayScaleDeviation_TextBox.Text;

                string title = "RGB灰度阈值";

                if (Param.Estimate("int", ref title, grayScaleDeviation, 1, 200))
                {
                    param_locate_grayScaleDeviation_TextBox.Text = int.Parse(grayScaleDeviation).ToString();

                    ReadyToSaveParam(true);

                    Param.calib_Pram.Delta = Convert.ToInt32(grayScaleDeviation);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "Delta", grayScaleDeviation);
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_locate_grayScaleDeviation_TextBox.Text = Param.calib_Pram.Delta.ToString();

                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //轮廓面积参数
        private void param_locate_contourArea_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_contourArea_TextBox.Text == "")
                {
                    return;
                }
                //轮廓面积参数
                string contourArea = param_locate_contourArea_TextBox.Text;

                string title = "轮廓面积参数";

                if (Param.Estimate("int", ref title, contourArea, 1, 1000))
                {
                    param_locate_contourArea_TextBox.Text = int.Parse(contourArea).ToString();

                    ReadyToSaveParam(true);

                    Param.calib_Pram.Area = Convert.ToInt32(contourArea);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "Area", contourArea);
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_locate_contourArea_TextBox.Text = Param.calib_Pram.Area.ToString();

                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //查找范围参数
        private void param_locate_querySocpe_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_querySocpe_TextBox.Text == "")
                {
                    return;
                }
                //查找范围参数
                string querySocpe = param_locate_querySocpe_TextBox.Text;

                string title = "RGB灰度范围";

                if (Param.Estimate("int", ref title, querySocpe, 1, 10))
                {
                    param_locate_querySocpe_TextBox.Text = int.Parse(querySocpe).ToString();

                    ReadyToSaveParam(true);

                    Param.calib_Pram.Value = Convert.ToInt32(querySocpe);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "Value", querySocpe);
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_locate_querySocpe_TextBox.Text = Param.calib_Pram.Value.ToString();

                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_locate_height_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_height_TextBox.Text == "")
                {
                    return;
                }
                //查找范围参数
                string markBoardHeight = param_locate_height_TextBox.Text;

                string title = "使用高度";

                if (Param.Estimate("int", ref title, markBoardHeight, 1, 10000))
                {
                    param_locate_height_TextBox.Text = int.Parse(markBoardHeight).ToString();

                    ReadyToSaveParam(true);

                    Param.markBoardHeight = Convert.ToInt32(markBoardHeight);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "MarkBoardHeight", markBoardHeight);
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_locate_height_TextBox.Text = Param.markBoardHeight.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_locate_depth_field_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_depth_field_TextBox.Text == "")
                {
                    return;
                }
                //查找范围参数
                string markBoardDepthField = param_locate_depth_field_TextBox.Text;

                string title = "识别高度范围";

                if (Param.Estimate("int", ref title, markBoardDepthField, 200, 500))
                {
                    param_locate_depth_field_TextBox.Text = int.Parse(markBoardDepthField).ToString();

                    ReadyToSaveParam(true);

                    Param.markBoardDepthField = Convert.ToInt32(markBoardDepthField);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "MarkBoardDepthField", markBoardDepthField);
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_locate_depth_field_TextBox.Text = Param.markBoardDepthField.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //扫码枪串口 串口号
        private void param_BarcodeGun_serial_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_BarcodeGun_serial_combobox.SelectedItem == null)
                {
                    return;
                }
                //串口号
                int gunCom = param_BarcodeGun_serial_combobox.SelectedIndex;

                string gunComStr = Param.SerialPortList[gunCom];
                Param.gunSerial.Serial = gunComStr;

                Param.ModifyListAdd("Config", "Com", gunComStr);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //扫码枪串口 波特率
        private void param_BarcodeGun_baudRate_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_BarcodeGun_baudRate_combobox.SelectedItem == null)
                {
                    return;
                }
                //波特率
                int baudRate = param_BarcodeGun_baudRate_combobox.SelectedIndex;

                string baudRateStr = Param.BaudRateList[baudRate];
                Param.gunSerial.BaudRate = Convert.ToInt32(baudRateStr);

                Param.ModifyListAdd("Config", "Baud", baudRateStr);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_BarcodeGun_commumethod_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_BarcodeGun_commumethod_combobox.SelectedItem == null)
                {
                    return;
                }
                //扫码枪通讯方式
                int barcodeGunCommumethod = param_BarcodeGun_commumethod_combobox.SelectedIndex;

                ComEnable(barcodeGunCommumethod == 0 ? true : false);

                Param.barcodeGunCommuMethod = Param.BarcodeGunCommuMethodList[barcodeGunCommumethod];

                Param.ModifyListAdd("Config", "BarcodeGunCommumethod", Param.barcodeGunCommuMethod.ToString());
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //站点名称
        private void param_sys_stationName_TextBox_TextChanged(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_sys_stationName_TextBox.Text == null)
                {
                    return;
                }
                //站点名称
                string stationName = param_sys_stationName_TextBox.Text;

                Param.Station = stationName;

                Param.ModifyListAdd("Config", "station", stationName);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //保存日志
        //private void param_sys_saveLog_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        //{
        //    try
        //    {
        //        if (!isInit || this.param_sys_saveLog_combobox.SelectedItem == null)
        //        {
        //            return;
        //        }
        //        //保存日志
        //        int saveLog = param_sys_saveLog_combobox.SelectedIndex;

        //        Param.IsSaveLog = saveLog == 0 ? true : false; 

        //        Param.ModifyListAdd("Config", "bSaveMsg", saveLog == 0 ? "True" : "False");
        //    }
        //    catch (Exception ex)
        //    {
        //        LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  
        //    }
        //}

        //来料偏差
        private void param_sys_deviation_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_sys_deviation_combobox.SelectedItem == null)
                {
                    return;
                }

                //来料偏差
                int deviation = param_sys_deviation_combobox.SelectedIndex;

                Param.IsDeviation = deviation == 0 ? true : false;

                DeviationEnable(Param.IsDeviation);

                if (DeviationPointEnableflag == false)
                {
                    DeviationPointEnable(false);
                }

                Param.ModifyListAdd("Config", "boffset", deviation == 0 ? "True" : "False");
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void DeviationEnable(bool flag)
        {
            //param_deviation_pointCloud_ComboBox.IsEnabled = flag;
            param_deviation_downsample_param_TextBox.IsEnabled = flag;
            //param_deviation_maxHeight_TextBox.IsEnabled = flag;
            //param_deviation_minHeight_TextBox.IsEnabled = flag;
            param_deviation_deviationMode_combobox.IsEnabled = flag;

            param_deviation_icp_dist_first_TextBox.IsEnabled = flag;
            param_deviation_icp_dist_second_TextBox.IsEnabled = flag;
            param_deviation_icp_estimation_method_ComboBox.IsEnabled = flag;
            param_deviation_icp_relative_fitness_TextBox.IsEnabled = flag;
            param_deviation_icp_relative_rmse_TextBox.IsEnabled = flag;
            param_deviation_icp_max_iteration_TextBox.IsEnabled = flag;
            param_deviation_remove_number_TextBox.IsEnabled = flag;
            param_deviation_first_method_ComboBox.IsEnabled = flag;

            param_deviation_icp_number_ComboBox.IsEnabled = flag;
            param_deviation_ckllpc_param_ComboBox.IsEnabled = flag;

            param_deviation_cluster_ComboBox.IsEnabled = flag;
            DeviationClusterParamEnable(flag);

        }
        bool DeviationPointEnableflag = true;
        private void DeviationPointEnable(bool flag)
        {
            DeviationPointEnableflag = flag;
            //param_deviation_pointCloud_ComboBox.IsEnabled = flag;
            param_deviation_downsample_param_TextBox.IsEnabled = flag;
            //param_deviation_maxHeight_TextBox.IsEnabled = flag;
            //param_deviation_minHeight_TextBox.IsEnabled = flag;
            param_deviation_icp_dist_first_TextBox.IsEnabled = flag;
            param_deviation_icp_dist_second_TextBox.IsEnabled = flag;
            param_deviation_icp_estimation_method_ComboBox.IsEnabled = flag;
            param_deviation_icp_relative_fitness_TextBox.IsEnabled = flag;
            param_deviation_icp_relative_rmse_TextBox.IsEnabled = flag;
            param_deviation_icp_max_iteration_TextBox.IsEnabled = flag;
            param_deviation_remove_number_TextBox.IsEnabled = flag;
            param_deviation_first_method_ComboBox.IsEnabled = flag;
            param_deviation_icp_number_ComboBox.IsEnabled = flag;
            param_deviation_ckllpc_param_ComboBox.IsEnabled = flag;

            param_deviation_cluster_ComboBox.IsEnabled = flag;
            DeviationClusterParamEnable(flag);

        }

        private void DeviationClusterParamEnable(bool flag)
        {
            if (flag)
            {
                param_deviation_epsilon_TextBox.IsEnabled = Param.deviation.IsCluster;
                param_deviation_minpts_TextBox.IsEnabled = Param.deviation.IsCluster;
            }
            else
            {
                param_deviation_epsilon_TextBox.IsEnabled = flag;
                param_deviation_minpts_TextBox.IsEnabled = flag;
            }
        }

        //扫码枪
        //private void param_sys_BarcodeGun_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        //{
        //    try
        //    {
        //        if (!isInit || this.param_sys_BarcodeGun_combobox.SelectedItem == null)
        //        {
        //            return;
        //        }
        //        //扫码枪
        //        int barcodeGun = param_sys_BarcodeGun_combobox.SelectedIndex;

        //        BarcodeGunEnable(barcodeGun == 0 ? true : false);

        //        Param.IsBarcodeGun = barcodeGun == 0 ? true : false; 
        //        HandleBarcodeGunPanelVisibility(Param.triggerMode);

        //        Param.ModifyListAdd("Config", "bComm", barcodeGun == 0 ? "True" : "False");
        //    }
        //    catch (Exception ex)
        //    {
        //        LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  
        //    }
        //}

        private void ComEnable(bool flag)
        {
            param_BarcodeGun_serial_combobox.IsEnabled = flag;
            param_BarcodeGun_baudRate_combobox.IsEnabled = flag;
        }

        private void BarcodeGunEnable(bool flag)
        {
            param_BarcodeGun_commumethod_combobox.IsEnabled = flag;

            if (flag)
            {
                ComEnable(param_BarcodeGun_commumethod_combobox.SelectedIndex == 0 ? true : false);
            }
            else
            {
                ComEnable(false);
            }
        }

        private void param_sys_debug_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (param_sys_debug_checker.IsChecked == true)
            {
                _viewModel.IsDebugMenuVibility = true;
                Param.DebugItem = true;
            }
            else
            {
                Param.DebugItem = false;
                _viewModel.IsDebugMenuVibility = false;
            }

            Param.ModifyListAdd("Config", "bDebug", Param.DebugItem ? "True" : "False");
        }

        private void param_camera_status_filter_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            Param.IsShowCameraStatus = param_camera_status_filter_checker.IsChecked == true;
            Param.ModifyListAdd("Config", "ShowCameraStatus", Param.IsShowCameraStatus ? "True" : "False");
        }

        private void param_debugOption_noControlGun_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (param_debugOption_noControlGun_checker.IsChecked == true)
            {
                Param.NoControlGun = true;
            }
            else
            {
                Param.NoControlGun = false;
            }

            Param.ModifyListAdd("Config", "bNoControlGun", Param.NoControlGun ? "True" : "False");
        }

        private void param_debugOption_noGun_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (param_debugOption_noGun_checker.IsChecked == true)
            {
                Param.NoGunMode = true;
            }
            else
            {
                Param.NoGunMode = false;
            }
            param_debugOption_AutoTeachByGun_checker.IsEnabled = !Param.NoGunMode;
            _viewModel.IsGunTestMenuEnable = !Param.NoGunMode;
            Param.ModifyListAdd("Config", "bNoGunMode", Param.NoGunMode ? "True" : "False");
        }

        private void param_debugOption_outputGunLog_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (param_debugOption_outputGunLog_checker.IsChecked == true)
            {
                Param.OutputGunLog = true;
            }
            else
            {
                Param.OutputGunLog = false;
            }

            Param.ModifyListAdd("Config", "bOutputGunLog", Param.OutputGunLog ? "True" : "False");
        }

        private void param_debugOption_techDoubleCheck_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (param_debugOption_techDoubleCheck_checker.IsChecked == true)
            {
                Param.TechDoubleCheck = true;
            }
            else
            {
                Param.TechDoubleCheck = false;
            }

            Param.ModifyListAdd("Config", "bTechDoubleCheck", Param.TechDoubleCheck ? "True" : "False");
        }

        //投影仪
        private void param_sys_projector_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_sys_projector_combobox.SelectedItem == null)
                {
                    return;
                }
                //投影仪
                int projector = param_sys_projector_combobox.SelectedIndex;

                Param.IsProjector = projector == 0 ? true : false;

                Param.ModifyListAdd("Config", "hasProjector", projector == 0 ? "True" : "False");
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //触发模式
        private void param_sys_triggerMode_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_sys_triggerMode_combobox.SelectedItem == null)
                {
                    return;
                }

                int triggerMode = param_sys_triggerMode_combobox.SelectedIndex;
                string triggerModeStr = Param.TriggerModeList[triggerMode].ToString();

                Param.triggerMode = triggerModeStr;

                Param.GlobalVariableModifyListAdd("Param", "Mode", triggerModeStr);
                //HandleBarcodeGunPanelVisibility(Param.triggerMode);

                SetGunRelItemsStatus();
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        /// <summary>
        /// 根据触发模式显示或隐藏扫码枪相关控件
        /// </summary>
        private void HandleBarcodeGunPanelVisibility(string triggerMode)
        {
            //bool flag = triggerMode == TriggerMode.扫码枪方式.ToString() || triggerMode == TriggerMode.扫码枪脚本方式.ToString();
            bool flag = Param.IsBarcodeGun;
            BarcodeGun_HeaderPanel.Visibility = flag ? Visibility.Visible : Visibility.Collapsed;
            BarcodeGun_Card.Visibility = flag ? Visibility.Visible : Visibility.Collapsed;
            BarcodeGun_ListViewItem.Visibility = flag ? Visibility.Visible : Visibility.Collapsed;
        }

        //标记板类型
        private void param_sys_boardType_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_sys_boardType_combobox.SelectedItem == null)
                {
                    return;
                }

                int boardType = param_sys_boardType_combobox.SelectedIndex;
                string boardTypeStr = Param.BoardTypeList[boardType].ToString();

                Param.boardType = boardTypeStr;

                Param.ModifyListAdd("Config", "boardType", boardTypeStr);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //日志等级
        private void param_sys_logLevel_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_sys_logLevel_combobox.SelectedItem == null)
                {
                    return;
                }

                //日志等级
                int logLevel = param_sys_logLevel_combobox.SelectedIndex;

                if (!Param.LogLevel.Equals(logLevel.ToString()))
                {
                    Param.LogLevel = logLevel.ToString();
                    Param.ModifyListAdd("Config", "LogLevel", logLevel.ToString());
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //锁枪模式选择触发事件
        private void param_sys_lockMode_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_sys_lockMode_combobox.SelectedItem == null)
                {
                    return;
                }

                int lockMode = param_sys_lockMode_combobox.SelectedIndex;

                if (!Param.LockMode.Equals(lockMode.ToString()))
                {
                    Param.LockMode = lockMode.ToString();
                    Param.ModifyListAdd("Config", "LockMode", lockMode.ToString());
                }

                if (lockMode == 1)
                {
                    param_sys_lockMode2_threshold_Label.IsEnabled = true;
                    param_sys_lockMode2_threshold_TextBox.IsEnabled = true;
                }
                else
                {
                    param_sys_lockMode2_threshold_Label.IsEnabled = false;
                    param_sys_lockMode2_threshold_TextBox.IsEnabled = false;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //锁枪模式2 阈值修改触发事件
        private void param_sys_lockMode2_threshold_TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_sys_stationName_TextBox.Text == null)
                {
                    return;
                }

                string lockMode2_threshold = param_sys_lockMode2_threshold_TextBox.Text;
                string title = "锁枪范围";
                if (Param.Estimate("int", ref title, lockMode2_threshold, 0, 100))
                {

                    Param.LockModeThreshold = Convert.ToInt32(lockMode2_threshold);

                    Param.ModifyListAdd("Config", "LockModeThresh", lockMode2_threshold);
                }
                else
                {
                    param_sys_lockMode2_threshold_TextBox.Text = Param.LockModeThreshold.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //来料参数
        private void param_deviation_downsample_param_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_downsample_param_TextBox.Text == "")
                {
                    return;
                }
                //来料参数
                string deviation = param_deviation_downsample_param_TextBox.Text;
                string title = "降采样系数";

                if (Param.Estimate("int", ref title, deviation, 1, 100))
                {
                    param_deviation_downsample_param_TextBox.Text = int.Parse(deviation).ToString();

                    ReadyToSaveParam(true);

                    Param.deviation.DeviationSet = Convert.ToInt32(deviation);

                    Param.ModifyListAdd("Limit", "voxel_size", deviation);
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_deviation_downsample_param_TextBox.Text = Param.deviation.DeviationSet.ToString();

                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //点云图
        //private void param_deviation_pointCloud_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        //{
        //    try
        //    {
        //        if (!isInit || this.param_deviation_pointCloud_ComboBox.SelectedItem == null)
        //        {
        //            return;
        //        }

        //        //点云图
        //        int pointCloud = param_deviation_pointCloud_ComboBox.SelectedIndex;

        //        Param.deviation.IsPointCloud = pointCloud == 0 ? true : false; 

        //        Param.ModifyListAdd("Limit", "ShowImg", pointCloud == 0 ? "True" : "False");

        //    }
        //    catch (Exception ex)
        //    {
        //        LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  
        //    }
        //}

        //来料偏差检测模式选择
        private void param_deviation_deviationMode_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_deviationMode_combobox.SelectedItem == null)
                {
                    return;
                }

                int deviationMode = param_deviation_deviationMode_combobox.SelectedIndex;
                if (deviationMode == 1)
                {
                    deviationMode = 3;
                }
                else if (deviationMode == 2)
                {
                    deviationMode = 4;
                }
                else if (deviationMode == 3)
                {
                    deviationMode = 5;
                }
                string deviationModeStr = Param.DeviationModeList[deviationMode].ToString();

                //Param.DeviationMode = deviationModeStr;

                //Param.deviation.DeviationMode = deviationMode;

                Param.ModifyListAdd("Limit", "Mode", deviationModeStr);

                if (deviationMode > 2)
                {
                    DeviationPointEnable(false);
                }
                else
                {
                    DeviationPointEnable(true);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_deviation_icp_number_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_icp_number_ComboBox.SelectedItem == null)
                {
                    return;
                }

                int icpNum = param_deviation_icp_number_ComboBox.SelectedIndex;
                string icpNumStr = (icpNum + 1).ToString();

                Param.deviation.ICPNumber = icpNum + 1;

                Param.ModifyListAdd("Limit", "ICPnumber", icpNumStr);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //最大高度
        private void param_deviation_maxHeight_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_maxHeight_TextBox.Text == "")
                {
                    MessageBox.Show("初始化未完成或输入高度值的值为空");
                    return;
                }
                //高度最大限定参数
                string maxHeight = param_deviation_maxHeight_TextBox.Text;
                string title = "最大高度";
                //最小高度
                string minHeight = param_deviation_minHeight_TextBox.Text;
                if (Param.Estimate("float", ref title, maxHeight, 1, 4))
                {
                    ReadyToSaveParam(true);
                    if (Convert.ToSingle(maxHeight) > Convert.ToSingle(minHeight))
                    {
                        ReadyToSaveParam(true);
                        Param.deviation.MaxHeight = float.Parse(maxHeight);

                        Param.ModifyListAdd("Limit", "Height_H", maxHeight);
                        param_deviation_maxHeight_TextBox.Text = Param.deviation.MaxHeight.ToString();

                    }
                    else
                    {
                        ReadyToSaveParam(false);
                        MessageBox.Show("最大值(" + maxHeight + ")小于或等于最小值(" + minHeight + ")," + "请重新输入", "注意", MessageBoxButton.OK);
                        param_deviation_maxHeight_TextBox.Text = Param.deviation.MaxHeight.ToString();

                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_deviation_maxHeight_TextBox.Text = Param.deviation.MaxHeight.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //最小高度
        private void param_deviation_minHeight_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_minHeight_TextBox.Text == "")
                {
                    MessageBox.Show("初始化未完成或输入高度值的值为空");
                    param_maxHeight_TextBox_check = true;
                    return;
                }
                //最小高度
                string minHeight = param_deviation_minHeight_TextBox.Text;
                //高度最大限定参数
                string maxHeight = param_deviation_maxHeight_TextBox.Text;
                string title = "最小高度";

                if (Param.Estimate("float", ref title, minHeight, 0, 3))
                {

                    if (Convert.ToSingle(minHeight) < Convert.ToSingle(maxHeight))
                    {
                        ReadyToSaveParam(true);

                        Param.deviation.MinHeight = float.Parse(minHeight);

                        Param.ModifyListAdd("Limit", "Height_L", minHeight);
                        param_deviation_minHeight_TextBox.Text = Param.deviation.MinHeight.ToString();

                    }
                    else
                    {
                        ReadyToSaveParam(false);
                        MessageBox.Show("最小值(" + minHeight + ")大于或等于最大值(" + maxHeight + ")," + "请重新输入", "注意", MessageBoxButton.OK);
                        param_deviation_minHeight_TextBox.Text = Param.deviation.MinHeight.ToString();

                    }
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_deviation_minHeight_TextBox.Text = Param.deviation.MinHeight.ToString();

                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //异常点过滤 邻居点数
        private void param_deviation_remove_number_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_downsample_param_TextBox.Text == "")
                {
                    return;
                }

                //异常过滤点数
                string removeParam = param_deviation_remove_number_TextBox.Text;

                string title = "异常过滤点数";

                if (Param.Estimate("int", ref title, removeParam, 1, 1000000))
                {
                    Param.deviation.RemoveNum = int.Parse(removeParam);
                    Param.ModifyListAdd("Limit", "RemoveNum", removeParam);
                    ReadyToSaveParam(true);
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_deviation_remove_number_TextBox.Text = Param.deviation.RemoveNum.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //点云匹配的方式
        private void param_deviation_first_method_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || param_deviation_first_method_ComboBox.SelectedItem != null)
                {
                    this.param_deviation_first_method_ComboBox.Text = this.param_deviation_first_method_ComboBox.SelectedItem.ToString();
                }

                int firstMethod = param_deviation_first_method_ComboBox.SelectedIndex;
                Param.deviation.FirstMethod = firstMethod;

                string firstMethodStr = Param.FirstMethodList[firstMethod].ToString();

                Param.FirstMethod = firstMethodStr;

                Param.ModifyListAdd("Limit", "FirstMethod", firstMethodStr);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //ICP匹配评估方式
        private void param_deviation_icp_estimation_method_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || param_deviation_icp_estimation_method_ComboBox.SelectedItem != null)
                {
                    this.param_deviation_icp_estimation_method_ComboBox.Text = this.param_deviation_icp_estimation_method_ComboBox.SelectedItem.ToString();
                }

                int icpEstimationMethod = param_deviation_icp_estimation_method_ComboBox.SelectedIndex;
                Param.deviation.ICPEstimation = icpEstimationMethod;

                string icpEstimationMethodStr = Param.EstimationMethodList[icpEstimationMethod].ToString();

                Param.EstimationMethod = icpEstimationMethodStr;

                Param.ModifyListAdd("Limit", "EstimationMethod", icpEstimationMethodStr);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //ICP匹配健壮分数
        private void param_deviation_icp_relative_fitness_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_icp_relative_fitness_TextBox.Text == "")
                {
                    return;
                }

                string icpFitness = param_deviation_icp_relative_fitness_TextBox.Text;

                string title = "ICP匹配健壮分数";

                if (Param.Estimate("float", ref title, icpFitness, 0, 1))
                {
                    Param.deviation.ICPFitness = float.Parse(icpFitness);
                    Param.ModifyListAdd("Limit", "ICPFitness", icpFitness);
                    ReadyToSaveParam(true);
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_deviation_icp_relative_fitness_TextBox.Text = Param.deviation.ICPFitness.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //ICP匹配RMSE分数
        private void param_deviation_icp_relative_rmse_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_icp_relative_rmse_TextBox.Text == "")
                {
                    return;
                }

                string icpRmse = param_deviation_icp_relative_rmse_TextBox.Text;

                string title = "ICP匹配RMSE分数";

                if (Param.Estimate("float", ref title, icpRmse, 0, 1))
                {
                    Param.deviation.ICPRmse = float.Parse(icpRmse);
                    Param.ModifyListAdd("Limit", "ICPRmse", icpRmse);
                    ReadyToSaveParam(true);
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_deviation_icp_relative_rmse_TextBox.Text = Param.deviation.ICPRmse.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //ICP匹配最大迭代次数
        private void param_deviation_icp_max_iteration_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_icp_max_iteration_TextBox.Text == "")
                {
                    return;
                }

                string icpMaxIter = param_deviation_icp_max_iteration_TextBox.Text;

                string title = "ICP匹配最大迭代次数";

                if (Param.Estimate("int", ref title, icpMaxIter, 1, 1000000))
                {
                    Param.deviation.ICPMaxIter = int.Parse(icpMaxIter);
                    Param.ModifyListAdd("Limit", "ICPMaxIter", icpMaxIter);
                    ReadyToSaveParam(true);
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_deviation_icp_max_iteration_TextBox.Text = Param.deviation.ICPMaxIter.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //ICP匹配点对距离
        private void param_deviation_icp_dist_first_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_icp_dist_first_TextBox.Text == "")
                {
                    return;
                }

                string icpDist = param_deviation_icp_dist_first_TextBox.Text;

                string title = "ICP点对距离1";

                if (Param.Estimate("int", ref title, icpDist, 1, 1000000))
                {
                    Param.deviation.ICPDistFirst = int.Parse(icpDist);
                    Param.ModifyListAdd("Limit", "ICPDistFirst", icpDist);
                    ReadyToSaveParam(true);
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_deviation_icp_dist_first_TextBox.Text = Param.deviation.ICPDistFirst.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_deviation_icp_dist_second_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_icp_dist_second_TextBox.Text == "")
                {
                    return;
                }

                string icpDist = param_deviation_icp_dist_second_TextBox.Text;

                string title = "ICP点对距离2";

                if (Param.Estimate("int", ref title, icpDist, 1, 1000000))
                {
                    Param.deviation.ICPDistSecond = int.Parse(icpDist);
                    Param.ModifyListAdd("Limit", "ICPDistSecond", icpDist);
                    ReadyToSaveParam(true);
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_deviation_icp_dist_second_TextBox.Text = Param.deviation.ICPDistSecond.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //服务器IP
        private void param_server_IP_TextBox_TextChanged(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_server_IP_TextBox.Text == "")
                {
                    return;
                }

                //ip
                string ip = param_server_IP_TextBox.Text;

                Param.serviceParam.IP = ip;

                Param.ModifyListAdd("Sever", "IP", ip);

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //端口号
        private void param_server_port_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_server_port_TextBox.Text == "")
                {
                    return;
                }

                //ip
                string port = param_server_port_TextBox.Text;
                string title = "服务器端口号";


                if (Param.Estimate("int", ref title, port, 1, 65535))
                {
                    param_server_port_TextBox.Text = int.Parse(port).ToString();

                    ReadyToSaveParam(true);

                    Param.serviceParam.Port = port;
                    Param.ModifyListAdd("Sever", "Port", port);
                }
                else
                {
                    ReadyToSaveParam(false);

                    param_server_port_TextBox.Text = Param.serviceParam.Port.ToString();

                }

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                param_server_ListBox.ItemsSource = null;
                param_server_ListBox.Items.Clear();
                List<string> list = new List<string>();

                foreach (var ip in Dns.GetHostByName(Dns.GetHostName()).AddressList)
                {
                    if (ip.AddressFamily.ToString().Equals("InterNetwork"))
                    {
                        list.Add(ip.ToString());
                    }
                }

                this.param_server_ListBox.ItemsSource = list;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }

        }

        private void param_server_ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                var list = param_server_ListBox.SelectedItem;

                if (param_server_ListBox.SelectedItem != null)
                {
                    this.param_server_IP_TextBox.Text = this.param_server_ListBox.SelectedItem.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_reNewList_ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (param_camera_reNewList_ListBox.SelectedItem != null)
                {
                    //if (!Param.CheckSameSN(param_camera_reNewList_ListBox.SelectedItem.ToString(), param_camera_no_ComboBox.SelectedIndex))
                    //{
                    //    MessageBox.Show("存在相同的相机SN，请重新配置！", "注意", MessageBoxButton.OK);

                    //    return;
                    //}

                    param_camera_SN_TextBox.Text = param_camera_reNewList_ListBox.SelectedItem.ToString().Substring(0, 12);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void menu_ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ListBox items && items.SelectedItem is MenuConfigModel model)
            {
                model.IsCheckedStateChanged = !model.IsCheckedStateChanged;
            }
        }

        private void gunStateShow_ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ListBox items && items.SelectedItem is GunStateShowModel model)
            {
                model.IsCheckedStateChanged = !model.IsCheckedStateChanged;
            }
        }

        private void param_GunStateListFontSize_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_GunStateListFontSize_combobox.SelectedItem == null)
                {
                    return;
                }
                //电枪状态列表字体
                int gunStateListFontSizeIndex = param_GunStateListFontSize_combobox.SelectedIndex;


                string gunStateListFontSize = Param.GunStateListFontSizeList[gunStateListFontSizeIndex];

                Param.gunStateListFontSize = Convert.ToInt32(gunStateListFontSize);

                Param.ModifyListAdd("Config", "GunStateListFontSize", gunStateListFontSize);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }



        private void param_freeLayout_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (param_freeLayout_checker.IsChecked == true)
            {
                Param.IsFreeLayout = true;
            }
            else
            {
                Param.IsFreeLayout = false;
            }

            Param.ModifyListAdd("Config", "bFreeLayout", Param.IsFreeLayout ? "True" : "False");
        }

        private void param_showMinimizeBtn_checkbox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            var check = (CheckBox)sender;

            var value = check.IsChecked == true;
            _viewModel.IsMinimizeButtonVisible = value;
            Param.ShowMinimizeBtn = value;
            Param.ModifyListAdd("Config", "ShowMinimizeBtn", value.ToString());
        }

        private void param_deviation_ckllpc_param_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_ckllpc_param_ComboBox.SelectedItem == null)
                {
                    return;
                }

                //点云图
                int pointCloud = param_deviation_ckllpc_param_ComboBox.SelectedIndex;

                Param.deviation.IsDownSampleShow = pointCloud == 0 ? true : false;

                Param.ModifyListAdd("Limit", "IsDownSampleShow", pointCloud == 0 ? "True" : "False");

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //private void param_sys_Continue_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        //{
        //    try
        //    {
        //        if (!isInit || this.param_sys_Continue_combobox.SelectedItem == null)
        //        {
        //            return;
        //        }
        //        //接续模式
        //        int ContinueYesOrNo = param_sys_Continue_combobox.SelectedIndex;

        //        Param.interruptContinue = ContinueYesOrNo == 0 ? true : false; 

        //        Param.ModifyListAdd("continue", "interruptContinue", ContinueYesOrNo == 0 ? "True" : "False");
        //        this.param_sys_CsvSave_combobox.IsEnabled = ContinueYesOrNo == 0 ? false : true;
        //        this.param_sys_CsvSave_combobox.SelectedIndex = ContinueYesOrNo == 0 ? 0 : this.param_sys_CsvSave_combobox.SelectedIndex;
        //    }
        //    catch (Exception ex)
        //    {
        //        LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  
        //    }
        //}

        private void param_deviation_cluster_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_cluster_ComboBox.SelectedItem == null)
                {
                    return;
                }

                //点云聚类
                int cluster = param_deviation_cluster_ComboBox.SelectedIndex;

                Param.deviation.IsCluster = cluster == 0 ? true : false;

                Param.ModifyListAdd("Limit", "IsCluster", cluster == 0 ? "True" : "False");

                DeviationClusterParamEnable(true);

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_deviation_epsilon_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_epsilon_TextBox.Text == "")
                {
                    return;
                }

                string epsilon = param_deviation_epsilon_TextBox.Text;

                string title = "邻域距离";

                if (Param.Estimate("int", ref title, epsilon, 1, 1000000))
                {
                    Param.deviation.Epsilon = int.Parse(epsilon);
                    Param.ModifyListAdd("Limit", "Epsilon", epsilon);
                    ReadyToSaveParam(true);
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_deviation_epsilon_TextBox.Text = Param.deviation.Epsilon.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_deviation_minpts_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_deviation_minpts_TextBox.Text == "")
                {
                    return;
                }

                string minpts = param_deviation_minpts_TextBox.Text;

                string title = "最小点数";

                if (Param.Estimate("int", ref title, minpts, 1, 1000000))
                {
                    Param.deviation.Minpts = int.Parse(minpts);
                    Param.ModifyListAdd("Limit", "Minpts", minpts);
                    ReadyToSaveParam(true);
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_deviation_minpts_TextBox.Text = Param.deviation.Minpts.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_camera_colorAutoExptime_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_camera_colorAutoExptime_combobox.SelectedItem == null)
                {
                    return;
                }

                //点云图
                int autoEx = param_camera_colorAutoExptime_combobox.SelectedIndex;

                //查找选中的相机
                int seletNum = this.param_camera_no_ComboBox.SelectedIndex;
                CamInfo ci = Param.CamList[seletNum];
                ci.Color_Auto_Exp = autoEx == 0 ? true : false;
                Param.CamList[seletNum] = ci;
                //增加修改列表
                Param.ModifyListAdd($"Cam{seletNum}", "Color_Auto_Exp", autoEx == 0 ? "True" : "False");
                param_camera_colorExptime_TextBox.IsEnabled = !ci.Color_Auto_Exp;
                param_camera_colorAnaloggain_TextBox.IsEnabled = !ci.Color_Auto_Exp;

            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_debugOption_AutoTeachByGun_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (param_debugOption_AutoTeachByGun_checker.IsChecked == true)
            {
                Param.AutoTeachMode = true;
            }
            else
            {
                Param.AutoTeachMode = false;
            }

            Param.ModifyListAdd("Config", "bAutoTeach", Param.AutoTeachMode ? "True" : "False");
        }

        //private void param_sys_ShowNGList_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        //{
        //    try
        //    {
        //        if (!isInit || this.param_sys_ShowNGList_combobox.SelectedItem == null)
        //        {
        //            return;
        //        }

        //        int YesOrNo = param_sys_ShowNGList_combobox.SelectedIndex;

        //        Param.ShowNGList = YesOrNo == 0 ? true : false; 

        //        Param.ModifyListAdd("Config", "ShowNGList", YesOrNo == 0 ? "True" : "False");
        //    }
        //    catch (Exception ex)
        //    {
        //        LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  
        //    }
        //}

        private void MainPageColorPicAngle_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.MainPageColorPicAngle_combobox.SelectedItem == null)
                {
                    return;
                }

                int angleindex = MainPageColorPicAngle_combobox.SelectedIndex;

                Param.MainPageColorAngle = angleindex;

                Param.ModifyListAdd("MainPagePic", "MainPageColorAngle", angleindex.ToString());
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //private void param_sys_CsvSave_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        //{
        //    try
        //    {
        //        if (!isInit || this.param_sys_CsvSave_combobox.SelectedItem == null)
        //        {
        //            return;
        //        }

        //        int YesOrNo = param_sys_CsvSave_combobox.SelectedIndex;

        //        Param.CsvSave = YesOrNo == 0 ? true : false; 

        //        Param.ModifyListAdd("continue", "CsvSave", YesOrNo == 0 ? "True" : "False");
        //    }
        //    catch (Exception ex)
        //    {
        //        LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  
        //    }
        //}

        private void param_sys_runningMode_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_sys_runningMode_combobox.SelectedItem == null)
                {
                    return;
                }

                bool option = param_sys_runningMode_combobox.SelectedIndex == 0;
                Param.ProcessSwitch = option;

                Param.GlobalVariableModifyListAdd("Param", "ProcessSwitch", option.ToString());
                this.param_sys_triggerMode_combobox.ItemsSource = Param.TriggerModeList;
                this.param_sys_triggerMode_combobox.SelectedIndex = 0;
                this.param_sysGlobal_commTemplate_checker.IsEnabled = Param.ProcessSwitch;
                this.param_sysGlobal_script_checker.IsEnabled = Param.ProcessSwitch && (!Param.CommTemplateSwitch);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_locate_cornerYDis_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_cornerYDis_TextBox.Text == "")
                {
                    return;
                }

                string cornerYDis = param_locate_cornerYDis_TextBox.Text;

                string title = "cornerYDis";

                if (Param.Estimate("float", ref title, cornerYDis, 0, 5))
                {
                    ReadyToSaveParam(true);

                    Param.calib_Pram.CornerYDis = float.Parse(cornerYDis);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "cornerYDis", cornerYDis);
                    param_locate_cornerYDis_TextBox.Text = Param.calib_Pram.CornerYDis.ToString();

                }
                else
                {
                    ReadyToSaveParam(false);
                    param_locate_cornerYDis_TextBox.Text = Param.calib_Pram.CornerYDis.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_locate_filter3DCulsterDis_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_filter3DCulsterDis_TextBox.Text == "")
                {
                    return;
                }

                string filter3DCulsterDis = param_locate_filter3DCulsterDis_TextBox.Text;

                string title = "filter3DCulsterDis";

                if (Param.Estimate("float", ref title, filter3DCulsterDis, 0, 5))
                {
                    ReadyToSaveParam(true);

                    Param.calib_Pram.Filter3DCulsterDis = float.Parse(filter3DCulsterDis);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "filter3DCulsterDis", filter3DCulsterDis);
                    param_locate_filter3DCulsterDis_TextBox.Text = Param.calib_Pram.Filter3DCulsterDis.ToString();

                }
                else
                {
                    ReadyToSaveParam(false);
                    param_locate_filter3DCulsterDis_TextBox.Text = Param.calib_Pram.Filter3DCulsterDis.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_locate_filterFarthest3DPointDis_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_filterFarthest3DPointDis_TextBox.Text == "")
                {
                    return;
                }

                string filterFarthest3DPointDis = param_locate_filterFarthest3DPointDis_TextBox.Text;
                string title = "filterFarthest3DPointDis";

                if (Param.Estimate("int", ref title, filterFarthest3DPointDis, 100, 200))
                {
                    ReadyToSaveParam(true);

                    Param.calib_Pram.FilterFarthest3DPointDis = Convert.ToInt32(filterFarthest3DPointDis);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "filterFarthest3DPointDis", filterFarthest3DPointDis);
                    param_locate_filterFarthest3DPointDis_TextBox.Text = Param.calib_Pram.FilterFarthest3DPointDis.ToString();
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_locate_filterFarthest3DPointDis_TextBox.Text = Param.calib_Pram.FilterFarthest3DPointDis.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_locate_filterClosest3DPointDis_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_filterClosest3DPointDis_TextBox.Text == "")
                {
                    return;
                }

                string filterClosest3DPointDis = param_locate_filterClosest3DPointDis_TextBox.Text;
                string title = "filterClosest3DPointDis";

                if (Param.Estimate("int", ref title, filterClosest3DPointDis, 30, 40))
                {
                    ReadyToSaveParam(true);

                    Param.calib_Pram.FilterClosest3DPointDis = Convert.ToInt32(filterClosest3DPointDis);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "filterClosest3DPointDis", filterClosest3DPointDis);
                    param_locate_filterClosest3DPointDis_TextBox.Text = Param.calib_Pram.FilterClosest3DPointDis.ToString();
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_locate_filterClosest3DPointDis_TextBox.Text = Param.calib_Pram.FilterClosest3DPointDis.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_locate_cluster3DPointDis_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_cluster3DPointDis_TextBox.Text == "")
                {
                    return;
                }

                string cluster3DPointDis = param_locate_cluster3DPointDis_TextBox.Text;
                string title = "cluster3DPointDis";

                if (Param.Estimate("int", ref title, cluster3DPointDis, 100, 150))
                {
                    ReadyToSaveParam(true);

                    Param.calib_Pram.Cluster3DPointDis = Convert.ToInt32(cluster3DPointDis);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "cluster3DPointDis", cluster3DPointDis);
                    param_locate_cluster3DPointDis_TextBox.Text = Param.calib_Pram.Cluster3DPointDis.ToString();
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_locate_cluster3DPointDis_TextBox.Text = Param.calib_Pram.Cluster3DPointDis.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_locate_thetaMin_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_thetaMin_TextBox.Text == "")
                {
                    return;
                }

                string thetaMin = param_locate_thetaMin_TextBox.Text;
                string title = "thetaMin";

                if (Param.Estimate("int", ref title, thetaMin, 80, 90))
                {
                    ReadyToSaveParam(true);

                    Param.calib_Pram.ThetaMin = Convert.ToInt32(thetaMin);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "thetaMin", thetaMin);
                    param_locate_thetaMin_TextBox.Text = Param.calib_Pram.ThetaMin.ToString();
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_locate_thetaMin_TextBox.Text = Param.calib_Pram.ThetaMin.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_locate_thetaMax_TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_locate_thetaMax_TextBox.Text == "")
                {
                    return;
                }

                string thetaMax = param_locate_thetaMax_TextBox.Text;
                string title = "thetaMax";

                if (Param.Estimate("int", ref title, thetaMax, 90, 100))
                {
                    ReadyToSaveParam(true);

                    Param.calib_Pram.ThetaMax = Convert.ToInt32(thetaMax);
                    //修改记录
                    Param.ModifyListAdd("CalibPram", "thetaMin", thetaMax);
                    param_locate_thetaMax_TextBox.Text = Param.calib_Pram.ThetaMax.ToString();
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_locate_thetaMax_TextBox.Text = Param.calib_Pram.ThetaMax.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_debugOption_AutoSaveMark_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (param_debugOption_AutoSaveMark_checker.IsChecked == true)
            {
                Param.AutoSaveMark = true;
            }
            else
            {
                Param.AutoSaveMark = false;
            }

            Param.ModifyListAdd("Config", "bAutoSaveMark", Param.AutoSaveMark ? "True" : "False");
        }

        private void param_deviationSet_checker_Checked(object sender, RoutedEventArgs e)
        {
            if (param_deviationSet_checker.IsChecked == false)
            {
                Param.UseDeviationParamTemplate = false;
                param_sys_deviation_card.Visibility = Visibility.Visible;

                devationTemplateGrid.Visibility = Visibility.Collapsed;

                DeviationSetInit();//来料偏差初始化
            }
            else
            {
                Param.UseDeviationParamTemplate = true;
                param_sys_deviation_card.Visibility = Visibility.Collapsed;

                devationTemplateGrid.Visibility = Visibility.Visible;
            }

            Param.ModifyListAdd("ParamTemplate", "UseDeviationParamTemplate", Param.UseDeviationParamTemplate ? "True" : "False");
        }


        private void param_locateSet_checker_Checked(object sender, RoutedEventArgs e)
        {
            if (param_locateSet_checker.IsChecked == true)
            {
                Param.UseLocateParamTemplate = true;
                if (Param.markBoardType == 0)
                {
                    locateGrid.Visibility = Visibility.Collapsed;
                    locateTemplateGrid.Visibility = Visibility.Visible;
                }
            }
            else
            {
                Param.UseLocateParamTemplate = false;
                locateGrid.Visibility = Visibility.Visible;
                locateTemplateGrid.Visibility = Visibility.Collapsed;
                LocateSetInit();//定位识别参数初始化
            }

            Param.ModifyListAdd("ParamTemplate", "UseLocateParamTemplate", Param.UseLocateParamTemplate ? "True" : "False");

        }


        private void param_debugOption_outputGunControlLog_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (param_debugOption_outputGunControlLog_checker.IsChecked == true)
            {
                Param.OutputGunControlLog = true;
            }
            else
            {
                Param.OutputGunControlLog = false;
            }

            Param.ModifyListAdd("Config", "bOutputGunControlLog", Param.OutputGunControlLog ? "True" : "False");
        }

        private void materialDesignBoardOne_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (materialDesignBoardOne.Visibility == Visibility.Visible)
            {
                expanderOne.Style = App.Current.Resources["ParamExpander1"] as Style;
            }
        }

        private void templateExpander_Loaded(object sender, RoutedEventArgs e)
        {
            Expander expander = sender as Expander;
            expander.Style = App.Current.Resources["ParamExpander1"] as Style;
        }

        private void param_sysGlobal_commTemplate_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (param_sysGlobal_commTemplate_checker.IsChecked == true)
            {
                Param.CommTemplateSwitch = true;
                this.param_sysGlobal_script_checker.IsChecked = false;
            }
            else
            {
                Param.CommTemplateSwitch = false;
            }

            Param.GlobalVariableModifyListAdd("Param", "CommTemplateSwitch", Param.CommTemplateSwitch ? "True" : "False");
            this.param_sysGlobal_script_checker.IsEnabled = Param.ProcessSwitch && (!Param.CommTemplateSwitch);
            this.param_sys_runningMode_combobox.IsEnabled = !Param.CommTemplateSwitch;
            this.param_sys_triggerMode_combobox.IsEnabled = !Param.CommTemplateSwitch;
        }

        private void param_sysGlobal_script_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            bool scriptInputSwitch;
            if (param_sysGlobal_script_checker.IsChecked == true)
            {
                scriptInputSwitch = true;
            }
            else
            {
                scriptInputSwitch = false;
            }

            Param.GlobalVariableModifyListAdd("Param", "ScriptInputSwitch", scriptInputSwitch ? "True" : "False");
        }

        private void param_sys_onPositionGradientBackground_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (param_sys_onPositionGradientBackground_checker.IsChecked == true)
            {
                Param.isOnPositonGradient = true;
            }
            else
            {
                Param.isOnPositonGradient = false;
            }

            Param.ModifyListAdd("Config", "bOnPositonGradient", Param.isOnPositonGradient ? "True" : "False");
        }

        private void param_sys_preventErrorMode_combobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            /* 防错模式：
             * 1. 有序 - 可以开启预拧功能
             * 2. 无序 - 不可开启预拧功能
             * 3. 多枪互锁 - 不可开启预拧功能
             */

            var selected = (sender as ComboBox)?.SelectedItem as ComboBoxItem;
            var content = selected?.Content?.ToString();

            if (string.IsNullOrEmpty(content))
                return;

            if (content == ILSTheme.GetString("param_sys_preventErrorMode_order"))
            {
                Param.IsDisorderMode = false;
                Param.IsMultiGunLockMode = false;
                param_prework_panel.Visibility = Visibility.Visible;
            }
            else if (content == ILSTheme.GetString("param_sys_preventErrorMode_disorder"))
            {
                Param.IsDisorderMode = true;
                Param.IsMultiGunLockMode = false;
                DisablePreWorkMode();
            }
            else if (content == ILSTheme.GetString("param_sys_preventErrorMode_multiGunLock"))
            {
                Param.IsDisorderMode = false;
                Param.IsMultiGunLockMode = true;
                DisablePreWorkMode();
            }

            Param.ModifyListAdd("Config", "IsDisorderMode", Param.IsDisorderMode.ToString());
            Param.ModifyListAdd("Config", "IsMultiGunLockMode", Param.IsMultiGunLockMode.ToString());

            void DisablePreWorkMode()
            {
                param_prework_panel.Visibility = Visibility.Collapsed;
                param_prework_checker.IsChecked = false;
                param_prework_checker_Checked(param_prework_checker, null!);
            }
        }

        private void param_GunDoOffset_checker_Checked(object sender, RoutedEventArgs e)
        {
            if (param_gun_trigger_checker.IsChecked == true)
            {
                Param.IsGunDoOffset = true;
            }
            else
            {
                Param.IsGunDoOffset = false;
            }

            Param.ModifyListAdd("GunInteractive", "GunDoOffset", Param.IsGunDoOffset ? "True" : "False");
        }

        private void param_SaveTighteningImage_checker_Checked(object sender, RoutedEventArgs e)
        {
            var check = (CheckBox)sender;
            bool isSaveTighteningImage = check.IsChecked == true;
            Param.ModifyListAdd("Save", "IsSaveTighteningImage", isSaveTighteningImage.ToString());
        }

        private void param_TighteningImage_Delete_Click(object sender, RoutedEventArgs e)
        {
            paramTighteningImageDeleteWindow window = new paramTighteningImageDeleteWindow();
            if (_tighteningImageDeleteWindowViewModel == null)
                _tighteningImageDeleteWindowViewModel = new paramTighteningImageDeleteWindowViewModel();
            window.DataContext = _tighteningImageDeleteWindowViewModel;
            window.ShowDialog();
        }

        private void param_prework_checker_Checked(object sender, RoutedEventArgs e)
        {
            var check = (CheckBox)sender;
            Param.IsPreWorkModeActive = check.IsChecked == true;
            Param.ModifyListAdd("Config", "IsPreWorkModeActive", Param.IsPreWorkModeActive.ToString());

            Param.interruptContinue = !Param.IsPreWorkModeActive;
            Param.ModifyListAdd("continue", "interruptContinue", Param.interruptContinue.ToString());

            if (Param.IsPreWorkModeActive)
            {
                this.param_sys_continue_checker.IsChecked = Param.interruptContinue;
            }
            this.param_sys_continue_label.IsEnabled = !Param.IsPreWorkModeActive;
            this.param_sys_continue_checker.IsEnabled = !Param.IsPreWorkModeActive;
        }

        private void param_sys_saveLog_checker_Checked(object sender, RoutedEventArgs e)
        {
            try
            {
                var check = (CheckBox)sender;
                Param.IsSaveLog = check.IsChecked == true;
                Param.ModifyListAdd("Config", "bSaveMsg", Param.IsSaveLog.ToString());

                this.param_sys_logLevel_label.IsEnabled = Param.IsSaveLog;
                this.param_sys_logLevel_combobox.IsEnabled = Param.IsSaveLog;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_sys_barcodeGun_checker_checked(object sender, RoutedEventArgs e)
        {
            try
            {
                var check = (CheckBox)sender;
                Param.IsBarcodeGun = check.IsChecked == true;
                Param.ModifyListAdd("Config", "bComm", Param.IsBarcodeGun.ToString());

                BarcodeGunEnable(Param.IsBarcodeGun);
                HandleBarcodeGunPanelVisibility(Param.triggerMode);
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_sys_continue_checker_checked(object sender, RoutedEventArgs e)
        {
            try
            {
                var check = (CheckBox)sender;
                Param.interruptContinue = check.IsChecked == true;
                Param.ModifyListAdd("Config", "bComm", Param.IsBarcodeGun.ToString());
                Param.ModifyListAdd("continue", "interruptContinue", Param.interruptContinue.ToString());

                param_sys_csvSave_checker.IsChecked = Param.interruptContinue;
                param_sys_csvSave_checker.IsEnabled = !Param.interruptContinue;
                param_sys_csvSave_label.IsEnabled = !Param.interruptContinue;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_sys_showNG_checker_checked(object sender, RoutedEventArgs e)
        {
            try
            {
                var check = (CheckBox)sender;
                Param.ShowNGList = check.IsChecked == true;
                Param.ModifyListAdd("Config", "ShowNGList", Param.ShowNGList.ToString());
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_sys_csvSave_checker_checked(object sender, RoutedEventArgs e)
        {
            try
            {
                var check = (CheckBox)sender;
                Param.CsvSave = check.IsChecked == true;
                Param.ModifyListAdd("continue", "CsvSave", Param.CsvSave.ToString());
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_PositionBox_checker_Checked(object sender, RoutedEventArgs e)
        {
            var check = (CheckBox)sender;
            Param.IsImagePositionBox = check.IsChecked == true;
            Param.ModifyListAdd("Config", "IsImagePositionBox", Param.IsImagePositionBox.ToString());
        }

        private void param_sys_tilt_detect_checker_Checked(object sender, RoutedEventArgs e)
        {
            var check = (CheckBox)sender;
            Param.TiltDetect = check.IsChecked == true;
            Param.ModifyListAdd("Config", "TiltDetect", Param.TiltDetect.ToString());
        }

        private void param_sys_tilt_threshold_textbox_LostFocus(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!isInit || string.IsNullOrEmpty(param_sys_tilt_threshold_textbox.Text))
                {
                    return;
                }

                string tiltThreshold = param_sys_tilt_threshold_textbox.Text;
                string title = "歪斜检测阈值";
                if (Param.Estimate("int", ref title, tiltThreshold, 0, 90))
                {
                    Param.TiltThreshold = Convert.ToInt32(tiltThreshold);
                    Param.ModifyListAdd("Config", "TiltThreshold", tiltThreshold);
                }
                else
                {
                    param_sys_tilt_threshold_textbox.Text = Param.TiltThreshold.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //打开使能 端口
        private void menu_Gun_open_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_open_ComboBox.SelectedItem != null)
                {
                    Param.publicData.i_enable = menu_Gun_open_ComboBox.SelectedIndex;
                    //Param.IniWrite("IO", "enable", Param.publicData.i_enable.ToString()); 
                    Param.ModifyListAdd("IO", "enable", Param.publicData.i_enable.ToString());
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //打开使能 值
        private void menu_Gun_open_value_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_open_value_ComboBox.SelectedItem != null)
                {
                    Param.publicData.b_enable = Convert.ToBoolean(menu_Gun_open_value_ComboBox.SelectedItem.ToString().Trim());
                    //Param.IniWrite("IO", "enableValue", Param.publicData.b_enable.ToString()); 
                    Param.ModifyListAdd("IO", "enableValue", Param.publicData.b_enable.ToString());
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //关闭使能 端口
        private void menu_Gun_close_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_close_ComboBox.SelectedItem != null)
                {
                    Param.publicData.i_unable = menu_Gun_close_ComboBox.SelectedIndex;
                    Param.ModifyListAdd("IO", "unable", Param.publicData.i_unable.ToString());
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }

        }

        //关闭使能 值
        private void menu_Gun_close_value_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_close_value_ComboBox.SelectedItem != null)
                {
                    Param.publicData.b_unable = Convert.ToBoolean(menu_Gun_close_value_ComboBox.SelectedItem.ToString().Trim());
                    Param.ModifyListAdd("IO", "unableValue", Param.publicData.b_unable.ToString());
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //OK信号 端口
        private void menu_Gun_OKMessage_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_OKMessage_ComboBox.SelectedItem != null)
                {
                    Param.publicData.i_OK = menu_Gun_OKMessage_ComboBox.SelectedIndex;
                    Param.ModifyListAdd("IO", "OK", Param.publicData.i_OK.ToString());
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //OK信号 值
        private void menu_Gun_OKMessage_value_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_OKMessage_value_ComboBox.SelectedItem != null)
                {
                    Param.publicData.b_OK = Convert.ToBoolean(menu_Gun_OKMessage_value_ComboBox.SelectedItem.ToString().Trim());
                    Param.ModifyListAdd("IO", "OKValue", Param.publicData.b_OK.ToString());
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //NG信号 端口
        private void menu_Gun_NGMessage_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_NGMessage_ComboBox.SelectedItem != null)
                {
                    Param.publicData.i_NG = menu_Gun_NGMessage_ComboBox.SelectedIndex;
                    Param.ModifyListAdd("IO", "NG", Param.publicData.i_NG.ToString());
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        //NG信号 值
        private void menu_Gun_NGMessage_value_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (menu_Gun_NGMessage_value_ComboBox.SelectedItem != null)
                {
                    Param.publicData.b_NG = Convert.ToBoolean(menu_Gun_NGMessage_value_ComboBox.SelectedItem.ToString().Trim());
                    Param.ModifyListAdd("IO", "NGValue", Param.publicData.b_NG.ToString());
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        // 来料偏差调试
        private void param_debugOption_deviationDebug_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            try
            {
                var check = (CheckBox)sender;
                var value = check.IsChecked == true;
                Param.IsDeviationDebugActive = true;
                Param.ModifyListAdd("Config", "IsDeviationDebugActive", "True");
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void param_debugOption_TimeJump_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (param_debugOption_TimeJump_checker.IsChecked == true)
            {
                Param.BoolTime = true;
            }
            else
            {
                Param.BoolTime = false;
            }

            Param.ModifyListAdd("Config", "boolTime", Param.BoolTime ? "True" : "False");
        }

        private void param_PositionBox_TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                if (!isInit || this.param_PositionBox_TextBox.Text == "")
                {
                    return;
                }


                string removeParam = param_PositionBox_TextBox.Text;

                string title = "时间跳转";

                if (Param.Estimate("int", ref title, removeParam, 0, 1000000)) //调用ParamLib库
                {
                    Param.IntTime = int.Parse(removeParam);
                    Param.ModifyListAdd("Config", "intTime", removeParam);
                    ReadyToSaveParam(true);
                }
                else
                {
                    ReadyToSaveParam(false);
                    param_PositionBox_TextBox.Text = Param.IntTime.ToString();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);  //调用TsLib库
            }
        }
    }

    public partial class MenuConfigModel : ObservableObject
    {
        public MenuConfigModel(string key, bool isChecked = true)
        {
            if (!String.IsNullOrEmpty(key))
            {
                if (string.Equals(key, "menu_t_zhi"))
                {
                    this.Content = ILSTheme.GetString("menu_t_zhi_q_dong");
                }
                else if (string.Equals(key, "menu_gbdwms"))
                {
                    this.Content = ILSTheme.GetString("menu_gbdwms_kqdwms");
                }
                else if (string.Equals(key, "menu_serve"))
                {
                    this.Content = ILSTheme.GetString("menu_serve");
                }
                else
                {
                    this.Content = ILSTheme.GetString(key);
                }
            }

            this.Key = key;
            this.IsChecked = isChecked;
        }

        [ObservableProperty]
        private string? content;

        [ObservableProperty]
        private string? key;

        [ObservableProperty]
        private bool isCheckedStateChanged;

        [ObservableProperty]
        private bool isChecked;
    }

    public partial class GunStateShowModel : ObservableObject
    {
        public GunStateShowModel(string key, bool isChecked = true)
        {
            if (!String.IsNullOrEmpty(key))
                this.Content = ILSTheme.GetString(key);

            this.Key = key;
            this.IsChecked = isChecked;
        }

        [ObservableProperty]
        private string? content;

        [ObservableProperty]
        private string? key;

        [ObservableProperty]
        private bool isCheckedStateChanged;

        [ObservableProperty]
        private bool isChecked;
    }

    public class BoardColorConverter : IValueConverter
    {
        public static BoardColorConverter Instance { get; } = new();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not CalibBoardType_3_4 pattern)
                return null!;

            // 形如 T24_1111_1111_1111
            return pattern.ToString().Split('_', 2)[1].Replace("_", "").Select(x => x == '1').ToArray();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoardTextConverter : IValueConverter
    {
        public static BoardTextConverter Instance { get; } = new();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not CalibBoardType_3_4 pattern)
                return value;

            return pattern.ToString()[..6];
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
