using System;
using System.Drawing;
using System.Reflection;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;

namespace IndustrialLocationSystem.UI
{
    public class FloatRect
    {
        public FloatRect(double left, double top, double right, double bottom)
        {
            this.Left = left;
            this.Top = top;
            this.Right = right;
            this.Bottom = bottom;
        }
        public FloatRect()
        {
            Left = 0;
            Top = 0;
            Right = 0;
            Bottom = 0;
        }
        public double Width
        {
            get
            {
                return Right - Left;
            }
        }

        public double Height
        {
            get
            {
                return Bottom - Top;
            }
        }
        public double Left;
        public double Top;
        public double Right;
        public double Bottom;
    }

    internal static class DpiHelper
    {
        private static readonly int DpiX;
        private static readonly int DpiY;

        private const double StandardDpiX = 96.0;
        private const double StandardDpiY = 96.0;

        private const int DpiPercent = 96;

        static DpiHelper()
        {
            var dpiXProperty = typeof(SystemParameters).GetProperty("DpiX", BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException($"Could not find DpiX property on {nameof(SystemParameters)}");
            var dpiYProperty = typeof(SystemParameters).GetProperty("Dpi", BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException($"Could not find Dpi property on {nameof(SystemParameters)}");


            DpiX = (int)dpiXProperty.GetValue(null, null)!;
            DpiY = (int)dpiYProperty.GetValue(null, null)!;
        }

        public static double TransformToDeviceY(Visual visual, double y)
        {
            var source = PresentationSource.FromVisual(visual);
            if (source?.CompositionTarget != null) return y * source.CompositionTarget.TransformToDevice.M22;

            return TransformToDeviceY(y);
        }

        public static double TransformToDeviceX(Visual visual, double x)
        {
            var source = PresentationSource.FromVisual(visual);
            if (source?.CompositionTarget != null) return x * source.CompositionTarget.TransformToDevice.M11;

            return TransformToDeviceX(x);
        }
        public static FloatRect GetScreenSize(Window window, bool isWorkingArea)
        {
            var intPtr = new WindowInteropHelper(window).Handle;
            var screen = Screen.FromHandle(intPtr);

            //var screen = Screen.FromPoint(new System.Drawing.Point((int)window.Left, (int)window.Top));
            using (Graphics currentGraphics = Graphics.FromHwnd(intPtr))
            {
                double dpiXRatio = currentGraphics.DpiX / DpiPercent;
                double dpiYRatio = currentGraphics.DpiY / DpiPercent;
                var screenWidth = isWorkingArea ? screen.WorkingArea.Width : screen.Bounds.Width;
                var screenHeigh = isWorkingArea ? screen.WorkingArea.Height : screen.Bounds.Height;
                //获取 dpi 单位的width heigh
                var width = screenWidth / dpiXRatio;
                var height = screenHeigh / dpiYRatio;
                double left = screen.Bounds.X / dpiXRatio;
                double top = screen.Bounds.Y / dpiXRatio;
                return new FloatRect(left, top, width + left, height + top);
            }
        }
            public static double TransformFromWidth(double width)
            {
                if (!double.IsNaN(width))
                {
                    //var screenDisplayArea = LSGlobal.var.ScreenArea;
                    //if (screenDisplayArea != null)
                    //{
                    //    var realWidth = screenDisplayArea.ScaleX * width;
                    //    return realWidth;
                    //}

                    //return width;
                }

                return 0;
            }

            public static double TransformFromHeight(double height)
            {
                if (!double.IsNaN(height))
                {
                    //var screenDisplayArea = LSGlobal.var.ScreenArea;
                    //if (screenDisplayArea != null)
                    //{
                    //    var realHeight = screenDisplayArea.ScaleY * height;
                    //    return realHeight;
                    //}

                    return height;
                }

                return 0;
            }

         public static double TransformToDeviceY(double y) => y * DpiY / StandardDpiY;

        public static double TransformToDeviceX(double x) => x * DpiX / StandardDpiX;
    }
}
