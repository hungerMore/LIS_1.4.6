using CommunityToolkit.Mvvm.ComponentModel;
using System.IO;
using System.Windows.Media.Imaging;

namespace IndustrialLocationSystem.Model
{
    public partial class ImageViewModel : ObservableObject
    {
        [ObservableProperty]
        private BitmapSource? image;

        [ObservableProperty]
        private double width;

        [ObservableProperty]
        private double height;

        public BitmapEncoder GetBitmapEncoder(string filePath)
        {
            var extName = Path.GetExtension(filePath).ToLower();
            if (extName.Equals(".png"))
            {
                return new PngBitmapEncoder();
            }
            else
            {
                return new JpegBitmapEncoder();
            }
        }

        [ObservableProperty]
        private bool isCameraImage = false;
    }
}
