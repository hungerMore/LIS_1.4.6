using System;
using System.Collections.Generic;
using System.Globalization;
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
using System.Windows.Shapes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TsLib.ProcessControl.Communication;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// CommTargetValueCalDialogWindow.xaml 的交互逻辑
    /// </summary>
    public partial class CommTargetValueCalDialogWindow : Window
    {
        CommTargetValueCalDialogViewModel commTargetValueCalDialogViewModel;
        public CommTargetValueCalDialogWindow()
        {
            InitializeComponent();
        }

        public CommTargetValueCalDialogWindow(CommTemplateModel commTemplateModel)
        {
            InitializeComponent();
            commTargetValueCalDialogViewModel = new CommTargetValueCalDialogViewModel();
            commTargetValueCalDialogViewModel.CommTemplateModel = commTemplateModel;
            commTargetValueCalDialogViewModel.Expression = commTemplateModel.TargetValue;
            //commTargetValueCalDialogViewModel.OldExpression = commTemplateModel.TargetValue;

            
            var type = CommStaticMethod.GetEnumTypeName<OutputTaskType>(commTemplateModel.TaskName); 
            if (type=="CommBool")
            commTargetValueCalDialogViewModel.ExampleExpression = "1.  value ? \"OK\" : \"NG\"" + "\r\n" + "2.  value+\"abc\"";
            else
                commTargetValueCalDialogViewModel.ExampleExpression = "1.  value+\"abc\"";


            if (commTemplateModel.CommDataType == "CommString")
            {
                //commTargetValueCalDialogViewModel.S7ButtonVisbility = false;
                //commTargetValueCalDialogViewModel.TcpButtonVisbility = true;
            }
            else
            {
                commTargetValueCalDialogViewModel.ExampleExpression = "1.  True" + "\r\n" + "2.  False";
                //commTargetValueCalDialogViewModel.S7ButtonVisbility = true;
                //commTargetValueCalDialogViewModel.TcpButtonVisbility = false;
            }
            this.DataContext = commTargetValueCalDialogViewModel;
        }

    }


    public partial class CommTargetValueCalDialogViewModel : ObservableObject
    {
        public CommTargetValueCalDialogViewModel()
        {
            
        }
        [ObservableProperty]
        private string expression;
        [ObservableProperty]
        private string exampleExpression;

        [ObservableProperty]
        private bool tcpButtonVisbility;

        [ObservableProperty]
        private bool s7ButtonVisbility;

        public CommTemplateModel CommTemplateModel { get; set; }

        [RelayCommand]
        public void CheckExpression(object value)
        {
            var res = CommStaticMethod.CheckExpression(expression, CommTemplateModel.TaskName, CommTemplateModel.CommDataType == "CommBool");
            if (res.isSuccess == true)
            {
                MessageBox.Show("校验成功！");
                //CommTemplateModel.TargetValue = expression;
            }
            else
            {
                MessageBox.Show("校验失败！");
            }
        }
        [RelayCommand]
        public void Confirm(object window)
        {
            var win=window as Window;
            var res = CommStaticMethod.CheckExpression(expression, CommTemplateModel.TaskName, CommTemplateModel.CommDataType == "CommBool");
            if (res.isSuccess == true)
            {
                //MessageBox.Show("校验成功！，");
                CommTemplateModel.TargetValue = expression;
                //win.Close();
                MessageBox.Show("校验成功！");
            }
            else
            {
                MessageBox.Show("校验失败！");
            }

        }
        [RelayCommand]
        public void CodeInsert(object parameter)
        {
            if (parameter is Tuple<TextBox, string> tuple)
            {
                var textBox = tuple.Item1;
                string insertText = tuple.Item2;

                if (textBox == null || string.IsNullOrEmpty(insertText))
                    return;

                // 获取当前光标位置
                int caretIndex = textBox.CaretIndex;
                if (Expression == null)
                {
                    Expression = "";
                }
                // 在光标位置插入字符串
                Expression = Expression.Insert(caretIndex, insertText);

                // 更新光标位置
                textBox.CaretIndex = caretIndex + insertText.Length;
            }

        }
    }
    public class TupleConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values[0] is TextBox textBox && values[1] is string content)
            {
                return Tuple.Create(textBox, content);
            }
            return null;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

}
