using System;
using System.Collections.Generic;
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
using System.Windows.Navigation;
using System.Windows.Shapes;
using IndustrialLocationSystem.Model;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// SetParamImageControl.xaml 的交互逻辑
    /// </summary>
    public partial class SetParamImageControl : UserControl
    {
        public SetParamImageViewModel ImageViewModel
        {
            get;
            set;
        }= new SetParamImageViewModel();
        public SetParamImageControl()
        {
            InitializeComponent();
            this.DataContext = ImageViewModel;
            this.MouseWheel += UserControl_MouseWheel;
            //scrollViewer.PreviewMouseWheel += (s, e) =>
            //{
            //    ImageViewModel.MouseWheelCommand.Execute(e);
            //};
            //image.MouseLeftButtonDown += (s, e) =>
            //{
            //    ImageViewModel.MouseLeftDownCommand.Execute(e);
            //};
            //image.MouseLeftButtonUp += (s, e) =>
            //{
            //    ImageViewModel.MouseLeftUpCommand.Execute(e);
            //};
            //image.MouseMove += (s, e) =>
            //{
            //    ImageViewModel.MouseMoveCommand.Execute(e);
            //};
        }

        private void UserControl_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            var viewModel = this.DataContext as SetParamImageViewModel;

            if (viewModel != null && viewModel.MouseWheelCommand.CanExecute(e))
            {
                viewModel.image = image;
                viewModel.MouseWheelCommand.Execute(e); // 直接传递 MouseWheelEventArgs  
            }
        }

    }
}
