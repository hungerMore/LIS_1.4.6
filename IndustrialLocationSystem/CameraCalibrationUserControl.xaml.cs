using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;
using IndustrialLocationSystem.UI.Base;
using IndustrialLocationSystem.Utils;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ParamLib;
using TsLib; //调用ParamLib库

namespace IndustrialLocationSystem
{
    /// <summary>
    /// CameraCalibrationControl.xaml 的交互逻辑
    /// </summary>
    public partial class CameraCalibrationControl : BaseSubView
    {
        /// <summary>
        /// 开始标定
        /// </summary>
        private const string StartCali = "menu_StartCali";
        private const string StopCali = "menu_StopCali";

        Menu _topMenu;
        MainWindowUIViewModel _viewModel;

        ImageViewModel ImageViewModelRgb;
        ImageViewModel ImageViewModelTop;
        ImageViewModel ImageViewModelBottom;
        GridLength _gridHeightCache;

        public CameraCalibrationControl(Menu item, MainWindowUIViewModel model)
        {
            InitializeComponent();

            this.CalibBoardCombobox.ItemsSource = Param.CalibList.Select(item => item.Calib_ID+1);  //调用ParamLib库
            //this.CalibBoardCombobox.IsEnabled = false;

            _topMenu = item;
            _viewModel = model;
            this.Loaded += CameraCalibrationControl_Loaded;
            this.Unloaded += CameraCalibrationControl_Unloaded;
            DataContext = _viewModel.CalibrationViewModel;
            logControl.BindingItemsSource(_viewModel?.LogViewModel);

            UpdateCalibInfo();

            Init();
        }

        private void Init()
        {
            if (_viewModel.MainControl.OnCalibImagesCallback != null)
            {
                return;
            }

            _viewModel.MainControl.OnCalibImagesCallback = ((image, ImageTop, ImageBottom) =>
            {
                this.ImageRgb.Dispatcher.Invoke(new Action(delegate
                {
                    if (image != null)
                    {
                        ImageViewModelRgb.Image = Common.ImageFormat(image);
                    }

                    if (ImageTop != null)
                    {
                        ImageViewModelTop.Image = Common.ImageFormat(ImageTop, PixelFormats.Gray8);
                    }

                    if (ImageBottom != null)
                    {
                        ImageViewModelBottom.Image = Common.ImageFormat(ImageBottom, PixelFormats.Gray8);
                    }
                }));
            });

            _viewModel.CalibrationViewModel.LoadCamList();

            this.CalibTypeComboBox.ItemsSource = Param.CalibTypeList;
            this.CalibTypeComboBox.SelectedIndex = 1;
            this.HeadTypeComboBox.ItemsSource = Param.HeadTypeList;
            this.HeadTypeComboBox.SelectedIndex = 1;
            this.CalibBoardTypeComboBox.ItemsSource = (Param.markBoardType == 1) ? Param.CalibBoardType_3_4_List : Param.CalibBoardTypeList;
            this.CalibBoardTypeComboBox.SelectedIndex = (Param.markBoardType == 1) ? 0 : 7;

            int calibBoardType = CalibBoardTypeComboBox.SelectedIndex;
            if (Param.markBoardType == 1)
            {
                Param.calibBoardType = (int)Param.CalibBoardType_3_4_List[calibBoardType];
            }
            else if (Param.markBoardType == 0)
            {
                Param.calibBoardType = (int)Param.CalibBoardTypeList[calibBoardType];
            }
        }

        private void CalibTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem != null)
            {
                if (_viewModel != null && _viewModel.MainControl != null && _viewModel.CalibrationViewModel != null)
                {
                    int calibType = CalibTypeComboBox.SelectedIndex;
                    //string calibBoardTypeStr = Param.CalibBoardTypeList[calibBoardType].ToString();
                    Param.calibType = calibType;

                    if (Param.calibType == 0)
                    {
                        HeadTypeComboBox.IsEnabled = true;
                        HeadTypeLabel.IsEnabled = true;

                        CalibBoardTypeComboBox.IsEnabled = false;
                        CalibBoardTypeLabel.IsEnabled = false;
                    }
                    else
                    {
                        HeadTypeComboBox.IsEnabled = false;
                        HeadTypeLabel.IsEnabled = false;

                        CalibBoardTypeComboBox.IsEnabled = false;
                        CalibBoardTypeLabel.IsEnabled = false;
                    }
                }
            }
        }

        private void HeadTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem != null)
            {
                if (_viewModel != null && _viewModel.MainControl != null && _viewModel.CalibrationViewModel != null)
                {
                    int headType = HeadTypeComboBox.SelectedIndex;
                    Param.headType = headType;
                }
            }
        }

        private void CalibPoseIDComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem != null)
            {
                if (_viewModel != null && _viewModel.MainControl != null && _viewModel.CalibrationViewModel != null)
                {
                    int calibBoardID = CalibBoardCombobox.SelectedIndex;
                    int poseID = CalibPoseIDComboBox.SelectedIndex;

                    this.XTextBox.Text = Param.CalibList[calibBoardID].poseInfo.poseDatas[poseID].x.ToString("F3");
                    this.YTextBox.Text = Param.CalibList[calibBoardID].poseInfo.poseDatas[poseID].y.ToString("F3");
                    this.ZTextBox.Text = Param.CalibList[calibBoardID].poseInfo.poseDatas[poseID].z.ToString("F3");
                }
            }
        }

        private void CalibBoardTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem != null)
            {
                if (_viewModel != null && _viewModel.MainControl != null && _viewModel.CalibrationViewModel != null)
                {
                    int calibBoardType = CalibBoardTypeComboBox.SelectedIndex;
                    if (Param.markBoardType == 1)
                    {
                        Param.calibBoardType = (int)Param.CalibBoardType_3_4_List[calibBoardType];
                    }
                    else if (Param.markBoardType == 0)
                    {
                        Param.calibBoardType = (int)Param.CalibBoardTypeList[calibBoardType];
                    }
                }
            }
        }

        private void CamIDComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem != null)
            {
                if (_viewModel != null && _viewModel.MainControl != null && _viewModel.CalibrationViewModel != null)
                {
                    _viewModel.MainControl.CamIDComboBox_SelectedIndexChangedHandler(comboBox.SelectedIndex);
                }
            }
        }

        private void CameraCalibrationControl_Unloaded(object sender, RoutedEventArgs e)
        {
            if (_topMenu != null)
            {
                _topMenu.ItemsSource = null;
                _topMenu.CommandBindings.Clear();
            }

            //if (_viewModel?.MainControl != null)
            //{
            //    _viewModel.MainControl.OnCalibCallback = null;
            //}
        }

        private void CameraCalibrationControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (_viewModel != null && _viewModel.LogViewModel != null)
            {
                _viewModel.LogViewModel.ClearLogList();
            }
            if (_topMenu != null)
            {
                _topMenu.ItemsSource = null;
                _topMenu.Items?.Clear();
                _topMenu.ItemsSource = _viewModel?.CalibrationViewModel?.MenuListViewModel;
                _topMenu.CommandBindings.Add(new CommandBinding(UI.Base.CommandManager.Menu_ItemOnSelectedCommand, OnClickMenuItemHandler));
            }

            if (_viewModel?.MainControl != null && _viewModel.MainControl.OnCalibCallback == null)
            {
                _viewModel.MainControl.OnCalibCallback = (enabled, updateData, msg) =>
                {
                    this.Dispatcher.Invoke(delegate { OnCalibCallback(enabled, updateData, msg); });
                };
            }

            try
            {
                _viewModel?.MainControl?.InitCalibration();

                ImageViewModelRgb = new ImageViewModel();
                this.ImageRgb.DataContext = ImageViewModelRgb;

                ImageViewModelTop = new ImageViewModel();
                this.imageGrayTop.DataContext = ImageViewModelTop;

                ImageViewModelBottom = new ImageViewModel();
                this.ImageGrayBottom.DataContext = ImageViewModelBottom;

                //判断相机是否初始化完成
                if (!_viewModel.MainControl.b_Init)
                {
                    EnableMenuItemByName(ILSTheme.GetString(StartCali), false);
                }
                EnableMenuItemByName(ILSTheme.GetString(StopCali), false);
                Param.ReNew();
                CalibBoardCombobox.SelectedIndex = 0;
                this.CalibTypeComboBox.SelectedIndex = 1;
                CaliStateButton.Background = Brushes.DarkGray;
                CaliStateButton.Content = "";
                _viewModel.CalibrationViewModel.LoadCamList();
                UpdateCalibInfo();
                this.CalibBoardTypeComboBox.ItemsSource = (Param.markBoardType == 1) ? Param.CalibBoardType_3_4_List : Param.CalibBoardTypeList;
                this.CalibBoardTypeComboBox.SelectedIndex = (Param.markBoardType == 1) ? 0 : 7;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }
        }

        private void OnCalibCallback(bool enabled, bool updateData, string msg)
        {
            //_viewModel?.CalibrationViewModel?.SetButtonEnable(ILSTheme.GetString("menu_StartCali"), true);
            if (enabled)
            {
                changeComboboxEnble(true);
                EnableMenuItemByName(ILSTheme.GetString(StartCali), true);
                EnableMenuItemByName(ILSTheme.GetString(StopCali), false);

            }
            //this.CalibBoardCombobox.IsEnabled = true;
            if (updateData)
            {
                UpdateCalibInfo();

                Param.ResetCalib();

                this.CaliStateButton.Content = msg;
                this.CaliStateButton.Background = Brushes.Green;
                MaterialDesignThemes.Wpf.ButtonProgressAssist.SetIsIndicatorVisible(this.CaliStateButton, false);
            }
            else if (!updateData && !string.IsNullOrEmpty(msg))
            {
                this.CaliStateButton.Content = "标定失败";
                this.CaliStateButton.Background = Brushes.DarkRed;
                MaterialDesignThemes.Wpf.ButtonProgressAssist.SetIsIndicatorVisible(this.CaliStateButton, false);
            }
        }

        private void changeComboboxEnble(bool enble)
        {
            this.CalibBoardCombobox.IsEnabled = enble;
            this.CalibPoseIDComboBox.IsEnabled = enble;
            this.CameraIDComboBox.IsEnabled = enble;
            this.CalibTypeComboBox.IsEnabled = enble;
        }

        private void OnClickMenuItemHandler(object sender, ExecutedRoutedEventArgs executedRoutedEventArgs)
        {
            if (executedRoutedEventArgs.Parameter is MenuItemViewModel model && _viewModel != null && _viewModel.MainControl != null)
            {
                if (String.Equals(model.Name, ILSTheme.GetString(StartCali)))
                {
                    changeComboboxEnble(false);

                    int selectIndex = this.CalibBoardCombobox.SelectedIndex;
                    int selectPoseIndex = this.CalibPoseIDComboBox.SelectedIndex;

                    if (Param.calibType == 0)
                    {
                        _viewModel?.MainControl?.DoCalibByBoard(selectIndex, selectPoseIndex);
                    }
                    else
                    {
                        bool? result = _viewModel?.MainControl?.DoCalibration(selectIndex, selectPoseIndex);
                        if (result == true)
                        {
                            this.CaliStateButton.Content = "标定中...";
                            this.CaliStateButton.Background = Brushes.DarkOrange;
                            MaterialDesignThemes.Wpf.ButtonProgressAssist.SetIsIndicatorVisible(this.CaliStateButton, true);
                            EnableMenuItemByName(ILSTheme.GetString(StartCali), false);
                            EnableMenuItemByName(ILSTheme.GetString(StopCali), true);
                        }

                    }
                }
                else if (string.Equals(model.Name, ILSTheme.GetString(StopCali)))
                {
                    MainControl.Instance.Thread_Calib?.Interrupt();
                    //MaterialDesignThemes.Wpf.ButtonProgressAssist.SetIsIndicatorVisible(this.CaliStateButton, false);
                    //EnableMenuItemByName(ILSTheme.GetString(StartCali), true);
                    //EnableMenuItemByName(ILSTheme.GetString(StopCali), false);
                }
            }
        }

        private void EnableMenuItemByName(string? name, bool isEnable)
        {
            if (!String.IsNullOrEmpty(name))
            {
                var index = _viewModel?.CalibrationViewModel?.GetMenuIndex(name);
                if (index != null)
                {
                    EnableMenuItemByIndex((int)index, isEnable);
                }
            }

            void EnableMenuItemByIndex(int index, bool isEnable)
            {
                if (_topMenu != null && index > -1)
                {
                    var menu = _topMenu.ItemContainerGenerator.ContainerFromIndex(index) as MenuItem;
                    if (menu != null && _viewModel != null && _viewModel.CalibrationViewModel != null)
                    {
                        Dispatcher.Invoke(() =>
                        {
                            menu.IsEnabled = isEnable;
                        });
                    }
                }
            }
        }

        private void CalibBoardCombobox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateCalibInfo();
        }

        private void UpdateCalibInfo()
        {
            int selectIndex = CalibBoardCombobox.SelectedIndex;
            Calib_Info calib_Info = Param.CalibList[selectIndex]; //调用ParamLib库
            CameraIDComboBox.SelectedIndex = 0;
            int selectPoseIndex = CalibPoseIDComboBox.SelectedIndex;
            if (selectPoseIndex != 0)
            {
                selectPoseIndex = 0;
                CalibPoseIDComboBox.SelectedIndex = 0;
            }
            if (_viewModel?.CalibrationViewModel != null)
            {
                var poseData = calib_Info.poseInfo.poseDatas[selectPoseIndex];
                _viewModel.CalibrationViewModel.XText = poseData.x.ToString("0.000");
                _viewModel.CalibrationViewModel.YText = poseData.y.ToString("0.000");
                _viewModel.CalibrationViewModel.ZText = poseData.z.ToString("0.000");
            }

            if (_viewModel != null && _viewModel.MainControl != null)
            {
                this.CalibPoseIDComboBox.ItemsSource = _viewModel.MainControl.GetPoseIDList(selectIndex);
                this.CalibBoardCombobox.ItemsSource = Param.CalibList.Select(item => item.Calib_ID+1);  //调用ParamLib库
            }
        }

        private void btnExpend_Click(object sender, RoutedEventArgs e)
        {
            GridLength temp = ContentGrid.RowDefinitions[2].Height;
            GridLength def = new GridLength(0);
            if (temp.Equals(def))
            {
                //恢复
                ContentGrid.RowDefinitions[2].Height = _gridHeightCache;
                ExpendIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.ChevronDown;
                ExpendIcon.Margin = new Thickness(0, 5, 0, 0);
                LogGrid.Margin = new Thickness(0, -2, 0, 0);
            }
            else
            {
                //折叠
                _gridHeightCache = ContentGrid.RowDefinitions[2].Height;
                ContentGrid.RowDefinitions[2].Height = def;
                ExpendIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.ChevronUp;
                ExpendIcon.Margin = new Thickness(0, 0, 0, 0);
                LogGrid.Margin = new Thickness(0, 0, 0, 0);
            }
        }
    }
}
