using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;
using Emgu.CV;
using Emgu.CV.Structure;
using IndustrialLocationSystem.DataTemplates.ViewModels;
using IndustrialLocationSystem.Dialogs;
using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Theme;
using IndustrialLocationSystem.UI.Base;
using IndustrialLocationSystem.Utils;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Xml.Linq;
using System.Xml.XPath;
using TsLib;
using TsLib.DataTemplates.ViewModels;
using ComboBox = System.Windows.Controls.ComboBox;
using CommandManager = IndustrialLocationSystem.UI.Base.CommandManager;
using ListViewItem = System.Windows.Controls.ListViewItem;
using MessageBox = System.Windows.Forms.MessageBox;
using TextBox = System.Windows.Controls.TextBox;
using ToolTip = System.Windows.Controls.ToolTip;

namespace IndustrialLocationSystem.UI
{
    /// <summary>
    /// TeachPage.xaml 的交互逻辑
    /// </summary>
    public partial class TeachPage : BaseSubView
    {
        #region ILSTheme 字段

        /// <summary>
        /// 预拧设置
        /// </summary>
        internal const string ynsz = "menu_ynsz";
        /// <summary>
        /// 互锁设置
        /// </summary>
        internal const string hssz = "menu_hssz";
        /// <summary>
        /// 调试
        /// </summary>
        internal const string debug = "menu_debug";
        /// <summary>
        /// 设置ROI
        /// </summary>
        internal const string szroi = "menu_szroi";
        /// <summary>
        /// 保存ROI
        /// </summary>
        internal const string bcroi = "menu_bcroi";
        /// <summary>
        /// 取消设置ROI
        /// </summary>
        internal const string qxszroi = "menu_qxszroi";
        /// <summary>
        /// 开始示教
        /// </summary>
        internal const string kssj = "menu_kssj";
        /// <summary>
        /// 结束示教
        /// </summary>
        internal const string jssj = "menu_jssj";
        /// <summary>
        /// 示教编辑
        /// </summary>
        internal const string sjbj = "menu_bj";
        /// <summary>
        /// 标记模板
        /// </summary>
        internal const string bjmb = "menu_bjmb";
        /// <summary>
        /// 结束自动模式
        /// </summary>
        internal const string jszdms = "menu_jszdms";
        /// <summary>
        /// 重做当前项
        /// </summary>
        internal const string czdqx = "menu_czdqx";
        /// <summary>
        /// 完成标记
        /// </summary>
        internal const string wcbj = "menu_wcbj";
        /// <summary>
        /// 设置位置框
        /// </summary>
        internal const string positionbox = "menu_positionbox";
        /// <summary>
        /// 保存位置框
        /// </summary>
        internal const string savepositionbox = "menu_savepositionbox";

        #endregion

        Menu _topMenu, _secondMenu;
        MainWindowUIViewModel _viewModel;
        PreTightSetWindow? preTightSetWindow;
        private List<PictureControl> _pictureControls { get; } = new();
        public static ObservableCollection<TechWorkViewModel>? TechWorkCollection = new(); //调用TsLib库
        GridLength _gridHeightCache;
        private bool EndTeachFlag = false;//结束示教标志
        private PictureControl? _modelControl => _pictureControls?.FirstOrDefault();
        private PictureControl? _cameraControl => _pictureControls?.LastOrDefault();

        private bool HasCheckedParam = true;

        // 用户如果进行过标记模板与示教，那么在结束示教时会判断是否存在预拧数据，如果有则为避免冲突而进行删除
        private bool hasRemarked = false;
        private bool hasTaught = false;

        public TeachPage(Menu item, Menu item2, MainWindowUIViewModel model)
        {
            InitializeComponent();
            _topMenu = item;
            _secondMenu = item2;
            _viewModel = model;
            Init();
            ParamGrid.DataContext = _viewModel?.TechPageViewModel?.TechParamsViewModel;
            ResultListView.ItemsSource = TechWorkCollection;
            ToolTipHelper.SetMouseToolTip(ResultListView, "双击单行数据可以重新示教对应点位", 3);
            logControl.BindingItemsSource(_viewModel?.LogViewModel);

            this.Loaded += TeachPage_Loaded;
            this.Unloaded += TeachPage_Unloaded;
        }

        private void TeachPage_Unloaded(object sender, RoutedEventArgs e)
        {
            if (_topMenu != null)
            {
                _topMenu.ItemsSource = null;
                _topMenu.CommandBindings.Clear();
            }
            if (_viewModel != null && _viewModel.TechPageViewModel != null)
                _viewModel.TechPageViewModel.isActive = false;
            if (_cameraControl != null && _cameraControl._picViewModel != null && _cameraControl._picViewModel.ImageViewModel != null && _cameraControl._picViewModel.ImageViewModel.IsCameraImage == true)
            {
                _cameraControl.ClearDrawOrMark();
            }
            //_viewModel.MainControl.DoStop();//停止线程

        }

        // 注册各个回调函数
        private void Init()
        {
            if (_viewModel == null || _viewModel.MainControl == null || _viewModel.TechPageViewModel == null || _viewModel.TechPageViewModel.TechParamsViewModel == null)
                return;

            _viewModel.TechPageViewModel.TechParamsViewModel.Control = _viewModel.MainControl;
            _viewModel.TechPageViewModel.TechParamsViewModel.InitCallback();
            this.DataContext = _viewModel.TechPageViewModel.TechParamsViewModel;

            if (_viewModel.MainControl.OnTechCallback == null)
                _viewModel.MainControl.OnTechCallback = ((enable, state, currentPost) =>
                {
                    this.Dispatcher.InvokeAsync(new Action(delegate ()
                    {

                        //EnableMunuItemByName(ILSTheme.GetString("menu_bjmb"), false);

                        if (_viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.TechParamsViewModel != null)
                        {
                            if (!String.IsNullOrEmpty(state))
                            {
                                _viewModel.TechPageViewModel.TechParamsViewModel.State = state;
                            }

                            if (!String.IsNullOrEmpty(currentPost))
                            {
                                _viewModel.TechPageViewModel.TechParamsViewModel.CurPost = currentPost;
                            }
                            if (Param.AutoTeachMode && _viewModel.MainControl.autofinish && !Param.NoGunMode)
                            {
                                CloseAutoTeachingForButton();
                            }
                        }

                    }));
                });

            if (_viewModel.MainControl.UpdateLabelContentAction == null)
            {
                _viewModel.MainControl.UpdateLabelContentAction = ((id, deviation) =>
                {
                    if (_viewModel.MainPageViewModel != null)
                    {
                        if (!String.IsNullOrEmpty(deviation))
                            _viewModel.MainPageViewModel.Deviation = deviation;
                        if (!String.IsNullOrEmpty(id))
                            _viewModel.MainPageViewModel.Id = id;

                    }
                });
            }

            if (_viewModel.MainControl.OnTeachImagesCallback == null)
            {
                _viewModel.MainControl.OnTeachImagesCallback = ((image, width, height, drawRect) =>
                {
                    this.Dispatcher.Invoke(new Action(delegate
                    {
                        if (image.Length == 0)
                        {
                            LogHelper.Event_LogShow("TeachPage:相机图像为空", LogLevel.Error); //调用TsLib库
                            return;
                        }

                        List<PictureControl> cameraImageList = _pictureControls.FindAll(t => t._picViewModel.ImageViewModel.IsCameraImage == true);
                        //if (images.Count < cameraImageList.Count)
                        //{
                        //    LogHelper.Event_LogShow("TeachPage:相机图像少于图片显示控件个数", LogLevel.Error);
                        //    return;
                        //}
                        if (cameraImageList.Count <= 0)
                        {
                            return;
                        }
                        if (isSetPositionBox)
                            drawRect = true;

                        if (!drawRect && cameraImageList.LastOrDefault()._drawingBoard.Rectangle != null)
                        {
                            cameraImageList.LastOrDefault()._drawingBoard.ClearDraw();
                        }

                        var viewModel = cameraImageList.LastOrDefault().DataContext as PicViewModel;
                        if (viewModel == null)
                            return;
                        viewModel.ImageViewModel.Image = Common.ImageFormat(image,!drawRect);
                        viewModel.IsAbleToDraw = true;
                        if (viewModel.ImageViewModel.Width == 0 && drawRect)
                        {
                            viewModel.ImageViewModel.Width = width;
                            viewModel.ImageViewModel.Height = height;
                            cameraImageList.LastOrDefault().Reload(width, height);
                        }
                    }));
                });
            }

            if (_viewModel.MainControl.OnTeachWorkCallBack == null)
            {

                _viewModel.MainControl.OnTeachWorkCallBack = ((title, i, arg) =>
                {
                    this.Dispatcher.Invoke(new Action(delegate
                    {
                        switch (title)
                        {
                            case "add":
                                TechWorkCollection?.Add(arg);
                                break;
                            case "remove":
                                var model = TechWorkCollection?.Where(x => x.ID.Equals(i.ToString())).FirstOrDefault();
                                if (model != null)
                                {
                                    TechWorkCollection?.Remove(model);
                                }
                                break;
                            case "clear":
                                TechWorkCollection?.Clear();
                                break;
                            case "modify":
                                if (TechWorkCollection?.Count > i)
                                {
                                    var result = TechWorkCollection.FirstOrDefault(obj => obj.ID == (i + 1).ToString());
                                    if (result != null)
                                    {
                                        if (!string.IsNullOrEmpty(arg.OffSet)) result.OffSet = arg.OffSet;
                                        if (!string.IsNullOrEmpty(arg.Radius)) result.Radius = arg.Radius;
                                        if (!string.IsNullOrEmpty(arg.ID)) result.ID = arg.ID;
                                        if (!string.IsNullOrEmpty(arg.X)) result.X = arg.X;
                                        if (!string.IsNullOrEmpty(arg.Y)) result.Y = arg.Y;
                                        if (!string.IsNullOrEmpty(arg.Z)) result.Z = arg.Z;
                                        if (!string.IsNullOrEmpty(arg.ImgX)) result.ImgX = arg.ImgX;
                                        if (!string.IsNullOrEmpty(arg.ImgY)) result.ImgY = arg.ImgY;
                                        if (!string.IsNullOrEmpty(arg.GunNotinMax)) result.GunNotinMax = arg.GunNotinMax;
                                    }
                                }
                                break;
                            default:
                                break;
                        }
                    }));
                });
            }

            if (_viewModel.MainControl.OnTeachWorkCallBackNG == null)
            {

                _viewModel.MainControl.OnTeachWorkCallBackNG = ((str) =>
                {
                    this.Dispatcher.Invoke(new Action(delegate
                    {
                        TeachPage_Loaded(null, null);
                    }));
                });
            }

            if (_viewModel.MainControl.MessageBoxResult == null)
                _viewModel.MainControl.MessageBoxResult = ((msg) =>
                {
                    if (MessageBox.Show("注意信息：" + msg, "是否确定保存", MessageBoxButtons.OKCancel) == DialogResult.OK)
                    {
                        return true;
                    }
                    return false;
                });

            if (_viewModel.MainControl.LoadTechMarkInfoAction == null)
                _viewModel.MainControl.LoadTechMarkInfoAction = ((list, file) =>
                {
                    if (list != null && _modelControl != null && _modelControl._markPoint != null)
                    {
                        if (!String.IsNullOrEmpty(file))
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
                            _modelControl._markPoint.Points = list;
                            if (_viewModel != null && _viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.TechParamsViewModel != null
                            && !string.IsNullOrEmpty(_viewModel.TechPageViewModel.TechParamsViewModel.Radius))
                            {
                                _modelControl._markPoint.Size = int.Parse(_viewModel.TechPageViewModel.TechParamsViewModel.Radius);
                                string str = Param.GunList[Convert.ToInt32(_viewModel.TechPageViewModel.TechParamsViewModel.SelectedGunIndex)].Color_box;

                                if (_modelControl != null && _modelControl._markPoint != null)
                                {
                                    if (!String.IsNullOrEmpty(str))
                                    {
                                        BrushConverter brushConverter = new BrushConverter();
                                        var obj = brushConverter.ConvertFromString(str);
                                        if (obj != null && (Brush)obj != null)
                                        {
                                            Brush brush = (Brush)obj;
                                            _modelControl._markPoint.CircleBrush = brush;
                                        }
                                    }
                                }
                            }

                            if (_modelControl._picViewModel != null)
                            {
                                _modelControl._picViewModel.ImageViewModel.Image = (BitmapSource)bitmap;
                                _modelControl.Reload(_modelControl._picViewModel.ImageViewModel.Image.PixelWidth, _modelControl._picViewModel.ImageViewModel.Image.PixelHeight);
                            }

                        }
                        else
                        {
                            _modelControl._markPoint.Points = list;
                            if (_viewModel != null && _viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.TechParamsViewModel != null
                            && !string.IsNullOrEmpty(_viewModel.TechPageViewModel.TechParamsViewModel.Radius))
                            {
                                _modelControl._markPoint.Size = int.Parse(_viewModel.TechPageViewModel.TechParamsViewModel.Radius);
                            }
                            if (_modelControl._picViewModel != null)
                            {
                                _modelControl.Reload(0, 0);
                            }
                        }

                    }
                });

            if (_viewModel.MainControl.LoadTechRectangleAction == null)
                _viewModel.MainControl.LoadTechRectangleAction = ((rectangle) =>
                {
                    if (rectangle.Height > 0 && rectangle.Width > 0)
                    {
                        if (_cameraControl != null && _cameraControl._picViewModel != null && _cameraControl._drawingBoard != null)
                        {
                            this.Dispatcher.Invoke(() =>
                            {
                                _cameraControl._picViewModel.IsAbleToDraw = true;
                                if (_cameraControl._drawingBoard.Rectangle == null && _viewModel.TechPageViewModel.isActive)
                                {
                                    _cameraControl._drawingBoard.Rectangle = new();

                                    _cameraControl._drawingBoard.Rectangle.Width = rectangle.Width;
                                    _cameraControl._drawingBoard.Rectangle.Height = rectangle.Height;
                                    _cameraControl._drawingBoard.X = rectangle.Left;
                                    _cameraControl._drawingBoard.Y = rectangle.Top;
                                    _cameraControl.Reload();
                                }
                            });
                            ;
                        }
                    }
                });

            if (_viewModel.MainControl.TechMarkMessageboxCallBack == null)
                _viewModel.MainControl.TechMarkMessageboxCallBack = (() =>
                {
                    DialogResult dialogResult = MessageBox.Show("存在未保存的示教模板信息，是否加载？", "提示", MessageBoxButtons.OKCancel, MessageBoxIcon.Information);
                    return (dialogResult == DialogResult.OK) ? true : false;
                });

            // 接收绘制 ROI 框完毕的消息，并自动弹出设置高度的窗口
            WeakReferenceMessenger.Default.Register<ValueChangedMessage<Rectangle>, string>(this, "roi", (_, m) =>
            {
                if (!this.IsVisible)
                    return;
                // 方法中会检查当前是否处于设置 ROI 模式
                DepthROIControl_MouseDoubleClick(_cameraControl, null!);
            });
        }

        private void TeachPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (_viewModel != null && _viewModel.TechPageViewModel != null)
                _viewModel.TechPageViewModel.isActive = true;
            if (_viewModel != null && _viewModel.LogViewModel != null)
                _viewModel.LogViewModel.ClearLogList();

            if (_topMenu != null)
            {
                _viewModel.TechPageViewModel.MenuListViewModel[0].Name = ILSTheme.GetString(bjmb);

                _topMenu.ItemsSource = null;
                _topMenu.Items?.Clear();
                _topMenu.ItemsSource = _viewModel?.TechPageViewModel?.MenuListViewModel;
                _topMenu.CommandBindings.Add(new CommandBinding(CommandManager.Menu_ItemOnSelectedCommand, OnClickMenuItemHandler));
                if (!Param.IsDeviation)
                    EnableMunuItemByName(ILSTheme.GetString(szroi), false);
                CollapseMunuItemByName(ILSTheme.GetString(qxszroi), true);
            }

            if (_pictureControls != null && _pictureControls.Count == 0)
            {
                LoadPictureControl();
            }

            try
            {
                Param.ReNew();
                //加载标记版信息
                _viewModel.TechPageViewModel.TechParamsViewModel.CalibIDList.Clear();
                //_viewModel.TechPageViewModel.TechParamsViewModel.PoseIDList.Clear();
                _viewModel.TechPageViewModel.TechParamsViewModel.SelectedCalibID = "";
                //_viewModel.TechPageViewModel.TechParamsViewModel.SelectedPoseID = "";
                _viewModel.TechPageViewModel.TechParamsViewModel.SelectedGunIndex = String.Empty;

                for (int i = 0; i < Param.CalibNum; i++) //调用ParamLib库
                {
                    _viewModel.TechPageViewModel.TechParamsViewModel.CalibIDList.Add((i+1).ToString());
                }

                //_viewModel.TechPageViewModel.TechParamsViewModel.SelectedCalibID = String.Empty;
                if (_viewModel != null && _viewModel.MainControl != null && _viewModel.TechPageViewModel != null)
                {
                    ClearModelImage();
                    bool b_xml = _viewModel.MainControl.InitTeaching();
                    if (_viewModel.TechPageViewModel.TechParamsViewModel != null)
                    {
                        //_viewModel.TechPageViewModel.TechParamsViewModel.LoadParam(b_xml);
                        //_viewModel.MainControl.Curr_TextChangedHandler("1");
                        //_viewModel.TechPageViewModel.TechParamsViewModel.SelectedGunIndex = Param.CalibList[0].GunID.ToString();
                        //_viewModel.TechPageViewModel.TechParamsViewModel.SelectedCalibID = "0";
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            _viewModel.TechPageViewModel.TechParamsViewModel.LoadParam(b_xml);
                            _viewModel.MainControl.Curr_TextChangedHandler("1");
                            _viewModel.TechPageViewModel.TechParamsViewModel.SelectedGunIndex = Param.CalibList[0].GunID.ToString();
                            _viewModel.TechPageViewModel.TechParamsViewModel.SelectedCalibID = "0";
                        }));
                    }
                }

                // 重置标记模板及开始示教相关的 flag
                hasRemarked = false;
                hasTaught = false;

                //螺丝总数不可修改
                SumTextBox.IsEnabled = false;

                // 根据参数设置中是否开启了预拧及互锁，控制相应菜单项的状态 
                EnableMunuItemByName(ILSTheme.GetString(ynsz), Param.IsPreWorkModeActive);
                EnableMunuItemByName(ILSTheme.GetString(hssz), Param.IsMultiGunLockMode);

                EnableMunuItemByName(ILSTheme.GetString(positionbox), Param.IsImagePositionBox);

                if (_viewModel.MainControl.List_TechXMLInfo != null && _viewModel.MainControl.List_TechXMLInfo.Count > 0)
                {
                    EndTeachFlag = true;
                }

                if (Param.markBoardType == 0)
                {
                    this.teachMarkBoardPattern.ItemsSource = Param.CalibBoardTypeList;
                }
                else
                {
                    this.teachMarkBoardPattern.ItemsSource = Param.CalibBoardType_3_4_List;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.Message, true, LogLevel.Error);

            }

        }

        private void ClearModelImage()
        {
            if (_modelControl != null && _modelControl._picViewModel != null)
            {
                _modelControl._picViewModel.ImageViewModel.Image = null;
                _modelControl.ClearDrawOrMark();
            }
            if (_cameraControl != null && _cameraControl._picViewModel != null && _cameraControl._picViewModel.ImageViewModel != null && _cameraControl._picViewModel.ImageViewModel.IsCameraImage == true)
            {
                _cameraControl.ClearDrawOrMark();
            }
        }

        PictureControl _rightPic;

        private void LoadPictureControl()
        {
            PicViewModel leftVM = new()
            {
                PictureIndex = 1,
                IsShowMarkPoint = true
            };
            PictureControl leftPic = new(leftVM);
            leftVM.OnClickFullCommand = new RelayCommand<object>(FullSizePictureControlCommand);
            if (_viewModel != null && _viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.PicViewModels != null)
                _viewModel.TechPageViewModel.PicViewModels.Add(leftVM);
            _pictureControls.Add(leftPic);
            PictureGrid.Children.Add(leftPic);
            //_modelControl = control;

            PicViewModel rightVM = new()
            {
                PictureIndex = 2,
                IsShowDrawBoard = true,
                OnClickFullCommand = new RelayCommand<object>(FullSizePictureControlCommand)
            };
            rightVM.ImageViewModel.IsCameraImage = true;
            PictureControl rightPic = new(rightVM);
            if (_viewModel != null && _viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.PicViewModels != null)
                _viewModel.TechPageViewModel.PicViewModels.Add(rightVM);
            rightPic.MouseDoubleClick += DepthROIControl_MouseDoubleClick;
            ToolTipHelper.SetMouseToolTip(rightPic, "双击图像可以设置Roi高度范围", 3);
            ToolTipService.SetIsEnabled(rightPic, false);
            _rightPic = rightPic;
            _pictureControls.Add(rightPic);
            PictureGrid.Children.Add(rightPic);
            //_cameraControl = control1;
        }

        /// <summary>
        /// 右侧相机实时图双击打开设置ROI高度范围的窗口
        /// </summary>
        private void DepthROIControl_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            // 当前不是设置ROI模式，不弹出窗口
            if (!MainControl.Instance.b_SetRoi)
                return;

            PictureControl control = sender as PictureControl;
            if (Param.deviation.DeviationMode == (int)DeviationMode.动态_标记板 && Param.markBoardType == 1)
            {
                TrackingBoardTypeSittingWindow trackingBoardTypeSitting = new TrackingBoardTypeSittingWindow();
                trackingBoardTypeSitting.ShowDialog();
                control._drawingBoard.doubleclickMouseUp();
                return;
            }
            if (Param.deviation.DeviationMode > 2||isSetPositionBox)
                return;

            var roiSettingControl = new DepthROISettingControl();
            if (roiSettingControl.ShowDialog() == true)
            {
                // 这里可以确定两个值是合法的用户输入
                // 使用两个 temp 字段存储 Param 中的值，以便在取消时恢复
                tempRoiMinHeight = Param.deviation.MinHeight;
                tempRoiMaxHeight = Param.deviation.MaxHeight;
                // 这里需要设置 Param 中的值，因为后续保存 ROI 相关的计算会用到
                Param.deviation.MinHeight = float.Parse(roiSettingControl.RoiMinHeight);
                Param.deviation.MaxHeight = float.Parse(roiSettingControl.RoiMaxHeight);
            }
            control._drawingBoard.doubleclickMouseUp();
        }

        // 在设置ROI时，如果设置了高度范围，则临时存储在下面的字段中，并最终在保存ROI时一并写入Param的字段及INI文件中
        private float? tempRoiMinHeight;
        private float? tempRoiMaxHeight;

        private void SaveImage()
        {
            if (_viewModel != null && _viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.PicViewModels != null && _viewModel.MainControl != null)
            {
                var model = _viewModel.TechPageViewModel.PicViewModels.FirstOrDefault();
                if (model != null)
                {
                    Dispatcher.Invoke(() =>
                    {
                        string filePath = Param.Str_Path + "\\Model.jpg"; //调用ParamLib库
                        if (File.Exists(filePath))
                        {
                            BitmapEncoder encoder = model.ImageViewModel.GetBitmapEncoder(filePath);
                            encoder.Frames.Add(BitmapFrame.Create(model.ImageViewModel.Image));
                            using (var stream = new FileStream(filePath, FileMode.Truncate, FileAccess.Write, FileShare.ReadWrite))
                            {
                                encoder.Save(stream);

                            }
                        }
                        else
                        {
                            BitmapEncoder encoder = model.ImageViewModel.GetBitmapEncoder(filePath);
                            encoder.Frames.Add(BitmapFrame.Create(model.ImageViewModel.Image));
                            using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.Delete))
                            {
                                encoder.Save(stream);
                                stream.Dispose();
                                stream.Close();
                            }
                        }
                    });

                }
            }
        }

        private void SaveImageNoSave()
        {
            if (_viewModel != null && _viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.PicViewModels != null && _viewModel.MainControl != null)
            {
                var model = _viewModel.TechPageViewModel.PicViewModels.FirstOrDefault();
                if (model != null)
                {
                    Dispatcher.Invoke(() =>
                    {
                        string filePath = _viewModel.MainControl.MarkCacheJPGPath; //调用ParamLib库
                        if (File.Exists(filePath))
                        {
                            BitmapEncoder encoder = model.ImageViewModel.GetBitmapEncoder(filePath);
                            encoder.Frames.Add(BitmapFrame.Create(model.ImageViewModel.Image));
                            using (var stream = new FileStream(filePath, FileMode.Truncate, FileAccess.Write, FileShare.ReadWrite))
                            {
                                encoder.Save(stream);

                            }
                        }
                        else
                        {
                            BitmapEncoder encoder = model.ImageViewModel.GetBitmapEncoder(filePath);
                            encoder.Frames.Add(BitmapFrame.Create(model.ImageViewModel.Image));
                            using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.Delete))
                            {
                                encoder.Save(stream);
                                stream.Dispose();
                                stream.Close();
                            }
                        }
                    });
                }
            }
        }

        /// <summary>
        /// 结束示教时将数据保存到XML文件中
        /// </summary>
        private bool SaveData()
        {
            if (_viewModel == null || _viewModel.MainControl == null || _viewModel.TechPageViewModel == null || _viewModel.TechPageViewModel.TechParamsViewModel == null)
            {
                return false;
            }

            // 当用户在示教界面操作过标记模板以及示教，则认为极有可能先前的示教点已经放弃。此时如果存在先前的预拧数据，则删除
            if (hasRemarked && hasTaught)
            {
                var doc = XDocument.Load(Param.ProjectXmlFilePath);
                bool needSave = false;
                var prework = doc.XPathSelectElement($"//Gun[@ID={MainControl.Instance.gunID}]/Tech[@Type='Pre-Work']");
                if (prework != null)
                {
                    prework.Remove();
                    needSave = true;
                    LogHelper.Event_LogShow("检测到过时的预拧数据，已清空", true, LogLevel.Info);
                }
                var syncgroup = doc.XPathSelectElement($"//SyncGroup");
                if (syncgroup != null)
                {
                    syncgroup.Remove();
                    needSave = true;
                    LogHelper.Event_LogShow("检测到过时的互锁数据，已清空", true, LogLevel.Info);
                }
                if (needSave)
                    doc.Save(Param.ProjectXmlFilePath);
            }

            if (Param.IsDeviation) //调用ParamLib库
            {
                string patternFile = _viewModel.MainControl.GetFilePathByDeviationMode(Param.deviation.DeviationMode);

                if (!File.Exists(patternFile)) //调用ParamLib库
                {
                    LogHelper.Event_LogShow("示教未完成(未设置ROI)，请检查设置后再保存", true, LogLevel.Error); //调用TsLib库
                    return false;
                }
                else
                {
                    string file = _viewModel.MainControl.GetFilePathByDeviationMode(Param.deviation.DeviationMode);

                    //判断文件大小
                    FileInfo fi = new FileInfo(file); //调用ParamLib库
                    if (fi.Length == 0)
                    {
                        LogHelper.Event_LogShow("示教未完成(保存深度图信息数据为空)，请检查ROI设置后再保存", true, LogLevel.Error); //调用TsLib库
                        return false;
                    }
                    if (Param.markBoardType == 1 && Param.deviation.DeviationMode == (int)DeviationMode.动态_标记板)
                    {
                        if (!_viewModel.MainControl.CheckTrackingBoardType())
                        {
                            LogHelper.Event_LogShow("示教未完成，随动板类型和标记板类型冲突，请重新设置随动板类型并保存ROI", IsShowInUi: true, LogLevel.Error);
                            return false;
                        }
                        if (!(File.Exists(Param.Str_Path + "left.jpg") && File.Exists(Param.Str_Path + "right.jpg")))
                        {
                            LogHelper.Event_LogShow("示教未完成，动态标记板模式，随动板类型设置与实际不符，请检查随动板设置后再保存", IsShowInUi: true, LogLevel.Error);
                            return false;
                        }
                    }
                }
            }

            if (_viewModel.MainControl.List_TechInfo.Info_Work != null && _viewModel.MainControl.List_TechInfo.Info_Work.Count > 0)
            {
                if (_viewModel.MainControl.List_TechInfo.Info_Work.Count != _viewModel.MainControl.i_SumNum)
                {
                    LogHelper.Event_LogShow($"示教未完成(示教信息总数{_viewModel.MainControl.List_TechInfo.Info_Work.Count}与设置螺丝总数{_viewModel.MainControl.i_SumNum}不一致)，请继续示教", true, LogLevel.Error); //调用TsLib库
                    return false;
                }
                if (_viewModel.MainControl.List_TechInfo.Info_Work.Count != _viewModel.MainControl.ListMarkTech.Count)
                {
                    LogHelper.Event_LogShow($"示教未完成(示教总数{_viewModel.MainControl.List_TechInfo.Info_Work.Count}与标记点总数{_viewModel.MainControl.ListMarkTech.Count}不匹配)，请检查后再保存", true, LogLevel.Error); //调用TsLib库
                    return false;
                }
            }

            if (_viewModel.MainControl.b_MarkSave)
            {
                SaveImage();
                _viewModel.MainControl.b_MarkSave = false;
            }
            if (_viewModel.MainControl.List_TechInfo.SumNum.ToString() != _viewModel.TechPageViewModel.TechParamsViewModel.Sum)
            {
                LogHelper.Event_LogShow("示教未完成(示教设置螺丝总数:" + _viewModel.TechPageViewModel.TechParamsViewModel.Sum + " 与数据存储的螺丝总数:" + _viewModel.MainControl.List_TechInfo.SumNum.ToString() + "不一致)，请检查后再保存", true, LogLevel.Error); //调用TsLib库
                return false;
            }

            if (!File.Exists(Param.Str_Path + "Model.jpg")) //调用ParamLib库
            {
                LogHelper.Event_LogShow("示教未完成(未设置螺丝示意图)，请检查后再保存", true, LogLevel.Error); //调用TsLib库
                return false;
            }

            var callbackResult = _viewModel.MainControl.OnTechPageSaveDataEvent();

            EndTeachFlag = true;//结束示教标志

            //设置批量修改按钮可用
            //ModifyBtn.IsEnabled = true;

            return callbackResult;
        }

        public void MouseMoveCommandExecute(object parameter)
        {
            if (parameter is System.Windows.Input.MouseEventArgs e)
            {
                Image imageControl = e.Source as Image;

                if (imageControl != null && imageControl.Source is BitmapSource bitmapSource)
                {
                    Point position = e.GetPosition(imageControl);

                    int x = (int)position.X;
                    int y = (int)position.Y;

                    int bytesPerPixel = (bitmapSource.Format.BitsPerPixel + 7) / 8;
                    int stride = bitmapSource.PixelWidth * bytesPerPixel;

                    byte[] pixelData = new byte[bytesPerPixel];
                    bitmapSource.CopyPixels(new Int32Rect(x, y, 1, 1), pixelData, stride, 0);

                    byte red = pixelData[2];
                    byte green = pixelData[1];
                    byte blue = pixelData[0];

                    // Now you have the RGB values at the hovered position
                    // You can use these values as needed
                }
            }
        }
        private void FullSizePictureControlCommand(object obj)
        {
            if (obj is PictureControl control)
            {
                if (control.DataContext is PicViewModel viewModel)
                {
                    if (!viewModel.IsFullSize)
                    {
                        PictureGrid.Children.Remove(control);
                        MaxSizeGrid.Children.Add(control);
                        MaxSizeGrid.Visibility = Visibility.Visible;
                        PictureGrid.Visibility = Visibility.Collapsed;
                    }
                    else
                    {
                        MaxSizeGrid.Children.Remove(control);
                        PictureGrid.Children.Insert(viewModel.PictureIndex - 1, control);
                        PictureGrid.Visibility = Visibility.Visible;
                        MaxSizeGrid.Visibility = Visibility.Collapsed;
                    }
                    viewModel.IsFullSize = !viewModel.IsFullSize;

                }
            }
        }
        /// <summary>
        /// 是否隐藏取消设置roi按钮
        /// </summary>
        /// <param name="name"></param>
        /// <param name="isVisible"></param>
        private void CollapseMunuItemByName(string? name, bool isVisible)
        {

            if (!String.IsNullOrEmpty(name))
            {
                var index = _viewModel?.TechPageViewModel?.GetMenuIndex(name);
                if (index != null)
                {
                    if (_topMenu != null && index > -1)
                    {
                        var menu = _topMenu.ItemContainerGenerator.ContainerFromIndex((int)index) as MenuItem;
                        if (menu != null && _viewModel != null && _viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.isActive)
                        {
                            Dispatcher.Invoke(() =>
                            {
                                menu.Visibility = isVisible ? Visibility.Collapsed : Visibility.Visible;
                            });
                        }
                    }
                }
            }
        }
        private void EnableMenuItemByIndex(int index, bool isEnable)
        {
            if (_topMenu != null && index > -1)
            {
                var menu = _topMenu.ItemContainerGenerator.ContainerFromIndex(index) as MenuItem;
                if (menu != null && _viewModel != null && _viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.isActive)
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
                var index = _viewModel?.TechPageViewModel?.GetMenuIndex(name);
                if (index != null)
                    EnableMenuItemByIndex((int)index, isEnable);
            }
        }

        private void EnableAllMenuItem(bool isEnable)
        {
            if (_topMenu != null && _viewModel != null && _viewModel.MainPageViewModel != null && _viewModel.MainPageViewModel.MenuListViewModel != null && _viewModel.TechPageViewModel.isActive)
            {
                for (int i = 0; i < _viewModel.MainPageViewModel.MenuListViewModel.Count; i++)
                {
                    var menu = _topMenu.ItemContainerGenerator.ContainerFromIndex(i) as MenuItem;
                    if (menu != null)
                    {
                        menu.IsEnabled = isEnable;
                    }
                }
            }

        }

        /// <summary>
        /// 标记模板功能相关的点击事件
        /// </summary>
        /// <param name="viewModel"></param>
        /// <returns></returns>
        private void MarkModelMenuOnClick(MenuItemViewModel viewModel)
        {
            // 标记模板
            if (string.Equals(ILSTheme.GetString(bjmb), viewModel.Name))
            {
                string modelPath = Param.Str_Path + "\\Model.jpg"; //调用ParamLib库
                bool loadNewImage = true;

                if (File.Exists(modelPath))
                {
                    var r = MessageBox.Show("已保存模板图，是否加载新的图片替换?", "提示", MessageBoxButtons.YesNoCancel);

                    if (r != DialogResult.Yes)
                        loadNewImage = false;
                    if (r == DialogResult.Cancel)
                        return;
                }

                SumTextBox.IsEnabled = true;

                // 加载新图片
                if (loadNewImage)
                {

                    DialogResult ret = MessageBox.Show("加载实时图像（是），加载本地图像（否）", "提示", MessageBoxButtons.YesNoCancel);
                    if (ret == DialogResult.Yes)
                    {
                        bool result = get_image();
                        if (_viewModel != null && _viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.PicViewModels != null && result)
                        {
                            string file = "D:\\Img_Teach\\Model.jpg";

                        retry:
                            if (File.Exists(file))
                            {
                                BitmapImage bitmap = new BitmapImage();

                                using (Stream ms = new MemoryStream(File.ReadAllBytes(file)))
                                {
                                    bitmap.BeginInit();
                                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                                    bitmap.StreamSource = ms;
                                    bitmap.EndInit();
                                    bitmap.Freeze();
                                }
                                var model = _viewModel.TechPageViewModel.PicViewModels.FirstOrDefault();
                                if (model != null)
                                {
                                    model.ImageViewModel.Image = (BitmapSource)bitmap;
                                    model.IsAbleToDraw = true;
                                    if (_modelControl != null)
                                    {
                                        _modelControl.ClearDrawOrMark();
                                        if (_viewModel != null && _viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.TechParamsViewModel != null
                                        && !string.IsNullOrEmpty(_viewModel.TechPageViewModel.TechParamsViewModel.Radius) && _modelControl._markPoint != null)
                                        {
                                            _modelControl._markPoint.Size = int.Parse(_viewModel.TechPageViewModel.TechParamsViewModel.Radius);
                                        }
                                        _modelControl.Reload(model.ImageViewModel.Image.PixelWidth, model.ImageViewModel.Image.PixelHeight);
                                    }
                                }
                            }
                            else
                            {
                                Thread.Sleep(100);
                                goto retry;
                            }
                        }

                        if (viewModel != null)
                        {
                            viewModel.Name = ILSTheme.GetString(wcbj);

                            //禁用按钮
                            SetTeachPageMenuEnable(false);
                        }

                        EndTeachFlag = false;
                    }
                    else if (ret == DialogResult.No)
                    {
                        var dialog = new OpenFileDialog
                        {
                            Filter = "标记模板|*.png;*.bmp;*.jpeg;*.jpg",
                            InitialDirectory = Param.configPath + "Model"
                        };

                        if (dialog.ShowDialog() == DialogResult.OK)
                        {
                            if (_viewModel != null && _viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.PicViewModels != null)
                            {
                                string file = dialog.FileName;
                                BitmapImage bitmap = new BitmapImage();
                                using (Stream ms = new MemoryStream(File.ReadAllBytes(file)))
                                {
                                    bitmap.BeginInit();
                                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                                    bitmap.StreamSource = ms;
                                    bitmap.EndInit();
                                    bitmap.Freeze();
                                }

                                var model = _viewModel.TechPageViewModel.PicViewModels.FirstOrDefault();
                                if (model != null)
                                {
                                    model.ImageViewModel.Image = (BitmapSource)bitmap;
                                    model.IsAbleToDraw = true;
                                    if (_modelControl != null)
                                    {
                                        _modelControl.ClearDrawOrMark();
                                        if (_viewModel != null && _viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.TechParamsViewModel != null
                                        && !string.IsNullOrEmpty(_viewModel.TechPageViewModel.TechParamsViewModel.Radius) && _modelControl._markPoint != null)
                                        {
                                            _modelControl._markPoint.Size = int.Parse(_viewModel.TechPageViewModel.TechParamsViewModel.Radius);
                                        }
                                        _modelControl.Reload(model.ImageViewModel.Image.PixelWidth, model.ImageViewModel.Image.PixelHeight);
                                    }
                                }
                            }

                            viewModel.Name = ILSTheme.GetString(wcbj);

                            //禁用按钮
                            SetTeachPageMenuEnable(false);

                            EndTeachFlag = false;
                        }
                    }
                }
                // 使用本地已保存的图片
                else
                {
                    if (_viewModel != null && _viewModel.TechPageViewModel != null)
                    {
                        BitmapImage bitmap = new BitmapImage();
                        using (Stream ms = new MemoryStream(File.ReadAllBytes(modelPath)))
                        {
                            bitmap.BeginInit();
                            bitmap.CacheOption = BitmapCacheOption.OnLoad;
                            bitmap.StreamSource = ms;
                            bitmap.EndInit();
                            bitmap.Freeze();
                        }

                        var model = _viewModel.TechPageViewModel.PicViewModels.FirstOrDefault();
                        if (model != null)
                        {
                            model.ImageViewModel.Image = (BitmapSource)bitmap;
                            model.IsAbleToDraw = true;
                            if (_modelControl != null)
                            {
                                _modelControl.ClearDrawOrMark();
                                _modelControl.Reload(0, 0);

                            }
                        }

                        if (viewModel != null)
                        {
                            viewModel.Name = ILSTheme.GetString(wcbj);

                            //禁用按钮
                            SetTeachPageMenuEnable(false);
                        }
                    }

                    EndTeachFlag = false;
                }
            }
            // 完成标记
            else if (string.Equals(ILSTheme.GetString(wcbj), viewModel.Name))
            {
                //
                //_viewModel.TechPageViewModel.TechParamsViewModel.Sum = textBox.Text;
                //_viewModel.MainControl.SunText_LeaveHandler(_viewModel.TechPageViewModel.TechParamsViewModel.Sum);

                List<MarkInfo>? markList = null;
                if (_modelControl != null)
                    markList = _modelControl.FinishMark();

                if (_viewModel != null && _viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.TechParamsViewModel != null && markList != null)
                {
                    if (0 == markList.Count)
                    {
                        LogHelper.Event_LogShow("标记总数为：0，请标记", true, LogLevel.Error);
                        return;
                    }

                    if (0 == Convert.ToInt32(_viewModel.TechPageViewModel.TechParamsViewModel.Sum))
                    {
                        LogHelper.Event_LogShow("螺丝总数为：0，请设置", true, LogLevel.Error);
                        return;
                    }

                    if (_viewModel.MainControl != null)
                        _viewModel.MainControl.FinishMark(markList);

                    _viewModel.MainControl.i_SumNum = _viewModel.MainControl.List_TechInfo.SumNum;
                    int reSumNum = _viewModel.MainControl.List_TechInfo.SumNum;
                    int markListCount = markList.Count;

                    if (markList.Count != Convert.ToInt32(_viewModel.TechPageViewModel.TechParamsViewModel.Sum))
                    {
                        string msg = $"标记点数量不等于螺丝总数，请检查。标记总数：{markList.Count}，螺丝总数：{_viewModel.TechPageViewModel.TechParamsViewModel.Sum}";
                        LogHelper.Event_LogShow(msg, true, LogLevel.Error);
                        //Param.OnShowMessageBoxCallBack(msg);
                    }
                    else
                    {
                        LogHelper.Event_LogShow($"标记完成，总数为：{markList.Count}", true);

                        string model_path = Param.configPath + "\\Vision_Configs\\" + Param.Project;
                        if (!Directory.Exists(model_path))
                        {
                            LogHelper.Event_LogShow("模板目录不存在，创建模板目录成功", true, LogLevel.Warn);
                            Directory.CreateDirectory(model_path);
                        }
                        //Param.OnShowMessageBoxCallBack("标记完成，总数为：" + markList.Count);
                        //
                        //_viewModel.MainControl.i_SumNum = markList.Count;

                        if (viewModel != null)
                        {
                            viewModel.Name = ILSTheme.GetString(bjmb);

                            //启用按钮
                            SetTeachPageMenuEnable(true);
                            SumTextBox.IsEnabled = false;
                            // 判定为用户重新进行了标记模板
                            hasRemarked = true;
                        }
                        if (_modelControl != null && _modelControl._markPoint != null)
                        {
                            _modelControl._markPoint.IsAbleToDraw = false;
                            var model = _viewModel.TechPageViewModel.PicViewModels.FirstOrDefault();
                            if (model != null)
                            {
                                model.IsAbleToDraw = false;
                            }
                        }

                        _viewModel.MainControl.SunText_LeaveHandler(_viewModel.TechPageViewModel.TechParamsViewModel.Sum);
                        // _viewModel.MainControl.SunText_LeaveHandler(_viewModel.MainControl.List_TechInfo.SumNum.ToString());

                        if (Param.AutoSaveMark)
                        {
                            SaveImageNoSave();
                            string xmlPath = _viewModel.MainControl.MarkCacheXmlPath;

                            _viewModel.MainControl.WriteXMLInfoMark(xmlPath);
                        }

                    }
                }

                EndTeachFlag = false;
            }

            EndTeachFlag = false;
        }

        /// <summary>
        /// TopMenu 中各个按钮的点击事件注册
        /// </summary>
        private void OnClickMenuItemHandler(object sender, ExecutedRoutedEventArgs executedRoutedEventArgs)
        {
            try 
            {
                CameraComboBox.Focus();
                if (!HasCheckedParam)
                {
                    CheckParamIsValid(true);
                    return;
                }

                if (executedRoutedEventArgs.Parameter is not MenuItemViewModel model || _viewModel == null || _viewModel.MainControl == null || _viewModel.TechPageViewModel == null)
                {
                    return;
                }

                if (String.Equals(model.Name, ILSTheme.GetString(bjmb)) || String.Equals(model.Name, ILSTheme.GetString(wcbj)))
                {
                    MarkModelMenuOnClick(model);
                }
                // 开始示教
                else if (String.Equals(model.Name, ILSTheme.GetString(kssj)))
                {
                    if (!Param.AutoTeachMode || Param.NoGunMode)
                    {
                        _viewModel.MainControl.DoTeaching();
                    }
                    else
                    {
                        //禁用按钮
                        EnableMunuItemByName(ILSTheme.GetString(szroi), false);
                        EnableMunuItemByName(ILSTheme.GetString(jssj), false);
                        EnableMunuItemByName(ILSTheme.GetString(bjmb), false);
                        EnableMunuItemByName(ILSTheme.GetString(szroi), false);
                        EnableMunuItemByName(ILSTheme.GetString(ynsz), false);
                        EnableMunuItemByName(ILSTheme.GetString(hssz), false);
                        EnableMunuItemByName(ILSTheme.GetString(debug), false);
                        EnableMunuItemByName(ILSTheme.GetString(sjbj), false);
                        model.Name = ILSTheme.GetString(jszdms);
                        EnableMunuItemByName(ILSTheme.GetString(jszdms), true);
                        if (Param.DebugItem)
                        {
                            // TODO: 这里采用的是从 SecondMenu 中获取第一个 MenuItem 的方式寻找调试按钮，后续需要优化
                            var debug_menu = _secondMenu.ItemContainerGenerator.ContainerFromIndex(0) as MenuItem;
                            debug_menu.IsEnabled = false;
                        }
                        _viewModel.SetAllRole(false);
                        int n = Convert.ToInt32(_viewModel.TechPageViewModel.TechParamsViewModel.SelectedGunIndex);
                        LogHelper.Event_LogShow($"即将开启电枪{n}的自动示教，示教过程中请勿切换电枪", true, logLevel: LogLevel.Warn);
                        _viewModel.MainControl.AutoTeaching(n);
                    }
                    // 判定为用户进行了示教
                    hasTaught = true;
                }
                // 结束自动模式
                else if (String.Equals(model.Name, ILSTheme.GetString(jszdms)))
                {
                    CloseAutoTeachingForButton();
                    _viewModel.MainControl.autofinish = true;
                }
                // 重做当前项
                else if (String.Equals(model.Name, ILSTheme.GetString(czdqx)))
                {
                    var text = _viewModel.MainControl.RedoTeaching();
                    if (!String.IsNullOrEmpty(text) && _viewModel.TechPageViewModel != null && _viewModel.TechPageViewModel.TechParamsViewModel != null)
                    {
                        _viewModel.TechPageViewModel.TechParamsViewModel.CurPost = text;
                    }
                }
                // 设置ROI
                else if (String.Equals(model.Name, ILSTheme.GetString(szroi)) || String.Equals(model.Name, ILSTheme.GetString(bcroi)))
                {
                    if (_viewModel.TechPageViewModel != null)
                    {
                        if (String.Equals(model.Name, ILSTheme.GetString(szroi)))
                        {
                            SetROI(model);
                        }
                        else
                        {
                            SaveRoi(model);
                        }
                    }
                }
                // 结束示教
                else if (String.Equals(model.Name, ILSTheme.GetString(jssj)))
                {
                    //if (!EndTeachFlag)
                    //{
                    //    LogHelper.Event_LogShow("示教未完成", true, LogLevel.Error);
                    //    return;
                    //}
                    SaveData();
                }
                // 预拧设置
                else if (String.Equals(model.Name, ILSTheme.GetString(ynsz)))
                {
                    if (!EndTeachFlag)
                    {
                        LogHelper.Event_LogShow("示教未完成前不可以设置预拧", true, LogLevel.Error);
                        return;
                    }

                    if (_viewModel.MainControl.List_TechInfo.Info_Work == null || _viewModel.MainControl.List_TechInfo.Info_Work.Count <= 0)
                    {
                        MessageBox.Show("示教信息TechInfo不存在，请示教后再进行操作", "注意", MessageBoxButtons.OK);
                        return;
                    }

                    //if (!File.Exists(Param.configPath + "\\Vision_Configs\\" + Param.Project + "\\" + Param.Project + ".xml"))
                    //{
                    //    MessageBox.Show("示教信息XML文件不存在，请示教后再进行操作", "注意", MessageBoxButtons.OK);
                    //    return;
                    //}

                    if (preTightSetWindow == null || !preTightSetWindow.IsLoaded)
                    {
                        preTightSetWindow = new PreTightSetWindow(_viewModel);
                    }

                    Point point = new Point(0, 0);
                    point = this.PointToScreen(point);

                    preTightSetWindow.Left = point.X + this.ActualWidth / 2 - preTightSetWindow.Width / 2;
                    preTightSetWindow.Top = point.Y + this.ActualHeight / 2 - preTightSetWindow.Height / 2;

                    // preTightSetWindow.Show();
                    // preTightSetWindow.Focus();
                    preTightSetWindow.ShowDialog();
                }
                // 互锁设置
                else if (string.Equals(model.Name, ILSTheme.GetString(hssz)))
                {
                    new InterlockManageWindow(_viewModel).ShowDialog();
                }
                // 取消设置ROI
                else if (string.Equals(model.Name, ILSTheme.GetString(qxszroi)))
                {
                    CancelSaveRoi(model);
                }
                // 示教编辑
                else if (string.Equals(model.Name, ILSTheme.GetString(sjbj)))
                {
                    var mbox = MessageBox.Show("使用示教编辑功能将会结束当前示教，并保存数据。是否继续？", "提示", MessageBoxButtons.YesNo);
                    if (mbox == DialogResult.Yes)
                    {
                        // 示教编辑需要先触发结束示教的操作，确保示教界面所有修改均已保存到XML文件中
                        if (SaveData())
                            new TeachEdit().ShowDialog();
                    }
                }
                //位置框
                else if (string.Equals(model.Name, ILSTheme.GetString(positionbox)) || string.Equals(model.Name, ILSTheme.GetString(savepositionbox)))
                {
                    if (_viewModel.TechPageViewModel != null)
                    {
                        if (String.Equals(model.Name, ILSTheme.GetString(positionbox)))
                        {
                            SetPositionBox(model);
                        }
                        else
                        {
                            SavePositionBox(model);
                        }
                    }
                }
            }
            catch(Exception ex) 
            {
                LogHelper.Event_LogShow($"开始示教模板出错：{ex.ToString()}", LogLevel.Error); //调用TsLib库
            }
        }

        bool isSetPositionBox=false;
        private void SetPositionBox(MenuItemViewModel model)
        {
            isSetPositionBox=true;
            //禁用按钮
            EnableMunuItemByName(ILSTheme.GetString(szroi), false);
            EnableMunuItemByName(ILSTheme.GetString(jssj), false);
            EnableMunuItemByName(ILSTheme.GetString(bjmb), false);
            EnableMunuItemByName(ILSTheme.GetString(kssj), false);
            EnableMunuItemByName(ILSTheme.GetString(ynsz), false);
            EnableMunuItemByName(ILSTheme.GetString(hssz), false);
            EnableMunuItemByName(ILSTheme.GetString(debug), false);
            EnableMunuItemByName(ILSTheme.GetString(sjbj), false);
            if (Param.DebugItem)
            {
                var debug_menu = _secondMenu.ItemContainerGenerator.ContainerFromIndex(0) as MenuItem;
                debug_menu.IsEnabled = false;
            }

            _viewModel.SetAllRole(false);

            LogHelper.Event_LogShow("工件位置框不会对作业流程产生作用，一般用于标记工件示教位置或者作业范围", true, logLevel: LogLevel.Info, true);
            //_viewModel.MainControl.b_SetRoi = true;

            model.Name = ILSTheme.GetString(savepositionbox);
            _viewModel.MainControl.LoadTechRectangleAction(_viewModel.MainControl.PositionBoxRect);
        }

        private void SavePositionBox(MenuItemViewModel model)
        {
            EnableMunuItemByName(ILSTheme.GetString(szroi), true);

            //启用按钮
            EnableMunuItemByName(ILSTheme.GetString(bcroi), true);
            EnableMunuItemByName(ILSTheme.GetString(jssj), true);
            EnableMunuItemByName(ILSTheme.GetString(bjmb), true);
            EnableMunuItemByName(ILSTheme.GetString(kssj), true);
            EnableMunuItemByName(ILSTheme.GetString(ynsz), Param.IsPreWorkModeActive);
            EnableMunuItemByName(ILSTheme.GetString(hssz), Param.IsMultiGunLockMode);
            EnableMunuItemByName(ILSTheme.GetString(debug), true);
            EnableMunuItemByName(ILSTheme.GetString(sjbj), true);
            if (Param.DebugItem)
            {
                var debug_menu = _secondMenu.ItemContainerGenerator.ContainerFromIndex(0) as MenuItem;
                debug_menu.IsEnabled = true;
            }

            _viewModel.SetRole(Param.UserRole);

            _viewModel.MainControl.b_SetRoi = false;
            isSetPositionBox = false;
            //_viewModel.MainControl?.SetRoiFlag(false);

            model.Name = ILSTheme.GetString(positionbox);
            //EnableMunuItemByName(ILSTheme.GetString(szroi), true);


            List<PictureControl> cameraImageList = _pictureControls.FindAll(t => t._picViewModel.ImageViewModel.IsCameraImage == true);
            if (cameraImageList != null && cameraImageList.FirstOrDefault() != null)
            {
                System.Drawing.Rectangle rect = new System.Drawing.Rectangle();
                this.Dispatcher.Invoke(() => { rect = cameraImageList.FirstOrDefault().FinishDraw(); });
                _viewModel.MainControl.PositionBoxRect.Width = rect.Width;
                _viewModel.MainControl.PositionBoxRect.Height = rect.Height;
                _viewModel.MainControl.PositionBoxRect.X = rect.X;
                _viewModel.MainControl.PositionBoxRect.Y = rect.Y;
                _viewModel.MainControl.PositionBoxCameraId = Param.CamID;
                _viewModel.MainControl.SavePositonBox();
            }
        }

        void CloseAutoTeachingForButton()
        {
            LogHelper.Event_LogShow("结束自动模式", true);
            //启用按钮
            EnableMunuItemByName(ILSTheme.GetString(szroi), true);
            EnableMunuItemByName(ILSTheme.GetString(jssj), true);
            EnableMunuItemByName(ILSTheme.GetString(bjmb), true);
            IEnumerable<MenuItemViewModel>? models = _viewModel?.TechPageViewModel?.MenuListViewModel.Where(x => String.Equals(x.Name, ILSTheme.GetString(jszdms)));
            if (models != null && models.Any())
            {
                var model1 = models.FirstOrDefault();
                model1.Name = ILSTheme.GetString(kssj);
            }
            EnableMunuItemByName(ILSTheme.GetString(kssj), true);
            EnableMunuItemByName(ILSTheme.GetString(ynsz), Param.IsPreWorkModeActive);
            EnableMunuItemByName(ILSTheme.GetString(hssz), Param.IsMultiGunLockMode);
            EnableMunuItemByName(ILSTheme.GetString(debug), true);
            EnableMunuItemByName(ILSTheme.GetString(sjbj), true);

            if (Param.DebugItem)
            {
                var debug_menu = _secondMenu.ItemContainerGenerator.ContainerFromIndex(0) as MenuItem;
                debug_menu.IsEnabled = true;
            }

            _viewModel.SetRole(Param.UserRole);
        }

        /// <summary>
        /// 将大多数TopMenu中的按钮的可用状态设置为flag
        /// </summary>
        /// <remarks>
        /// 例外：预拧设置、互锁设置、设置位置框，需要根据 Param 中的相关字段的状态来控制
        /// </remarks>
        private void SetTeachPageMenuEnable(bool flag)
        {
            EnableMunuItemByName(ILSTheme.GetString(positionbox), flag && Param.IsImagePositionBox);
            EnableMunuItemByName(ILSTheme.GetString(szroi), flag);
            EnableMunuItemByName(ILSTheme.GetString(jssj), flag);
            EnableMunuItemByName(ILSTheme.GetString(kssj), flag);
            EnableMunuItemByName(ILSTheme.GetString(ynsz), flag && Param.IsPreWorkModeActive);
            EnableMunuItemByName(ILSTheme.GetString(hssz), flag && Param.IsMultiGunLockMode);
            EnableMunuItemByName(ILSTheme.GetString(sjbj), flag);
        }

        #region 设置 ROI 相关

        private async void SetROI(MenuItemViewModel model)
        {
            //禁用按钮
            EnableMunuItemByName(ILSTheme.GetString(szroi), false);
            EnableMunuItemByName(ILSTheme.GetString(jssj), false);
            EnableMunuItemByName(ILSTheme.GetString(bjmb), false);
            EnableMunuItemByName(ILSTheme.GetString(kssj), false);
            EnableMunuItemByName(ILSTheme.GetString(ynsz), false);
            EnableMunuItemByName(ILSTheme.GetString(hssz), false);
            EnableMunuItemByName(ILSTheme.GetString(debug), false);
            EnableMunuItemByName(ILSTheme.GetString(sjbj), false);

            if (Param.IsImagePositionBox)
            {
                EnableMunuItemByName(ILSTheme.GetString(positionbox), false);
            }

            if (Param.DebugItem)
            {
                var debug_menu = _secondMenu.ItemContainerGenerator.ContainerFromIndex(0) as MenuItem;
                debug_menu.IsEnabled = false;
            }

            _viewModel.SetAllRole(false);

            if (Param.deviation.DeviationMode == 0)
            {
                ToolTipService.SetIsEnabled(_rightPic, true);
                (_rightPic.ToolTip as ToolTip).Content = "双击图像设置ROI高度范围";
            }

            if (Param.markBoardType == 1 && Param.deviation.DeviationMode == (int)DeviationMode.动态_标记板)
            {
                _viewModel.MainControl.b_SetRoi = true;
                LogHelper.Event_LogShow("动态标记板模式：请先双击图像打开随动板类型设置窗口设置随动板类型，确保仅对应随动板在视野内，再点击保存ROI按钮", true, logLevel: LogLevel.Info, true);
                (_rightPic.ToolTip as ToolTip).Content = "双击图像可以设置随动板类型";
                ToolTipService.SetIsEnabled(_rightPic, true);
            }
            else
            {
                _viewModel.MainControl.b_SetRoi = true;
            }
            _pictureControls.FindAll(t => t._picViewModel.ImageViewModel.IsCameraImage == true).ForEach(t => t.Reload(1280, 960));

            if (Param.deviation.DeviationMode < 3)
            {
                CameraComboBox.SelectedIndex = Param.deviation.DeviationCamID;

                _viewModel.MainControl?.SetRoiFlag(true);
                await Task.Run(ChangeCameraMode);
            }

            model.Name = ILSTheme.GetString(bcroi);
            EnableMunuItemByName(ILSTheme.GetString(bcroi), true);
            CollapseMunuItemByName(ILSTheme.GetString(qxszroi), false);
            var picviewmodel = _viewModel.TechPageViewModel.PicViewModels;
            picviewmodel[1].IsHeightPanelVisible = true;
        }

        private void CancelSaveRoi(MenuItemViewModel model)
        {
            ToolTipService.SetIsEnabled(_rightPic, false);

            EnableMunuItemByName(ILSTheme.GetString(bcroi), false);

            //启用按钮
            EnableMunuItemByName(ILSTheme.GetString(bcroi), true);
            EnableMunuItemByName(ILSTheme.GetString(jssj), true);
            EnableMunuItemByName(ILSTheme.GetString(bjmb), true);
            EnableMunuItemByName(ILSTheme.GetString(kssj), true);
            EnableMunuItemByName(ILSTheme.GetString(ynsz), Param.IsPreWorkModeActive);
            EnableMunuItemByName(ILSTheme.GetString(hssz), Param.IsMultiGunLockMode);
            EnableMunuItemByName(ILSTheme.GetString(debug), true);
            EnableMunuItemByName(ILSTheme.GetString(sjbj), true);
            EnableMunuItemByName(ILSTheme.GetString(positionbox), Param.IsImagePositionBox);

            if (Param.DebugItem)
            {
                var debug_menu = _secondMenu.ItemContainerGenerator.ContainerFromIndex(0) as MenuItem;
                debug_menu.IsEnabled = true;
            }

            _viewModel.SetRole(Param.UserRole); //调用ParamLib库

            _viewModel.MainControl.b_SetRoi = false;
            _viewModel.MainControl?.SetRoiFlag(false);

            IEnumerable<MenuItemViewModel>? models = _viewModel?.TechPageViewModel?.MenuListViewModel.Where(x => String.Equals(x.Name, ILSTheme.GetString(bcroi)));
            if (models != null)
            {
                var model1 = models.FirstOrDefault();
                model1.Name = ILSTheme.GetString(szroi);
            }
            _viewModel?.MainControl?.ChangeCameraToIR();
            EnableMunuItemByName(ILSTheme.GetString(szroi), true);
            CollapseMunuItemByName(ILSTheme.GetString(qxszroi), true);
            var picviewmodel = _viewModel.TechPageViewModel?.PicViewModels;
            picviewmodel[1].IsHeightPanelVisible = false;
            //model.Name = ILSTheme.GetString("menu_szroi");

            // 说明用户在设置ROI期间修改了高度范围，但最终并没有保存
            // 此时需要将Param中的值恢复为之前的状态
            if (tempRoiMinHeight.HasValue && tempRoiMaxHeight.HasValue)
            {
                Param.deviation.MinHeight = tempRoiMinHeight.Value;
                Param.deviation.MaxHeight = tempRoiMaxHeight.Value;
                tempRoiMinHeight = null;
                tempRoiMaxHeight = null;
            }
        }

        private async void SaveRoi(MenuItemViewModel model)
        {
            ToolTipService.SetIsEnabled(_rightPic, false);
            EnableMunuItemByName(ILSTheme.GetString(bcroi), false);
            EnableMunuItemByName(ILSTheme.GetString(qxszroi), false);

            if (Param.deviation.DeviationMode < 3)
            {
                await Task.Run(SavePointModel);
            }
            else
            {
                await Task.Run(SaveRealfixModel);
            }

            //启用按钮
            EnableMunuItemByName(ILSTheme.GetString(bcroi), true);
            EnableMunuItemByName(ILSTheme.GetString(jssj), true);
            EnableMunuItemByName(ILSTheme.GetString(bjmb), true);
            EnableMunuItemByName(ILSTheme.GetString(kssj), true);
            EnableMunuItemByName(ILSTheme.GetString(ynsz), Param.IsPreWorkModeActive);
            EnableMunuItemByName(ILSTheme.GetString(hssz), Param.IsMultiGunLockMode);
            EnableMunuItemByName(ILSTheme.GetString(debug), true);
            EnableMunuItemByName(ILSTheme.GetString(sjbj), true);
            EnableMunuItemByName(ILSTheme.GetString(qxszroi), true);

            if (Param.IsImagePositionBox)
                EnableMunuItemByName(ILSTheme.GetString(positionbox), true);
            if (Param.DebugItem)
            {
                var debug_menu = _secondMenu.ItemContainerGenerator.ContainerFromIndex(0) as MenuItem;
                debug_menu.IsEnabled = true;
            }

            _viewModel.SetRole(Param.UserRole); //调用ParamLib库

            _viewModel.MainControl.b_SetRoi = false;
            _viewModel.MainControl?.SetRoiFlag(false);

            model.Name = ILSTheme.GetString(szroi);
            EnableMunuItemByName(ILSTheme.GetString(szroi), true);
            CollapseMunuItemByName(ILSTheme.GetString(qxszroi), true);
            var picviewmodel = _viewModel.TechPageViewModel.PicViewModels;
            picviewmodel[1].IsHeightPanelVisible = false;

            if (tempRoiMinHeight.HasValue && tempRoiMaxHeight.HasValue)
            {
                // 此时Param.deviation中的相关值已经改变，所以只需要使用ModifyListAdd将它们添加到保存列表中即可

                Param.ModifyListAdd("Limit", "Height_L", Param.deviation.MinHeight.ToString());
                Param.ModifyListAdd("Limit", "Height_H", Param.deviation.MaxHeight.ToString());

                if (Param.UseDeviationParamTemplate)
                {
                    var manager = TemplateManagerViewModel.GetDevationTemplateViewModel();
                    var selectedItem = manager.DeviationTemplateList[Param.DeviationParamIndex];

                    selectedItem.Deviation.MinHeight = Param.deviation.MinHeight;
                    selectedItem.Deviation.MaxHeight = Param.deviation.MaxHeight;

                    var path = TemplateDeviationViewModel.GetPath() + selectedItem.Name + ".xml";
                    TemplateViewModel.SaveTemplateXML(path, selectedItem);
                }

                if (!Param.Save())
                {
                    MessageBox.Show("ROI 最大最小高度保存失败。", "错误");
                }

                tempRoiMinHeight = null;
                tempRoiMaxHeight = null;
            }
        }

        #endregion

        private bool SaveRealfixModel()
        {
            bool res = true;
            try
            {
                List<PictureControl> cameraImageList = _pictureControls.FindAll(t => t._picViewModel.ImageViewModel.IsCameraImage == true);
                if (cameraImageList != null && cameraImageList.FirstOrDefault() != null)
                {
                    System.Drawing.Rectangle rect = new System.Drawing.Rectangle();
                    this.Dispatcher.Invoke(() => { rect = cameraImageList.FirstOrDefault().FinishDraw(); });
                    MainControl.Instance.SaveRealfixModel(rect);
                }
            }
            catch (Exception ex)
            {
                res = false;
                LogHelper.Event_LogShow($"示教保存realfix模板出错：{ex.ToString()}", LogLevel.Error); //调用TsLib库
            }

            return res;
        }

        private bool ChangeCameraMode()
        {
            bool res = true;
            try
            {
                _viewModel.MainControl?.ChangeCameraMode(false, true);
            }
            catch (Exception ex)
            {
                res = false;
                LogHelper.Event_LogShow($"设置ROI时切换相机模式出错：{ex.ToString()}", LogLevel.Error); //调用TsLib库
            }

            return res;
        }

        private bool SavePointModel()
        {
            bool res = true;
            try
            {
                List<PictureControl> cameraImageList = _pictureControls.FindAll(t => t._picViewModel.ImageViewModel.IsCameraImage == true);
                if (cameraImageList != null && cameraImageList.FirstOrDefault() != null)
                {
                    System.Drawing.Rectangle rect = new System.Drawing.Rectangle();
                    this.Dispatcher.Invoke(() => { rect = cameraImageList.FirstOrDefault().FinishDraw(); });
                    MainControl.Instance.SavePointModel(rect);
                }
            }
            catch (Exception ex)
            {
                res = false;
                LogHelper.Event_LogShow($"示教保存ROI出错：{ex.ToString()}", LogLevel.Error); //调用TsLib库
            }

            return res;
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem != null)
            {
                if (_viewModel != null && _viewModel.TechPageViewModel != null &&
                    _viewModel.TechPageViewModel.TechParamsViewModel != null && _viewModel.MainControl != null)
                {
                    if (comboBox.SelectedIndex == _viewModel.MainControl.comboindex) return;

                    if (!_viewModel.MainControl.b_TechChange)
                    {
                        if (Convert.ToBoolean(MessageBox.Show("数据没有提交保存，请确认是否切换界面 ? ?", "提示")))
                        {

                        }
                        else if (_viewModel.TechPageViewModel.TechParamsViewModel.GunIndexList != null && _viewModel.TechPageViewModel.TechParamsViewModel.GunIndexList.Count > _viewModel.MainControl.comboindex)
                        {

                            _viewModel.TechPageViewModel.TechParamsViewModel.SelectedGunIndex = _viewModel.TechPageViewModel.TechParamsViewModel.GunIndexList[_viewModel.MainControl.comboindex];
                            return;
                        }
                    }
                    ClearModelImage();
                    bool result = _viewModel.MainControl.GunIndex_SelectedIndexChangedHandler(comboBox.SelectedIndex, comboBox.SelectedItem.ToString());
                    _viewModel.TechPageViewModel.TechParamsViewModel.ModelList?.Clear();
                    _viewModel.TechPageViewModel.TechParamsViewModel.SelectedModel = null;
                    for (int i = 0; i < Param.GunList.Count; i++) //调用ParamLib库
                    {
                        if (_viewModel.MainControl.gunID == Param.GunList[i].GunID) //调用ParamLib库
                        {

                            _viewModel.TechPageViewModel.TechParamsViewModel.ModelList = new ObservableCollection<string>(Param.GetPsetListByID(i));
                            //_viewModel.TechPageViewModel.TechParamsViewModel.ModelList = new ObservableCollection<string>(Param.GunCommList[i].GetPsetList());

                            // _viewModel.MainControl.GunCommList[i].GetPsetList().ForEach(t => _viewModel.TechPageViewModel.TechParamsViewModel.ModelList.Add(t));

                            //if (Param.GunList[i].P_Set != 0)
                            //{
                            //    for (int n = 0; n < Param.GunList[i].P_Set; n++)
                            //    {
                            //        _viewModel.TechPageViewModel.TechParamsViewModel.ModelList?.Add((n + 1).ToString());
                            //    }
                            //}
                        }
                    }
                    //_viewModel.TechPageViewModel.TechParamsViewModel.CalibIDList?.Clear();
                    //_viewModel.TechPageViewModel.TechParamsViewModel.SelectedCalibID = null;


                    //for (int k = 0; k < _viewModel.MainControl.ListCalib.Count; k++)
                    //{
                    //    if (_viewModel.MainControl.gunID == _viewModel.MainControl.ListCalib[k].GunID)
                    //        _viewModel.TechPageViewModel.TechParamsViewModel.CalibIDList?.Add(_viewModel.MainControl.ListCalib[k].Calib_ID.ToString());
                    //}
                    //for (int k = 0; k < Param.CalibList.Count; k++)
                    //{
                    //    if (_viewModel.MainControl.gunID == Param.CalibList[k].GunID)
                    //        _viewModel.TechPageViewModel.TechParamsViewModel.CalibIDList?.Add(Param.CalibList[k].Calib_ID.ToString());
                    //}

                    _viewModel.TechPageViewModel.TechParamsViewModel.Sum = _viewModel.MainControl.i_SumNum.ToString();

                    if (_viewModel.MainControl.i_CurrPost.ToString() != _viewModel.TechPageViewModel.TechParamsViewModel.CurPost)
                    {
                        _viewModel.TechPageViewModel.TechParamsViewModel.CurPost = _viewModel.MainControl.i_CurrPost.ToString();
                    }
                    else
                    {
                        Curr_Text_TextChanged(null, null);
                    }
                    if (!result)
                        return;

                    if (_viewModel.MainControl.b_Change)
                    {
                        if (_modelControl != null && _modelControl._markPoint != null)
                            _modelControl._markPoint.IsAbleToDraw = false;

                        _viewModel.MainControl.b_Mark = true;
                    }
                    else
                    {
                        if (_viewModel.TechPageViewModel.MenuListViewModel != null)
                        {
                            var model = _viewModel.TechPageViewModel.MenuListViewModel.FirstOrDefault();
                            if (model != null)
                                model.Name = ILSTheme.GetString(bjmb);
                        }
                        _viewModel.MainControl.b_Mark = false;
                    }
                }


            }
        }

        private void Curr_Text_TextChanged(object? sender, TextChangedEventArgs? e)
        {
            if (sender is TextBox textBox && !String.IsNullOrEmpty(textBox.Text) && _viewModel != null && _viewModel.MainControl != null)
            {
                _viewModel.MainControl.Curr_TextChangedHandler(textBox.Text);
            }
        }

        private void SumText_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is System.Windows.Controls.TextBox textBox && !String.IsNullOrEmpty(textBox.Text) && _viewModel != null && _viewModel.MainControl != null)
            {
                // _viewModel.TechPageViewModel.TechParamsViewModel.Sum = textBox.Text;

                if (textBox.IsFocused)
                {
                    return;
                }
                var result = _viewModel.MainControl.SumText_TextChangedHandler(textBox.Text);
                if (!result.isSuccess && !String.IsNullOrEmpty(result.text) && _viewModel != null && _viewModel.TechPageViewModel != null)
                {
                    _viewModel.TechPageViewModel.TechParamsViewModel.Sum = result.text;
                    textBox.SelectionStart = textBox.Text.Length;

                }

                //if (_viewModel.MainControl.b_Modify)
                //{
                //    _viewModel.MainControl.i_End = Convert.ToInt32(textBox.Text);

                //    if (_viewModel.MainControl.List_TechInfo.Info_Work != null && (_viewModel.MainControl.i_End > _viewModel.MainControl.List_TechInfo.Info_Work.Count || _viewModel.MainControl.i_End < 0))
                //    {
                //        MessageBox.Show("设置的终止位置超出数据长度的范围，请重新设置", "注意");
                //    }
                //    if (_viewModel.MainControl.i_End < _viewModel.MainControl.i_Start)
                //    {
                //        MessageBox.Show("设置的终止位置小于起始位置，请重新设置", "注意");
                //    }
                //}
            }
        }

        private void SumText_LostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.TextBox textBox && _viewModel != null && _viewModel.MainControl != null)
            {
                var result = _viewModel.MainControl.SumText_TextChangedHandler(textBox.Text);
                if (!result.isSuccess && !String.IsNullOrEmpty(result.text) && _viewModel != null && _viewModel.TechPageViewModel != null)
                {
                    //if (!string.Equals(_viewModel.TechPageViewModel.TechParamsViewModel.Sum, result.text))
                    {
                        CheckParamIsValid(false);
                    }
                    _viewModel.TechPageViewModel.TechParamsViewModel.Sum = result.text;
                    textBox.SelectionStart = textBox.Text.Length;
                    textBox.Text = result.text;

                }
                else
                {
                    if (_viewModel != null && _viewModel.TechPageViewModel != null)
                    {
                        _viewModel.TechPageViewModel.TechParamsViewModel.Sum = result.text;
                    }
                    CheckParamIsValid(true);

                }
            }
        }

        private void WorkComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem != null)
            {
                if (_viewModel != null && _viewModel.MainControl != null)
                {
                    _viewModel.MainControl.WorkComboBox_SelectedIndexChangedHandler(comboBox.SelectedIndex);
                }
            }
        }

        private void ModelComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem != null)
            {
                if (comboBox.SelectedItem is string item && _viewModel != null && _viewModel.MainControl != null)
                {
                    _viewModel.MainControl.ModelComboBox_SelectedIndexChangedHandler(item.ToString());
                }
            }
        }

        private void TypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is System.Windows.Controls.ComboBox comboBox && comboBox.SelectedItem != null)
            {
                if (comboBox.SelectedItem is Screw item && _viewModel != null && _viewModel.MainControl != null) //调用ParamLib库
                {
                    _viewModel.MainControl.TypeComboBox_SelectedIndexChangedHandler(item.ToString());
                }
            }

        }
        private void CalibIDComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (sender is System.Windows.Controls.ComboBox comboBox && comboBox.SelectedItem != null)
                {
                    if (comboBox.SelectedItem is string item && _viewModel != null && _viewModel.MainControl != null)
                    {
                        int index = Convert.ToInt32(item) - 1;
                        _viewModel.MainControl.CalibIDComboBox_SelectedIndexChangedHandler(index.ToString());

                        _viewModel.TechPageViewModel.TechParamsViewModel.SelectedGunIndex = Param.CalibList[index].GunID.ToString();

                        if (_viewModel.MainControl.autofinish == false)
                        {
                            _viewModel.MainControl.autofinish = true;
                        }

                        _viewModel.TechPageViewModel.TechParamsViewModel.PoseIDList.Clear();
                        for (int i = 0; i < Param.CalibList[index].poseInfo.poseNum; i++) //调用ParamLib库
                        {
                            _viewModel.TechPageViewModel.TechParamsViewModel.PoseIDList.Add((i + 1).ToString());
                        }

                        if (_viewModel.TechPageViewModel.TechParamsViewModel.PoseIDList?.Count > 0)
                        {
                            _viewModel.TechPageViewModel.TechParamsViewModel.SelectedPoseID = "";
                            //_viewModel.TechPageViewModel.TechParamsViewModel.SelectedPoseID = _viewModel.TechPageViewModel.TechParamsViewModel.PoseIDList?.FirstOrDefault();
                            _viewModel.TechPageViewModel.TechParamsViewModel.SelectedPoseID = "0";
                        }

                        int idx = 0;
                        if (Param.markBoardType == 0)
                        {
                            if (Param.CalibList.Count > 0)
                            {
                                if (Param.CalibList[Convert.ToInt32(comboBox.SelectedItem) - 1].color < 3000)
                                {
                                    idx = Param.CalibBoardTypeList.IndexOf(Enum.Parse<CalibColor>(Enum.GetName(typeof(CalibColor), Param.CalibList[Convert.ToInt32(comboBox.SelectedItem) - 1].color)));
                                }
                            }

                        }
                        else if (Param.markBoardType == 1)
                        {
                            if (Param.CalibList.Count > 0)
                            {
                                if (Param.CalibList[Convert.ToInt32(comboBox.SelectedItem) - 1].color > 3000)
                                {
                                    idx = Param.CalibBoardType_3_4_List.IndexOf(Enum.Parse<CalibBoardType_3_4>(Enum.GetName(typeof(CalibBoardType_3_4), Param.CalibList[Convert.ToInt32(comboBox.SelectedItem) - 1].color)));
                                }
                            }
                        }

                        this.teachMarkBoardPattern.SelectedIndex = idx;
                    }
                }
            }
            catch (Exception ex)
            {
                Param.ResetCalib();
                LogHelper.Event_LogShow(ex.ToString(), true, LogLevel.Error); //调用TsLib库
            }
        }

        private void PoseIDComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is System.Windows.Controls.ComboBox comboBox && comboBox.SelectedItem != null)
            {
                if (comboBox.SelectedItem is string item && _viewModel != null && _viewModel.MainControl != null)
                {
                    _viewModel.MainControl.PoseIDComboBox_SelectedIndexChangedHandler((Convert.ToInt32(item)-1).ToString());
                }
            }
        }

        private void RadiusText_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is TextBox textBox && !String.IsNullOrEmpty(textBox.Text) && _viewModel != null && _viewModel.MainControl != null)
            {
                if (textBox.IsFocused)
                    return;
                var result = _viewModel.MainControl.RadiusText_TextChangedHandler(textBox.Text);
                if (result.isSuccess)
                {
                    if (_modelControl != null && _modelControl._markPoint != null)
                        _modelControl._markPoint.Size = Convert.ToInt32(textBox.Text);
                }
                else
                {
                    if (!String.IsNullOrEmpty(result.text))
                    {
                        if (_viewModel != null && _viewModel.TechPageViewModel != null)
                        {
                            _viewModel.TechPageViewModel.TechParamsViewModel.Radius = result.text;
                            textBox.SelectionStart = textBox.Text.Length;

                        }
                    }

                }
            }

        }
        private void RadiusText_LostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox textBox && _viewModel != null && _viewModel.MainControl != null)
            {
                var result = _viewModel.MainControl.RadiusText_TextChangedHandler(textBox.Text);
                if (result.isSuccess)
                {
                    if (_viewModel != null && _viewModel.TechPageViewModel != null)
                        _viewModel.TechPageViewModel.TechParamsViewModel.Radius = result.text;

                    CheckParamIsValid(true);

                    if (_modelControl != null && _modelControl._markPoint != null)
                        _modelControl._markPoint.Size = Convert.ToInt32(textBox.Text);


                }
                else
                {
                    if (!String.IsNullOrEmpty(result.text))
                    {
                        if (_viewModel != null && _viewModel.TechPageViewModel != null)
                        {
                            if (!string.Equals(_viewModel.TechPageViewModel.TechParamsViewModel.Radius, result.text))
                            {
                                CheckParamIsValid(false);
                            }
                            _viewModel.TechPageViewModel.TechParamsViewModel.Radius = result.text;
                            textBox.SelectionStart = textBox.Text.Length;

                        }
                    }

                }
            }

        }
        private void OffsetTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is TextBox textBox && !String.IsNullOrEmpty(textBox.Text) && _viewModel != null && _viewModel.MainControl != null)
            {
                if (textBox.IsFocused)
                    return;
                var result = _viewModel.MainControl.OffsetText_TextChangedHandler(textBox.Text);
                if (!result.isSuccess && !String.IsNullOrEmpty(result.text) && _viewModel != null && _viewModel.TechPageViewModel != null)
                {
                    _viewModel.TechPageViewModel.TechParamsViewModel.Offset = result.text;
                    textBox.SelectionStart = textBox.Text.Length;

                }
            }
        }
        private void OffsetTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox textBox && _viewModel != null && _viewModel.MainControl != null)
            {
                var result = _viewModel.MainControl.OffsetText_TextChangedHandler(textBox.Text);
                if (!result.isSuccess && !String.IsNullOrEmpty(result.text) && _viewModel != null && _viewModel.TechPageViewModel != null)
                {
                    if (!string.Equals(_viewModel.TechPageViewModel.TechParamsViewModel.Offset, result.text))
                    {
                        CheckParamIsValid(false);
                    }
                    _viewModel.TechPageViewModel.TechParamsViewModel.Offset = result.text;
                    textBox.SelectionStart = textBox.Text.Length;

                }
                else
                {
                    if (_viewModel != null && _viewModel.TechPageViewModel != null)
                    {
                        _viewModel.TechPageViewModel.TechParamsViewModel.Offset = result.text;
                    }
                    CheckParamIsValid(true);

                }
            }

        }

        private void CamComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem != null)
            {
                if (_viewModel != null && _viewModel.MainControl != null && _viewModel.TechPageViewModel != null)
                {
                    _viewModel.MainControl.CamIDComboBox_SelectedIndexChangedHandler(comboBox.SelectedIndex);
                }
            }
        }

        private void ListViewItem_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is ListViewItem item && _viewModel != null && _viewModel.MainControl != null && item.DataContext is TechWorkViewModel model
                && TechWorkCollection != null && _viewModel.TechPageViewModel != null)
            {
                _viewModel.MainControl.i_CurrPost = Convert.ToInt16(model.ID);
                _viewModel.TechPageViewModel.TechParamsViewModel.CurPost = _viewModel.MainControl.i_CurrPost.ToString();
                LogHelper.Event_LogShow("示教界面：重新示教当前点", true); //调用TsLib库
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

        bool iscode = false;
        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is not TextBox textBox || string.IsNullOrEmpty(textBox.Text))
                return;
            string text = _viewModel.TechPageViewModel.TechParamsViewModel.SelectedGunIndex;

            if (_viewModel == null || _viewModel.TechPageViewModel == null ||
                _viewModel.TechPageViewModel.TechParamsViewModel == null || _viewModel.MainControl == null)
                return;

            if (iscode)
            {
                iscode = false;
                return;
            }

            if (!_viewModel.MainControl.b_TechChange)
            {
                if (MessageBox.Show("数据没有提交保存，请确认是否切换界面 ? ?", "提示", MessageBoxButtons.OKCancel) != DialogResult.OK)
                {
                    if (_viewModel.TechPageViewModel.TechParamsViewModel.GunIndexList != null && _viewModel.TechPageViewModel.TechParamsViewModel.GunIndexList.Count > _viewModel.MainControl.comboindex)
                    {
                        iscode = true;
                        _viewModel.TechPageViewModel.TechParamsViewModel.SelectedGunIndex = _viewModel.TechPageViewModel.TechParamsViewModel.GunIndexList[_viewModel.MainControl.comboindex];
                        string index = _viewModel.TechPageViewModel.TechParamsViewModel.SelectedGunIndex;
                        _viewModel.TechPageViewModel.TechParamsViewModel.SelectedCalibID = Param.CalibList[Convert.ToInt32(index)].Calib_ID.ToString();
                        return;
                    }
                }
            }

            ClearModelImage();
            bool result = _viewModel.MainControl.GunIndex_SelectedIndexChangedHandler(Convert.ToInt32(text), text);
            _viewModel.TechPageViewModel.TechParamsViewModel.ModelList?.Clear();
            _viewModel.TechPageViewModel.TechParamsViewModel.SelectedModel = null;
            for (int i = 0; i < Param.GunList.Count; i++) //调用ParamLib库
            {
                if (_viewModel.MainControl.gunID == Param.GunList[i].GunID) //调用ParamLib库
                {
                    _viewModel.TechPageViewModel.TechParamsViewModel.ModelList = new ObservableCollection<string>(Param.GetPsetListByID(i));
                    //_viewModel.TechPageViewModel.TechParamsViewModel.ModelList = new ObservableCollection<string>(Param.GunCommList[i].GetPsetList());

                    //if (Param.GunCommList[i].GetPsetList().Count() != 0)
                    //{
                    //    _viewModel.TechPageViewModel.TechParamsViewModel.ModelList = new ObservableCollection<string>(Param.GunCommList[i].GetPsetList());
                    //}
                    //else
                    //{ 
                    //    if (Param.GunList[i].P_Set != 0)
                    //    {
                    //        for (int n = 0; n < Param.GunList[i].P_Set; n++)
                    //        {
                    //            _viewModel.TechPageViewModel.TechParamsViewModel.ModelList?.Add((n + 1).ToString());
                    //        }
                    //    }
                    //}
                }
            }
            //_viewModel.TechPageViewModel.TechParamsViewModel.CalibIDList?.Clear();
            //_viewModel.TechPageViewModel.TechParamsViewModel.SelectedCalibID = null;


            //for (int k = 0; k < _viewModel.MainControl.ListCalib.Count; k++)
            //{
            //    if (_viewModel.MainControl.gunID == _viewModel.MainControl.ListCalib[k].GunID)
            //        _viewModel.TechPageViewModel.TechParamsViewModel.CalibIDList?.Add(_viewModel.MainControl.ListCalib[k].Calib_ID.ToString());
            //}
            //for (int k = 0; k < Param.CalibList.Count; k++)
            //{
            //    if (_viewModel.MainControl.gunID == Param.CalibList[k].GunID)
            //        _viewModel.TechPageViewModel.TechParamsViewModel.CalibIDList?.Add(Param.CalibList[k].Calib_ID.ToString());
            //}

            _viewModel.TechPageViewModel.TechParamsViewModel.Sum = _viewModel.MainControl.i_SumNum.ToString();

            _viewModel.TechPageViewModel.TechParamsViewModel.EndPost = _viewModel.MainControl.i_SumNum.ToString();

            if (_viewModel.MainControl.i_CurrPost.ToString() != _viewModel.TechPageViewModel.TechParamsViewModel.CurPost)
            {
                _viewModel.TechPageViewModel.TechParamsViewModel.CurPost = _viewModel.MainControl.i_CurrPost.ToString();
            }
            else
            {
                Curr_Text_TextChanged(null, null);
            }


            if (!result)
                return;
            string str = Param.GunList[Convert.ToInt32(_viewModel.TechPageViewModel.TechParamsViewModel.SelectedGunIndex)].Color_box;

            if (_modelControl != null && _modelControl._markPoint != null)
            {
                if (!String.IsNullOrEmpty(str))
                {
                    BrushConverter brushConverter = new BrushConverter();
                    var obj = brushConverter.ConvertFromString(str);
                    if (obj != null && (Brush)obj != null)
                    {
                        Brush brush = (Brush)obj;
                        _modelControl._markPoint.CircleBrush = brush;
                    }
                }
            }
            if (_viewModel.MainControl.b_Change)
            {

                if (_modelControl != null && _modelControl._markPoint != null)
                    _modelControl._markPoint.IsAbleToDraw = false;

                _viewModel.MainControl.b_Mark = true;
            }
            else
            {
                if (_viewModel.TechPageViewModel.MenuListViewModel != null)
                {
                    var model = _viewModel.TechPageViewModel.MenuListViewModel.FirstOrDefault();
                    if (model != null)
                        model.Name = ILSTheme.GetString(bjmb);
                }
                _viewModel.MainControl.b_Mark = false;
            }
        }

        private void CheckParamIsValid(bool hasChecked)
        {
            HasCheckedParam = hasChecked;
        }

        private void Grid_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            CameraComboBox.Focus();

        }

        public bool get_image()
        {
            byte[] data_rgb = new byte[1280 * 960 * 3 * Param.CamNum];
            //ushort[] data_depth = new ushort[640 * 480];
            byte[] data_IR_L = new byte[1280 * 960 * Param.CamNum];
            byte[] data_IR_R = new byte[1280 * 960 * Param.CamNum];
            byte[] data_Depth = new byte[1280 * 960 * 3 * Param.CamNum];
            byte[] data_Depth16 = new byte[1280 * 960 * 2 * Param.CamNum];
            float[] pointJXB = new float[7];
            int[] out_i = new int[Param.CamNum];

            Image<Bgr, Byte> imgRGB = null;
            Image<Gray, Byte> imgIR_R = null;
            Image<Gray, Byte> imgIR_L = null;
            Image<Bgr, Byte> imgDepth = null;

            int i = MainControl.fetch_all(data_IR_L, data_IR_R, data_rgb, data_Depth, pointJXB, out_i, data_Depth16);
            if (i == 0)
            {
                imgRGB = new Image<Bgr, byte>(1280, 960);
                if (data_rgb != null)
                {
                    List<byte[]> List_byte = MainControl.SplitList(data_rgb, 1280 * 960 * 3);

                    if (List_byte.Count > 0)
                    {
                        imgRGB.Bytes = List_byte[Param.CamID];
                    }

                    Bgr backgroundColor = new Bgr(255,255,255);

                    // 调用 Rotate 方法，指定角度和背景色，设置 crop 为 false 以适应旋转后的完整图像
                    imgRGB = imgRGB.Rotate(Param.MainPageColorAngle*90, backgroundColor,false);
                    if (Param.CamNum == 1)
                    {
                        string filePath = "D:\\Img_Teach\\";
                        if (!Directory.Exists(filePath))
                        {
                            Directory.CreateDirectory(filePath);
                            imgRGB.Save(filePath + "Model.jpg");
                        }
                        else
                        {
                            imgRGB.Save(filePath + "Model.jpg");
                        }
                        //imgRGB.Save(Param.Str_Path + "Model.jpg");
                    }
                    if (Param.CamNum == 2)
                    {
                        for (int j = 0; j < Param.CamNum; j++)
                        {
                            imgRGB.Bytes = List_byte[j];
                            string filePath = "D:\\Img_Teach\\";
                            if (!Directory.Exists(filePath))
                            {
                                Directory.CreateDirectory(filePath);
                                imgRGB.Save(filePath + j + ".jpg");
                            }
                            else
                            {
                                imgRGB.Save(filePath + j + ".jpg");
                            }
                        }

                        MainControl.JoinImages("D:\\Img_Teach\\0.jpg", "D:\\Img_Teach\\1.jpg", "D:\\Img_Teach\\");
                    }
                }
                return true;
            }
            return false;
        }
    }
}
