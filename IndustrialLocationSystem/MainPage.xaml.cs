using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using IndustrialLocationSystem.Dialogs;
using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;
using IndustrialLocationSystem.UI.Base;
using IndustrialLocationSystem.Utils;
using Microsoft.CodeAnalysis;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Xml.Linq;
using TsLib;
using Application = System.Windows.Application;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using CommandManager = IndustrialLocationSystem.UI.Base.CommandManager;
using TextBox = System.Windows.Controls.TextBox;

namespace IndustrialLocationSystem.UI
{
    /// <summary>
    /// MainPage.xaml 的交互逻辑
    /// </summary>
    public partial class MainPage : BaseSubView
    {
        private readonly string llpc = ILSTheme.GetString("menu_llpc");
        private readonly string tzhi = ILSTheme.GetString("menu_t_zhi");
        private readonly string qdong = ILSTheme.GetString("menu_q_dong");
        private readonly string gbdwms = ILSTheme.GetString("menu_gbdwms");
        private readonly string kqdwms = ILSTheme.GetString("menu_kqdwms");
        private readonly string tgdqd = ILSTheme.GetString("menu_tgdqd");
        private readonly string cqdqz = ILSTheme.GetString("menu_cqdqz");
        private readonly string cxllpc = ILSTheme.GetString("menu_cxllpc");
        private readonly string server_status = ILSTheme.GetString("menu_server_status");
        private readonly string ckllpcjg = ILSTheme.GetString("menu_ckllpcjg");
        private readonly string qhgc = ILSTheme.GetString("menu_qhgc");

        private readonly Menu? _topMenu;
        MainWindowUIViewModel? _viewModel;
        ObservableCollection<GunStateViewModel>? GunStateCollection;
        ObservableCollection<GunResultViewModel>? GunResultCollection;
        DispatcherTimer NowDiskDateTimer;
        DispatcherTimer DiskTimer;

        public string NowDisDateTimerStr { get; set; }

        private PictureControl? _modelControl => _pictureControls?.FirstOrDefault();

        List<PictureControl> _pictureControls = new List<PictureControl>();
        GridLength _gridHeightCache;

        public MainPage(Menu item, Menu item2, MainWindowUIViewModel model)
        {
            InitializeComponent();
            _topMenu = item;
            Loaded += MainPage_Loaded;
            Unloaded += MainPage_Unloaded;
            _viewModel = model;
            this.DataContext = _viewModel.MainPageViewModel;
            logControl.BindingItemsSource(_viewModel?.LogViewModel);
            GunResultCollection = new ObservableCollection<GunResultViewModel>();
            GunStateCollection = new ObservableCollection<GunStateViewModel>();
            InitCallBack();
            GunStateListView.ItemsSource = GunStateCollection;
            GunResultListView.ItemsSource = GunResultCollection;
            NowDiskDateTimer = new DispatcherTimer() { Interval = TimeSpan.FromSeconds(1) };
            NowDiskDateTimer.Tick += new EventHandler(NowDiskDateTimer_Tick);
            NowDiskDateTimer.Start();
            DiskTimer_Tick(null, null);
            DiskTimer = new DispatcherTimer() { Interval = TimeSpan.FromSeconds(10) };
            DiskTimer.Tick += new EventHandler(DiskTimer_Tick);
            DiskTimer.Start();
            string file = Param.configPath + "\\logo.png";

            if (File.Exists(file))
            {
                Uri uri = new Uri(file);
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                using (Stream ms = new MemoryStream(File.ReadAllBytes(file)))
                {
                    bitmap.StreamSource = ms;
                    bitmap.EndInit();
                    bitmap.Freeze();
                }
                LogoImage.Source = bitmap;
            }

            // 接到来自 MainControl 的来料偏差计算结束的消息后，启用切换工程按钮
            WeakReferenceMessenger.Default.Register<string, string>(this, "setoff", (_, m) =>
            {
                if (m == "offset_done")
                    EnableMunuItemByName(qhgc, true);
            });
        }

        private void DiskTimer_Tick(object? sender, EventArgs e)
        {
            string driveName = "D";
            DriveInfo drive = new DriveInfo(driveName);
            double freeSpace = 0;
            double totalSpace = 0;

            if (drive.IsReady)
            {
                freeSpace = drive.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
                totalSpace = drive.TotalSize / (1024.0 * 1024.0 * 1024.0);
                if (freeSpace < (50 / 1024.0) && Param.IsSaveTighteningImage && _viewModel.MainControl.prostate == ProState.Offset)
                {
                    System.Windows.MessageBox.Show("保存拧紧图功能已打开，D盘容量不足50MB！");
                }
            }

            _viewModel.MainPageViewModel.BottomBarDiskText = $"D盘可用容量/总容量：{freeSpace.ToString("F0")} GB / {totalSpace.ToString("f0")} GB   ";
        }

        private void NowDiskDateTimer_Tick(object? sender, EventArgs e)
        {
            var now = DateTime.Now;
            NowDisDateTimerStr = now.ToString();
            this.NowTime_TextBlock.Text = NowDisDateTimerStr;
            string sTime = now.ToString("HH:mm");
            if ("08:00" == sTime)
            {
                Task.Run(() =>
                {
                    try
                    {
                        int savedays = Param.SaveTighteningImage.SaveDays;

                        if (!Param.IsSaveTighteningImage || !Param.SaveTighteningImage.IsAutoSave)
                            return;

                        LogHelper.Event_LogShow("删除图片开始");
                        foreach (var monthDirectory in Directory.GetDirectories(Param.logPath + "\\Images"))
                        {
                            // 提取年份-月份部分，比如 "2024-9"
                            string[] yearMonthParts = System.IO.Path.GetFileName(monthDirectory).Split('-');
                            if (yearMonthParts.Length != 2 ||
                                !int.TryParse(yearMonthParts[0], out int year) ||
                                !int.TryParse(yearMonthParts[1], out int month))
                            {
                                continue; // 跳过无效的文件夹
                            }

                            foreach (var dayDirectory in Directory.GetDirectories(monthDirectory))
                            {
                                // 提取日期部分，比如 "2024-9-14"
                                string folderName = System.IO.Path.GetFileName(dayDirectory);
                                if (!DateTime.TryParseExact(folderName, "yyyy-M-d", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime folderDate))
                                    continue;

                                if ((now - folderDate).TotalDays > savedays)
                                {
                                    try
                                    {
                                        Console.WriteLine($"删除文件夹: {dayDirectory}");
                                        Directory.Delete(dayDirectory, true);
                                    }
                                    catch (Exception ex)
                                    {
                                        LogHelper.Event_LogShow("删除图片文件夹失败");
                                    }
                                }
                            }
                        }
                        LogHelper.Event_LogShow("删除图片结束");
                    }
                    catch (Exception ex)
                    {

                        LogHelper.Event_LogShow("删除图片出错");
                    }
                });
            }

        }

        private void InitCallBack()
        {
            try
            {
                Param.ChangeCameraAction += _viewModel.MainControl.updatecameraParam;
                Param.ChangeCameraParamAction += _viewModel.MainControl.UpdateAllCameraParam;
                Param.UpdateTopMenuAction += UpdateTopMenu;
                Param.UpdateIModeAction += _viewModel.MainControl.UpdateMode;
                Param.GlobalParamChanged += Param_GlobalParamChanged;
                if (_viewModel?.MainControl?.OnGunResultCallBack == null)
                {
                    _viewModel.MainControl.OnGunResultCallBack = ((sender, i, args) =>
                    {
                        this.Dispatcher.Invoke(delegate
                        {

                            if (sender.Equals("clear"))
                            {
                                GunResultCollection?.Clear();
                            }
                            else if (sender.Equals("add"))
                            {
                                // GunResultCollection?.Clear();
                                //args?.ForEach(p => GunResultCollection?.Add(p));
                                GunResultCollection?.Add(args);
                                //选中并滚动到最后一条数据
                                int lastIndex = GunResultListView.Items.Count - 1;
                                this.GunResultListView.SelectedIndex = lastIndex;
                                this.GunResultListView.ScrollIntoView(GunResultListView.SelectedItem);
                            }
                        });
                    });
                }

                if (_viewModel.MainControl.OnGunStateCallBack == null)
                {
                    _viewModel.MainControl.OnGunStateCallBack = ((sender, i, args) =>
                    {
                        this.Dispatcher.Invoke(new Action(delegate
                        {
                            switch (sender)
                            {
                                case "add":
                                    GunStateCollection?.Add(args);
                                    UpdateGunState();
                                    break;
                                case "clear":
                                    GunStateCollection?.Clear();
                                    UpdateGunState();
                                    break;
                                case "modify":
                                    GunStateCollectionModify(i, args);
                                    UpdateGunState();
                                    break;
                                case "remove":
                                    RemoveGunState();
                                    break;
                                default:
                                    break;
                            }
                        }));
                    });
                }

                if (_viewModel.MainControl.OnOnlyGunPositionStateCallBack == null)
                {
                    _viewModel.MainControl.OnOnlyGunPositionStateCallBack = ((errlevel, i) =>
                    {
                        try
                        {
                            if (!Param.isOnPositonGradient)
                            {
                                return;
                            }
                            this.Dispatcher.Invoke(new Action(delegate
                            {
                                if (GunStateCollection.Count() > i)
                                    GunStateCollection[i].GunPositionStateConverterParameter = errlevel.ToString();
                            }));
                        }
                        catch (Exception ex)
                        {

                            LogHelper.Event_LogShow(ex.ToString(), TsLib.LogLevel.Error);
                        }
                    });
                }

                if (_viewModel.MainControl.LoadMainPageMarkCircleActionSH == null)   //加闪烁
                    _viewModel.MainControl.LoadMainPageMarkCircleActionSH = ((gunId, list, borderThickness, i, radius, color) =>
                    {
                        Dispatcher.Invoke(() =>
                        {
                            //if (_modelControl == null)
                            //    _modelControl = TryGetCurrentModelControl();
                            if (list != null && _modelControl != null && _modelControl._markPoint != null)
                            {
                                //_modelControl._markPoint.ClearCircle(gunId);
                                _modelControl._markPoint.removecircle(gunId);
                                try
                                {
                                    if (!String.IsNullOrEmpty(list[i].Color))
                                    {
                                        BrushConverter brushConverter = new BrushConverter();
                                        var obj = brushConverter.ConvertFromString(color);

                                        if (obj != null && (Brush)obj != null)
                                        {
                                            Brush brush = (Brush)obj;
                                            _modelControl._markPoint.CircleBrush = brush;
                                            _modelControl._markPoint.AddCircle2(gunId, list[i], "", radius, brush, borderThickness);
                                        }
                                    }

                                    else
                                        _modelControl._markPoint.AddCircle2(gunId, list[i], "", radius, Brushes.Blue, borderThickness);
                                }
                                catch (Exception ex) { 
                                
                                }
                            }

                        });


                    });

                if (_viewModel.MainControl.LoadMainPageMarkCircleActionQC == null)
                    _viewModel.MainControl.LoadMainPageMarkCircleActionQC = ((gunId, list) =>
                    {
                        Dispatcher.Invoke(() =>
                        {

                            if (list != null && _modelControl != null && _modelControl._markPoint != null)
                            {
                                _modelControl._markPoint.clearallpoint();
                            }

                        });


                    });

                if (_viewModel.MainControl.OnOffSetCallback == null)
                    _viewModel.MainControl.OnOffSetCallback = ((success, isDone) =>
                    {
                        if (success && isDone)
                        {
                            //EnableMunuItemByName(llpc, true);
                            //EnableMunuItemByName(qdong, true);

                            if (!String.IsNullOrEmpty(Param.publicData.m_StrRole) && !String.Equals(Param.publicData.m_StrRole != null, "操作员"))
                            {
                                _viewModel.IsTechMenuEnable = true;
                                _viewModel.IsParamSetMenuEnable = true;
                                _viewModel.IsSetParamMenuEnable = true;

                            }
                            _viewModel.IsLoadFileMenuEnable = true;
                            EnableMunuItemByName(ckllpcjg, true);
                            _viewModel.MainControl.ckllpcEnble = true;
                            EnableMunuItemByName(cxllpc, true);
                        }
                        else if (!success && isDone)
                        {
                            EnableMunuItemByName(llpc, !_viewModel.MainControl.preoffline);

                            EnableMunuItemByName(cxllpc, false);
                            _viewModel.MainControl.AddGradientBackground?.Invoke(false, 1, 0, 1);

                        }
                        else if (success && !isDone)
                        {
                            EnableMunuItemByName(llpc, false);
                            EnableMunuItemByName(qdong, false);
                            EnableMunuItemByName(tzhi, false);
                            EnableMunuItemByName(gbdwms, false);
                            EnableMunuItemByName(kqdwms, false);
                            EnableMunuItemByName(tgdqd, false);
                            EnableMunuItemByName(server_status, false);
                            EnableMunuItemByName(ckllpcjg, false);
                            EnableMunuItemByName(cxllpc, false);
                            _viewModel.IsTechMenuEnable = false;
                            _viewModel.IsParamSetMenuEnable = false;
                            _viewModel.IsSetParamMenuEnable = false;
                            _viewModel.IsLoadFileMenuEnable = false;
                        }
                        else
                        {
                            EnableMunuItemByName(llpc, false);
                            EnableMunuItemByName(cxllpc, false);
                        }

                        EnableMunuItemByName(tzhi, true);
                        EnableMunuItemByName(qdong, true);
                        EnableMunuItemByName(gbdwms, true);
                        EnableMunuItemByName(kqdwms, true);
                        EnableMunuItemByName(tgdqd, true);
                        EnableMunuItemByName(server_status, true);
                        // EnableMunuItemByName(ckllpcjg, true);      //需要注销
                        _viewModel.SetRole(Param.UserRole);
                    });
                if (_viewModel.MainControl.OnOffSetFailedCallback == null)
                {
                    _viewModel.MainControl.OnOffSetFailedCallback = (() =>
                    {
                        EnableMunuItemByName(llpc, true);
                        EnableMunuItemByName(qdong, true);
                        EnableMunuItemByName(tzhi, true);
                        EnableMunuItemByName(gbdwms, true);
                        EnableMunuItemByName(kqdwms, true);
                        EnableMunuItemByName(ILSTheme.GetString("menu_debugItem"), true);
                        EnableMunuItemByName(ckllpcjg, true);
                        _viewModel.MainControl.ckllpcEnble = true;
                        EnableMunuItemByName(cxllpc, true);
                        _viewModel.SetRole(Param.UserRole);
                    });
                }
                if (_viewModel.MainControl.OnStartCallback == null)
                    _viewModel.MainControl.OnStartCallback = ((enable, device_offline) =>
                    {
                        Dispatcher.Invoke(() =>
                        {
                            if (enable)
                            {
                                if (_viewModel != null && _viewModel.MainPageViewModel != null)
                                {
                                    _viewModel.MainPageViewModel.SetName(qdong, tzhi);

                                    if (_viewModel.MainPageViewModel.MenuListViewModel.Any(x => x.Name.Equals(kqdwms)))
                                    {
                                        bool success = SetLocationMode(kqdwms);
                                        if (success)
                                            _viewModel.MainPageViewModel.SetName(kqdwms, gbdwms);
                                    }
                                }

                                EnableMunuItemByName(tzhi, true);
                                EnableMunuItemByName(llpc, !_viewModel.MainControl.preoffline);
                                EnableMunuItemByName(server_status, true);
                                EnableMunuItemByName(ckllpcjg, _viewModel.MainControl.ckllpcEnble);
                                EnableMunuItemByName(cxllpc, !_viewModel.MainControl.preoffline);
                            }
                            else
                            {
                                _viewModel.MainPageViewModel.SetName(tzhi, qdong);
                                EnableMunuItemByName(qdong, !device_offline);
                                EnableMunuItemByName(llpc, false);
                                EnableMunuItemByName(cxllpc, false);

                                _viewModel.IsCameraCaliMenuEnable = !_viewModel.MainControl.preoffline;//标定
                                _viewModel.IsTechMenuEnable = !_viewModel.MainControl.preoffline;
                                _viewModel.SetRole(Param.UserRole);
                            }
                        });
                    });

                if (_viewModel.MainControl.OnOnlyStartCallback == null)
                    _viewModel.MainControl.OnOnlyStartCallback = ((enable) =>
                    {
                        Dispatcher.Invoke(() =>
                        {
                            if (enable)
                            {
                                if (_viewModel != null && _viewModel.MainPageViewModel != null && _viewModel._tabManager.IsInMainPage)
                                {
                                    _viewModel.MainPageViewModel.SetName(qdong, tzhi);
                                    EnableMunuItemByName(ckllpcjg, _viewModel.MainControl.ckllpcEnble);
                                    //if (_viewModel.MainPageViewModel.MenuListViewModel.Any(x => x.Name.Equals(kqdwms)))
                                    //{
                                    //    bool success = SetLocationMode(kqdwms);
                                    //    if (success)
                                    //        _viewModel.MainPageViewModel.SetName(kqdwms, gbdwms);
                                    //}



                                }
                            }
                            else
                            {
                                _viewModel.MainPageViewModel.SetName(tzhi, qdong);
                            }
                        });
                    });

                if (_viewModel.MainControl.AddMainPageMarkInfoAction == null)  //加文字
                    _viewModel.MainControl.AddMainPageMarkInfoAction = ((id, markInfo, num, size, color, borderThickness) =>
                    {
                        Dispatcher.Invoke(() =>
                        {
                            // 如果传入的 color=-1，表示当前点属于一个未完成的互锁同步组
                            try
                            {
                                string str = color >= 0 ? Param.GunList[color].Color_box : "";
                                if (_modelControl != null && _modelControl._markPoint != null)
                                {
                                    if (!String.IsNullOrEmpty(str))
                                    {
                                        BrushConverter brushConverter = new BrushConverter();
                                        var obj = brushConverter.ConvertFromString(str);

                                        if (obj != null && (Brush)obj != null)
                                        {
                                            Brush brush = (Brush)obj;
                                            //_modelControl._markPoint.removepoint(id, num);
                                            _modelControl._markPoint.AddPoint(id, markInfo, num, size, brush, borderThickness);
                                        }
                                    }
                                    else
                                    {
                                        //_modelControl._markPoint.removepoint(id, num);
                                        _modelControl._markPoint.AddPoint(id, markInfo, num, size, Brushes.Blue, borderThickness);
                                    }

                                }
                            }
                            catch (Exception e)
                            {

                            };
                        
                        });

                    });

                if (_viewModel.MainControl.AddMainPageMarkBaInfoAction == null)  //加背景
                    _viewModel.MainControl.AddMainPageMarkBaInfoAction = ((id, markInfo, num, size, color, borderThickness) =>
                    {
                        Dispatcher.Invoke(() =>
                        {
                            if (_modelControl != null && _modelControl._markPoint != null)
                            {
                                Brush brush = color switch
                                {
                                    0 => Brushes.SkyBlue,
                                    1 => Brushes.Green,
                                    _ => new SolidColorBrush(new Color { R = 0, G = 128, B = 0, A = 192 }), // 互锁模式下的特殊半完成状态
                                };
                                _modelControl._markPoint.removepoint(id, num);
                                _modelControl._markPoint.AddPointEx(id, markInfo, num, size, brush, borderThickness);
                            }
                        });
                    });

                if (_viewModel.MainControl.LoadMainPageModelImage == null)
                    _viewModel.MainControl.LoadMainPageModelImage = ((file) =>
                    {
                        Dispatcher.Invoke(() =>
                        {
                            if (_modelControl != null)
                            {

                                if (!String.IsNullOrEmpty(file) && File.Exists(file) && _modelControl._picViewModel != null)
                                {
                                    Uri uri = new Uri(file);
                                    BitmapImage bitmap = new BitmapImage();
                                    bitmap.BeginInit();
                                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                                    using (Stream ms = new MemoryStream(File.ReadAllBytes(file)))
                                    {
                                        bitmap.StreamSource = ms;
                                        bitmap.EndInit();
                                        bitmap.Freeze();
                                    }
                                    if (_modelControl._markPoint != null)
                                    {
                                        _modelControl._markPoint.ClearMark();
                                    }
                                    _modelControl._picViewModel.ImageViewModel.Image = (BitmapSource)bitmap;
                                    _modelControl.Reload(_modelControl._picViewModel.ImageViewModel.Image.PixelWidth, _modelControl._picViewModel.ImageViewModel.Image.PixelHeight);
                                }

                            }

                        });

                    });

                if (_viewModel != null && _viewModel.MainControl != null && _viewModel.MainControl.ImageCallBack == null)
                {
                    _viewModel.MainControl.ImageCallBack = ((images, width, height, out_i) =>
                    {
                        this.PictureGrid.Dispatcher.Invoke(new Action(delegate
                        {
                            try
                            {
                                if (images.Count <= 0)
                                {
                                    LogHelper.Event_LogShow("MainPage:相机图像为空", LogLevel.Error);
                                    return;
                                }

                                List<PictureControl> cameraImageList = _pictureControls.FindAll(t => t._picViewModel.ImageViewModel.IsCameraImage == true);
                                if (images.Count < cameraImageList.Count)
                                {
                                    LogHelper.Event_LogShow("MainPage:相机图像少于图片显示控件个数", LogLevel.Error);
                                    return;
                                }

                                for (int i = 0; i < cameraImageList.Count; i++)
                                {
                                    var viewModel = cameraImageList[i].DataContext as PicViewModel;

                                    if (Param.IsImagePositionBox && i == _viewModel.MainControl.PositionBoxCameraId)
                                    {
                                        Common.x = _viewModel.MainControl.PositionBoxRect.X;
                                        Common.y = _viewModel.MainControl.PositionBoxRect.Y;
                                        Common.width = _viewModel.MainControl.PositionBoxRect.Width;
                                        Common.height = _viewModel.MainControl.PositionBoxRect.Height;
                                        viewModel.ImageViewModel.Image = Common.DrawRectangleOnImage(images[i]);
                                    }
                                    else
                                    {
                                        viewModel.ImageViewModel.Image = Common.ImageFormat(images[i]);
                                    }
                                    viewModel.ImageViewModel.Width = width;
                                    viewModel.ImageViewModel.Height = height;
                                    cameraImageList[i].Reload_Ex(width, height);
                                }
                            }
                            catch (Exception ex)
                            {
                                LogHelper.Event_LogShow(ex.ToString());
                            }
                        }));
                    });
                }

                _viewModel.MainControl.ImageSaveCallBack = ((path, fileName, updatatemp) =>
                    {
                        try
                        {
                            if (!Directory.Exists(path))
                            {
                                Directory.CreateDirectory(path);
                            }
                            List<PictureControl> cameraImageList = _pictureControls.FindAll(t => t._picViewModel.ImageViewModel.IsCameraImage == true);


                            for (int i = 0; i < cameraImageList.Count; i++)
                            {
                                BitmapSource bitmapSource = null;

                                Dispatcher.Invoke(
                                    () =>
                                    {
                                        PicViewModel viewModel = cameraImageList[i].DataContext as PicViewModel;
                                        bitmapSource = viewModel.ImageViewModel.Image.Clone();
                                        bitmapSource.Freeze();
                                    }
                                    );
                                BitmapSource watermarkedImage = Common.AddWatermark(bitmapSource, "工程名：" + Param.project + "\r\n" + "位置序号：" + updatatemp.currentPos);
                                string fileFullName = $"{path}\\{fileName}_{i}.jpg";
                                using (FileStream stream = new FileStream(fileFullName, FileMode.Create))
                                {
                                    JpegBitmapEncoder encoder = new JpegBitmapEncoder();

                                    encoder.QualityLevel = 75;

                                    encoder.Frames.Add(BitmapFrame.Create(watermarkedImage));
                                    encoder.Save(stream);
                                }

                            }
                        }
                        catch (Exception ex)
                        {

                            LogHelper.Event_LogShow("存图报错", LogLevel.Error);
                        }
                    });

                if (_viewModel != null && _viewModel.MainControl != null && _viewModel.MainControl.ImageIRCallBack == null)
                {
                    _viewModel.MainControl.ImageIRCallBack = ((images, width, height, out_i) =>
                    {
                        this.PictureGrid.Dispatcher.Invoke(new Action(delegate
                        {
                            if (images.Count <= 0)
                            {
                                LogHelper.Event_LogShow("MainPage:相机图像为空", LogLevel.Error);
                                return;
                            }

                            List<PictureControl> cameraImageList = _pictureControls.FindAll(t => t._picViewModel.ImageViewModel.IsCameraImage == true);
                            if (images.Count < cameraImageList.Count)
                            {
                                LogHelper.Event_LogShow("MainPage:相机图像少于图片显示控件个数", LogLevel.Error);
                                return;
                            }

                            for (int i = 0; i < cameraImageList.Count; i++)
                            {
                                var viewModel = cameraImageList[i].DataContext as PicViewModel;

                                viewModel.ImageViewModel.Image = Common.ImageFormat(images[i], PixelFormats.Gray8);
                                viewModel.ImageViewModel.Width = width;
                                viewModel.ImageViewModel.Height = height;
                                cameraImageList[i].Reload(width, height);
                            }
                        }));
                    });
                }

                if (_viewModel.MainControl.UpdateLabelContentAction == null)
                {
                    _viewModel.MainControl.UpdateLabelContentAction = ((id, deviation) =>
                    {
                        if (_viewModel.MainPageViewModel != null)
                        {
                            if (!String.IsNullOrEmpty(deviation))
                            {
                                _viewModel.MainPageViewModel.Deviation = deviation;
                            }
                            if (!String.IsNullOrEmpty(id) && Param.publicData.b_Depth)
                            {
                                _viewModel.MainPageViewModel.Id = id;
                            }
                        }
                    });
                }
                if (_viewModel.MainControl.OnCreateProjectCallBack == null)
                {
                    _viewModel.MainControl.OnCreateProjectCallBack = ((name) =>
                    {
                        if (!string.IsNullOrEmpty(name) && _viewModel.MainPageViewModel != null)
                        {
                            _viewModel.MainControl.UpdateProjectName(name);
                            _viewModel.MainPageViewModel.ProjectName = name;

                        }
                    });
                }

                if (_viewModel.MainControl.OnLoadProjectCallBack == null)
                {
                    _viewModel.MainControl.OnLoadProjectCallBack = ((name) =>
                    {
                        if (!string.IsNullOrEmpty(name) && _viewModel.MainPageViewModel != null)
                        {
                            //_viewModel.MainControl.UpdateProjectName(name);
                            _viewModel.MainPageViewModel.ProjectName = name;

                        }
                    });
                }

                if (_viewModel.MainControl.OnUpdateProductIDCallBack == null)
                {
                    _viewModel.MainControl.OnUpdateProductIDCallBack = ((name) =>
                    {
                        if (!string.IsNullOrEmpty(name) && _viewModel.MainPageViewModel != null)
                        {
                            Param.productID = name;
                            _viewModel.MainPageViewModel.Id = name;
                        }
                    });
                }

                if (_viewModel.MainControl.OnMainClearCallback == null)
                {
                    _viewModel.MainControl.OnMainClearCallback = ((flag) =>
                    {
                        this.Dispatcher.Invoke(() =>
                        {
                            _modelControl.ClearDrawOrMark();
                            if (flag)
                            {
                                _modelControl._picViewModel.ImageViewModel.Image = null;
                            }

                        });
                    });
                }

                if (_viewModel.MainControl.OnCameraOfflineCallback == null)
                {
                    _viewModel.MainControl.OnCameraOfflineCallback = (() =>
                    {
                        this.Dispatcher?.Invoke(() =>
                        {
                            //禁用所有按钮
                            EnableMunuItemByName(llpc, false);
                            EnableMunuItemByName(qdong, false);
                            EnableMunuItemByName(tzhi, false);
                            EnableMunuItemByName(kqdwms, false);
                            EnableMunuItemByName(gbdwms, false);
                            EnableMunuItemByName(tgdqd, false);
                            EnableMunuItemByName(server_status, false);
                            EnableMunuItemByName(ckllpcjg, false);
                            EnableMunuItemByName(cxllpc, false);
                            _viewModel.SetAllRole(false);
                        });

                    });

                }

                if (_viewModel.MainControl.EnableMunuItemByNameCallBack == null)
                {
                    _viewModel.MainControl.EnableMunuItemByNameCallBack = ((name, enable) =>
                    {
                        EnableMunuItemByName(name, enable);
                    });
                }

                if (_viewModel.MainControl.updatetechstart == null)
                {
                    _viewModel.MainControl.updatetechstart = (() =>
                    {
                        _viewModel.SetRole(Param.UserRole);                //重连以后的权限设置，暂时写在这
                        return _viewModel._tabManager.IsInTeachOrCalibPage;
                    });
                }
                if (_viewModel.MainControl.SecondMenuAction == null)
                {
                    _viewModel.MainControl.SecondMenuAction = (() =>
                    {
                        _viewModel.IsDebugMenuVibility = Param.DebugItem;
                        _viewModel.IsMinimizeButtonVisible = Param.ShowMinimizeBtn;
                    });
                }

                if (_viewModel.MainControl.BarcodeScannerStartCallBack == null)
                    _viewModel.MainControl.BarcodeScannerStartCallBack = (() =>
                    {
                        Dispatcher.Invoke(() =>
                        {
                            _viewModel.MainControl.scannerListener.Start();
                        });
                    });

                if (_viewModel.MainControl.BarcodeScannerStopCallBack == null)
                    _viewModel.MainControl.BarcodeScannerStopCallBack = (() =>
                    {
                        Dispatcher.Invoke(() =>
                        {
                            _viewModel.MainControl.scannerListener.Stop();
                        });
                    });

                if (_viewModel.MainControl.UpdateMainPageControlNum == null)
                    _viewModel.MainControl.UpdateMainPageControlNum = (() =>
                    {
                        Dispatcher.Invoke(() =>
                        {
                            UpdatePictureControlNum();
                        });
                    });

                if (_viewModel.MainControl.AddGradientBackground == null)
                    _viewModel.MainControl.AddGradientBackground = ((isOnPosition, errlevel, gunid, sum) =>
                    {
                        try
                        {
                            //_viewModel.MainControl.AddGradientBackground?.Invoke(false, 1, 0, 1);
                            if (isOnPosition == false && errlevel > 0 && sum == 1)
                            {
                                Dispatcher.Invoke(() =>
                                {
                                    for (int i = 0; i < 4; i++)
                                    {
                                        ChangeGradientColor(isOnPosition, i, errlevel);
                                    }
                                    return;
                                });
                            }
                            if (!Param.isOnPositonGradient)
                            {
                                return;
                            }
                            if (_viewModel.MainControl.prostate != ProState.Run)
                            {
                                if (!(isOnPosition == false && errlevel == 1))
                                {
                                    return;
                                }
                            }

                            Application.Current.Dispatcher.Invoke(() =>
                            {
                                if (sum == 1)
                                {
                                    for (int i = 0; i < 4; i++)
                                    {
                                        ChangeGradientColor(isOnPosition, i, errlevel);
                                    }

                                }
                                else if (sum == 2)
                                {
                                    ChangeGradientColor(isOnPosition, gunid, errlevel);
                                    ChangeGradientColor(isOnPosition, gunid + 2, errlevel);
                                }
                                else if (sum <= 4)
                                {
                                    ChangeGradientColor(isOnPosition, gunid, errlevel);
                                }
                            });

                        }
                        catch (Exception ex)
                        {
                            LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
                        }
                    });

                if (GlobalData.publicData.GunDisconnectAction == null)
                {
                    GlobalData.publicData.GunDisconnectAction = (str) =>
                    {
                        string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff：");
                        Dispatcher.BeginInvoke(() =>
                        {
                            GunErrorWindow.GunErrorWindowInstance.Show();
                            GunErrorWindow.GunErrorWindowInstance.UpdateContent(time + str);
                        });
                    };
                }
            }

            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void Param_GlobalParamChanged(string obj)
        {
            switch (obj)
            {
                case "ScriptInputSwitch":
                    {
                        foreach (var item in _viewModel.CommViewModel.CommInfoList)
                        {
                            item.InputCommDataList.Clear();
                            item.InputCommTaskList.Clear();
                        }
                        _viewModel.CommViewModel.SaveCommInfoList();
                        break;
                    }
                default: break;
            }
        }

        private void ChangeGradientColor(bool gun1OnPosition, int gunid, int errlevel)
        {
            Color brush = Colors.Transparent;
            if (gun1OnPosition)
            {
                brush = Colors.Green;
            }
            else if (errlevel > 0 && !gun1OnPosition)
            {
                brush = Colors.Transparent;
            }
            else if (!gun1OnPosition && errlevel == 0)
            {
                brush = Colors.Red;
            }
            else if (!gun1OnPosition && errlevel == -1)
            {
                brush = Colors.Red;
            }
            else if (!gun1OnPosition && errlevel == -2)
            {
                brush = Colors.Transparent;
            }
            Resources[$"GradientColor{gunid + 1}"] = brush;
        }

        private void UpdateTopMenu()
        {
            try
            {
                Dispatcher.Invoke(() =>
                {
                    if (_viewModel != null && _viewModel._tabManager.IsInMainPage)
                    {
                        _viewModel.MainPageViewModel.UpdateMenuList();
                        _topMenu.ItemsSource = null;
                        _topMenu.ItemsSource = _viewModel?.MainPageViewModel?.MenuListViewModel;
                        DisableAllTopMenu();
                    }
                    if (_viewModel != null)
                    {
                        _viewModel.IsGunTestMenuEnable = !Param.NoGunMode;
                        _viewModel.MainControl.SecondMenuAction();

                        _viewModel.SetRole(Param.UserRole);

                        _viewModel.MainPageViewModel.BottomBarText = UpdateText();
                        string UpdateText()
                        {
                            string text = "[  ";
                            if (Param.ProcessSwitch)
                            {
                                text += ILSTheme.GetString("param_sys_runningMode") + ILSTheme.GetString("param_sys_runningMode_online");
                            }
                            else
                            {
                                text += ILSTheme.GetString("param_sys_runningMode") + ILSTheme.GetString("param_sys_runningMode_standalone");
                            }

                            text += " | " + ILSTheme.GetString("param_sys_triggerMode") + Param.triggerMode;
                            text += " | " + ILSTheme.GetString("param_sys_logLevel") + Param.LogLevelList[Convert.ToInt32(Param.LogLevel)].ToString();
                            if (Param.IsDeviation)
                            {
                                text += " | " + ILSTheme.GetString("param_sys_deviation") + Param.DeviationMode;
                            }
                            else
                            {
                                text += " | " + ILSTheme.GetString("param_sys_deviation") + ILSTheme.GetString("param_sys_ContinueClose");
                            }

                            if (Param.IsMultiGunLockMode)
                            {
                                text += " | " + ILSTheme.GetString("param_sys_preventErrorMode") + ILSTheme.GetString("param_sys_preventErrorMode_multiGunLock");
                            }
                            else if (Param.IsDisorderMode)
                            {
                                text += " | " + ILSTheme.GetString("param_sys_preventErrorMode") + ILSTheme.GetString("param_sys_preventErrorMode_disorder");
                            }
                            else
                            {
                                text += " | " + ILSTheme.GetString("param_sys_preventErrorMode") + ILSTheme.GetString("param_sys_preventErrorMode_order");
                            }

                            if (Param.NoGunMode)
                            {
                                text += " | " + ILSTheme.GetString("param_debugOption_noGun") + ILSTheme.GetString("param_sys_ContinueOpen");
                            }

                            text += " | " + ILSTheme.GetString("param_board_demarcate");
                            for (int i = 0; i < Param.CalibNum; i++)
                            {
                                text += "标记板" + i.ToString() + "(" + Param.CalibList[i].limit.ToString() + ")";

                                if (i + 1 < Param.CalibNum)
                                {
                                    text += ",";
                                }
                            }

                            text += "  ]";
                            return text;
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString() + "topmenu更新出错", LogLevel.Error);
            }
        }

        private void DisableAllTopMenu()
        {
            EnableMunuItemByName(llpc, false);
            EnableMunuItemByName(qdong, false);
            EnableMunuItemByName(tzhi, false);
            EnableMunuItemByName(gbdwms, false);
            EnableMunuItemByName(kqdwms, false);
            EnableMunuItemByName(tgdqd, false);
            EnableMunuItemByName(server_status, false);
            EnableMunuItemByName(ckllpcjg, false);
            EnableMunuItemByName(cxllpc, false);
            //EnableMunuItemByName(qhgc, false); // 任何情况下切换工程按钮都是可用的
        }

        private void UpdateGunState()
        {
            if (_modelControl == null || _pictureControls == null)
            {
                return;
            }
            if (MaxSizeGrid.Children.Count > 0)
            {
                PictureControl control = (MaxSizeGrid.Children[0]) as PictureControl;
                control?.UpdateGunState(GunStateCollection);
            }
            else
            {
                _pictureControls[0].UpdateGunState(GunStateCollection);
            }

            //foreach (var modelControl in _pictureControls)
            //{
            //    modelControl.UpdateGunState(GunStateCollection);  
            //}
        }

        private void RemoveGunState()
        {
            if (_modelControl == null || _pictureControls == null)
            {
                return;
            }

            foreach (var modelControl in _pictureControls)
            {
                modelControl.UpdateGunState(null);
            }
        }

        private void GunStateCollectionModify(int i, GunStateViewModel args)
        {
            if (GunStateCollection.Count > i)
            {
                GunStateViewModel gsv = GunStateCollection[i];

                if (!String.IsNullOrEmpty(args.GunState))
                {
                    gsv.GunState = args.GunState;
                }

                if (!String.IsNullOrEmpty(args.PositionState))
                {
                    gsv.PositionState = args.PositionState;
                    if (Param.isOnPositonGradient)
                    {
                        gsv.GunPositionStateConverterParameter = args.GunPositionStateConverterParameter;
                    }
                }

                gsv.NumContent = args.NumContent ?? gsv.NumContent;
                gsv.SumContent = args.SumContent ?? gsv.SumContent;
                gsv.DegContent = args.DegContent ?? gsv.DegContent;
                gsv.ModelContent = args.ModelContent ?? gsv.ModelContent;
                gsv.NMContent = args.NMContent ?? gsv.NMContent;
                gsv.WorkContent = args.WorkContent ?? gsv.WorkContent;

                gsv.GunStateIsVisable = args.GunStateIsVisable ?? gsv.GunStateIsVisable;
                gsv.NMContentIsVisable = args.NMContentIsVisable ?? gsv.NMContentIsVisable;
                gsv.DegContentIsVisable = args.DegContentIsVisable ?? gsv.DegContentIsVisable;
                gsv.PositionStateIsVisable = args.PositionStateIsVisable ?? gsv.PositionStateIsVisable;
                GunStateCollection[i] = gsv;
            }
        }

        private void MainPage_Unloaded(object sender, RoutedEventArgs e)
        {
            if (_topMenu != null)
            {
                _topMenu.ItemsSource = null;
                _topMenu.CommandBindings.Clear();
            }

            if (_viewModel != null && _viewModel.MainPageViewModel != null)
            {
                _viewModel.MainPageViewModel.isActive = false;
            }

            // _viewModel.MainControl.DoStop();
        }

        private void EnableMenuItemByIndex(int index, bool isEnable)
        {
            if (_topMenu != null && index > -1)
            {
                var menu = _topMenu.ItemContainerGenerator.ContainerFromIndex(index) as MenuItem;
                if (menu != null && _viewModel != null && _viewModel.MainPageViewModel != null && _viewModel.MainPageViewModel.isActive)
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

                var index = _viewModel?.MainPageViewModel?.GetMenuIndex(name);
                if (index != null)
                    EnableMenuItemByIndex((int)index, isEnable);
            }
        }
        private void EnableAllMenuItem(bool isEnable, string modelName = null)
        {
            if (_topMenu != null && _viewModel != null && _viewModel.MainPageViewModel != null && _viewModel.MainPageViewModel.MenuListViewModel != null && _viewModel.MainPageViewModel.isActive)
            {
                //判断当前菜单中是否有启动按钮
                bool isLLPCEnable = false;
                if (_viewModel.MainPageViewModel.MenuListViewModel.Any(t => t.Name.Equals(qdong)))
                {
                    isLLPCEnable = true;
                }

                for (int i = 0; i < _viewModel.MainPageViewModel.MenuListViewModel.Count; i++)
                {
                    if (_viewModel.MainPageViewModel.MenuListViewModel[i].Name == modelName)
                    {
                        return;
                    }

                    var menu = _topMenu.ItemContainerGenerator.ContainerFromIndex(i) as MenuItem;
                    if (menu != null)
                    {
                        if (_viewModel.MainPageViewModel.MenuListViewModel[i].Name.Equals(llpc) && isLLPCEnable)
                        {
                            menu.IsEnabled = false;
                        }
                        else
                        {
                            menu.IsEnabled = isEnable;
                        }
                    }
                }
            }
        }

        private void MainPage_Loaded(object sender, RoutedEventArgs e)
        {
            _viewModel.MainPageViewModel.SplitterIsEnabled = Param.IsFreeLayout;
            if (Param.IsFreeLayout)
                _viewModel.MainPageViewModel.GunStateListFontSize = Param.gunStateListFontSize;
            else
                _viewModel.MainPageViewModel.GunStateListFontSize = 15;
            _viewModel.MainPageViewModel.GunStateListColumnWidth = _viewModel.MainPageViewModel.GunStateListFontSize * 5;

            _viewModel._tabManager.IsInMainPage = true;
            if (Param.IsNeedReConnectCamera)
            {
                Param.IsNeedReConnectCamera = false;
                _viewModel.MainControl.updatecameraParam();
            }
            _topMenu?.Items?.Clear();
            if (_viewModel != null && _viewModel.MainPageViewModel != null)
                _viewModel.MainPageViewModel.isActive = true;

            if (_viewModel != null && _viewModel.LogViewModel != null)
                _viewModel.LogViewModel.ClearLogList();

            if (_topMenu != null)
            {
                UpdateTopMenu();
                //_topMenu.ItemsSource = _viewModel?.MainPageViewModel?.MenuListViewModel;
                EnableMunuItemByName(ckllpcjg, false);             //需要注销
                //_editMenuItem = _topMenu.ItemContainerGenerator.ContainerFromIndex(_topMenu.Items.Count - 1) as MenuItem;
                //_topMenu.CommandBindings.Add(new CommandBinding(CommandManager.Menu_DeleteBtnCommand, DeleteHandler));
                _topMenu.CommandBindings.Add(new CommandBinding(CommandManager.Menu_ItemOnSelectedCommand, OnClicMenuItemHandler));

                //if (_editMenuItem != null)
                //{
                //    _editMenuItem.CommandBindings.Add(new CommandBinding(CommandManager.Menu_AddItemCommand, AddHandler));
                //    _editMenuItem.Foreground = (System.Windows.Media.Brush)Application.Current.FindResource("Button.Static.Foreground");
                //    _editMenuItem.Name = _viewModel?.MainPageViewModel?.MenuListViewModel?.LastOrDefault()?.Name;
                //}（
                CheckMenuItemEnable();
            }
            if (_pictureControls != null && _pictureControls.Count == 0)
            {
                //model
                PicViewModel model = new();
                model.OnClickFullCommand = new RelayCommand<object>(OnClickFullCommand);
                model.IsShowMarkPoint = true;
                model.IsAbleToDraw = false;
                model.PictureIndex = 1;
                model.IsShowGunState = true;
                PictureControl control = new(model);
                _pictureControls.Add(control);
                PictureGrid.Children.Add(control);
                //_modelControl = control;
                //camera
                for (int i = 0; i < Param.CamNum; i++)
                {
                    PicViewModel model1 = new();
                    model1.IsShowGunState = false;
                    model1.ImageViewModel.IsCameraImage = true;
                    model1.IsShowDrawBoard = true;
                    model1.OnClickFullCommand = new RelayCommand<object>(OnClickFullCommand);
                    model1.IsAbleToDraw = false;
                    model1.PictureIndex = i + 2;
                    PictureControl control1 = new(model1);
                    // PictureControl的构造中调用了Init方法，会初始化DrawingBoard
                    control1._drawingBoard!.ContextMenu = GetContextMenu();
                    _pictureControls.Add(control1);
                    PictureGrid.Children.Add(control1);
                    if (i == 1)
                        PictureGrid.Rows = i + 1;
                    PictureGrid.Columns = i / 3 + 2;
                }
            }
            else if (_pictureControls != null && _pictureControls.Count > 0 && _pictureControls.Count - 1 != Param.CamNum)
            {
                _pictureControls.RemoveRange(1, _pictureControls.Count - 1);
                PictureGrid.Children.Clear();
                PictureGrid.Children.Add(_modelControl);
                for (int i = 0; i < Param.CamNum; i++)
                {
                    PicViewModel model1 = new();
                    model1.IsShowGunState = false;
                    model1.ImageViewModel.IsCameraImage = true;
                    model1.IsShowDrawBoard = true;
                    model1.OnClickFullCommand = new RelayCommand<object>(OnClickFullCommand);
                    model1.IsAbleToDraw = false;
                    model1.PictureIndex = i + 2;
                    PictureControl control1 = new(model1);
                    _pictureControls.Add(control1);
                    PictureGrid.Children.Add(control1);
                    if (i <= 1)
                        PictureGrid.Rows = i + 1;

                    PictureGrid.Columns = i / 3 + 2;
                }
            }
            _modelControl?.ClearDrawOrMark();
            try
            {
                _viewModel?.MainControl?.InitMain();

                //_viewModel?.MainControl?.GunResultCollection.Clear();
                //置灰来料偏差按钮
                //EnableMenuItemByIndex(0, false);
                _viewModel.MainPageViewModel.UserRole = Param.UserRole;
                _viewModel.MainPageViewModel.UserName = Param.UserName;
                _viewModel.MainPageViewModel.UserInfo = $"{Param.UserName}({Param.UserRole})";

                _viewModel.MainPageViewModel.Load();
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        public void UpdatePictureControlNum()
        {
            if (_pictureControls != null && _pictureControls.Count > 0 && _pictureControls.Count - 1 != Param.CamNum)
            {
                _pictureControls.RemoveRange(1, _pictureControls.Count - 1);
                PictureGrid.Children.Clear();
                PictureGrid.Children.Add(_modelControl);
                for (int i = 0; i < Param.CamNum; i++)
                {
                    PicViewModel model1 = new();
                    model1.IsShowGunState = false;
                    model1.ImageViewModel.IsCameraImage = true;
                    model1.IsShowDrawBoard = true;
                    model1.OnClickFullCommand = new RelayCommand<object>(OnClickFullCommand);
                    model1.IsAbleToDraw = false;
                    model1.PictureIndex = i + 2;
                    PictureControl control1 = new(model1);
                    _pictureControls.Add(control1);
                    PictureGrid.Children.Add(control1);
                    if (i <= 1)
                        PictureGrid.Rows = i + 1;

                    PictureGrid.Columns = i / 3 + 2;
                }
            }
        }

        // 主界面右侧图像面板的右键菜单
        private ContextMenu GetContextMenu()
        {
            MenuItem button1 = new MenuItem { Header = "RGB" };
            MenuItem button2 = new MenuItem { Header = "IR_L" };
            MenuItem button3 = new MenuItem { Header = "IR_R" };

            button1.Click += RGB_click;
            button2.Click += IR_L_click;
            button3.Click += IR_R_click;

            ContextMenu contextMenu = new ContextMenu();
            contextMenu.Items.Add(button1);
            contextMenu.Items.Add(button2);
            contextMenu.Items.Add(button3);

            return contextMenu;
        }

        private void CheckMenuItemEnable()
        {
            if (_viewModel != null && _viewModel.MainPageViewModel != null && _viewModel.MainPageViewModel.MenuListViewModel != null)
            {
                var list = _viewModel.MainPageViewModel.MenuListViewModel.Where(i => i.IsEnable == false).ToList();
                if (list.Count > 0)
                {
                    foreach (var item in list)
                    {
                        EnableMunuItemByName(item.Name, false);
                    }
                }
            }
        }

        private void OnClickFullCommand(object obj)
        {
            if (obj is PictureControl control)
            {
                if (control.DataContext is PicViewModel viewModel)
                {
                    if (!viewModel.IsFullSize)
                    {
                        if (viewModel.ImageViewModel.IsCameraImage && !viewModel.IsShowGunState)
                        {
                            viewModel.IsShowGunState = true;
                        }

                        PictureGrid.Children.Remove(control);
                        MaxSizeGrid.Children.Add(control);
                        MaxSizeGrid.Visibility = Visibility.Visible;
                        PictureGrid.Visibility = Visibility.Collapsed;
                        UpdateGunState();
                    }
                    else
                    {
                        if (viewModel.ImageViewModel.IsCameraImage && viewModel.IsShowGunState)
                        {
                            viewModel.IsShowGunState = false;
                        }

                        MaxSizeGrid.Children.Remove(control);
                        PictureGrid.Children.Insert(viewModel.PictureIndex - 1, control);
                        PictureGrid.Visibility = Visibility.Visible;
                        MaxSizeGrid.Visibility = Visibility.Collapsed;
                        RemoveGunState();
                        UpdateGunState();
                    }

                    viewModel.IsFullSize = !viewModel.IsFullSize;
                }
            }
        }

        private void OnClicMenuItemHandler(object sender, ExecutedRoutedEventArgs executedRoutedEventArgs)
        {
            if (executedRoutedEventArgs.Parameter is MenuItemViewModel model && _viewModel != null && _viewModel.MainControl != null)
            {
                //if (_editMenuItem != null && String.Equals(model.Name, _editMenuItem.Name))
                //{
                //    _editMenuItem.IsSubmenuOpen = true;
                //}

                // 开始作业
                if (String.Equals(model.Name, llpc))
                {
                    #region 判断参数中电枪数量与XML文件是否一致

                    /*
                     * 如果不一致，会导致后续 Gun.DoStart 报错
                     * 这里会检查 XML 文件中 Project 节点下 Gun 节点的数量，并（在询问用户后）删除多余的节点
                     */

                    var xmlFile = Param.Str_Path + "\\" + Param.Project + ".xml";
                    var doc = XDocument.Load(xmlFile);
                    var root = doc.Root!;
                    var guns = root.Elements("Gun").ToList();

                    if (guns.Count > Param.GunNum)
                    {
                        var dialog = MessageBox.Show("示教数据中电枪个数与参数设置不一致，是否删除多余的电枪数据？", "提示", MessageBoxButton.YesNo);
                        if (dialog == MessageBoxResult.Yes)
                        {
                            foreach (var gun in guns.Skip(Param.GunNum).Reverse())
                                gun.Remove();
                            doc.Save(xmlFile);
                            // 触发 MainControl 中的重新加载参数、停止、启动操作，使来料偏差可以正常进行
                            if (!_viewModel.MainControl.LoadData())
                            {
                                LogHelper.Event_LogShow("加载示教数据失败！", true, LogLevel.Error);
                                return;
                            }
                            _viewModel.MainControl.DoStop();
                            _viewModel.MainControl.DoStart();
                        }
                    }

                    // 开始计算来料偏差期间，禁用切换工程按钮
                    EnableMunuItemByName(qhgc, false);

                    #endregion

                    if (!_viewModel.MainControl.GetOffsetStatus())
                    {
                        // 在不离开主界面的情况下重新点击来料偏差，会重新加载 XML，进而调用 InitTechInfo 更新算法库的示教点信息
                        // 发现调用这个方法会导致有序的渐变色在完成操作流程后不消失的问题，先注释掉
                        //_viewModel.MainControl.LoadXMLData();

                        //清空来料偏差
                        if (_viewModel != null && _viewModel.MainPageViewModel != null)
                        {
                            _viewModel.MainPageViewModel.Deviation = "";
                        }

                        GunStateCollection?.Clear();
                        if (Param.interruptContinue == false || Param.deviationCompleted == "0")
                            GunResultCollection?.Clear();

                        if (_viewModel.MainControl.DoOffset())
                        {
                            EnableMunuItemByName(llpc, false);
                            EnableMunuItemByName(tzhi, false);
                            EnableMunuItemByName(qdong, false);
                            EnableMunuItemByName(gbdwms, false);
                            EnableMunuItemByName(kqdwms, false);
                            EnableMunuItemByName(tgdqd, false);
                            EnableMunuItemByName(server_status, false);
                            EnableMunuItemByName(ckllpcjg, false);
                            EnableMunuItemByName(cxllpc, false);
                            //禁用按钮
                            _viewModel.SetAllRole(false);
                        }
                    }
                    else
                    {
                        LogHelper.Event_LogShow("来料偏差进行中，请等待......", IsShowInUi: true, logLevel: LogLevel.Warn);
                    }
                }
                // 启动
                else if (String.Equals(model.Name, qdong))
                {
                    if (_viewModel.MainControl.DoStart())
                    {
                        EnableMunuItemByName(llpc, true);
                        EnableMunuItemByName(cxllpc, false);
                        model.Name = tzhi;
                    }
                }
                // 重启当前组
                else if (String.Equals(model.Name, cqdqz))
                {
                    _viewModel.MainControl.ReTighten();
                }
                // 跳过当前点
                else if (String.Equals(model.Name, tgdqd))
                {
                    if (GlobalData.publicData.b_Depth == false)
                    {
                        _viewModel.MainControl.SkipCurScrew();
                    }
                    else
                    {
                        LogHelper.Event_LogShow("未进入来料偏差流程，无法跳过点位", IsShowInUi: true, logLevel: LogLevel.Warn);
                    }
                }
                // 关闭/开启定位模式
                else if (String.Equals(model.Name, gbdwms) || String.Equals(model.Name, kqdwms))
                {
                    if (_viewModel.MainPageViewModel != null && SetLocationMode(model.Name))
                    {
                        model.Name = _viewModel.MainPageViewModel.IsLocationModeOn ? kqdwms : gbdwms;
                    }
                }
                // 服务器状态
                else if (String.Equals(model.Name, server_status))
                {
                    if (Param.i_Mode >= 2)
                    {
                        if (serveStateWindow != null)
                        {
                            serveStateWindow.WindowState = WindowState.Normal;
                            return;
                        }
                        serveStateWindow = new ServeStateWindow();
                        serveStateWindow.Closed += (sender, e) =>
                        {
                            serveStateWindow = null;
                        };
                        serveStateWindow.Show();
                        serveStateWindow.Topmost = true;
                    }
                    else
                    {
                        LogHelper.Event_LogShow("当前工作模式不支持查看服务器状态！", IsShowInUi: true, logLevel: LogLevel.Info, true);
                    }
                }
                // 停止
                else if (String.Equals(model.Name, tzhi) && _viewModel.MainControl.DoStop())
                {
                    EnableMunuItemByName(llpc, false);
                    EnableMunuItemByName(cxllpc, false);
                    model.Name = qdong;
                    _viewModel.MainPageViewModel.Id = "";
                    Param.productID = "";
                    _viewModel.MainPageViewModel.Deviation = "";
                }
                // 查看来料偏差结果
                else if (String.Equals(model.Name, ckllpcjg))
                {
                    bool mode1 = Param.deviation.DeviationMode == (int)DeviationMode.静态_点云;
                    bool mode2 = Param.deviation.DeviationMode == (int)DeviationMode.静态_彩色图;
                    if (!Param.IsDeviation || (Param.IsDeviation && !mode1 && !mode2))
                    {
                        LogHelper.Event_LogShow("当前来料偏差设置不支持", true, LogLevel.Warn);
                        return;
                    }
                    EnableMunuItemByName(ckllpcjg, false);
                    EnableMunuItemByName(qhgc, false);

                    if (showPointCloudWindow != null)
                    {
                        showPointCloudWindow.Close();
                    }
                    showPointCloudWindow = new ShowPointCloudWindow();
                    showPointCloudWindow.Topmost = true;
                    showPointCloudWindow.Closed += (o, s) =>
                    {
                        EnableMunuItemByName(ckllpcjg, true);
                        EnableMunuItemByName(qhgc, true);
                    };
                    showPointCloudWindow.Show();
                    if (Param.deviation.DeviationMode == (int)DeviationMode.静态_点云)
                    {
                        _viewModel.MainControl.show += showPointCloudWindow.ShowPoint;
                        _viewModel.MainControl.LookllpcResult(Param.deviation.DeviationSet, Param.deviation.RemoveNum, Param.deviation.IsDownSampleShow);
                    }
                }
                // 重新来料偏差
                else if (String.Equals(model.Name, cxllpc))
                {
                    EnableMunuItemByName(cxllpc, false);
                    _viewModel.MainControl.resetoff();

                    EnableMunuItemByName(llpc, false);
                    EnableMunuItemByName(tzhi, false);
                    EnableMunuItemByName(qdong, false);
                    EnableMunuItemByName(gbdwms, false);
                    EnableMunuItemByName(kqdwms, false);
                    EnableMunuItemByName(tgdqd, false);
                    EnableMunuItemByName(server_status, false);
                    EnableMunuItemByName(ckllpcjg, false);
                    //禁用按钮
                    _viewModel.SetAllRole(false);

                }
                // 切换工程
                else if (string.Equals(model.Name, qhgc))
                {
                    MainWindow.Instance.MenuItem_Click_LoadProject();
                }
            }
        }
        ShowPointCloudWindow showPointCloudWindow;
        ServeStateWindow serveStateWindow;
        private bool SetLocationMode(string name)
        {
            bool success = false;
            try
            {
                success = _viewModel.MainControl.SetLocationMode(_viewModel.MainPageViewModel.IsLocationModeOn);
                if (success)
                {
                    _viewModel.MainControl.LocationMode = _viewModel.MainPageViewModel.IsLocationModeOn;
                    _viewModel.MainPageViewModel.IsLocationModeOn = !_viewModel.MainPageViewModel.IsLocationModeOn;
                    success = true;

                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow($"ERROR::{ex.ToString()}", LogLevel.Error);
            }

            return success;
        }

        private void ProjectId_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (e.OriginalSource is TextBox textBox && !String.IsNullOrEmpty(textBox.Text) && _viewModel != null && _viewModel.MainControl != null)
            {
                _viewModel.MainControl.UpdateProjectId(textBox.Text);
            }
        }

        private void RGB_click(object sender, RoutedEventArgs e)
        {
            Param.imageType = 0;
        }

        private void IR_L_click(object sender, RoutedEventArgs e)
        {
            Param.imageType = 1;
        }

        private void IR_R_click(object sender, RoutedEventArgs e)
        {
            Param.imageType = 2;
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
