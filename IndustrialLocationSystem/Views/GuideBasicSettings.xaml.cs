using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;
using IndustrialLocationSystem.Model;
using IndustrialLocationSystem.UI.Base;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using TsLib;

namespace IndustrialLocationSystem;

public partial class GuideBasicSettings : BaseSubView
{
    public GuideBasicSettings()
    {
        InitializeComponent();
    }

    private void SubView_Loaded(object sender, RoutedEventArgs e)
    {
        MainWindow.Instance.TopMenu.Items.Clear();
        if (!MainWindowUIViewModel.Instance.IsGuideModeOn)
        {
            MainWindowUIViewModel.Instance.IsGuideModeOn = true;
            var viewModel = new GuideBasicSettingsViewModel();
            this.DataContext = viewModel;
            viewModel.RenewCameraListCommand.Execute(null);
        }
    }
}

partial class GuideBasicSettingsViewModel : ObservableObject
{
    public GuideBasicSettingsViewModel()
    {
        SelectedCameraModel = CameraModels[0];
        MarkBoardCount = 1;
        GunCount = 1;

        WeakReferenceMessenger.Default.Register<ValueChangedMessage<bool>, string>(this, "camera-status", (_, m) =>
        {
            IsCameraValid = m.Value;
        });
    }

    #region 相机

    [ObservableProperty]
    private int cameraCount = 1;

    partial void OnCameraCountChanged(int value)
    {
        CameraModels = new(Enumerable.Range(1, value).Select(i => new CameraModel { Index = i }));
        SelectedCameraModel = CameraModels[0];
    }

    [ObservableProperty]
    private ObservableCollection<CameraModel> cameraModels = new() { new() { Index = 1 } };

    [ObservableProperty]
    private CameraModel selectedCameraModel;

    [ObservableProperty]
    private ObservableCollection<string> cameraList = new();

    [RelayCommand]
    void ValidateCameraList()
    {
        IsCommMethodVisible =
            CameraModels.All(x => !string.IsNullOrEmpty(x.SN))
            && CameraModels.Select(x => x.SN).Distinct().Count() == CameraCount;
    }

    [RelayCommand]
    private async Task RenewCameraListAsync()
    {
        try
        {
            byte[] SNs = new byte[1200];
            int[] count = new int[1];
            int[] camStatus = new int[100];
            //string? selectedSN = SelectedCameraModel?.SN;
            if (await Task.Run(() => {
                lock (MainWindowUIViewModel.Instance.MainControl.searchCameraLock)
                {
                    return Param.searchDeviceList(SNs, count, Param.IsShowCameraStatus, camStatus) == 0;
                }
            }))
            {
                CameraList.Clear();
                var tmpList = new List<string>();
                for (int i = 0; i < count[0]; i++)
                {
                    byte[] sn = new byte[12];
                    for (int n = 0; n < 12; n++)
                    {
                        sn[n] = SNs[i * 12 + n];
                    }

                    string str = Encoding.ASCII.GetString(sn);

                    if (camStatus[i] != 0)
                    {
                        for (int j = 0; j < Param.CamNum; j++)
                        {
                            if (Param.CamList[j].CamSn != Encoding.ASCII.GetString(sn))
                            {
                                str = Encoding.ASCII.GetString(sn) + "(" + camStatus[i].ToString() + ")";
                            }
                        }
                    }

                    tmpList.Add(str);
                }
                tmpList.Sort();
                CameraList = new(tmpList);
                //if (SelectedCameraModel != null)
                //    SelectedCameraModel.SN = selectedSN;
                SelectedCommMethod = null;
            }
        }
        catch (Exception ex)
        {
            LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
        }
    }

    #endregion

    #region 通讯方式

    [ObservableProperty]
    private bool isCommMethodVisible = false;

    partial void OnIsCommMethodVisibleChanged(bool value)
    {
        if (!value)
            IsMarkBoardGunVisible = false;
        else
            OnSelectedCommMethodChanged(SelectedCommMethod);
    }

    public bool IsGunSettingsVisible => SelectedCommMethod == "单机"
        || SelectedCommMethod == "联机" && SelectedTriggerMode != null && SelectedTriggerMode.StartsWith("通讯不控枪");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGunSettingsVisible))]
    private string? selectedCommMethod;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGunSettingsVisible))]
    private string? selectedTriggerMode;

    partial void OnSelectedCommMethodChanged(string? value)
    {
        if (value == "单机")
        {
            SelectedTriggerMode = null;
        }

        AutoSetMarkBoardGunVisibility();
    }

    partial void OnSelectedTriggerModeChanged(string? value)
    {
        AutoSetMarkBoardGunVisibility();
    }

    private void AutoSetMarkBoardGunVisibility()
    {
        if (!IsCommMethodVisible)
            IsMarkBoardGunVisible = false;
        else if (SelectedCommMethod == "单机")
            IsMarkBoardGunVisible = true;
        else if (SelectedCommMethod == "联机" && !string.IsNullOrEmpty(SelectedTriggerMode))
            IsMarkBoardGunVisible = true;
        else
            IsMarkBoardGunVisible = false;
    }

    #endregion

    #region 标记板与电枪

    [ObservableProperty]
    private bool isMarkBoardGunVisible = false;

    [ObservableProperty]
    private int markBoardCount;

    partial void OnMarkBoardCountChanged(int value)
    {
        MarkBoards = Enumerable
            .Range(1, value)
            .Select(x => new MarkBoardModel { Index = x })
            .ToList();
        SelectedMarkBoard = MarkBoards[0];
    }

    [ObservableProperty]
    private MarkBoardModel? selectedMarkBoard;

    [ObservableProperty]
    private List<MarkBoardModel> markBoards;

    [ObservableProperty]
    private int gunCount;

    partial void OnGunCountChanged(int value)
    {
        GunModels = Enumerable.Range(1, value).Select(x => new GunModel { Index = x }).ToList();
        SelectedGunModel = GunModels[0];
    }

    [ObservableProperty]
    private List<GunModel> gunModels;

    [ObservableProperty]
    private GunModel? selectedGunModel;

    #endregion

    #region 结果展示（仅调试用）

    [ObservableProperty]
    private string? results;

    [RelayCommand]
    private void RefreshResults()
    {
        var settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
        };
        Results = JsonConvert.SerializeObject(
            new
            {
                Camera = new { CameraCount, CameraModels },
                Comm = new { CommMethod = SelectedCommMethod, TriggerMode = SelectedTriggerMode },
                MarkGun = new
                {
                    MarkBoardCount,
                    MarkBoards,
                    GunCount,
                    Guns = GunModels,
                },
            },
            settings
        );
    }

    #endregion

    #region 参数校验与保存

    [ObservableProperty]
    private bool allParametersValid = false;

    [ObservableProperty]
    private bool isCameraValid = false;

    [RelayCommand]
    private void ValidateAllParameters()
    {
        AllParametersValid = false;

        // 相机
        var emptyCamera = CameraModels.FirstOrDefault(x => string.IsNullOrEmpty(x.SN));
        if (emptyCamera != null)
        {
            MessageBox.Show($"相机{emptyCamera.Index}的SN不能为空。", "错误");
            return;
        }

        if (CameraModels.Select(x => x.SN).Distinct().Count() != CameraCount)
        {
            MessageBox.Show("相机SN重复。", "错误");
            return;
        }

        // 通讯方式
        if (string.IsNullOrEmpty(SelectedCommMethod))
        {
            MessageBox.Show("请选择通讯方式。", "错误");
            return;
        }
        if (SelectedCommMethod == "联机" && string.IsNullOrEmpty(SelectedTriggerMode))
        {
            MessageBox.Show("请选择触发方式。", "错误");
            return;
        }

        // 标记板与电枪
        var invalidMarkBoard = MarkBoards.FirstOrDefault(x => x.GunId == null || x.Pattern == null);
        if (invalidMarkBoard != null)
        {
            MessageBox.Show($"标记板{invalidMarkBoard.Index}的电枪ID或标定板类型未配置。", "错误");
            return;
        }
        if (MarkBoards.GroupBy(x => x.Pattern).Any(g => g.Count() > 1))
        {
            MessageBox.Show("标记板图案重复。", "错误");
            return;
        }

        if (SelectedCommMethod == "单机")
        {
            // 单机模式下，所有电枪都需要进行配置
            var invalidGun = GunModels.FirstOrDefault(x =>
                x.IP == null || x.Port == null || x.Color == null || x.Type == null
            );
            if (invalidGun != null)
            {
                MessageBox.Show($"电枪{invalidGun.Index}存在未配置的参数。", "错误");
                return;
            }

            if (GunModels.GroupBy(x => $"{x.IP}:{x.Port}").Any(g => g.Count() > 1))
            {
                MessageBox.Show("电枪IP及Port重复。", "错误");
                return;
            }

            foreach (var gun in GunModels)
            {
                if (gun.Port < 0 || gun.Port > 65535)
                {
                    MessageBox.Show($"电枪{gun.Index}的端口号应在 0~65535 范围内。", "错误");
                    return;
                }
                if (!IsValidIP(gun.IP!))
                {
                    MessageBox.Show($"电枪{gun.Index}的IP地址不合法。", "错误");
                    return;
                }
            }

            //if (GunModels.GroupBy(x => x.Color).Any(g => g.Count() > 1))
            //{
            //    MessageBox.Show("电枪颜色重复。", "错误");
            //    return;
            //}
        }

        AllParametersValid = true;

        static bool IsValidIP(string ip)
        {
            var parts = ip.Split('.');
            if (parts.Length != 4)
                return false;
            foreach (var part in parts)
            {
                if (part.StartsWith("0") && part.Length > 1)
                    return false;
                if (!int.TryParse(part, out var num))
                    return false;
                if (num < 0 || num > 255)
                    return false;
            }
            return true;
        }
    }

#pragma warning disable CS8604, CS8629
    [RelayCommand]
    private void SaveAllParameters()
    {
        ValidateAllParameters();
        if (!AllParametersValid)
            return;

        // 相机
        Param.ModifyListAdd("Config", "CamNum", CameraCount.ToString());
        foreach (var cam in CameraModels)
            Param.ModifyListAdd($"Cam{IdSubtract(cam.Index)}", "camera", cam.SN);

        // 运行模式
        Param.GlobalVariableModifyListAdd("Param", "ProcessSwitch", (SelectedCommMethod == "联机").ToString());
        if (!string.IsNullOrEmpty(SelectedTriggerMode))
            Param.GlobalVariableModifyListAdd("Param", "Mode", SelectedTriggerMode);
        else
            Param.GlobalVariableModifyListAdd("Param", "Mode", "手动方式");

        // 标记板
        Param.ModifyListAdd("Config", "CalibNum", MarkBoardCount.ToString());
        Param.ModifyListAdd("Config", "markBoardType", "1"); // 3x4 标记板
        foreach (var board in MarkBoards)
        {
            Param.ModifyListAdd($"Calib{IdSubtract(board.Index)}", "GunID", IdSubtract(board.GunId).ToString());
            Param.ModifyListAdd($"Calib{IdSubtract(board.Index)}", "Color", ((int)board.Pattern).ToString());
        }

        // 电枪
        Param.ModifyListAdd("Config", "GunNum", GunCount.ToString());
        if (IsGunSettingsVisible)
        {
            foreach (var gun in GunModels)
            {
                Param.ModifyListAdd($"Gun{IdSubtract(gun.Index)}", "Gun", gun.Type);
                Param.ModifyListAdd($"Gun{IdSubtract(gun.Index)}", "Mode", "Net-LAN");
                Param.ModifyListAdd($"Gun{IdSubtract(gun.Index)}", "IP", gun.IP);
                Param.ModifyListAdd($"Gun{IdSubtract(gun.Index)}", "Port", gun.Port.ToString());
                Param.ModifyListAdd($"Gun{IdSubtract(gun.Index)}", "GunColorbox", gun.Color);
            }

            // 在单机模式下，保存时关闭全局参数：通讯模板及脚本输入
            Param.GlobalVariableModifyListAdd("Param", "CommTemplateSwitch", "False");
            Param.GlobalVariableModifyListAdd("Param", "ScriptInputSwitch", "False");
        }

        // 在单机模式且通讯不控枪的模式下，添加电枪测试界面
        var isGunSetNeeded = SelectedCommMethod == "单机" || SelectedTriggerMode != null && SelectedTriggerMode.StartsWith("通讯不控枪");
        MainWindowUIViewModel.Instance.IsGunSetButtonVisible = isGunSetNeeded;

        try
        {
            if (Param.Save())
            {
                MessageBox.Show("参数保存成功。", "提示");
                Param.ReNew();
            }
            else
                MessageBox.Show("参数保存失败。", "错误");
        }
        catch (Exception e)
        {
            LogHelper.Event_LogShow(e.ToString(), LogLevel.Error);
        }
        finally
        {
            Param.ModifyList.Clear();
        }
    }

    static int? IdSubtract(int? value)
    {
        if (value == null)
            return null;
        return (int)value - 1;
    }
#pragma warning restore CS8604, CS8629

    #endregion
}

class CameraModel
{
    [JsonProperty("Id")]
    public int Index { get; set; }
    public string? SN { get; set; }
}

class MarkBoardModel
{
    [JsonProperty("Id")]
    public int Index { get; set; }
    public int? GunId { get; set; } = 1;

    [JsonConverter(typeof(StringEnumConverter))]
    public CalibBoardType_3_4? Pattern { get; set; } = CalibBoardType_3_4.AX5023_1111_0111_1011;
}

class GunModel
{
    [JsonProperty("Id")]
    public int Index { get; set; }
    public string? Type { get; set; } = "Desoutter CVI3";
    public string? IP { get; set; } = "192.168.2.212";
    public int? Port { get; set; } = 4545;
    public string? Color { get; set; } = "Blue";
}

class CameraSNConverter : IValueConverter
{
    public static CameraSNConverter Instance { get; } = new CameraSNConverter();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string s)
            return DependencyProperty.UnsetValue;

        var idx = s.IndexOf('(');
        return idx == -1 ? s : s[..idx];
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}