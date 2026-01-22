using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;

namespace IndustrialLocationSystem.LogManager
{
    public enum LogTreeLevel
    {
        Folder,
        LogFile
    }

    public partial class LogTreeNodeViewModel : ObservableObject
    {
        [ObservableProperty]
        private LogTreeLevel _logTreeLevel;

        [ObservableProperty]
        private string? _name;

        [ObservableProperty]
        bool _isSelected;

        public Visibility CheckVisibility
        {
            get
            {
                if (LogTreeLevel == LogTreeLevel.Folder && Children.Count == 0)
                {
                    return Visibility.Hidden;
                }

                return Visibility.Visible;
            }
        }

        [ObservableProperty]
        bool _isChecked;

        [ObservableProperty]
        private string? _path;

        [ObservableProperty]
        private ImageSource? _imgPath;

        [ObservableProperty]
        private bool isExpanded;

        partial void OnIsExpandedChanged(bool value)
        {
            if (Children.Count > 0)
            {
                if (IsExpanded)
                {
                    ImgPath = App.Current.Resources["FolderOpenImage"] as DrawingImage;
                }
                else
                {
                    ImgPath = App.Current.Resources["FolderImage"] as DrawingImage;
                }
            }
        }

        public LogTreeNodeViewModel? Parent { get; set; }

        public ObservableCollection<LogTreeNodeViewModel> Children { get; set; } = new ObservableCollection<LogTreeNodeViewModel>();
    }
}
