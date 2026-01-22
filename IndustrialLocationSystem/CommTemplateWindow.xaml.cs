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
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// CommTemplateWindow.xaml 的交互逻辑
    /// </summary>
    public partial class CommTemplateWindow : Window
    {
        private const int WM_NCHITTEST = 0x0084;
        private const int HTCLIENT = 0x1;  // 普通客户区
        private const int HTCAPTION = 0x2;  // 标题栏区域
        public CommTemplateWindowViewModel TemplateViewModel { get; set; }
        public CommTemplateWindow()
        {
            InitializeComponent();
            TemplateViewModel = new CommTemplateWindowViewModel();
            this.DataContext = TemplateViewModel;
            this.SourceInitialized += MainWindow_SourceInitialized;
        }
        private void MainWindow_SourceInitialized(object sender, EventArgs e)
        {
            IntPtr handle = (new WindowInteropHelper(this)).Handle;
            HwndSource source = HwndSource.FromHwnd(handle);
            source.AddHook(WndProc);
        }
        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_NCHITTEST)
            {
                handled = true;
                Point mousePoint = new Point((lParam.ToInt32() & 0xFFFF), (lParam.ToInt32() >> 16));
                Point windowPoint = this.PointFromScreen(mousePoint);

                if (windowPoint.Y <= 30)  // 标题栏区域
                {
                    return new IntPtr(HTCAPTION);  // 允许窗口拖动
                }

                // 禁止调整大小
                return new IntPtr(HTCLIENT); 
            }

            return IntPtr.Zero;
        }
    }
}
