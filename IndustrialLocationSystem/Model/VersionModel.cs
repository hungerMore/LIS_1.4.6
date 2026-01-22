using CommunityToolkit.Mvvm.ComponentModel;


//using TsLib; //不需要了
using ParamLib; //调用ParamLib库

namespace IndustrialLocationSystem.Model
{
    public partial class VersionModel : ObservableObject
    {
        [ObservableProperty]
        private string? errorMessage;

        [ObservableProperty]
        private int errorCode;

        [ObservableProperty]
        private int capcity;

        [ObservableProperty]
        private long expiredTime;

        partial void OnExpiredTimeChanged(long value)
        {
            // NOTE: 这里不需要通知 ExpiredTimeStr 属性吗？
            if (value == -1)
            {
                expiredTimeStr = "永久有效";
            }
            else
            {
                expiredTimeStr = Param.GetDateTimeByTicks(expiredTime)?.ToString("yyyy-MM-dd"); //调用ParamLib库
            }
        }

        [ObservableProperty]
        private string? expiredTimeStr;

        [ObservableProperty]
        private string? product;

        [ObservableProperty]
        private string? companyName;
    }
}
