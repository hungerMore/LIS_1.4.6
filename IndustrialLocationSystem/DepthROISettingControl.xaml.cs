using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ParamLib;
using System.Windows;

namespace IndustrialLocationSystem;

[INotifyPropertyChanged]
public partial class DepthROISettingControl : Window
{
    [ObservableProperty]
    private string roiMinHeight;

    [ObservableProperty]
    private string roiMaxHeight;

    public DepthROISettingControl()
    {
        InitializeComponent();
        ResizeMode = ResizeMode.NoResize;
        RoiMinHeight = Param.deviation.MinHeight.ToString();
        RoiMaxHeight = Param.deviation.MaxHeight.ToString();
        this.DataContext = this;
    }

    [RelayCommand]
    private void Confirm()
    {
        if (!float.TryParse(RoiMinHeight, out var min))
        {
            RoiMinHeight = Param.deviation.MinHeight.ToString();

            MessageBox.Show("最小高度输入有误。", "错误");
            return;
        }

        if (!float.TryParse(RoiMaxHeight, out var max))
        {
            RoiMaxHeight = Param.deviation.MaxHeight.ToString();

            MessageBox.Show("最大高度输入有误。", "错误");
            return;
        }

        if (min < 0 || min > 3)
        {
            RoiMinHeight = Param.deviation.MinHeight.ToString();

            MessageBox.Show("最小高度需要在0-3范围内。", "错误");
            return;
        }

        if (max < 1 || max > 4)
        {
            RoiMaxHeight = Param.deviation.MaxHeight.ToString();

            MessageBox.Show("最大高度需要在1-4范围内。", "错误");
            return;
        }

        if (min >= max)
        {
            RoiMinHeight = Param.deviation.MinHeight.ToString();
            RoiMaxHeight = Param.deviation.MaxHeight.ToString();

            MessageBox.Show($"最小高度（{min}）不能大于等于最大高度（{max}）。", "错误");
            return;
        }

        DialogResult = true;
    }

    [RelayCommand]
    private void Cancel()
    {
        DialogResult = false;
    }
}
