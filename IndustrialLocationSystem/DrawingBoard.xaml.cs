using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// DrawingBoard.xaml 的交互逻辑
    /// </summary>
    public partial class DrawingBoard : UserControl
    {
        private Rectangle? _rec = new();
        bool _isMouseDown = false;
        Point _startPoint;
        double _top;
        double _left;
        bool _isFinish;
        public Rectangle? Rectangle;

        public double X;
        public double Y;
        public bool IsAbleToDraw { get; set; }
        public double ImageWidth;
        public double ImageHeight;

        // 记录用户是否重新绘制了框（需要鼠标按下+移动+释放）
        private bool hasRedrawn = false;
        private bool hasMouseMoved = false;

        public DrawingBoard()
        {
            InitializeComponent();
            _canvas.Children.Add(_rec);
            //BingdingStroke();
            _rec.StrokeThickness = 2;
            this.Loaded += DrawingBoard_Loaded;
            this.SizeChanged += DrawingBoard_SizeChanged;
        }
        public void ReDraw()
        {
            if (_rec != null && Rectangle != null && this.ActualWidth > 0)
            {
                AddRectangle(Rectangle, X, Y);
            }
        }
        private void DrawingBoard_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ReDraw();
        }
        private void DrawingBoard_Loaded(object sender, RoutedEventArgs e)
        {
            if (_rec != null && !_isFinish && Rectangle != null)
            {
                AddRectangle(Rectangle, X, Y);
            }
        }

        private void BindingStroke()
        {
            var strokeBinding = new Binding
            {
                Source = _rec,
                Path = new PropertyPath("Stroke")
            };
            this.line1.SetBinding(Line.StrokeProperty, strokeBinding);
            this.line2.SetBinding(Line.StrokeProperty, strokeBinding);
        }

        private void AddRectangle(Rectangle rectangle, double left, double top)
        {
            if (_rec != null && ImageHeight != 0 && ImageWidth != 0)
            {
                _rec.Stroke = Brushes.White;
                _left = left / ImageWidth * this.ActualWidth;
                _top = top / ImageHeight * this.ActualHeight;
                _rec.Width = rectangle.Width / ImageWidth * this.ActualWidth;
                _rec.Height = rectangle.Height / ImageHeight * this.ActualHeight;
                _rec.Margin = new Thickness(_left, _top, 0, 0);
                _cross.Margin = new Thickness(_left + _rec.Width / 2 - 5, _top + _rec.Height / 2, 0, 0);
                _cross.Visibility = Visibility.Visible;
                _isFinish = true;
                if (_canvas.Children.Count == 0)
                    _canvas.Children.Add(_rec);
            }

        }
        private void FinishDraw()
        {
            Rectangle ??= new();

            if (_rec != null)
            {
                Rectangle.Width = Math.Round(_rec.Width / this.ActualWidth * ImageWidth, 0);
                Rectangle.Height = Math.Round(_rec.Height / this.ActualHeight * ImageHeight, 0);
                X = Math.Round(_left / this.ActualWidth * ImageWidth, 0);
                Y = Math.Round(_top / this.ActualHeight * ImageHeight, 0);

                _isFinish = true;
            }
        }

        public void ClearDraw()
        {
            //_isFinish = false;
            _canvas.Children.Clear();
            //_rec = null;
            Rectangle = null;

        }
        public event Action<int, int> CalcuateRGB;

        #region canvas Event
        private void Canvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!IsAbleToDraw)
                return;
            _startPoint = e.GetPosition(_canvas);
            _isMouseDown = true;
            e.Handled = true;
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {

            if (_isMouseDown)
            {
                var rect = new Rect(_startPoint, e.GetPosition(_canvas));
                if (_rec != null)
                {
                    if (_canvas.Children.Count == 0)
                        _canvas.Children.Add(_rec);
                    _rec.Width = rect.Width;
                    _rec.Height = rect.Height;
                    _rec.Margin = new Thickness(rect.Left, rect.Top, 0, 0);
                    _rec.Stroke = Brushes.Yellow;
                    _top = rect.Top;
                    _left = rect.Left;
                    _cross.Margin = new Thickness(rect.Left + _rec.ActualWidth / 2 - 5, rect.Top + _rec.ActualHeight / 2, 0, 0);
                    _cross.Visibility = Visibility.Visible;
                    if (!_isFinish)
                        _isFinish = true;
                    e.Handled = true;

                    hasRedrawn = true;
                }
            }
            double x1 = (e.GetPosition(_canvas).X) / this.ActualWidth * ImageWidth;
            double y1 = (e.GetPosition(_canvas).Y) / this.ActualHeight * ImageHeight;
            CalcuateRGB((int)Math.Round(x1), (int)Math.Round(y1));
        }

        private void Canvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!IsAbleToDraw)
                return;
            _isMouseDown = false;
            if (_rec != null)
                _rec.Stroke = Brushes.Yellow;
            FinishDraw();
            e.Handled = true;

            if (hasRedrawn)
            {
                // 绘制完毕，示教界面将会弹出设置高度的窗口
                WeakReferenceMessenger.Default.Send(new ValueChangedMessage<Rectangle?>(_rec), "roi");
                hasRedrawn = false;
            }
        }

        private void Canvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!IsAbleToDraw)
                return;
            if (_rec != null)
            {
                //_rec.Stroke = Brushes.Red;
                _cross.Visibility = Visibility.Hidden;
                FinishDraw();
            }

        }
        public void doubleclickMouseUp()
        {
            if (!IsAbleToDraw)
                return;
            _isMouseDown = false;
            if (_rec != null)
                _rec.Stroke = Brushes.Yellow;
            FinishDraw();
        }

        #endregion
    }
}
