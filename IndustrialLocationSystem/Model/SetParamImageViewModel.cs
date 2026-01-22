using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PixelFormat = System.Windows.Media.PixelFormat;

namespace IndustrialLocationSystem.Model
{
    public partial class SetParamImageViewModel : ObservableObject
    {
        private Popup popup;
        private TextBlock popupText;
        private Point origin;
        private Point start;
        private bool isMouseCaptured;
        public Image image { get; set; }

        public SetParamImageViewModel()
        {
            image = new Image();
            popup = new Popup
            {
                Placement = PlacementMode.Mouse,
                StaysOpen = false
            };

            // 创建Popup内容
            var border = new Border
            {
                Background = Brushes.White,
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(5)
            };

            popupText = new TextBlock();
            border.Child = popupText;
            popup.Child = border;
            popup.StaysOpen = true;
        }

        [RelayCommand]
        private void MouseDoubleClick(object obj)
        {
            isMouseCaptured = false;
            image = obj as Image;
            if (image == null) return;

            // Reset the transformation
            image.RenderTransform = new MatrixTransform(new Matrix(1, 0, 0, 1, 0, 0));
        }

        [RelayCommand]
        private void MouseLeftButtonDown(object im)
        {
            image = im as Image;
            if (isMouseCaptured) return;

            var e = Mouse.PrimaryDevice.ActiveSource;

            start = Mouse.GetPosition(Application.Current.MainWindow);
            origin.X = ((MatrixTransform)image.RenderTransform).Matrix.OffsetX;
            origin.Y = ((MatrixTransform)image.RenderTransform).Matrix.OffsetY;

            isMouseCaptured = true;
            Mouse.Capture(image);
        }

        [RelayCommand]
        private void MouseLeftButtonUp(object im)
        {
            Image image = im as Image;
            isMouseCaptured = false;
            Mouse.Capture(null);
        }

        [RelayCommand]
        private void MouseMove(object im)
        {
            image = im as Image;
            if (image == null) return;

            Point position = Mouse.GetPosition(image);
            if (image.Source is BitmapSource bitmapSource)
            {
                int x = (int)(position.X * bitmapSource.PixelWidth / image.ActualWidth);
                int y = (int)(position.Y * bitmapSource.PixelHeight / image.ActualHeight);

                if (x >= 0 && y >= 0 && x < bitmapSource.PixelWidth && y < bitmapSource.PixelHeight)
                {
                    MousePoint.X = x; MousePoint.Y = y;
                    byte gray = 0;
                    PixelFormat pixelFormat = bitmapSource.Format;
                    int width = bitmapSource.PixelWidth;
                    int height = bitmapSource.PixelHeight;
                    if (pixelFormat == PixelFormats.Gray8)
                    {
                        // 处理灰度图像
                        byte[] pixelData = new byte[width * height];
                        bitmapSource.CopyPixels(pixelData, width, 0);
                        int index = y * width + x;
                        gray = pixelData[index];
                    }
                    else if (pixelFormat == PixelFormats.Bgr24)
                    {
                        // 处理彩色图像
                        int stride = width * 3; // 每行的字节数
                        byte[] pixelData = new byte[stride * height];
                        bitmapSource.CopyPixels(pixelData, stride, 0);
                        int index = (y * stride) + (x * 3);
                        byte blue = pixelData[index];
                        byte green = pixelData[index + 1];
                        byte red = pixelData[index + 2];

                        // 将RGB转换为灰度值
                        byte grayValue = (byte)(0.299 * red + 0.587 * green + 0.114 * blue);
                        gray = grayValue;
                    }

                    // 更新Popup内容
                    popupText.Text = $"X: {x}, Y: {y} - Gray: {gray}";
                    popup.IsOpen = false;
                    popup.IsOpen = true; // 显示Popup
                }
                else
                {
                    MousePoint.X = -1; MousePoint.Y = -1;
                    popup.IsOpen = false; // 如果位置无效，则关闭ContextMenu
                }

            }

            if (!isMouseCaptured) return;

            Point p = Mouse.GetPosition(Application.Current.MainWindow);
            Matrix m = ((MatrixTransform)image.RenderTransform).Matrix;

            m.OffsetX = origin.X + (p.X - start.X);
            m.OffsetY = origin.Y + (p.Y - start.Y);

            image.RenderTransform = new MatrixTransform(m);


        }

        [RelayCommand]
        private void MouseWheel(object im)
        {

            MouseWheelEventArgs im1 = im as MouseWheelEventArgs;


            if (image == null) return;

            Point p = im1.GetPosition(image);

            Matrix m = ((MatrixTransform)image.RenderTransform).Matrix;

            double scale = im1.Delta > 0 ? 1.1 : 1 / 1.1;
            m.ScaleAtPrepend(scale, scale, p.X, p.Y);

            image.RenderTransform = new MatrixTransform(m);
        }

        [RelayCommand]
        private void MouseLeave(object im)
        {
            if (popup != null)
            {
                popup.IsOpen = false;
            }
        }

        [ObservableProperty]
        public ImageSource imageSource;

        public Point MousePoint=new Point(-1,-1);
    }
}
