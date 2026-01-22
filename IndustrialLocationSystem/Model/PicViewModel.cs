using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace IndustrialLocationSystem.Model
{
    public partial class PicViewModel : ObservableObject
    {
        public PicViewModel()
        {
            imageViewModel = new ImageViewModel();
        }

        [ObservableProperty]
        private ImageViewModel imageViewModel;

        [ObservableProperty]
        private bool isHeightPanelVisible;

        [ObservableProperty]
        private int pictureIndex;

        [ObservableProperty]
        private bool isFullSize;

        [ObservableProperty]
        private bool maxSizeBtnVisibility;

        [ObservableProperty]
        private bool miniSizeBtnVisibility;

        [ObservableProperty]
        private ICommand? onClickFullCommand;

        [ObservableProperty]
        private bool isAbleToDraw;

        [ObservableProperty]
        private bool isShowDrawBoard;

        [ObservableProperty]
        private bool isShowMarkPoint;

        [ObservableProperty]
        private bool isShowGunState;

        public bool CommandCanExecute(object param)
        {
            return true;
        }
    }
}
