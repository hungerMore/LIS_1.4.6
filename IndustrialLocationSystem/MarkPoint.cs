using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace IndustrialLocationSystem
{
    public class Mark
    {
        public MarkInfo Point { get; set; } //调用ParamLib库
        public string Num { get; set; }
        public int Radius { get; set; }
        public Brush Brush { get; set; }
        public int BorderThicknes { get; set; }
        public int Id { get; set; }
        public Mark(int id, MarkInfo point, string num, int radius, Brush brush, int borderThicknes) //调用ParamLib库
        {
            Point = point;
            Num = num;
            Radius = radius;
            Brush = brush;
            BorderThicknes = borderThicknes;
            Id = id;
        }
    }

    public class MarkPoint
    {
        Canvas? _canvas;
        int _count = 0;

        public List<MarkInfo>? Points { get; set; } //调用ParamLib库
        public int Size { get; set; } = 15;
        public bool IsAbleToDraw { get; set; } = true;
        public double ImageWidth { get; set; }
        public double ImageHeight { get; set; }
        public Brush CircleBrush { get; set; }
        private List<Mark> _mainPageMarkList;
        //private List<Mark> _mainPageCircleList;
        private Dictionary<int, List<Mark>> _mainPageCircleDictionary;
        private const int MaxPointCount = 200;

        public void ReMark()
        {
            if (_canvas != null && _canvas.Width > 0)
            {
                _canvas.Children?.Clear();
                _count = 0;
                Mark();

            }
        }
        private void Mark()
        {
            if (Points != null && Points.Count > 0 && _canvas != null && ImageHeight != 0 && ImageWidth != 0)
            {
                for (int i = 0; i < Points.Count; i++)
                {
                    var point = Points[i];
                    point.X = (int)(point.X / ImageWidth * _canvas.ActualWidth);
                    point.Y = (int)(point.Y / ImageHeight * _canvas.ActualHeight);
                    if (_canvas.Children.Count >= MaxPointCount)
                    {
                        return;
                    }
                    AddPointWithOwnSize(point);
                }
            }
        }
        public MarkPoint(Canvas canvas, List<MarkInfo>? points = null) //调用ParamLib库
        {
            _canvas = canvas;
            _canvas.Background = Brushes.Transparent;
            _canvas.MouseRightButtonDown += _canvas_MouseRightButtonDown;
            _canvas.MouseLeftButtonDown += _canvas_MouseLeftButtonDown;
            _canvas.SizeChanged += _canvas_SizeChanged;
            CircleBrush = Brushes.Transparent;
            if (points != null)
            {
                Points = points;
                Mark();
            }
            else
                Points = new List<MarkInfo>(); //调用ParamLib库
        }

        private async void _canvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            await Task.Delay(1);
            await Task.Run(() =>
            {

                Application.Current.Dispatcher.Invoke(() =>
                {
                    if (Points != null && Points.Count > 0)
                        ReMark();
                    else
                    {
                        bool hasClear = false;
                        if (_mainPageMarkList != null && _mainPageMarkList.Count > 0)
                        {

                            _canvas?.Children?.Clear();
                            hasClear = true;
                            foreach (var item in _mainPageMarkList)
                            {
                                ReAddPoint(item.Id, item.Point, item.Num, item.Radius, item.Brush, item.BorderThicknes);
                            }
                        }

                        if (_mainPageCircleDictionary != null && _mainPageCircleDictionary.Count > 0)
                        {
                            if (!hasClear)
                                _canvas?.Children?.Clear();
                            foreach (var list in _mainPageCircleDictionary)
                            {
                                if (list.Value != null && list.Value.Count > 0)
                                {
                                    foreach (var item in list.Value)
                                    {
                                        ReAddPoint(item.Id, item.Point, item.Num, item.Radius, item.Brush, item.BorderThicknes);

                                    }
                                }

                            }

                            //foreach (var item in _mainPageCircleList)
                            //{
                            //    ReAddPoint(item.Point, item.Num, item.Radius, item.Brush, item.BorderThicknes);
                            //}
                        }

                    }
                });
            });


        }

        private void _canvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Canvas canvas && IsAbleToDraw)
            {
                Point mouseDownPoint = e.MouseDevice.GetPosition(canvas);
                if (mouseDownPoint.X > canvas.ActualWidth - Size || mouseDownPoint.Y > canvas.ActualHeight - Size || mouseDownPoint.X < Size || mouseDownPoint.Y < Size
                    || canvas.Children.Count >= MaxPointCount)
                {
                    return;
                }
                AddPoint(new MarkInfo() //调用ParamLib库
                {
                    X = (int)mouseDownPoint.X,
                    Y = (int)mouseDownPoint.Y,
                });
                // Convert.ToInt16(DpiHelper.TransformToDeviceX(mouseDownPoint.X));

                Points?.Add(new MarkInfo() //调用ParamLib库
                {
                    X = (int)Math.Round(mouseDownPoint.X / canvas.ActualWidth * ImageWidth, 0),
                    Y = (int)Math.Round(mouseDownPoint.Y / canvas.ActualHeight * ImageHeight, 0),
                    Radius = Size,
                });
                WeakReferenceMessenger.Default.Send<ValueChangedMessage<int>, string>(new(Points?.Count ?? 0), "addmark");
                HighLightPoints(false);
            }
        }

        private void _canvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Canvas canvas && Points != null && Points.Count > 0 && IsAbleToDraw)
            {
                var index = Points.Count - 1;
                if (canvas.Children.Count > index && canvas.Children[index] is Border border)
                    RemovePoint(border, index);
                HighLightPoints(true);
                WeakReferenceMessenger.Default.Send<ValueChangedMessage<int>, string>(new(Points?.Count ?? 0), "addmark");
            }
        }

        public void HighLightPoints(bool highLight)
        {
            if (_canvas != null)
            {
                UIElementCollection Childrens = _canvas.Children;
                foreach (var item in Childrens)
                {
                    if (item is Border bo)
                    {
                        if (highLight)
                            bo.BorderThickness = new Thickness(2);
                        else
                            bo.BorderThickness = new Thickness(1);

                    }
                }
            }

        }
        private void AddPointWithOwnSize(MarkInfo point) //调用ParamLib库
        {
            _count++;
            if (point.Radius < 1)
            {
                point.Radius = 15;
            }
            var pt = GetPoint(point.Radius);
            pt.SetValue(Canvas.LeftProperty, (double)point.X - point.Radius);
            pt.SetValue(Canvas.TopProperty, (double)point.Y - point.Radius);
            _canvas?.Children.Add(pt);
        }
        private void AddPoint(MarkInfo point) //调用ParamLib库
        {
            _count++;
            var pt = GetPoint();
            pt.SetValue(Canvas.LeftProperty, (double)point.X - Size);
            pt.SetValue(Canvas.TopProperty, (double)point.Y - Size);
            _canvas?.Children.Add(pt);

        }
        public void clearallpoint()
        {
            _canvas?.Children.Clear();
        }
        public void ClearCircle(int n = 0)
        {
            bool hasClear = false;
            if (_mainPageMarkList != null && _mainPageMarkList.Count > 0)
            {
                //_canvas?.Children?.Clear();
                hasClear = true;

                foreach (var item in _mainPageMarkList)
                {
                    removepoint(item.Id, item.Num);
                    ReAddPoint(item.Id, item.Point, item.Num, item.Radius, item.Brush, item.BorderThicknes);
                }
            }
            if (_mainPageCircleDictionary != null && _mainPageCircleDictionary.ContainsKey(n))
            {
                _mainPageCircleDictionary.Remove(n);
                if (_mainPageCircleDictionary.Count > 0)
                {
                    if (!hasClear)
                        _canvas?.Children?.Clear();
                    foreach (var list in _mainPageCircleDictionary)
                    {
                        if (list.Value != null && list.Value.Count > 0)
                        {
                            foreach (var item in list.Value)
                            {
                                removepoint(item.Id, item.Num);
                                ReAddPoint(item.Id, item.Point, item.Num, item.Radius, item.Brush, item.BorderThicknes);

                            }
                        }

                    }
                }
            }
        }

        public void AddCircle2(int id, MarkInfo point, string num, int size, Brush brush, int borderThicknes = 4) //调用ParamLib库
        {
            //if (_mainPageCircleDictionary == null)
            //    _mainPageCircleDictionary = new();
            //if (_mainPageCircleDictionary.ContainsKey(id))
            //{
            //    _mainPageCircleDictionary[id].Add(new IndustrialLocationSystem.Mark(point, num, size, brush, borderThicknes));
            //}
            //else
            //{
            //    List<Mark> list = new List<Mark>();
            //    list.Add(new IndustrialLocationSystem.Mark(point, num, size, brush, borderThicknes));
            //    _mainPageCircleDictionary.Add(id, list);
            //}
            if (_canvas != null)
            {
                var pt = GetPoint(num, size, brush, borderThicknes);
                point.X = (int)(point.X / ImageWidth * _canvas.ActualWidth);
                point.Y = (int)(point.Y / ImageHeight * _canvas.ActualHeight);
                pt.SetValue(Canvas.LeftProperty, (double)point.X - size);
                pt.SetValue(Canvas.TopProperty, (double)point.Y - size);
                pt.Tag = "A" + id;
                _canvas.Children.Add(pt);
            }
        }
        public void removepoint(int id, string num)
        {
            List<Border> bordersToRemove = _canvas.Children.OfType<Border>()
                       .Where(b => b.Tag?.ToString() == id + "," + num)
            .ToList();
            List<Mark> listmark = new List<Mark>();
            if (_mainPageMarkList != null)
            {
                listmark = _mainPageMarkList.OfType<Mark>().Where(m => ((m.Id == id) && (m.Num == num))).ToList();
            }
            foreach (Border border in bordersToRemove)
            {
                _canvas.Children.Remove(border); // 从Canvas中移除Border
            }
            if (listmark.Count > 0)
            {
                foreach (Mark mark in listmark)
                {
                    _mainPageMarkList.Remove(mark);
                }
            }

        }
        public void removecircle(int id)
        {
            List<Border> bordersToRemove = _canvas.Children.OfType<Border>()
                       .Where(b => b.Tag?.ToString() == "A" + id)
    .ToList();
            foreach (Border border in bordersToRemove)
            {
                _canvas.Children.Remove(border); // 从Canvas中移除Border
            }
        }
        public void AddPoint(int id, MarkInfo point, string num, int size, Brush brush, int borderThicknes = 2) //调用ParamLib库
        {
            if (_mainPageMarkList == null)
                _mainPageMarkList = new();
            _mainPageMarkList.Add(new Mark(id, point, num, size, brush, borderThicknes));
            if (_canvas != null)
            {
                var pt = GetPoint(num, size, brush, borderThicknes);
                point.X = (int)(point.X / ImageWidth * _canvas.ActualWidth);
                point.Y = (int)(point.Y / ImageHeight * _canvas.ActualHeight);
                pt.SetValue(Canvas.LeftProperty, (double)point.X - size);
                pt.SetValue(Canvas.TopProperty, (double)point.Y - size);
                pt.Tag = id + "," + num;
                _canvas.Children.Add(pt);
            }
        }

        public void AddPointEx(int id, MarkInfo point, string num, int size, Brush brush, int borderThicknes = 2) //调用ParamLib库
        {
            if (_mainPageMarkList == null)
                _mainPageMarkList = new();
            _mainPageMarkList.Add(new Mark(id, point, num, size, brush, borderThicknes));
            if (_canvas != null)
            {
                var pt = GetPointEx(num, size, brush, borderThicknes);
                point.X = (int)(point.X / ImageWidth * _canvas.ActualWidth);
                point.Y = (int)(point.Y / ImageHeight * _canvas.ActualHeight);
                pt.SetValue(Canvas.LeftProperty, (double)point.X - size);
                pt.SetValue(Canvas.TopProperty, (double)point.Y - size);
                pt.Tag = id + "," + num;
                _canvas.Children.Add(pt);
            }
        }


        private void ReAddPoint(int id, MarkInfo point, string num, int size, Brush brush, int borderThicknes) //调用ParamLib库
        {
            if (_canvas != null)
            {
                if (brush == Brushes.SkyBlue || brush == Brushes.Green)
                {
                    var pt = GetPointEx(num, size, brush, borderThicknes);
                    point.X = (int)(point.X / ImageWidth * _canvas.ActualWidth);
                    point.Y = (int)(point.Y / ImageHeight * _canvas.ActualHeight);
                    pt.SetValue(Canvas.LeftProperty, (double)point.X - size);
                    pt.SetValue(Canvas.TopProperty, (double)point.Y - size);
                    pt.Tag = id + "," + num;
                    _canvas.Children.Add(pt);
                }
                else
                {
                    var pt = GetPoint(num, size, brush, borderThicknes);
                    point.X = (int)(point.X / ImageWidth * _canvas.ActualWidth);
                    point.Y = (int)(point.Y / ImageHeight * _canvas.ActualHeight);
                    pt.SetValue(Canvas.LeftProperty, (double)point.X - size);
                    pt.SetValue(Canvas.TopProperty, (double)point.Y - size);
                    pt.Tag = id + "," + num;
                    _canvas.Children.Add(pt);
                }

            }
        }
        public void ClearMark()
        {
            _canvas?.Children.Clear();
            _mainPageMarkList?.Clear();
            Points?.Clear();
            _mainPageCircleDictionary?.Clear();
            _count = 0;
        }
        private void RemovePoint(Border border, int index)
        {
            _canvas?.Children.Remove(border);
            if (_count > 0)
                _count--;
            if (index >= 0 && Points != null && Points.Count > index)
                Points.RemoveAt(index);
        }
        private Border? GetPoint(int size)
        {
            if (size < 1)
                return null;
            Border border = new Border();
            TextBlock textBlock = new TextBlock();
            textBlock.Text = _count.ToString();
            textBlock.FontSize = 16;
            border.Width = size * 2;
            border.Height = size * 2;
            border.CornerRadius = new System.Windows.CornerRadius(size * 2);
            border.Child = textBlock;
            border.Tag = _count;
            if (CircleBrush != Brushes.Transparent)
            {
                border.BorderBrush = CircleBrush;
                textBlock.Foreground = CircleBrush;
            }
            else
            {
                border.BorderBrush = Brushes.Blue;
                textBlock.Foreground = Brushes.Blue;
            }

            border.BorderThickness = new Thickness(1);
            textBlock.HorizontalAlignment = HorizontalAlignment.Center;
            textBlock.VerticalAlignment = VerticalAlignment.Center;
            textBlock.TextAlignment = TextAlignment.Center;
            border.Cursor = Cursors.Hand;
            return border;

        }

        private Border GetPoint()
        {
            TextBlock textBlock = new TextBlock
            {
                Text = _count.ToString(),
                FontSize = 16,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };
            Border border = new Border
            {
                Width = Size * 2,
                Height = Size * 2,
                CornerRadius = new CornerRadius(Size * 2),
                Tag = _count,
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };

            if (CircleBrush != Brushes.Transparent)
            {
                border.BorderBrush = CircleBrush;
                textBlock.Foreground = CircleBrush;
            }
            else
            {
                border.BorderBrush = Brushes.Blue;
                textBlock.Foreground = Brushes.Blue;
            }

            border.Child = textBlock;

            return border;
        }

        private Border GetPoint(string num, int size, Brush brush, int borderThickness)
        {
            Border border = new Border();
            TextBlock textBlock = new TextBlock();

            if (!String.IsNullOrEmpty(num))
            {
                textBlock.Text = num;
                textBlock.FontSize = 16;
                textBlock.Foreground = brush;
                textBlock.Background = Brushes.Transparent;
                textBlock.HorizontalAlignment = HorizontalAlignment.Center;
                textBlock.VerticalAlignment = VerticalAlignment.Center;
                textBlock.TextAlignment = TextAlignment.Center;
                border.Child = textBlock;
            }

            border.Width = size * 2;
            border.Height = size * 2;
            border.CornerRadius = new CornerRadius(size * 2);
            border.Tag = num;
            border.BorderBrush = brush;
            border.Opacity = 1;
            border.Background = Brushes.Transparent;
            if (borderThickness > 0)
                border.BorderThickness = new Thickness(borderThickness);
            else
                border.BorderThickness = new Thickness(1);
            return border;

        }

        private Border GetPointEx(string num, int size, Brush brush, int borderThickness)
        {
            Border border = new Border();
            TextBlock textBlock = new TextBlock();

            if (!String.IsNullOrEmpty(num))
            {
                textBlock.Text = num;
                //textBlock.FontSize = 16;
                //textBlock.Foreground = brush;
                textBlock.Background = brush;
                textBlock.HorizontalAlignment = HorizontalAlignment.Center;
                textBlock.VerticalAlignment = VerticalAlignment.Center;
                textBlock.TextAlignment = TextAlignment.Center;
                border.Child = textBlock;
            }

            border.Width = size * 2;
            border.Height = size * 2;
            border.CornerRadius = new CornerRadius(size * 2);
            border.Tag = num;
            //border.Background = brush;
            border.Background = Brushes.Transparent;
            border.Opacity = 1;
            border.BorderBrush = brush;
            if (borderThickness > 0)
                border.BorderThickness = new Thickness(borderThickness);
            else
                border.BorderThickness = new Thickness(1);
            return border;

        }

    }
}
