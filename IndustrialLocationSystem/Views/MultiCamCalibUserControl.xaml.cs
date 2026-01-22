using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Emgu.CV;
using Emgu.CV.Structure;
using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.UI.Base;
using ParamLib;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TsLib;

namespace IndustrialLocationSystem;

public partial class MultiCamCalibUserControl : BaseSubView
{
    public MultiCamCalibUserControl()
    {
        InitializeComponent();
        this.DataContext = new MultiCamCalibViewModel();
    }

    private void SubView_Loaded(object sender, RoutedEventArgs e)
    {
        MainWindow.Instance.TopMenu.Items.Clear();
        logControl.BindingItemsSource(MainWindowUIViewModel.Instance.LogViewModel);

        try
        {
            ((MultiCamCalibViewModel)DataContext).Init();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "无法进行多相机标定。原因：\n" + ex.Message,
                "错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
            LogHelper.Event_LogShow("无法进行多相机标定。原因：" + ex.ToString(), LogLevel.Error);
        }
    }

    private void SubView_Unloaded(object sender, RoutedEventArgs e)
    {
        var vm = (MultiCamCalibViewModel)DataContext;
        logControl.BindingItemsSource(null);
        if (vm.IsFetchCamRunning)
            vm.StopCameraCommand.Execute(null);
    }
}

partial class MultiCamCalibViewModel : ObservableObject
{
    // 1028 1562
    public string[] CameraMode { get; } = new string[] { "Color", "IR" };

    private const int Resolution = 1280 * 960;

    private const string ImageSavePath = @"D:\Log_File\MultiCamCalib\";

    private double[]? calibResult;

    [ObservableProperty]
    private bool isLogPanelVisible = true;

    [RelayCommand]
    private void ToggleLogPanelVisibility() => IsLogPanelVisible = !IsLogPanelVisible;

    [ObservableProperty]
    private int cameraCount;

    [ObservableProperty]
    private CameraImage[] cameraImages;

    [ObservableProperty]
    private string selectCameraMode;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CaptureImageCommand), nameof(CalibrateCommand), nameof(ClearResultsCommand))]
    private bool isFetchCamRunning;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ClearResultsCommand), nameof(CalibrateCommand))]
    private int currentIndex = 0;

    public MultiCamCalibViewModel()
    {
        SelectCameraMode = CameraMode[0];
        //Init();
    }

    private Thread? fetchCamThread;

    public void Init()
    {
        CurrentIndex = 0;
        CameraCount = Param.CamNum;
        CameraImages = Param.CamList.Select(c => new CameraImage(c.CamSn)).ToArray();

        EnsureEmptyImageSaveFolder();
    }

    private void EnsureEmptyImageSaveFolder()
    {
        // 确定保存图片的路径文件夹存在，且为空
        if (!Directory.Exists(ImageSavePath))
        {
            Directory.CreateDirectory(ImageSavePath);
        }
        // 如果文件夹存在且不为空，删除文件夹下所有文件
        else
        {
            var files = Directory.GetFiles(ImageSavePath);
            foreach (var file in files)
            {
                File.Delete(file);
            }
        }
    }

    [RelayCommand]
    private void StartCamera()
    {
        // 判断相机SN是否存在重复的情况
        if (Param.CamList.GroupBy(c => c.CamSn).Any(g => g.Count() > 1))
        {
            MessageBox.Show("相机SN存在重复，请重新配置。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        fetchCamThread = new Thread(FetchCameraImages);
        fetchCamThread.Start();
        IsFetchCamRunning = true;
        LogHelper.Event_LogShow("开始采集多相机图像", true);
    }

    [RelayCommand]
    private void StopCamera()
    {
        fetchCamThread.Interrupt();
        fetchCamThread.Join();
        fetchCamThread = null;
        IsFetchCamRunning = false;

        foreach (var image in CameraImages)
        {
            image.Image = null;
        }

        LogHelper.Event_LogShow("停止采集多相机图像", true);
    }

    [RelayCommand(CanExecute = nameof(IsFetchCamRunning))]
    private void CaptureImage()
    {
        if (CurrentIndex >= 99)
        {
            MessageBox.Show("采集图片数量已达到上限。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        try
        {
            foreach (var cam in CameraImages)
            {
                //var mode = Array.IndexOf(CameraMode, SelectCameraMode); // Color: 0, IR: 1
                var filename = $"{cam.SN}_{SelectCameraMode.ToLower()}_{currentIndex}.png";
                SaveImageSourceAsPng(cam.Image!, Path.Combine(ImageSavePath, filename));
            }
            LogHelper.Event_LogShow($"保存第{CurrentIndex + 1}组图片至{ImageSavePath.TrimEnd('\\')}", true);
            CurrentIndex++;
        }
        catch (Exception e)
        {
            MessageBox.Show("保存图片失败。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            LogHelper.Event_LogShow("保存图片失败，原因：" + e.Message, LogLevel.Error);
        }
    }

    bool CanCalibrate() => CurrentIndex > 1 && !IsFetchCamRunning;

    [RelayCommand(CanExecute = nameof(CanCalibrate))]
    private void Calibrate()
    {
        if (CurrentIndex < 10)
        {
            var result = MessageBox.Show(
                "当前采集的相机图像较少，建议采集10张以上。是否继续？",
                "提示",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning
            );

            if (result == MessageBoxResult.No)
                return;
        }

        try
        {
            int mode = Array.IndexOf(CameraMode, SelectCameraMode);
            calibResult = new double[16];
            var coeff = new double[1];
            var res = MainControl.multiCamCalib(new string(ImageSavePath), mode, calibResult, coeff);
            if (res != 0)
            {
                MessageBox.Show("多相机标定失败。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            MessageBox.Show(
                $"多相机标定成功。标定误差系数：{coeff[0]}",
                "提示",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );
            LogHelper.Event_LogShow("多相机标定成功，标定误差系数：" + coeff[0], true);
            SaveResultsCommand.NotifyCanExecuteChanged();
        }
        catch (AccessViolationException)
        {
            MessageBox.Show("多相机标定失败。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            LogHelper.Event_LogShow("多相机标定失败，原因：AccessViolationException", LogLevel.Error);
        }
        catch (Exception e)
        {
            MessageBox.Show("多相机标定失败。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            LogHelper.Event_LogShow("多相机标定失败，原因：" + e.Message, LogLevel.Error);
        }
    }

    bool CanSaveResults() => calibResult != null;

    [RelayCommand(CanExecute = nameof(CanSaveResults))]
    private void SaveResults()
    {
        if (calibResult is null)
            return;
        var outputFilePath = Path.Combine(Param.configPath, "extrinsic_ils.txt");
        if (File.Exists(outputFilePath))
        {
            var dr = MessageBox.Show(
                "多相机标定的结果文件已存在，是否覆盖？",
                "提示",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning
            );
            if (dr == MessageBoxResult.No)
                return;
        }
        File.WriteAllText(outputFilePath, string.Join(' ', calibResult));
        MessageBox.Show("多相机标定结果已保存。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    bool CanClearResults() => CurrentIndex > 0 && !IsFetchCamRunning;

    [RelayCommand(CanExecute = nameof(CanClearResults))]
    private void ClearResults()
    {
        CurrentIndex = 0;
        EnsureEmptyImageSaveFolder();
    }

    private void FetchCameraImages()
    {
        while (true)
        {
            try
            {
                Thread.Sleep(1);

                var data_rgb = new byte[Resolution * 3 * CameraCount];
                var data_IR_L = new byte[Resolution * CameraCount];
                var data_IR_R = new byte[Resolution * CameraCount];
                var data_Depth = new byte[Resolution * 3 * CameraCount];
                var data_Depth16 = new byte[Resolution * 2 * CameraCount];
                var pointJXB = new float[7];
                var iout = new int[CameraCount];

                var i = MainControl.fetch_all(data_IR_L, data_IR_R, data_rgb, data_Depth, pointJXB, iout, data_Depth16);

                if (SelectCameraMode == CameraMode[0])
                {
                    var bytes = MainControl.SplitList(data_rgb, Resolution * 3);
                    Debug.Assert(bytes.Count == CameraImages.Length);
                    for (int j = 0; j < bytes.Count; j++)
                    {
                        var image = new Image<Bgr, byte>(1280, 960);
                        image.Bytes = bytes[j];
                        CameraImages[j].SetImage(image.ToBitmap(1280, 960));
                    }
                }
                else
                {
                    var bytes = MainControl.SplitList(data_IR_L, Resolution);
                    Debug.Assert(bytes.Count == CameraImages.Length);
                    for (int j = 0; j < bytes.Count; j++)
                    {
                        var image = new Image<Gray, byte>(1280, 960);
                        image.Bytes = bytes[j];
                        CameraImages[j].SetImage(image.ToBitmap(1280, 960));
                    }
                }
            }
            catch (ThreadInterruptedException)
            {
                break;
            }
            catch (Exception e)
            {
                LogHelper.Event_LogShow("采集多相机图像失败，原因：" + e.Message, LogLevel.Error);
                break;
            }
        }
    }

    static void SaveImageSourceAsPng(ImageSource source, string filename)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create((BitmapSource)source));
        using var stream = new FileStream(filename, FileMode.Create);
        encoder.Save(stream);
    }
}

partial class CameraImage : ObservableObject
{
    public string? SN { get; }

    [ObservableProperty]
    private ImageSource? image;

    public CameraImage(string sn)
    {
        if (!string.IsNullOrWhiteSpace(sn))
            SN = sn;
        else
            SN = null;
    }

    public void SetImage(Bitmap bitmap)
    {
        Image = BitmapToBitmapImage(bitmap);
    }

    /// <summary>
    /// 将字节数组转换为位图图像
    /// </summary>
    private static ImageSource BytesToBitmapImage(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>
    /// 将System.Drawing.Bitmap转换为BitmapImage
    /// </summary>
    private static ImageSource BitmapToBitmapImage(Bitmap bitmap)
    {
        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Bmp);
        stream.Position = 0;
        var bitmapImage = new BitmapImage();
        bitmapImage.BeginInit();
        bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
        bitmapImage.StreamSource = stream;
        bitmapImage.EndInit();
        bitmapImage.Freeze();
        return bitmapImage;
    }
}
