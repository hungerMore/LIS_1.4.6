using CommunityToolkit.Mvvm.ComponentModel;
using IndustrialLocationSystem.DataTemplates.Attach.Validation;
using IndustrialLocationSystem.DataTemplates.ViewModels;
using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;
using IndustrialLocationSystem.UI.Base;
using IndustrialLocationSystem.Utils;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TsLib;
using TsLib.DataTemplates.Attach.Attributes;
using TsLib.DataTemplates.ViewModels;
using static TsLib.SetParamWorkThread;
using Button = System.Windows.Controls.Button;
using TextBox = System.Windows.Controls.TextBox;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// SetParamControl.xaml 的交互逻辑
    /// </summary>
    public partial class SetParamControl : BaseSubView
    {
        LocateParamData3_4 locateParamData3_4;
        SetParamSelectData setParamSelectData;
        TemplateManagerViewModel? deviationParamTemplateViewModel;
        TemplateManagerViewModel? locateParamViewModel;
        TemplateViewModel paramViewModel;
        SetParamWorkThread setParamWorkThread;
        Menu _topMenu;
        MainWindowUIViewModel _viewModel;
        List<string> _menuList;
        private bool online;

        private bool inllpcPage = true;
        private bool b_init = false;
        private bool b_openglSupport = true;

        #region   load
        public SetParamControl()
        {
            InitializeComponent();
        }

        public SetParamControl(Menu item, MainWindowUIViewModel model)
        {
            InitializeComponent();
            _topMenu = item;
            _viewModel = model;
            logControl.BindingItemsSource(_viewModel?.LogViewModel);
            setParamSelectData = new SetParamSelectData();
            modelgrid.DataContext = setParamSelectData;
            locatesavelevelcombx.DataContext = setParamSelectData;
            locateloadstylecombx.DataContext = setParamSelectData;
            Loaded += SetParamControl_Loaded;
            Unloaded += SetParamControl_Unloaded;
            _viewModel.MainControl.show += (src, p3d, objrt) =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (TemplateViewModel.inSetParam)
                        pointCloudControl.ShowPoint(src, p3d, setParamWorkThread.objRT);
                });


            };
            CreateContextMenu();
            if (PointCloudControl.SupportCheck() < 1)
            {
                b_openglSupport = false;
            }
            else
            {
                pointCloudControl.load(40, 40);
            }

            cleatButton.Click += (sender, e) =>
            {
                ClearNum();
            };
            if (_viewModel.MainControl.monitorFinish == null)
                _viewModel.MainControl.monitorFinish = async (isFinish) =>
                {
                    if (!_viewModel.MainControl.blockMonitor || !isFinish)
                        return;
                    if (setParamSelectData != null && setParamSelectData.ModelCanSelect)
                        return;
                    if (b_init)
                    {
                        Dispatcher.Invoke(() =>
                        {
                            setParamWorkThread.deviceoffline = false;
                            setParamSelectData.ModelCanSelect = true;
                        });

                    }
                    else
                    {
                        await Task.Run(async () =>
                        {
                            while (!b_init)
                            {
                                await Task.Delay(100);
                            }

                            Dispatcher.Invoke(() =>
                            {
                                setParamWorkThread.deviceoffline = false;
                                setParamSelectData.ModelCanSelect = true;
                            });
                        });
                    }
                };
        }

        private void ParamTemplateInit()
        {
            TemplateViewModel.CheckOrCreateParamTemplate();
            if (setParamWorkThread == null)
                setParamWorkThread = new SetParamWorkThread();

            if (b_init == false)
                setParamWorkThread.inInit = true;
            setParamWorkThread.deviceoffline = _viewModel.MainControl.preoffline || _viewModel.MainControl.checkFlag;
            if (setParamWorkThread.deviceoffline == true)
            {
                online = false;
            }
            else
            {
                online = true;
            }

            if (!Param.IsDeviation || Param.deviation.DeviationMode != (int)DeviationMode.静态_点云)
            {
                //跳转到定位识别
                ChangeLocatePage();
            }
            else
            {
                ChangeDevationPage();
            }

            if (setParamWorkThread.finishWork == null)
                setParamWorkThread.finishWork += () =>
                {
                    setParamSelectData.MoudleCanSelect = true;
                    if ((!Param.IsDeviation || Param.deviation.DeviationMode != (int)DeviationMode.静态_点云))
                    {
                        setParamSelectData.MoudleCanSelect = false;
                    }
                    setParamSelectData.ModelCanSelect = true;
                    if (setParamWorkThread.deviceoffline == true)
                    {
                        setParamSelectData.ModelCanSelect = false;
                    }
                    _viewModel.SetRole(Param.UserRole);
                    setParamWorkThread.changeStateButton(online, inllpcPage);
                    SwitchMenuitem(false);
                    if (setParamWorkThread.num < setParamWorkThread.locateOfflineSumCount && !online && !setParamWorkThread.isfinishsinglelocate && !inllpcPage)
                    {
                        SwitchMenuitem(true, true);
                    }
                    else if (setParamWorkThread.num == setParamWorkThread.locateOfflineSumCount && !online && !setParamWorkThread.isfinishsinglelocate && !inllpcPage)
                    {
                        SwitchMenuitem(false);
                    }

                };
            if (setParamWorkThread.finishLocateSingleWork == null)
                setParamWorkThread.finishLocateSingleWork += () =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        setParamWorkThread.isfinishsinglelocate = true;
                        LogHelper.Event_LogShow("单张导入计算遍历完成", true);
                        if (setParamWorkThread.num == setParamWorkThread.locateOfflineSumCount && !online)
                        {
                            SwitchMenuitem(false);
                        }
                    });
                };
            if (setParamWorkThread.finishOnce == null)
                setParamWorkThread.finishOnce += (accuracy, num_right, num_wrong, num) =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        txtAccuracy.Text = accuracy;
                        txtnumright.Text = num_right;
                        txtnumwrong.Text = num_wrong;
                        txtnum.Text = num;
                    });
                };
            if (setParamWorkThread.finishFirst == null)
                setParamWorkThread.finishFirst += () =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        EnbleItemByIndex(0, true);
                    });
                };
        }

        private void SetParamControl_Unloaded(object sender, RoutedEventArgs e)
        {
            _viewModel.MainControl.blockMonitor = false;
            TemplateViewModel.inSetParam = false;
            if (setParamWorkThread == null)
            {
                return;
            }
            setParamWorkThread.tread_start = false;
            setParamWorkThread.Unload();
            setParamWorkThread = null;
            _viewModel.MainControl.OnSetParamLocateImagesCallback?.Invoke(null, null, null);
            locateLoadButton.ToolTip = null;
            locateSaveButton.ToolTip = null;
            loadOfflinePointCloudBtn.ToolTip = null;
            setParamSelectData.LocateLoadStyle = 0;
            setParamSelectData.LocateSaveLevel = 0;
            savepointcloudcheckbox.IsChecked = false;
        }

        private void SetParamControl_Loaded(object sender, RoutedEventArgs e)
        {
            var sw = Stopwatch.StartNew();
            b_init = false;
            if (!b_openglSupport)
            {
                System.Windows.MessageBox.Show("OpenGL版本过低，请检查显卡设置和驱动，调参工具界面无法进入，将返回主界面");
                _viewModel._tabManager.OnMenuItemClick(new MenuItem() { Header = ILSTheme.GetString("menu_zjm") ?? "主界面" }, null);
                return;
            }
            g1.Visibility = Visibility.Visible;
            g2.Visibility = Visibility.Collapsed;
            _viewModel.MainControl.blockMonitor = true;
            _viewModel?.LogViewModel.Clear();
            _viewModel.MainControl.InitSetParam();
            _menuList = new();
            _menuList.Add(ILSTheme.GetString("menu_SetParam_start") ?? "");
            _menuList.Add(ILSTheme.GetString("menu_SetParam_offlineStart") ?? "");
            _menuList.Add(ILSTheme.GetString("menu_SetParam_saveParam") ?? "");
            _topMenu?.Items?.Clear();
            txtAccuracy.Text = "";
            foreach (var name in _menuList)
            {
                MenuItem item = new();
                item.Header = name;
                item.Click += MenuItenClick;
                _topMenu?.Items.Add(item);
            }

            ParamTemplateInit();
            SwitchMenuitem(false);
            if (setParamWorkThread.deviceoffline == true)
            {
                setParamSelectData.ModelCanSelect = false;
                setParamWorkThread.changeStateButton(false, inllpcPage);
            }
            else
            {
                setParamSelectData.ModelCanSelect = true;
                setParamWorkThread.changeStateButton(true, inllpcPage);
            }

            foreach (ToolStripMenuItem item in pointCloudControl.host.Child.ContextMenuStrip.Items)
            {
                if (item.Text == ILSTheme.GetString("SetParam_processedImage"))
                {
                    item.Checked = true;
                    setParamWorkThread.isDownSampleShow = true;
                }
            }
            if (Param.markBoardType == 1)
            {
                imageborder.ContextMenu.Visibility = Visibility.Collapsed;
            }
            else
            {
                imageborder.ContextMenu.Visibility = Visibility.Visible;
                foreach (MenuItem item in imageborder.ContextMenu.Items)
                {
                    if (item.Header == ILSTheme.GetString("SetParam_srcImage"))
                    {
                        item.IsChecked = true;
                    }
                }
            }

            if (_viewModel.MainControl.monitorInSetParamCallBack == null)
            {
                _viewModel.MainControl.monitorInSetParamCallBack = () =>
                {
                    if (TemplateViewModel.inSetParam)
                    {
                        Dispatcher.Invoke(() =>
                        {
                            var result = System.Windows.MessageBox.Show("相机中途掉线！是否回到主界面激活重连线程？\n(点击取消将锁定离线模式)", "注意", MessageBoxButton.OKCancel);
                            if (result == System.Windows.MessageBoxResult.OK)
                            {
                                _viewModel._tabManager.OnMenuItemClick(new MenuItem() { Header = ILSTheme.GetString("menu_zjm") ?? "主界面" }, null);
                            }
                            else if (result == System.Windows.MessageBoxResult.Cancel)
                            {
                                setParamSelectData.ModelIndex = 1;
                            }
                        });
                    }
                };
            }

            if (_viewModel.MainControl.OnSetParamLocateImagesCallback == null)
            {

                _viewModel.MainControl.OnSetParamLocateImagesCallback = ((image, ImageTop, ImageBottom) =>
                {
                    this.ImageRgb.Dispatcher.Invoke(new Action(delegate
                    {
                        if (image != null)
                        {
                            ImageRgb.ImageViewModel.ImageSource = Common.ImageFormat(image);
                        }
                        else
                        {
                            ImageRgb.ImageViewModel.ImageSource = CreateEmptyBitmapImage();
                        }

                        if (ImageTop != null)
                        {
                            ImageGrayTop.ImageViewModel.ImageSource = Common.ImageFormat(ImageTop, PixelFormats.Gray8);
                        }
                        else
                        {
                            ImageGrayTop.ImageViewModel.ImageSource = CreateEmptyBitmapImage();
                        }

                        if (ImageBottom != null)
                        {
                            ImageGrayBottom.ImageViewModel.ImageSource = Common.ImageFormat(ImageBottom, PixelFormats.Gray8);
                        }
                        else
                        {
                            ImageGrayBottom.ImageViewModel.ImageSource = CreateEmptyBitmapImage();
                        }
                    }));
                });
            }


            if ((!Param.IsDeviation || Param.deviation.DeviationMode != (int)DeviationMode.静态_点云))
            {
                setParamSelectData.MoudleCanSelect = false;

                //if (Param.markBoardType == 1)
                //{
                //    LogHelper.Event_LogShow("暂未支持3x4标记板, 无法进行定位识别调参", true, LogLevel.Warn, true);
                //}

                if (!Param.IsDeviation)
                {
                    LogHelper.Event_LogShow("来料偏差功能未开启, 无法进行来料偏差调参", true, LogLevel.Warn, true);
                }

                if (Param.deviation.DeviationMode != (int)DeviationMode.静态_点云)
                {
                    LogHelper.Event_LogShow("来料偏差模式未配置为点云, 无法进行来料偏差调参", true, LogLevel.Warn, true);
                }
            }
            else
            {
                setParamSelectData.MoudleCanSelect = true;
            }
            setParamWorkThread.inInit = false;
            b_init = true;

            sw.Stop();
            LogHelper.Event_LogShow("调参工具进入耗时" + sw.ElapsedMilliseconds.ToString() + "ms");
        }
        #endregion

        #region contextmenu

        private void CreateContextMenu()
        {
            //点云控件创建contextmenu
            var contextMenu = new ContextMenuStrip();
            var option1 = new ToolStripMenuItem(ILSTheme.GetString("SetParam_processedImage") ?? "") { CheckOnClick = true };
            var option2 = new ToolStripMenuItem(ILSTheme.GetString("SetParam_originalImage") ?? "") { CheckOnClick = true };
            option1.CheckStateChanged += (s, e) => OnOptionCheckStateChanged(s, e, contextMenu);
            option2.CheckStateChanged += (s, e) => OnOptionCheckStateChanged(s, e, contextMenu);

            contextMenu.Items.Add(option1);
            contextMenu.Items.Add(option2);


            var host = pointCloudControl.host as WindowsFormsHost;
            if (host != null && host.Child != null)
            {
                host.Child.ContextMenuStrip = contextMenu;
            }

            //image控件创建contextmenu
            var contextMenuImage = new ContextMenu();

            var srcImageMenu = new MenuItem { Header = ILSTheme.GetString("SetParam_srcImage") ?? "", IsCheckable = true, IsChecked = true };
            var grayImageMenu = new MenuItem { Header = ILSTheme.GetString("SetParam_grayImage") ?? "", IsCheckable = true };
            var lowGrayImageMenu = new MenuItem { Header = ILSTheme.GetString("SetParam_lowGrayImage") ?? "", IsCheckable = true };

            srcImageMenu.Checked += (s, e) => OnImageOptionCheckStateChanged(s, e, contextMenuImage);
            srcImageMenu.Unchecked += (s, e) => OnImageOptionCheckStateChanged(s, e, contextMenuImage);

            grayImageMenu.Checked += (s, e) => OnImageOptionCheckStateChanged(s, e, contextMenuImage);
            grayImageMenu.Unchecked += (s, e) => OnImageOptionCheckStateChanged(s, e, contextMenuImage);

            lowGrayImageMenu.Checked += (s, e) => OnImageOptionCheckStateChanged(s, e, contextMenuImage);
            lowGrayImageMenu.Unchecked += (s, e) => OnImageOptionCheckStateChanged(s, e, contextMenuImage);

            contextMenuImage.Items.Add(srcImageMenu);
            contextMenuImage.Items.Add(grayImageMenu);
            contextMenuImage.Items.Add(lowGrayImageMenu);


            imageborder.ContextMenu = contextMenuImage;
        }
        private bool isUpdatingCheckStates = false;

        private void OnOptionCheckStateChanged(object sender, EventArgs e, ContextMenuStrip contextMenu)
        {
            if (isUpdatingCheckStates)
            {
                return;
            }
            ToolStripMenuItem clickedItem = sender as ToolStripMenuItem;
            if (clickedItem != null)
            {
                if (clickedItem.Checked)
                {

                    if (clickedItem.Text == ILSTheme.GetString("SetParam_processedImage"))
                    {
                        setParamWorkThread.isDownSampleShow = true;
                    }
                    else if (clickedItem.Text == ILSTheme.GetString("SetParam_originalImage"))
                    {
                        setParamWorkThread.isDownSampleShow = false;
                    }

                    isUpdatingCheckStates = true;

                    // 取消其他所有项的选中状态（除了当前项）
                    foreach (ToolStripMenuItem item in contextMenu.Items)
                    {
                        if (item != clickedItem)
                        {
                            item.Checked = false;
                        }
                    }

                    // 重新启用 CheckStateChanged 事件
                    isUpdatingCheckStates = false;

                    contextMenu.Invalidate();
                    contextMenu.Update();
                }
                else
                {
                    isUpdatingCheckStates = true;
                    clickedItem.Checked = true;
                    isUpdatingCheckStates = false;
                }
            }
        }

        private void OnImageOptionCheckStateChanged(object sender, RoutedEventArgs e, ContextMenu contextMenu)
        {
            if (isUpdatingCheckStates)
            {
                return;
            }

            MenuItem clickedItem = sender as MenuItem;
            if (clickedItem != null)
            {
                if (clickedItem.IsChecked)
                {
                    if (clickedItem.Header.ToString() == ILSTheme.GetString("SetParam_srcImage"))
                    {
                        setParamWorkThread.imageShowLevel = ImageLevel.src;
                    }
                    else if (clickedItem.Header.ToString() == ILSTheme.GetString("SetParam_grayImage"))
                    {
                        setParamWorkThread.imageShowLevel = ImageLevel.highgray;
                    }
                    else if (clickedItem.Header.ToString() == ILSTheme.GetString("SetParam_lowGrayImage"))
                    {
                        setParamWorkThread.imageShowLevel = ImageLevel.lowgray;
                    }

                    isUpdatingCheckStates = true;

                    // 取消其他所有项的选中状态（除了当前项）
                    foreach (MenuItem item in contextMenu.Items)
                    {
                        if (item != clickedItem)
                        {
                            item.IsChecked = false;
                        }
                    }

                    isUpdatingCheckStates = false;


                    contextMenu.UpdateLayout();
                }
                else
                {
                    isUpdatingCheckStates = true;
                    clickedItem.IsChecked = true;
                    isUpdatingCheckStates = false;
                }
            }
        }
        #endregion

        # region 日志部分
        double _gridHeightCache;
        private void btnExpend_Click(object sender, RoutedEventArgs e)
        {
            GridLength temp = ContentGrid.RowDefinitions[1].Height;
            GridLength def = new GridLength(0);
            if (temp.Equals(def))
            {
                //恢复
                ContentGrid.RowDefinitions[1].Height = new GridLength(_gridHeightCache);
                ContentGrid.Height = ContentGrid.RowDefinitions[0].Height.Value + ContentGrid.RowDefinitions[1].Height.Value;
                grid.RowDefinitions[1].Height = new GridLength(ContentGrid.Height);
                ExpendIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.ChevronDown;
                ExpendIcon.Margin = new Thickness(0, 5, 0, 0);
                LogGrid.Margin = new Thickness(0, -2, 0, 0);
            }
            else
            {
                //折叠
                _gridHeightCache = ContentGrid.RowDefinitions[1].ActualHeight;
                ContentGrid.RowDefinitions[1].Height = def;
                ContentGrid.Height = ContentGrid.RowDefinitions[0].Height.Value;
                grid.RowDefinitions[1].Height = ContentGrid.RowDefinitions[0].Height;
                ExpendIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.ChevronUp;
                ExpendIcon.Margin = new Thickness(0, 0, 0, 0);
                LogGrid.Margin = new Thickness(0, 0, 0, 0);
            }
        }


        #endregion

        #region  方法

        private void OnLostFocus(object t)
        {
            TextBox textBox = t as TextBox;
            var arr = textBox.Tag.ToString().Split('.');

            var labelName = ILSTheme.GetString(arr[1]);

            string propertyName = arr[0];
            string name = char.ToLower(propertyName[0]) + propertyName.Substring(1);
            var fieldInfo = locateParamData3_4.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            var rangeAttribute = fieldInfo.GetCustomAttribute<RangeAttribute>();
            PropertyInfo propertyInfo = locateParamData3_4.GetType().GetProperty(propertyName);
            var newValue = textBox.Text;
            //RangeAttribute? rangeAttribute=propertyInfo.GetCustomAttribute(typeof(RangeAttribute)) as RangeAttribute;
            //RangeAttribute? rangeAttribute = propertyInfo.GetCustomAttributes(typeof(RangeAttribute), true).FirstOrDefault() as RangeAttribute;
            (bool IsVaild, string Message) result = (true, string.Empty);

            //var range = propertyInfo.GetCustomAttribute(typeof(RangeAttribute));

            if (rangeAttribute != null)
            {

                result = IntegerValidation.Validate(textBox.Text, labelName, rangeAttribute.Min, rangeAttribute.Max);

            }

            if (!result.IsVaild)
            {
                //System.Windows.MessageBox.Show($"{labelName} 的值 {newValue} 不在允许的范围内 ({rangeAttribute.Minimum}-{rangeAttribute.Maximum})", "Invalid Value", MessageBoxButton.OK, MessageBoxImage.Warning);
                //               System.Windows.MessageBox.Show(result.Message);
                System.Windows.MessageBox.Show(result.Message);
                textBox.Text = propertyInfo.GetValue(locateParamData3_4).ToString();
                //propertyInfo.SetValue(this, (int)propertyInfo.GetValue(this));
            }
            else
            {
                propertyInfo.SetValue(locateParamData3_4, Convert.ToInt32(newValue));
            }
        }

        public void SwitchMenuitem(bool isAction, bool isSingle = false, bool isStopAction = false, bool depthImageShow = false)
        {
            Dispatcher.Invoke(() =>
            {
                if (inllpcPage)
                {
                    if (online)
                    {
                        if (isAction)
                        {
                            EnbleItemByIndex(0, false);
                            EnbleItemByIndex(2, false);
                            (_topMenu.Items[0] as MenuItem).Header = ILSTheme.GetString("menu_SetParam_stop");
                            (_topMenu.Items[1] as MenuItem).Visibility = Visibility.Collapsed;

                        }
                        else
                        {
                            EnbleItemByIndex(2, true);
                            EnbleItemByIndex(0, true);
                            (_topMenu.Items[0] as MenuItem).Header = ILSTheme.GetString("menu_SetParam_start");
                            (_topMenu.Items[1] as MenuItem).Visibility = Visibility.Collapsed;
                        }
                        if (isStopAction)
                        {
                            EnbleItemByIndex(0, isEnable: false);
                        }
                    }
                    else
                    {
                        if (isAction)
                        {
                            EnbleItemByIndex(0, false);
                            EnbleItemByIndex(2, false);
                            (_topMenu.Items[0] as MenuItem).Header = ILSTheme.GetString("menu_SetParam_stop");
                            (_topMenu.Items[1] as MenuItem).Visibility = Visibility.Collapsed;
                        }
                        else
                        {
                            if (setParamWorkThread.offlinePath.Length > 1)
                            {
                                EnbleItemByIndex(0, true);
                            }
                            else
                            {
                                EnbleItemByIndex(0, false);
                            }
                            (_topMenu.Items[0] as MenuItem).Header = ILSTheme.GetString("menu_SetParam_offlineStart");
                            (_topMenu.Items[1] as MenuItem).Visibility = Visibility.Collapsed;
                            EnbleItemByIndex(2, true);
                        }
                    }
                }
                else
                {
                    if (online)
                    {
                        if (depthImageShow)
                        {
                            EnbleItemByIndex(2, false);
                            EnbleItemByIndex(0, false);
                            return;
                        }
                        if (isAction)
                        {
                            (_topMenu.Items[0] as MenuItem).Header = ILSTheme.GetString("menu_SetParam_stop");
                            (_topMenu.Items[1] as MenuItem).Visibility = Visibility.Collapsed;
                            EnbleItemByIndex(2, false);
                        }
                        else
                        {
                            EnbleItemByIndex(2, true);
                            EnbleItemByIndex(0, true);
                            (_topMenu.Items[0] as MenuItem).Header = ILSTheme.GetString("menu_SetParam_start");
                            (_topMenu.Items[1] as MenuItem).Visibility = Visibility.Collapsed;
                        }
                        if (isStopAction)
                        {
                            EnbleItemByIndex(0, isEnable: false);
                        }
                    }
                    else
                    {
                        if (isAction)
                        {
                            EnbleItemByIndex(2, false);
                            EnbleItemByIndex(0, false);
                        }
                        else
                        {
                            if (setParamWorkThread.locateLoadDerectory.Length > 0)
                            {
                                EnbleItemByIndex(0, true);
                            }
                            else
                            {
                                EnbleItemByIndex(0, false);
                            }
                            (_topMenu.Items[0] as MenuItem).Header = ILSTheme.GetString("menu_SetParam_offlineStart");
                            (_topMenu.Items[1] as MenuItem).Visibility = Visibility.Collapsed;
                            EnbleItemByIndex(2, true);

                        }
                        if (isSingle)
                        {
                            if (setParamWorkThread.locateLoadDerectory.Length > 0)
                            {
                                EnbleItemByIndex(0, true);
                            }
                            else
                            {
                                EnbleItemByIndex(0, false);
                            }
                            (_topMenu.Items[0] as MenuItem).Header = ILSTheme.GetString("menu_SetParam_offlineStart");
                            (_topMenu.Items[1] as MenuItem).Visibility = Visibility.Visible;
                            (_topMenu.Items[1] as MenuItem).Header = ILSTheme.GetString("menu_SetParam_locateStop");
                        }
                    }
                }
            });


        }
        private void ChangeCalModel(bool isOnline)
        {
            if (setParamWorkThread.deviceoffline == true)
            {
                setParamSelectData.ModelCanSelect = false;
                setParamWorkThread.changeStateButton(false, inllpcPage);
                online = false;
            }
            else
            {
                setParamWorkThread.changeStateButton(isOnline, inllpcPage);
                online = isOnline;
            }
            SwitchMenuitem(false);
            setParamSelectData.ModelIndex = online ? 0 : 1;
            string name = online ? "在线" : "离线";
            LogHelper.Event_LogShow($"{(inllpcPage ? "来料偏差" : "定位识别")}界面，切换到{name}计算模式", true);
        }

        public static BitmapImage CreateEmptyBitmapImage()
        {
            byte[] transparentPixel = { 137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82, 0, 0, 0, 1, 0, 0, 0, 1, 8, 6, 0, 0, 0, 31, 21, 196, 137, 0, 0, 0, 13, 73, 68, 65, 84, 120, 156, 99, 100, 0, 0, 0, 2, 0, 1, 221, 213, 204, 237, 0, 0, 0, 0, 73, 69, 78, 68, 174, 66, 96, 130 };
            using (var stream = new MemoryStream(transparentPixel))
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.StreamSource = stream;
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
        }
        public void EnbleItemByIndex(int index, bool isEnable)
        {
            var menu = _topMenu.ItemContainerGenerator.ContainerFromIndex(index) as MenuItem;
            if (menu != null && _viewModel != null && _viewModel.ProjectViewModel != null)
            {
                Dispatcher.Invoke(() =>
                {
                    menu.IsEnabled = isEnable;
                });
            }
        }



        private async void asyncSaveParam()
        {

            await Task.Run(() =>
            {
                if (inllpcPage)
                {
                    if (Param.UseDeviationParamTemplate)
                    {
                        string name = deviationParamTemplateViewModel.DeviationTemplateList[Param.DeviationParamIndex].Name;
                        var path = TemplateDeviationViewModel.GetPath() + name + ".xml";
                        paramViewModel.Name = name;
                        paramViewModel.CanDelete = deviationParamTemplateViewModel.DeviationTemplateList[Param.DeviationParamIndex].CanDelete;
                        TemplateViewModel.SaveTemplateXML(path, paramViewModel);
                    }
                    TemplateDeviationViewModel.Save(paramViewModel.Deviation);
                    if (TemplateViewModel.inSetParam && paramViewModel.OperateType == typeof(TemplateDeviationViewModel))
                    {
                        Param.ModifyListAdd($"Cam{Param.deviation.DeviationCamID}", "Depth_Exp", paramViewModel.Deviation.Depth_Exp.ToString());
                        Param.ModifyListAdd($"Cam{Param.deviation.DeviationCamID}", "Depth_Gain", paramViewModel.Deviation.Depth_Gain.ToString());
                        Param.ModifyListAdd($"Cam{Param.deviation.DeviationCamID}", "Depth_AlogGain", paramViewModel.Deviation.Depth_AlogGain.ToString());
                        Param.Save();
                        MainControl.setCamCoef(Param.CamList[Param.deviation.DeviationCamID].Depth_Gain, Param.CamList[Param.deviation.DeviationCamID].Depth_AlogGain, Param.CamList[Param.deviation.DeviationCamID].Depth_Exp, Param.deviation.DeviationCamID);
                    }
                }
                else if (Param.markBoardType == 1)
                {
                    Param.ModifyListAdd($"Cam{locateParamData3_4.SelectedID}", "Exposure", locateParamData3_4.Exposure.ToString());
                    Param.ModifyListAdd($"Cam{locateParamData3_4.SelectedID}", "GainValue", locateParamData3_4.GainValue.ToString());
                    Param.ModifyListAdd($"Cam{locateParamData3_4.SelectedID}", "AlogGain", locateParamData3_4.AlogGain.ToString());
                    Param.ModifyListAdd("CalibPram", "MarkBoardHeight", locateParamData3_4.MarkBoardHeight.ToString());
                    Param.ModifyListAdd("CalibPram", "MarkBoardDepthField", locateParamData3_4.MarkBoardDepthField.ToString());
                    Param.Save();
                    MainControl.setCamCoef(Param.CamList[locateParamData3_4.SelectedID].GainValue, Param.CamList[locateParamData3_4.SelectedID].AlogGain, Param.CamList[locateParamData3_4.SelectedID].Exposure, locateParamData3_4.SelectedID);
                }
                else
                {
                    if (Param.UseLocateParamTemplate)
                    {
                        string name = locateParamViewModel.TemplateList[Param.CalibParamIndex].Name;
                        var path = TemplateCalibPramViewModel.GetPath() + name + ".xml";
                        paramViewModel.Name = name;
                        paramViewModel.CanDelete = locateParamViewModel.TemplateList[Param.CalibParamIndex].CanDelete;


                        TemplateViewModel.SaveTemplateXML(path, paramViewModel);
                    }
                    TemplateCalibPramViewModel.Save(paramViewModel.CalibParam);
                    if (TemplateViewModel.inSetParam && paramViewModel.OperateType == typeof(TemplateCalibPramViewModel))
                    {
                        Param.ModifyListAdd($"Cam{TemplateCalibPramViewModel.selectedCameraID}", "Exposure", paramViewModel.CalibParam.Exposure.ToString());
                        Param.ModifyListAdd($"Cam{TemplateCalibPramViewModel.selectedCameraID}", "GainValue", paramViewModel.CalibParam.GainValue.ToString());
                        Param.ModifyListAdd($"Cam{TemplateCalibPramViewModel.selectedCameraID}", "AlogGain", paramViewModel.CalibParam.AlogGain.ToString());
                        Param.Save();
                        MainControl.setCamCoef(Param.CamList[TemplateCalibPramViewModel.selectedCameraID].GainValue, Param.CamList[TemplateCalibPramViewModel.selectedCameraID].AlogGain, Param.CamList[TemplateCalibPramViewModel.selectedCameraID].Exposure, TemplateCalibPramViewModel.selectedCameraID);
                    }
                }
            });

            Dispatcher.Invoke(() =>
            {
                System.Windows.MessageBox.Show($"{(inllpcPage ? "来料偏差" : "定位识别")}同步参数成功");
            });
        }

        public void ChangeLocatePage()
        {
            if (Param.markBoardType == 1)
            {
                setParamWorkThread.locateParamData3_4 = new LocateParamData3_4();
                locateParamData3_4 = setParamWorkThread.locateParamData3_4;
                gridLocate1.DataContext = locateParamData3_4;
                this.setParamWorkThread.changeInputState += (online, llpcpage) =>
                {
                    if (llpcpage)
                    {
                        locateParamData3_4.IsOnlineEnable = online;

                        locateParamData3_4.IsNormalEnable = true;
                    }
                    else
                    {
                        locateParamData3_4.IsOnlineEnable = online;

                        locateParamData3_4.IsNormalEnable = true;
                    }
                };
                //locateParamData3_4.LostFocusCommand = new RelayCommand<object>(OnLostFocus);
                locateParamData3_4.OnLostFocusAction = OnLostFocus;
                gridLocate_GroupBox.Visibility = Visibility.Collapsed;
                gridLocate1_GroupBox.Visibility = Visibility.Visible;
            }
            else
            {
                gridLocate_GroupBox.Visibility = Visibility.Visible;
                gridLocate1_GroupBox.Visibility = Visibility.Collapsed;
            }
            locateParamViewModel = TemplateManagerViewModel.GetCalibTemplateViewModel();
            paramViewModel = TemplateViewModel.GetNewTemplate();
            paramViewModel.OperateType = typeof(TemplateCalibPramViewModel);
            gridLocate.DataContext = paramViewModel;
            gridLocateLoad.DataContext = paramViewModel;
            gridLocate.Tag = locateParamViewModel;
            locateParamViewModel.setParamTemplateViewModel = paramViewModel;

            setParamWorkThread.SetLocateParam(paramViewModel.CalibParam, _viewModel.MainControl);
            setParamWorkThread.swithModel(online ? setParamModel.onlineLocate : setParamModel.offlineLocateSingle);
            g1.Visibility = Visibility.Collapsed;
            g2.Visibility = Visibility.Visible;
            inllpcPage = false;
            ChangeCalModel(online);
            modelgb_Devation.Content = null;
            modelgb_Locate.Content = modelgrid;
            setParamSelectData.ModuleIndex = 1;
        }

        public void ChangeDevationPage()
        {

            deviationParamTemplateViewModel = TemplateManagerViewModel.GetDevationTemplateViewModel();

            paramViewModel = TemplateViewModel.GetNewTemplate();
            paramViewModel.OperateType = typeof(TemplateDeviationViewModel);
            g1.DataContext = paramViewModel;
            gridDevation.Tag = deviationParamTemplateViewModel;
            gridDevationExpander.Tag = deviationParamTemplateViewModel;
            deviationParamTemplateViewModel.setParamTemplateViewModel = paramViewModel;

            setParamWorkThread.SetDevationParam(paramViewModel.Deviation, _viewModel.MainControl);
            setParamWorkThread.swithModel(online ? setParamModel.onlinellpc : setParamModel.offlinellpc);
            TemplateViewModel.inSetParam = true;
            g1.Visibility = Visibility.Visible;
            g2.Visibility = Visibility.Collapsed;
            inllpcPage = true;
            ChangeCalModel(online);
            modelgb_Locate.Content = null;
            modelgb_Devation.Content = modelgrid;
            setParamSelectData.ModuleIndex = 0;
        }

        private static bool ReadPointCloudFromFile(string filename, List<float> points)
        {
            if (!File.Exists(filename))
            {
                LogHelper.Event_LogShow("读取点云不存在");
                return false;
            }

            using (StreamReader reader = new StreamReader(filename))
            {
                while (!reader.EndOfStream)
                {
                    string line = reader.ReadLine();
                    string[] parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 3)
                    {
                        float x = float.Parse(parts[0]);
                        float y = float.Parse(parts[1]);
                        float z = float.Parse(parts[2]);
                        points.AddRange(new float[] { x, y, z });
                    }
                }
            }
            return true;
        }

        private void ClearNum()
        {
            setParamWorkThread.num = 0;
            setParamWorkThread.num_right = 0;
            setParamWorkThread.num_wrong = 0;
            txtnumright.Text = "0";
            txtnumwrong.Text = "0";
            txtnum.Text = "0";
        }


        #endregion

        #region 点击事件

        private void ComboBox_PageSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!b_init)
                return;
            System.Windows.Controls.ComboBox comboBox = sender as System.Windows.Controls.ComboBox;
            string content = (comboBox.SelectedItem as ComboBoxItem).Content.ToString();
            if (content == ILSTheme.GetString("menu_SetParam_changeLocate"))
            {
                ChangeLocatePage();
                comboBox.SelectedIndex = 1;
            }
            else if (content == ILSTheme.GetString("menu_SetParam_changeDevation"))
            {
                if ((_topMenu.Items[0] as MenuItem).Header == ILSTheme.GetString("menu_SetParam_locateStop"))
                {
                    System.Windows.MessageBox.Show("单张导入还未结束，请结束后再切换页面");
                    comboBox.SelectedIndex = 0;
                    return;
                }
                ChangeDevationPage();
            }
        }

        private void ComboBox_LineSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!b_init)
                return;
            System.Windows.Controls.ComboBox comboBox = sender as System.Windows.Controls.ComboBox;
            string content = (comboBox.SelectedItem as ComboBoxItem).Content.ToString();
            string newheader = content == ILSTheme.GetString("SetParam_onlineSate") ? ILSTheme.GetString("SetParam_onlineSate") : ILSTheme.GetString("SetParam_offlineSate");
            ChangeCalModel((content == ILSTheme.GetString("SetParam_onlineSate") ? true : false));
            ClearNum();
            LogHelper.Event_LogShow($"切换到{newheader}");
        }

        private void MenuItenClick(object sender, RoutedEventArgs e)
        {
            grid.Focus();
            var button = sender as MenuItem;
            if (button.IsEnabled == false)
                return;
            if (button.Header == ILSTheme.GetString("menu_SetParam_start"))
            {


                if (inllpcPage)
                {
                    string path = Param.Str_Path + "Depth.txt";
                    if (!File.Exists(path))
                    {
                        System.Windows.MessageBox.Show("当前工程模板点云不存在，无法开始点云匹配计算");
                        return;
                    }
                    setParamWorkThread.swithModel(SetParamWorkThread.setParamModel.onlinellpc);
                    setParamWorkThread.StartOrStop(SetParamWorkThread.setParamModel.onlinellpc, true);
                }
                else
                {
                    if (setParamWorkThread.saveImageLevel > 0 && string.IsNullOrEmpty(setParamWorkThread.locateSavedDerectory))
                    {
                        System.Windows.MessageBox.Show("已选择保存图像，请先设置要保存图像的文件夹！");
                        return;
                    }
                    setParamWorkThread.swithModel(SetParamWorkThread.setParamModel.onlineLocate);
                    setParamWorkThread.StartOrStop(SetParamWorkThread.setParamModel.onlineLocate, true);
                }
                SwitchMenuitem(true);
                setParamSelectData.MoudleCanSelect = false;
                setParamSelectData.ModelCanSelect = false;
                _viewModel.SetAllRole(false);
            }
            else if (button.Header == ILSTheme.GetString("menu_SetParam_stop"))
            {
                button.Header = ILSTheme.GetString("menu_SetParam_start");
                SwitchMenuitem(true, false, true);
                if (inllpcPage)
                {
                    setParamWorkThread.StartOrStop(SetParamWorkThread.setParamModel.onlinellpc, false);
                }
                else
                {
                    setParamWorkThread.StartOrStop(SetParamWorkThread.setParamModel.onlineLocate, false);
                }

            }
            else if (button.Header == ILSTheme.GetString("menu_SetParam_offlineStart"))
            {
                if (inllpcPage)
                {
                    string path = Param.Str_Path + "Depth.txt";
                    if (!File.Exists(path))
                    {
                        System.Windows.MessageBox.Show("当前工程模板点云不存在，无法开始点云匹配计算");
                        return;
                    }
                }
                _viewModel.SetAllRole(false);
                SwitchMenuitem(true);
                setParamSelectData.MoudleCanSelect = false;
                setParamSelectData.ModelCanSelect = false;
                if (inllpcPage)
                {

                    setParamWorkThread.swithModel(SetParamWorkThread.setParamModel.offlinellpc);
                    setParamWorkThread.StartOrStop(SetParamWorkThread.setParamModel.offlinellpc, true);
                }
                else
                {
                    if ((_topMenu.Items[0] as MenuItem).Header != ILSTheme.GetString("menu_SetParam_locateStop"))
                    {
                        int count = setParamWorkThread.GetCountDirectory();
                        if (count == 0)
                        {
                            System.Windows.MessageBox.Show("选择的导入路径没有图片，请重新选择");
                            SwitchMenuitem(false);
                            setParamWorkThread.finishWork.Invoke();
                            return;
                        }
                        if (setParamWorkThread.isMutiOfflineCal)
                            ClearNum();
                    }
                    setParamWorkThread.swithModel(SetParamWorkThread.setParamModel.offlineLocateSingle);
                    setParamWorkThread.StartOrStop(SetParamWorkThread.setParamModel.offlineLocateSingle, true);
                    if (!setParamWorkThread.isMutiOfflineCal)
                    {
                        //SwitchMenuitem(true, true);
                        setParamWorkThread.isfinishsinglelocate = false;
                    }
                }
            }
            else if (button.Header == ILSTheme.GetString("menu_SetParam_locateStop"))
            {
                ClearNum();
                SwitchMenuitem(false);
                LogHelper.Event_LogShow("单张导入计算中断", true);
            }
            else if (button.Header == ILSTheme.GetString("menu_SetParam_saveParam"))
            {
                asyncSaveParam();
            }
        }
        private void savePointCloud_Checked(object sender, RoutedEventArgs e)
        {
            if (setParamWorkThread == null)
                return;
            var checkbox = sender as System.Windows.Controls.CheckBox;
            if (checkbox.IsChecked == true)
            {
                setParamWorkThread.offlinePath = "1";
                //LogHelper.Event_LogShow($"来料偏差在线模式:保存点云到本地功能打开", true);
            }
            else
            {
                setParamWorkThread.offlinePath = "";
                //LogHelper.Event_LogShow($"来料偏差在线模式:保存点云到本地功能关闭", true);
            }
        }

        private void loadOfflinePoint_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "离线点云|*.txt";
            dialog.InitialDirectory = Param.logPath + "\\PCD";
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                setParamWorkThread.offlinePath = dialog.FileName;
                SwitchMenuitem(false);
                ((Button)sender).ToolTip = "离线点云:" + setParamWorkThread.offlinePath;
                ToolTipService.SetInitialShowDelay(sender as Button, 0);
                LogHelper.Event_LogShow($"来料偏差离线模式:设置离线点云路径为{setParamWorkThread.offlinePath}", true);
            }
        }

        private void loadModelPoint_Click(object sender, RoutedEventArgs e)
        {
            List<float> pointslist = new List<float>();
            string path = Param.Str_Path + "Depth.txt";
            bool readres = ReadPointCloudFromFile(path, pointslist);
            if (readres)
            {
                pointCloudControl.ShowPoint(pointslist.ToArray(), new float[0], new float[16] {
            // 按行优先顺序填充矩阵元素
            1, 0, 0, 0,
            0, 1, 0, 0,
            0, 0, 1, 0,
            0, 0, 0, 1
        });
            }
            else
            {
                LogHelper.Event_LogShow("导入模板点云失败", true, LogLevel.Error);
            }

        }
        private void OuterGrid_MouseDown(object sender, MouseButtonEventArgs e)
        {
            (sender as UIElement)?.Focus();
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (setParamWorkThread != null)
            {
                setParamWorkThread.saveImageLevel = (sender as System.Windows.Controls.ComboBox).SelectedIndex;
            }
        }

        private void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            string directory = Param.logPath + "\\setParamImg";
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            var folderBrowserDialog = new FolderBrowserDialog();
            folderBrowserDialog.Description = "导入文件夹选择";
            folderBrowserDialog.ShowNewFolderButton = true;
            folderBrowserDialog.InitialDirectory = directory;
            //folderBrowserDialog.SelectedPath = directory;
            DialogResult result = folderBrowserDialog.ShowDialog();

            if (result == DialogResult.OK)
            {
                setParamWorkThread.locateLoadDerectory = folderBrowserDialog.SelectedPath;
                ((Button)sender).ToolTip = "导入:" + setParamWorkThread.locateLoadDerectory;
                ToolTipService.SetInitialShowDelay((sender as Button), 0);
                SwitchMenuitem(false);
                LogHelper.Event_LogShow($"定位识别离线模式:导入文件夹设置为:{setParamWorkThread.locateLoadDerectory}", true);
            }
        }
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string directory = Param.logPath + "\\setParamImg";
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            var folderBrowserDialog = new FolderBrowserDialog();
            folderBrowserDialog.Description = "导出文件夹选择";
            folderBrowserDialog.ShowNewFolderButton = true;
            folderBrowserDialog.InitialDirectory = directory;
            System.Windows.Forms.DialogResult result = folderBrowserDialog.ShowDialog();

            if (result == System.Windows.Forms.DialogResult.OK)
            {
                setParamWorkThread.locateSavedDerectory = folderBrowserDialog.SelectedPath;
                (sender as System.Windows.Controls.Button).ToolTip = "导出:" + setParamWorkThread.locateSavedDerectory;
                ToolTipService.SetInitialShowDelay((sender as System.Windows.Controls.Button), 0);
                LogHelper.Event_LogShow($"定位识别在线模式:保存图片文件夹设置为:{setParamWorkThread.locateSavedDerectory}", true);
            }
        }

        private void selectedLoadStyleChanged(object sender, SelectionChangedEventArgs e)
        {
            int index = (sender as System.Windows.Controls.ComboBox).SelectedIndex;
            if (setParamWorkThread == null)
                return;
            setParamWorkThread.isMutiOfflineCal = index > 0 ? false : true;
            ClearNum();
            if (setParamWorkThread.isMutiOfflineCal || online)
            {
                SwitchMenuitem(false);
            }
        }

        private void LocateDepthImageShowButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            if (button.Content.ToString() == ILSTheme.GetString("SetParam_locateDepthImgShow"))
            {
                SwitchMenuitem(true, false, true, true);
                setParamSelectData.MoudleCanSelect = false;
                setParamSelectData.ModelCanSelect = false;
                _viewModel.SetAllRole(false);


                _viewModel.MainControl?.SetRoiFlag(true);
                setParamWorkThread.swithModel(setParamModel.onlineDepthImage);
                setParamWorkThread.StartOrStop(setParamModel.onlineDepthImage, true);
                button.Content = ILSTheme.GetString("SetParam_locateDepthImgClose");
                ImageRgb.MouseMove += ImageRgb_MouseMove;
                ImageRgb.MouseLeave += (sender, e) => { CalcuateDepth(-100, -100); };
            }
            else
            {
                _viewModel.MainControl?.SetRoiFlag(false);
                setParamWorkThread.StartOrStop(setParamModel.onlineDepthImage, false);
                setParamWorkThread.swithModel(setParamModel.onlineLocate);
                //_viewModel.MainControl.OnSetParamLocateImagesCallback?.Invoke(null,null,null);
                button.Content = ILSTheme.GetString("SetParam_locateDepthImgShow");
                ImageRgb.MouseMove -= ImageRgb_MouseMove;
                ImageRgb.MouseLeave -= (sender, e) => { CalcuateDepth(-100, -100); };

                SwitchMenuitem(false);
                _viewModel.SetAllRole(true);
            }


        }

        private void ImageRgb_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            CalcuateDepth((int)ImageRgb.ImageViewModel.MousePoint.X, (int)ImageRgb.ImageViewModel.MousePoint.Y);
        }

        private void CalcuateDepth(int x, int y)
        {
            try
            {
                if (setParamWorkThread.data_Depth16 != null)
                {
                    int dataIndex = y * 1280 * 2 + x * 2;
                    ushort pixelValue;
                    if (x < 0 && y < 0)
                    {
                        pixelValue = 0;
                    }
                    else
                    {
                        pixelValue = BitConverter.ToUInt16(setParamWorkThread.data_Depth16, dataIndex + 1280 * 960 * 2 * (Param.deviation.DeviationCamID));
                    }
                    heightvalueTB.Text = "高度值：" + ((float)pixelValue / 1000).ToString() + "m";
                    double left = 10; // 左侧偏移
                    double bottom = 10; // 底部偏移
                    if (x == -100 && y == -100)
                    {
                        Canvas.SetLeft(heightvalueTB, -100);
                        Canvas.SetTop(heightvalueTB, -100);
                    }
                    else
                    {
                        Canvas.SetLeft(heightvalueTB, left);
                        Canvas.SetTop(heightvalueTB, ImageRgb.ActualHeight - heightvalueTB.ActualHeight - bottom);
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow($"高度值显示出错：{ex.ToString()}", LogLevel.Error); //调用TsLib库
            }
        }
        #endregion
    }

    public partial class SetParamSelectData : ObservableObject
    {
        [ObservableProperty]
        private int moduleIndex;

        [ObservableProperty]
        private int modelIndex;

        [ObservableProperty]
        private bool moudleCanSelect = true;

        [ObservableProperty]
        private bool modelCanSelect = true;

        [ObservableProperty]
        private int locateLoadStyle = 0;

        [ObservableProperty]
        private int locateSaveLevel = 0;
    }


}
