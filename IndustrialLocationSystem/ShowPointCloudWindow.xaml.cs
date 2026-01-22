using IndustrialLocationSystem.Utils;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using TsLib;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// ShowPointCloudWindow.xaml 的交互逻辑
    /// </summary>
    public partial class ShowPointCloudWindow : Window
    {
        PointCloudControl pointCloudControl;
        SetParamImageControl imageControl;
        public ShowPointCloudWindow()
        {
            InitializeComponent();
            if(Param.deviation.DeviationMode==(int)DeviationMode.静态_点云)
            {
                pointCloudControl = new PointCloudControl();
                pointCloudControl.HorizontalAlignment = HorizontalAlignment.Stretch;
                pointCloudControl.VerticalAlignment = VerticalAlignment.Stretch;
                g.Children.Add(pointCloudControl);
            }
            else if (Param.deviation.DeviationMode == (int)DeviationMode.静态_彩色图)
            {
                imageControl = new SetParamImageControl();
                imageControl.HorizontalAlignment =HorizontalAlignment.Stretch;
                imageControl.VerticalAlignment=VerticalAlignment.Stretch;
                byte[] bytes= SetParamWorkThread.LoadImageToByteArray(Param.Str_Path + "result.png",System.Drawing.Imaging.PixelFormat.Format24bppRgb);
                imageControl.ImageViewModel.ImageSource = Common.ImageFormat(bytes);
                g.Children.Add(imageControl);
            }
        }
      //  void reset()
      //  {
      //      Window3DShow = new RenderWindowControl();
      //      Window3DShow.AddTestActors = false;
      //      Window3DShow.Dock = System.Windows.Forms.DockStyle.Fill;
      //      // Window3DShow.Location = new System.Drawing.Point(0, 0);
      //      Window3DShow.Name = "renderWindowControl1";
      //      Window3DShow.TabIndex = 0;
      //      Window3DShow.TestText = null;

      //      host.Child = Window3DShow;
      //      renWin = Window3DShow.RenderWindow; ;
      //      ren1 = renWin.GetRenderers().GetFirstRenderer(); //获取渲染器

      //      ren1.SetBackground(.1, .2, .3);
          
      //  }
      //static RenderWindowControl Window3DShow; 
      //static vtkPoints points1;
      //static vtkPoints points2;
      //static vtkMatrix4x4 matrix;
      //static vtkPolyDataMapper maceMapper;
      //static vtkPolyDataMapper maceMapper2;
      //static vtkActor srcActor;
      //static vtkActor p3DActor;
      //static vtkRenderer ren1;
      //static vtkRenderWindow renWin;
      //static vtkRenderWindowInteractor iren;
      //static vtkInteractorStyleTrackballCamera interactorStyle; 
      //static vtkCamera camera;
      
      //  public static  void ShowPoint(float[] src, float[] p3D, float[] objRT)
      //  {
      //      try {
      //          // Create the RenderWindow, Renderer and both Actors
      //          //ren1 = vtkRenderer.New();
      //          //renWin = vtkRenderWindow.New();
      //          //renWin.SetWindowName("ils-llpcjg");
      //          //renWin.AddRenderer(ren1);
      //          //iren = vtkRenderWindowInteractor.New();
      //          //iren.SetRenderWindow(renWin);
      //           points1 = new vtkPoints();
      //           points2 = new vtkPoints();
      //           matrix = vtkMatrix4x4.New();



      //          //创建polydata
      //          ren1.RemoveAllViewProps();
      //          ReadPointCloudFromArray(points1, points2, src, p3D);
      //          vtkPolyData polydata1 = vtkPolyData.New();
      //          polydata1.SetPoints(points1);
      //          vtkPolyData polydata2 = vtkPolyData.New();
      //          polydata2.SetPoints(points2);
            


      //          //模板点云
      //          vtkVertexGlyphFilter glyphFilter = vtkVertexGlyphFilter.New();
      //          glyphFilter.SetInputData(polydata1);
      //          glyphFilter.Update();

      //          //interactorStyle = vtkInteractorStyleTrackballCamera.New();
      //          //iren.SetInteractorStyle(interactorStyle);

      //          vtkPolyDataMapper mapper = vtkPolyDataMapper.New();
      //          mapper.SetColorModeToDefault();

      //          mapper.SetScalarVisibility(1);
      //          mapper.SetInputConnection(glyphFilter.GetOutputPort());

      //          srcActor = vtkActor.New();
      //          srcActor.GetProperty().SetPointSize(5);
      //          srcActor.SetMapper(mapper);
      //          srcActor.GetProperty().SetColor(255, 0, 0);
      //          GetMatrixFromobjRT(objRT, matrix);
      //          srcActor.SetUserMatrix(matrix);
      //          ren1.AddActor(srcActor);


      //          //新采集点云
      //          vtkVertexGlyphFilter glyphFilter2 = vtkVertexGlyphFilter.New();
      //          glyphFilter2.SetInputData(polydata2);
      //          glyphFilter2.Update();

      //          //interactorStyle = vtkInteractorStyleTrackballCamera.New();
      //          //iren.SetInteractorStyle(interactorStyle);

      //          vtkPolyDataMapper mapper2 = vtkPolyDataMapper.New();
      //          mapper2.SetColorModeToDefault();

      //          mapper2.SetScalarVisibility(1);
      //          mapper2.SetInputConnection(glyphFilter2.GetOutputPort());

      //          p3DActor = vtkActor.New();
      //          p3DActor.SetMapper(mapper2);
      //          p3DActor.GetProperty().SetColor(0, 0, 255);
      //          p3DActor.GetProperty().SetPointSize(5);
      //          ren1.AddActor(p3DActor);


      //          //坐标轴
      //          vtkAxesActor axes = vtkAxesActor.New();

      //          //axes.SetTotalLength((MaxZ - MinZ) / 10, (MaxZ - MinZ) / 10, (MaxZ - MinZ) / 10);
      //          axes.AxisLabelsOff();
      //          ren1.AddActor(axes);

      //          iren = Window3DShow.RenderWindow.GetInteractor();
      //          iren.SetRenderWindow(renWin);

      //          // 最后调整
      //          ren1.SetBackground(.1, .2, .3);
      //          //renWin.SetSize(800, 800);

      //          SetCamera();
      //          interactorStyle = vtkInteractorStyleTrackballCamera.New();
      //          iren.SetInteractorStyle(interactorStyle);


      //          renWin.Render();
      //          //iren.Start();


      //          iren.Initialize();
      //          iren.Start();

      //          //Clean up
      //         // deleteAllVTKObjects();

      //      }
      //      catch(Exception ex)
      //      {
      //          LogHelper.Event_LogShow("点云显示报错"+ex.Message.ToString(),LogLevel.Error);
      //      }
      //  }

      //  static void SetCamera()
      //  {

      //      camera = vtkCamera.New();
      //      ren1.SetActiveCamera(camera);
      //      //  renderer.GetActiveCamera();

      //      //z轴
      //      camera.SetPosition(0, 0, -1);
      //      camera.SetFocalPoint(0, 0, 0);
      //      camera.SetViewUp(0, -1, 0);
      //      camera.SetParallelProjection(1);
      //      try
      //      {

      //          ren1.ResetCamera();
      //      }
      //      catch { }
      //  }

      //  static void ReadPointCloudFromArray(vtkPoints points1, vtkPoints points2, float[] src, float[] p3D)
      //  {
      //      for (int i = 0; i < src.Length / 3; i++)
      //      {
      //          double x = src[i * 3];
      //          double y = src[i * 3 + 1];
      //          double z = src[i * 3 + 2];
      //          points1.InsertNextPoint(x, y, z);
      //      }
      //      for (int i = 0; i < p3D.Length / 3; i++)
      //      {
      //          double x = p3D[i * 3];
      //          double y = p3D[i * 3 + 1];
      //          double z = p3D[i * 3 + 2];
      //          points2.InsertNextPoint(x, y, z);
      //      }
      //  }
      //  static void ReadMatrixFromFile(string filename, vtkMatrix4x4 matrix)
      //  {
      //      if (!File.Exists(filename))
      //      {
      //          Console.WriteLine("文件不存在：" + filename);
      //          return;
      //      }

      //      using (StreamReader reader = new StreamReader(filename))
      //      {
      //          while (!reader.EndOfStream)
      //          {
      //              string line = reader.ReadLine();
      //              string[] matrixData = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
      //              if (matrixData.Length == 16)
      //              {

      //                  for (int row = 0; row < 4; row++)
      //                  {
      //                      for (int col = 0; col < 4; col++)
      //                      {
      //                          int index = row * 4 + col;
      //                          matrix.SetElement(row, col, Convert.ToDouble(matrixData[index]));
      //                      }
      //                  }
      //              }
      //          }
      //      }
      //  }
      //  private static void GetMatrixFromobjRT(float[] objRT, vtkMatrix4x4 matrix)
      //  {
      //      for (int row = 0; row < 4; row++)
      //      {
      //          for (int col = 0; col < 4; col++)
      //          {
      //              int index = row * 4 + col;
      //              matrix.SetElement(row, col, Convert.ToDouble(objRT[index]));
      //          }
      //      }
      //  }
      //  static void ReadPointCloudFromFile(string filename, vtkPoints points)
      //  {
      //      if (!File.Exists(filename))
      //      {
      //          Console.WriteLine("文件不存在：" + filename);
      //          return;
      //      }

      //      using (StreamReader reader = new StreamReader(filename))
      //      {
      //          while (!reader.EndOfStream)
      //          {
      //              string line = reader.ReadLine();
      //              string[] parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
      //              if (parts.Length >= 3)
      //              {
      //                  double x = double.Parse(parts[0], CultureInfo.InvariantCulture);
      //                  double y = double.Parse(parts[1], CultureInfo.InvariantCulture);
      //                  double z = double.Parse(parts[2], CultureInfo.InvariantCulture);
      //                  points.InsertNextPoint(x, y, z);
      //              }
      //          }
      //      }
      //  }

      //  public void deleteAllVTKObjects()
      //  {
      //      //clean up vtk objects
      //      if (Window3DShow != null) { Window3DShow.Dispose(); }
      //      if (interactorStyle != null) { interactorStyle.Dispose(); }
      //      if (camera != null) { camera.Dispose(); }
      //      if (maceMapper != null) { maceMapper.Dispose(); }
      //      if (maceMapper2 != null) { maceMapper2.Dispose(); }
      //      if (srcActor != null) { srcActor.Dispose(); }
      //      if (p3DActor != null) { p3DActor.Dispose(); }
      //      if (ren1 != null) { ren1.Dispose(); }
      //      if (renWin != null) { renWin.Dispose(); }
      //      if (iren != null) { iren.Dispose(); }

      //  }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            //reset();
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            //deleteAllVTKObjects();
        }
        public bool isActiviated = true;
        private void Window_Deactivated(object sender, EventArgs e)
        {
            isActiviated = false;
        }
        public  void ShowPoint(float[] src, float[] p3D, float[] objRT)
        {
            pointCloudControl.ShowPoint(src, p3D, objRT);
        }
    }
}
