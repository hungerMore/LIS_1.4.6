using CommunityToolkit.Mvvm.ComponentModel;

namespace IndustrialLocationSystem.LogManager
{
    public partial class LogTabItemViewModel : ObservableObject
    {
        [ObservableProperty]
        private string? header;

        [ObservableProperty]
        private string? path;

        [ObservableProperty]
        private string? content;

        [ObservableProperty]
        private bool isChecked;
    }
}
