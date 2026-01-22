using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.Utils;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using TsLib;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// PictureControl.xaml 的交互逻辑
    /// </summary>
    public partial class PictureControl : UserControl
    {
        public MarkPoint? _markPoint;
        public DrawingBoard? _drawingBoard;
        public PicViewModel? _picViewModel { get; }

        private Grid? _gunStateGrid;
        public PictureControl(PicViewModel viewModel)
        {
            InitializeComponent();
            _picViewModel = viewModel;
            DataContext = _picViewModel;
            Image.DataContext = _picViewModel.ImageViewModel;

            Init();
        }
        private void Init()
        {
            if (_picViewModel != null && _picViewModel.IsShowDrawBoard)
            {
                if (_drawingBoard == null)
                {
                    _drawingBoard = new DrawingBoard();
                    MainGrid.Children.Add(_drawingBoard);
                    _drawingBoard.Background = Brushes.Transparent;
                    BindingHeightPeoperty(_drawingBoard, "Image");
                    BindingWidthPeoperty(_drawingBoard, "Image");
                    _drawingBoard.IsAbleToDraw = _picViewModel.IsAbleToDraw;
                    _drawingBoard.ImageWidth = _picViewModel.ImageViewModel.Width;
                    _drawingBoard.ImageHeight = _picViewModel.ImageViewModel.Height;
                    _drawingBoard.CalcuateRGB += _drawingBoardCalcuateDepth;
                }
            }
            else if (_picViewModel != null && _picViewModel.IsShowMarkPoint)
            {
                if (_markPoint == null)
                {
                    Canvas pointCanvas = new Canvas();
                    pointCanvas.Background = Brushes.Transparent;
                    MainGrid.Children.Add(pointCanvas);
                    _markPoint = new MarkPoint(pointCanvas);
                    _markPoint.ImageWidth = _picViewModel.ImageViewModel.Width;
                    _markPoint.ImageHeight = _picViewModel.ImageViewModel.Height;
                    BindingHeightPeoperty(pointCanvas, "Image");
                    BindingWidthPeoperty(pointCanvas, "Image");
                    _markPoint.IsAbleToDraw = _picViewModel.IsAbleToDraw;
                }
            }
        }


        private void _drawingBoardCalcuateDepth(int x, int y)
        {
            try
            {
                if (MainControl.data_Depth16 != null)
                {
                    int dataIndex = y * 1280 * 2 + x * 2;
                    ushort pixelValue;
                    pixelValue = BitConverter.ToUInt16(MainControl.data_Depth16, dataIndex + 1280 * 960 * 2 * (Param.CamID));
                    heightvalueTB.Text = "高度值：" +pixelValue.ToString()+"mm";
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow($"高度值显示出错：{ex.ToString()}", LogLevel.Error); //调用TsLib库
            }
        }

        public void UpdateGunState(ObservableCollection<GunStateViewModel>? collection) //调用TsLib库
        {
            if (_picViewModel != null)
            {
                if (collection != null && collection.Count > 0)
                {
                    if (_gunStateGrid == null)
                    {
                        _gunStateGrid = new Grid();
                        _gunStateGrid.Margin = new Thickness(0, 15, 15, 0);
                        Binding binding = new()
                        {
                            Path = new PropertyPath("IsShowGunState"),
                            IsAsync = true,
                            Source = _picViewModel,
                            Converter = new BooleanToVisibilityConverter()
                        };
                        _gunStateGrid.SetBinding(UserControl.VisibilityProperty, binding);
                        MainGrid.Children.Add(_gunStateGrid);
                    }
                    var list = collection.ToList();
                    if (_gunStateGrid.Children.Count == 0 && list.Count > 0)
                    {
                        foreach (var model in list)
                        {
                            AddGunStateControl(model);
                        }
                    }
                    else if (_gunStateGrid.Children.Count > 0 && list.Count > 0 && _gunStateGrid.Children.Count < list.Count)
                    {
                        for (int i = 0; i < _gunStateGrid.Children.Count; i++)
                        {
                            if (_gunStateGrid.Children[i] is GunStateControl control)
                            {
                                control.DataContext = list[i];
                            }
                        }
                        int addCount = list.Count - _gunStateGrid.Children.Count;
                        for (int i = 0; i < addCount; i++)
                        {
                            AddGunStateControl(list[addCount + i]);
                        }
                    }
                    else if (_gunStateGrid.Children.Count > 0 && list.Count > 0 && _gunStateGrid.Children.Count > list.Count)
                    {
                        _gunStateGrid.Children.Clear();
                        foreach (var model in list)
                        {
                            AddGunStateControl(model);
                        }
                    }
                    else if (list.Count > 0 && list.Count > 0 && _gunStateGrid.Children.Count == list.Count)
                    {
                        for (int i = 0; i < list.Count; i++)
                        {
                            if (_gunStateGrid.Children[i] is GunStateControl control)
                            {
                                control.DataContext = list[i];
                            }
                        }
                    }
                }
                else
                {
                    _gunStateGrid?.Children.Clear();
                }
            }
        }

        private void AddGunStateControl(GunStateViewModel model)  //调用TsLib库
        {
            if (_gunStateGrid == null || model == null)
                return;
            GunStateControl control = new();
            control.DataContext = model;

            if (_gunStateGrid.Children.Count == 0)
            {
                control.HorizontalAlignment = HorizontalAlignment.Left;
                control.VerticalAlignment = VerticalAlignment.Top;
                _gunStateGrid.Children.Add(control);

            }
            else if (_gunStateGrid.Children.Count == 1)
            {
                control.HorizontalAlignment = HorizontalAlignment.Right;
                control.VerticalAlignment = VerticalAlignment.Top;
                _gunStateGrid.Children.Add(control);

            }
            else if (_gunStateGrid.Children.Count == 2)
            {
                control.HorizontalAlignment = HorizontalAlignment.Left;
                control.VerticalAlignment = VerticalAlignment.Bottom;
                _gunStateGrid.Children.Add(control);

            }
            else if (_gunStateGrid.Children.Count == 3)
            {
                control.HorizontalAlignment = HorizontalAlignment.Right;
                control.VerticalAlignment = VerticalAlignment.Bottom;
                _gunStateGrid.Children.Add(control);
            }
        }

        public void SetRotationAngle()
        {
            //if (_picViewModel.ImageViewModel.IsCameraImage)
            //{
            //    rotater.CenterX = Image.ActualWidth / 2;
            //    rotater.CenterY = Image.ActualHeight / 2;
            //    rotater.Angle = Param.MainPageColorAngle * 90;
            //}
        }
        public void Reload_Ex(double width = 0, double height = 0)
        {
            if (_picViewModel != null && _picViewModel.IsShowDrawBoard && _drawingBoard != null)
            {
                //rotater.CenterX = Image.ActualWidth / 2;
                //rotater.CenterY = Image.ActualHeight / 2;
                //rotater.Angle = Param.MainPageColorAngle * 90;
                _drawingBoard.IsAbleToDraw = _picViewModel.IsAbleToDraw;
                if (width > 0)
                {
                    _drawingBoard.ImageWidth = width;
                    _picViewModel.ImageViewModel.Width = width;
                }
                else
                    _drawingBoard.ImageWidth = _picViewModel.ImageViewModel.Width;

                if (height > 0)
                {
                    _drawingBoard.ImageHeight = height;
                    _picViewModel.ImageViewModel.Height = height;
                }
                else
                    _drawingBoard.ImageHeight = _picViewModel.ImageViewModel.Height;

                _drawingBoard.ReDraw();
            }
            else if (_picViewModel != null && _picViewModel.IsShowMarkPoint && _markPoint != null)
            {
                _markPoint.IsAbleToDraw = _picViewModel.IsAbleToDraw;
                if (width > 0)
                    _markPoint.ImageWidth = width;
                else if (_picViewModel.ImageViewModel.Width > 0)
                    _markPoint.ImageWidth = _picViewModel.ImageViewModel.Width;

                if (height > 0)
                    _markPoint.ImageHeight = height;
                else if (_picViewModel.ImageViewModel.Height > 0)
                    _markPoint.ImageHeight = _picViewModel.ImageViewModel.Height;
                _markPoint.ReMark();
            }
        }

        public void Reload(double width = 0, double height = 0)
        {
            if (_picViewModel != null && _picViewModel.IsShowDrawBoard && _drawingBoard != null)
            {
                _drawingBoard.IsAbleToDraw = _picViewModel.IsAbleToDraw;
                if (width > 0)
                {
                    _drawingBoard.ImageWidth = width;
                    _picViewModel.ImageViewModel.Width = width;
                }
                else
                    _drawingBoard.ImageWidth = _picViewModel.ImageViewModel.Width;

                if (height > 0)
                {
                    _drawingBoard.ImageHeight = height;
                    _picViewModel.ImageViewModel.Height = height;
                }
                else
                    _drawingBoard.ImageHeight = _picViewModel.ImageViewModel.Height;

                _drawingBoard.ReDraw();
            }
            else if (_picViewModel != null && _picViewModel.IsShowMarkPoint && _markPoint != null)
            {
                _markPoint.IsAbleToDraw = _picViewModel.IsAbleToDraw;
                if (width > 0)
                    _markPoint.ImageWidth = width;
                else if (_picViewModel.ImageViewModel.Width > 0)
                    _markPoint.ImageWidth = _picViewModel.ImageViewModel.Width;

                if (height > 0)
                    _markPoint.ImageHeight = height;
                else if (_picViewModel.ImageViewModel.Height > 0)
                    _markPoint.ImageHeight = _picViewModel.ImageViewModel.Height;
                _markPoint.ReMark();
            }
        }

        public void Reload(System.Drawing.Color color, double width = 0, double height = 0)
        {
            if (_picViewModel != null && _picViewModel.IsShowDrawBoard && _drawingBoard != null)
            {
                _drawingBoard.IsAbleToDraw = _picViewModel.IsAbleToDraw;
                if (width > 0)
                {
                    _drawingBoard.ImageWidth = width;
                    _picViewModel.ImageViewModel.Width = width;
                }
                else
                    _drawingBoard.ImageWidth = _picViewModel.ImageViewModel.Width;

                if (height > 0)
                {
                    _drawingBoard.ImageHeight = height;
                    _picViewModel.ImageViewModel.Height = height;
                }
                else
                    _drawingBoard.ImageHeight = _picViewModel.ImageViewModel.Height;

                _drawingBoard.ReDraw();
            }
            else if (_picViewModel != null && _picViewModel.IsShowMarkPoint && _markPoint != null)
            {
                _markPoint.ImageHeight = _picViewModel.ImageViewModel.Height;
                _markPoint.IsAbleToDraw = _picViewModel.IsAbleToDraw;
                if (width > 0)
                    _markPoint.ImageWidth = width;
                else
                    _markPoint.ImageWidth = _picViewModel.ImageViewModel.Width;

                if (height > 0)
                    _markPoint.ImageHeight = height;
                else
                    _markPoint.ImageHeight = _picViewModel.ImageViewModel.Height;
                _markPoint.ReMark();
            }
        }

        public void ClearDrawOrMark()
        {
            if (_picViewModel != null && _picViewModel.IsShowDrawBoard && _drawingBoard != null)
            {
                _drawingBoard.ClearDraw();

            }
            else if (_picViewModel != null && _picViewModel.IsShowMarkPoint && _markPoint != null)
            {
                _markPoint.ClearMark();
            }
        }

        public List<MarkInfo>? FinishMark() //调用ParamLib库
        {
            if (_picViewModel != null && _picViewModel.IsShowMarkPoint && _markPoint != null)
            {
                return _markPoint.Points; //调用ParamLib库
            }
            return null;
        }

        public System.Drawing.Rectangle FinishDraw()
        {
            if (_picViewModel != null && _picViewModel.IsShowDrawBoard && _drawingBoard != null && _drawingBoard.Rectangle != null)
            {
                return new System.Drawing.Rectangle((int)_drawingBoard.X, (int)_drawingBoard.Y, (int)_drawingBoard.Rectangle.Width, (int)_drawingBoard.Rectangle.Height);
            }

            return new System.Drawing.Rectangle(0, 0, 0, 0);
        }

        private void BindingHeightPeoperty(FrameworkElement target, string sourceName)
        {
            var binding = new Binding
            {
                ElementName = sourceName,
                Path = new PropertyPath("ActualHeight"),
                IsAsync = true
            };
            target.SetBinding(UserControl.HeightProperty, binding);
        }

        private void BindingWidthPeoperty(FrameworkElement target, string sourceName)
        {
            var binding = new Binding
            {
                ElementName = sourceName,
                Path = new PropertyPath("ActualWidth"),
                IsAsync = true
            };
            target.SetBinding(UserControl.WidthProperty, binding);
        }

        public void UnBindingDataContext()
        {
            DataContext = null;
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (_picViewModel != null)
            {
                if (!_picViewModel.IsFullSize)
                    ResizeBtn.Kind = MaterialDesignThemes.Wpf.PackIconKind.FullscreenExit;
                else
                    ResizeBtn.Kind = MaterialDesignThemes.Wpf.PackIconKind.Fullscreen;
            }
        }
    }
}
