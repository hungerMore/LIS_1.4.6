using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Forms.Integration;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Forms.Integration;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// PointCloudControl.xaml 的交互逻辑
    /// </summary>
    public partial class PointCloudControl : UserControl
    {
        System.Windows.Forms.UserControl vtkcontrol = new System.Windows.Forms.UserControl();
        public PointCloudControl()
        {
            InitializeComponent();
            
            host.Child = vtkcontrol;

            // 确保 Windows Forms UserControl 大小与 WindowsFormsHost 一致
           // vtkcontrol.Dock = System.Windows.Forms.DockStyle.Fill;

            vtkcontrol.Layout += WinFormsUserControl_Layout;
        }
        ~PointCloudControl()
        {
            closeWindow(widgetPtr);
        }

        [DllImport(@"QVTKControl.dll", EntryPoint = "Create3DWindow")]
        extern public static IntPtr Create3DWindow(long parentHWND, int width, int height);

        [DllImport(@"QVTKControl.dll", EntryPoint = "SizeChanged3D")]
        extern public static void SizeChanged3D(IntPtr mywidget, long parentHWND, int width, int height);

        [DllImport(@"QVTKControl.dll", EntryPoint = "closeWindow")]
        extern public static void closeWindow(IntPtr mywidget);

        [DllImport(@"QVTKControl.dll", EntryPoint = "showTwoPointCloud", CallingConvention = CallingConvention.Cdecl)]
        extern public static void showTwoPointCloud(IntPtr mywidget, float[] point1, int num1, float[] point2, int num2, float[] objRT);

        [DllImport(@"QVTKControl.dll", EntryPoint = "ClearView")]
        extern public static void ClearView(IntPtr mywidget);

        [DllImport(@"QVTKControl.dll", EntryPoint = "SupportCheck")]
        extern public static int SupportCheck();

        IntPtr widgetPtr = IntPtr.Zero;

        bool init = false;

        public bool stopShow = false;
        public void load(int width,int height)
        {
            vtkcontrol.BackColor= System.Drawing.Color.FromArgb(0xFF, 0x1A, 0x33, 0x4D);
            long parentHWND = (long)(this.vtkcontrol.Handle.ToInt64());
            widgetPtr = Create3DWindow(parentHWND, width,height);
            host.Visibility = Visibility.Hidden;
            init = true;
        }



        public void testshow(float[] points1, float[] points2, float[] o)
        {
            //if (widgetPtr == IntPtr.Zero)
            //    load();
            Random rand = new Random();

            // 生成100个随机点的点云1
            float[] point1 = new float[300]; // 100个点，每个点有3个坐标值
            for (int i = 0; i < 100; ++i)
            {
                point1[i * 3] = (float)rand.NextDouble() * 10;
                point1[i * 3 + 1] = (float)rand.NextDouble() * 10;
                point1[i * 3 + 2] = (float)rand.NextDouble() * 10;
            }

            // 生成100个随机点的点云2
            float[] point2 = new float[300]; // 100个点，每个点有3个坐标值
            for (int i = 0; i < 100; ++i)
            {
                point2[i * 3] = (float)rand.NextDouble() * 10;
                point2[i * 3 + 1] = (float)rand.NextDouble() * 10;
                point2[i * 3 + 2] = (float)rand.NextDouble() * 10;
            }

            // 点云中的点数
            int numPoints1 = point1.Length / 3; // 假设每个点有三个坐标
            int numPoints2 = point2.Length / 3; // 同上

            // 变换参数（这里只是一个示例值）
            float[] objRT = new float[16] {
            // 按行优先顺序填充矩阵元素
            1, 0, 0, 0,
            0, 1, 0, 0,
            0, 0, 1, 0,
            0, 0, 0, 1
        };

            // 调用本地方法显示点云
            showTwoPointCloud(widgetPtr, point1, numPoints1, point2, numPoints2, objRT);
        }
        object lockobject=new object();
        public  void ShowPoint(float[] points1, float[] points2, float[] objRT)
        {
            lock(lockobject)
            {
                int numPoints1 = points1.Length / 3;
                int numPoints2 = points2.Length / 3;
                if (!stopShow&& objRT!=null&& numPoints1>0)
                {
                    //ClearView(widgetPtr);
                    showTwoPointCloud(widgetPtr, points1, numPoints1, points2, numPoints2, objRT);
                }
            }
        }


        private void UserControl_SizeChanged(object sender, SizeChangedEventArgs e)
        {
        }

        private void WinFormsUserControl_Layout(object sender, System.Windows.Forms.LayoutEventArgs e)
        {
            
            if (vtkcontrol != null)
            {
                int winFormsActualWidth = vtkcontrol.Width;
                int winFormsActualHeight = vtkcontrol.Height;
                if (widgetPtr == IntPtr.Zero && winFormsActualWidth != 0 && winFormsActualHeight != 0)
                {
                    load(40, 40);
                    
                }
                    

                if (widgetPtr != IntPtr.Zero && winFormsActualWidth != 0 && winFormsActualHeight != 0)
                    Dispatcher.BeginInvoke(new Action(() =>
                    {

                        SizeChanged3D(widgetPtr, (long)(this.vtkcontrol.Handle.ToInt64()), winFormsActualWidth, winFormsActualHeight);
                        host.Visibility = Visibility.Visible;
                    }));
            }
        }

        private void UserControl_Unloaded(object sender, RoutedEventArgs e)
        {
            stopShow = true;
            if(widgetPtr!= IntPtr.Zero)
            ClearView(widgetPtr);
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            stopShow = false;
        }
    }
}
