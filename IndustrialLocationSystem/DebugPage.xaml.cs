using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.UI.Base;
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
using System.Windows.Navigation;
using System.Windows.Shapes;
using IndustrialLocationSystem.Utils;
using IndustrialLocationSystem.Theme;
using ParamLib;
using System.IO;
using TsLib;

namespace IndustrialLocationSystem.UI
{
    /// <summary>
    /// DebugWindow.xaml 的交互逻辑
    /// </summary>
    public partial class DebugPage : BaseSubView
    {
        Menu _topMenu;
        MainWindowUIViewModel _viewModel;

        ImageViewModel ImageViewModelRgb;
        ImageViewModel ImageViewModelTop;
        ImageViewModel ImageViewModelBottom;
        GridLength _gridHeightCache;

        public DebugPage(Menu topMenu, Model.MainWindowUIViewModel _mainUIViewModel)
        {
            InitializeComponent();

            _topMenu = topMenu;
            _viewModel = _mainUIViewModel;

            this.Loaded += DebugPage_Loaded;
            this.Unloaded += DebugPage_Unloaded;
            DataContext = _viewModel.DebugViewModel;

            logControl.BindingItemsSource(_viewModel?.LogViewModel);

            Init();
        }

        private void Init()
        {
            if (_viewModel.MainControl.OnDebugImagesCallback != null)
            {
                return;
            }

            _viewModel.MainControl.OnDebugImagesCallback = ((image, ImageTop, ImageBottom) =>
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

            _viewModel.DebugViewModel.LoadCamList();
        }

        private void DebugPage_Unloaded(object sender, RoutedEventArgs e)
        {
            if (_topMenu != null)
            {
                _topMenu.ItemsSource = null;
                _topMenu.CommandBindings.Clear();
            }
        }
        private void DebugPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (_topMenu != null)
            {
                _topMenu.ItemsSource = null;
                _topMenu.Items?.Clear();
                _topMenu.ItemsSource = _viewModel?.DebugViewModel?.MenuListViewModel;
                _topMenu.CommandBindings.Add(new CommandBinding(UI.Base.CommandManager.Menu_ItemOnSelectedCommand, OnClickMenuItemHandler));
            }

            if (_viewModel?.MainControl != null && _viewModel.MainControl.OnDebugCallback == null)
            {
                _viewModel.MainControl.OnDebugCallback = (enabled, updateData, msg) =>
                {
                    this.Dispatcher.Invoke((delegate { OnDebugCallback(enabled, updateData, msg); }));
                };
            }

            try
            {
                _viewModel?.MainControl?.InitDebugPage();

                ImageViewModelRgb = new ImageViewModel();
                this.ImageRgb.DataContext = ImageViewModelRgb;

                ImageViewModelTop = new ImageViewModel();
                this.imageGrayTop.DataContext = ImageViewModelTop;

                ImageViewModelBottom = new ImageViewModel();
                this.ImageGrayBottom.DataContext = ImageViewModelBottom;

                //判断相机是否初始化完成
                if (!_viewModel.MainControl.b_Init)
                {
                    //EnableMenuItemByName(ILSTheme.GetString("menu_StartCali"), false);
                }

                if (_viewModel != null && _viewModel.LogViewModel != null)
                {
                    _viewModel.LogViewModel.Clear();
                }
                _viewModel.DebugViewModel.LoadCamList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }
        }

        private void OnDebugCallback(bool enabled, bool updateData, string msg)
        {
            //if (enabled)
            //{
            //    CalibBoardCombobox.IsEnabled = true;
            //    EnableMenuItemByName(ILSTheme.GetString("menu_StartCali"), true);
            //}

            //if (updateData)
            //{
            //    UpdateCalibInfo();

            //    this.menu_Gun_result_Button.Content = msg;
            //    this.menu_Gun_result_Button.Background = Brushes.Green;
            //    MaterialDesignThemes.Wpf.ButtonProgressAssist.SetIsIndicatorVisible(this.menu_Gun_result_Button, false);
            //}
            //else if (!updateData && !string.IsNullOrEmpty(msg))
            //{
            //    this.menu_Gun_result_Button.Content = msg;
            //    this.menu_Gun_result_Button.Background = Brushes.DarkRed;
            //    MaterialDesignThemes.Wpf.ButtonProgressAssist.SetIsIndicatorVisible(this.menu_Gun_result_Button, false);
            //}
        }

        private void OnClickMenuItemHandler(object sender, ExecutedRoutedEventArgs executedRoutedEventArgs)
        {
            if (executedRoutedEventArgs.Parameter is MenuItemViewModel model && _viewModel != null && _viewModel.MainControl != null)
            {
                //if (String.Equals(model.Name, ILSTheme.GetString("menu_StartCali")))
                //{
                    //this.CalibBoardCombobox.IsEnabled = false;

                    //int selectIndex = this.CalibBoardCombobox.SelectedIndex;
                    //_viewModel?.MainControl?.DoCalibration(selectIndex);

                    //this.menu_Gun_result_Button.Content = "标定中...";
                    //this.menu_Gun_result_Button.Background = Brushes.DarkOrange;
                    //MaterialDesignThemes.Wpf.ButtonProgressAssist.SetIsIndicatorVisible(this.menu_Gun_result_Button, true);

                    //EnableMenuItemByName(ILSTheme.GetString("menu_StartCali"), false);
                //}
            }
        }
        private void EnableMenuItemByName(string? name, bool isEnable)
        {
            if (!String.IsNullOrEmpty(name))
            {
                var index = _viewModel?.DebugViewModel?.GetMenuIndex(name);
                if (index != null)
                {
                    EnableMenuItemByIndex((int)index, isEnable);
                }
            }
        }
        private void EnableMenuItemByIndex(int index, bool isEnable)
        {
            if (_topMenu != null && index > -1)
            {
                var menu = _topMenu.ItemContainerGenerator.ContainerFromIndex(index) as MenuItem;
                if (menu != null && _viewModel != null && _viewModel.DebugViewModel != null)
                {
                    Dispatcher.Invoke(() =>
                    {
                        menu.IsEnabled = isEnable;
                    });
                }
            }
        }

        private void btnExpend_Click(object sender, RoutedEventArgs e)
        {
            GridLength temp = ContentGrid0.RowDefinitions[2].Height;
            GridLength def = new GridLength(0);
            if (temp.Equals(def))
            {
                //恢复
                ContentGrid0.RowDefinitions[2].Height = _gridHeightCache;
                ExpendIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.ChevronDown;
                ExpendIcon.Margin = new Thickness(0, 5, 0, 0);
                LogGrid.Margin = new Thickness(0, -2, 0, 0);
            }
            else
            {
                //折叠
                _gridHeightCache = ContentGrid0.RowDefinitions[2].Height;
                ContentGrid0.RowDefinitions[2].Height = def;
                ExpendIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.ChevronUp;
                ExpendIcon.Margin = new Thickness(0, 0, 0, 0);
                LogGrid.Margin = new Thickness(0, 0, 0, 0);
            }
        }

        private void btnLeftImageChoice_Button_Click(object sender, RoutedEventArgs e)
        {
            System.Windows.Forms.OpenFileDialog openFileDialog = new System.Windows.Forms.OpenFileDialog();

            if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                LeftImageChoice_TextBox.Text = openFileDialog.FileName;
            }
        }

        private void btnRightImageChoice_Button_Click(object sender, RoutedEventArgs e)
        {
            System.Windows.Forms.OpenFileDialog openFileDialog = new System.Windows.Forms.OpenFileDialog();

            if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                RightImageChoice_TextBox.Text = openFileDialog.FileName;
            }
        }

        private void btnNewImageChoice_Button_Click(object sender, RoutedEventArgs e)
        {
            System.Windows.Forms.FolderBrowserDialog openFolderDialog = new System.Windows.Forms.FolderBrowserDialog();

            if (openFolderDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                NewImageChoice_TextBox.Text = openFolderDialog.SelectedPath;
            }
        }

        private void btnGenModelImage_Button_Click(object sender, RoutedEventArgs e)
        {
            string leftImg = LeftImageChoice_TextBox.Text;
            string rightImg = RightImageChoice_TextBox.Text;
            string newImg = NewImageChoice_TextBox.Text;

            MainControl.JoinImages(leftImg, rightImg, newImg);
        }

        private void saveImages_CheckedChanged(object sender, RoutedEventArgs e)
        {
            //if (saveImages.IsChecked == true)
            //{
            //    Param.SaveImageInCalib = true;
            //    removeImages.IsEnabled = false;
            //    _viewModel.SetAllRole(false);
            //}
            //else
            //{
            //    Param.SaveImageInCalib = false;
            //    removeImages.IsEnabled = true;
            //    _viewModel.SetRole(Param.UserRole); 
            //}
        }

        private void debug_saveImages_checker_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (debug_saveImages_checkbox.IsChecked == true)
            {
                Param.SaveImageInCalib = true;
                removeImages.IsEnabled = false;
                _viewModel.SetAllRole(false);
            }
            else
            {
                Param.SaveImageInCalib = false;
                removeImages.IsEnabled = true;
                _viewModel.SetRole(Param.UserRole);
            }

            //Param.ModifyListAdd("Config", "ShowCameraStatus", Param.IsShowCameraStatus ? "True" : "False");
        }


        private void btnRemoveImages_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string path = "D:\\Img_Cam";

                for (int i = 0; i < Param.CamNum; i++)
                {
                    string imagePath = path + i.ToString();
                    if (Directory.Exists(imagePath))
                    {
                        Directory.Delete(imagePath, true);
                        LogHelper.Event_LogShow("camera" + i.ToString() + "清除图像成功！", true, LogLevel.Info);
                    }
                    else
                    {
                        LogHelper.Event_LogShow("camera" + i.ToString() + "没有保存的图像！", true, LogLevel.Info);
                    }
                }
            }
            catch
            {
                LogHelper.Event_LogShow("清除图像失败",  LogLevel.Error);
            }
            
        }

        private void CamIDComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem != null)
            {
                if (_viewModel != null && _viewModel.MainControl != null && _viewModel.DebugViewModel != null)
                {
                    _viewModel.MainControl.CamIDComboBox_SelectedIndexChangedHandler(comboBox.SelectedIndex);
                }
            }
        }

        private void debug_page_advanced_config_checker_checked(object sender, RoutedEventArgs e)
        {
            if (debugPage_advancedConfgSwitcher.IsChecked == true)
            {
                Param.advancedConfig = true;

                MessageBox.Show("参数设置项（相机-color参数，标定板-标定结果，来料偏差-高度）开启可编辑模式");
            }
            else
            {
                Param.advancedConfig = false;
            }
        }
    }
}
