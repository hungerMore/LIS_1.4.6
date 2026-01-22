using ParamLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using TsLib; //调用TsLib库，其中log功能不是必须的

namespace IndustrialLocationSystem.Utils
{
    public class Common
    {
        /// <summary>
        ///默认1280*960
        /// </summary>
        /// <param name="image"></param>
        /// <returns></returns>
        public static BitmapSource ImageFormat(byte[] image,bool rotate= true)
        {
            return ImageFormat(image, 1280, 960, rotate);
        }

        public static BitmapSource ImageFormat(byte[] image, PixelFormat format)
        {
            return ImageFormat(image, format, 1280, 960);
        }

        public static BitmapSource ImageFormat(byte[] image, int width, int height, bool rotate = true)
        {
            BitmapSource bitmap = null;
            try
            {
                PixelFormat format = PixelFormats.Bgr24; //RGB
                int rawStride = (width * format.BitsPerPixel + 7) / 8;
                bitmap = BitmapSource.Create(width, height, 96, 96, format, null, image, rawStride);

                if(Param.MainPageColorAngle!=0&& rotate)
                {
                    // 使用 TransformedBitmap 对 BitmapSource 进行旋转
                    var transformedBitmap = new TransformedBitmap();
                    transformedBitmap.BeginInit();
                    transformedBitmap.Source = bitmap;
                    transformedBitmap.Transform = new RotateTransform(Param.MainPageColorAngle * 90);  // 设置旋转角度
                    transformedBitmap.EndInit();
                    bitmap = transformedBitmap;  // 返回旋转后的 BitmapSource
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }

            return bitmap;
        }
        public static BitmapSource ImageFormat(byte[] image, PixelFormat format, int width, int height)
        {
            BitmapSource bitmap = null;
            try
            {
                int rawStride = (width * format.BitsPerPixel + 7) / 8;
                bitmap = BitmapSource.Create(width, height, 96, 96, format, null, image, rawStride);

                if (Param.MainPageColorAngle != 0)
                {
                    // 使用 TransformedBitmap 对 BitmapSource 进行旋转
                    var transformedBitmap = new TransformedBitmap();
                    transformedBitmap.BeginInit();
                    transformedBitmap.Source = bitmap;
                    transformedBitmap.Transform = new RotateTransform(Param.MainPageColorAngle * 90);  // 设置旋转角度
                    transformedBitmap.EndInit();
                    bitmap = transformedBitmap;  // 返回旋转后的 BitmapSource
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }

            return bitmap;
        }

        public static BitmapSource AddWatermark(BitmapSource sourceImage, string watermarkText)
        {
            // 创建一个 DrawingVisual 用于绘制图像和水印
            DrawingVisual drawingVisual = new DrawingVisual();
            using (DrawingContext drawingContext = drawingVisual.RenderOpen())
            {
                // 绘制原始图像
                drawingContext.DrawImage(sourceImage, new Rect(0, 0, sourceImage.PixelWidth, sourceImage.PixelHeight));

                // 创建水印文本格式
                FormattedText formattedText = new FormattedText(
                    watermarkText,
                    System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Arial"),
                    32, // 字体大小
                    Brushes.Red, // 字体颜色
                    VisualTreeHelper.GetDpi(drawingVisual).PixelsPerDip);

                // 设置水印的位置 (这里是图像的右下角)
                Point textLocation = new Point(sourceImage.PixelWidth - formattedText.Width - 10, sourceImage.PixelHeight - formattedText.Height - 10);

                // 绘制水印文本
                drawingContext.DrawText(formattedText, textLocation);
            }

            // 使用 RenderTargetBitmap 创建最终的带水印图像
            RenderTargetBitmap renderBitmap = new RenderTargetBitmap(
                sourceImage.PixelWidth, sourceImage.PixelHeight,
                sourceImage.DpiX, sourceImage.DpiY,
                PixelFormats.Pbgra32);

            renderBitmap.Render(drawingVisual);

            return renderBitmap;
        }


        public static double x, y, width, height;
        public static BitmapSource DrawRectangleOnImage(byte[] image)
        {

            BitmapSource bitmapSource = ImageFormat(image);


            DrawingVisual drawingVisual = new DrawingVisual();


            using (DrawingContext drawingContext = drawingVisual.RenderOpen())
            {

                drawingContext.DrawImage(bitmapSource, new Rect(0, 0, bitmapSource.PixelWidth, bitmapSource.PixelHeight));


                Rect rect = new Rect(x, y, width, height);
                SolidColorBrush borderBrush = new SolidColorBrush(Colors.Yellow);
                Pen pen = new Pen(borderBrush, 4);


                drawingContext.DrawRectangle(null, pen, rect);
            }

            // 将绘制的内容转换为新的 BitmapSource
            RenderTargetBitmap renderBitmap = new RenderTargetBitmap(bitmapSource.PixelWidth, bitmapSource.PixelHeight, bitmapSource.DpiX, bitmapSource.DpiY, PixelFormats.Pbgra32);
            renderBitmap.Render(drawingVisual);

            return renderBitmap;
        }

    }

    public static class ToolTipHelper
    {
        /// <summary>
        /// 为控件添加在鼠标位置显示的 ToolTip，且在指定时间后自动隐藏
        /// </summary>
        /// <param name="control">要添加 ToolTip 的控件</param>
        /// <param name="content">ToolTip 的内容</param>
        /// <param name="displayDuration">ToolTip 显示的时间（秒）</param>
        public static void SetMouseToolTip(UIElement control, string content, int displayDuration)
        {
            ToolTip toolTip = new ToolTip
            {
                Content = content,
                Placement = PlacementMode.Mouse 
            };
            control.SetValue(ToolTipService.ToolTipProperty, toolTip);
            //ToolTipService.SetInitialShowDelay(control, 0);
            control.MouseEnter += (s, e) =>
            {
                UIElement contriol= s as UIElement;
                if (ToolTipService.GetIsEnabled(contriol))
                {
                    toolTip.IsOpen = true; 
                }
                else
                {
                    toolTip.IsOpen = false; 
                }

                DispatcherTimer timer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromSeconds(displayDuration)
                };
                timer.Tick += (sender, args) =>
                {
                    toolTip.IsOpen = false;
                    timer.Stop(); 
                };
                timer.Start();
            };
        }
    }
}
