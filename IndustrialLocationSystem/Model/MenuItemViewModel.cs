using CommunityToolkit.Mvvm.ComponentModel;

namespace IndustrialLocationSystem.Model
{
    public partial class MenuItemViewModel : ObservableObject
    {
        public MenuItemViewModel(string name, bool showDeleteBtn = false, string key = "")
        {
            Name = name;
            ShowDeleteBtn = showDeleteBtn;
            IsEnable = true;
            Key = key;
        }

        [ObservableProperty]
        private bool showDeleteBtn;

        [ObservableProperty]
        private string? name;

        [ObservableProperty]
        private string? key;

        [ObservableProperty]
        private bool isEditMenu;

        [ObservableProperty]
        private bool isEnable;
    }
}
