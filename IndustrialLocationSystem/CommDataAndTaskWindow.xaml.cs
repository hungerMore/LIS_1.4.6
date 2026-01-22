using IndustrialLocationSystem.Model;
using MaterialDesignThemes.Wpf;
using ParamLib;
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
using TsLib;
using TsLib.ProcessControl.Communication;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// CommDataManageWindow.xaml 的交互逻辑
    /// </summary>
    public partial class CommDataAndTaskWindow : Window
    {
        CommInfoModel? _commInfoModel;

        CommTemplateViewModel _commTemplateViewModel;
        public CommDataAndTaskWindow(CommInfoModel model)
        {
            InitializeComponent();
            _commInfoModel = model;
            _commTemplateViewModel= new CommTemplateViewModel();
            _commTemplateViewModel.infoModelTOTemplateModel(_commInfoModel);
            this.Loaded += CommDataManageWindow_Loaded;
            this.Closing += CommDataAndTaskWindow_Closed;
        }

        private void CommDataAndTaskWindow_Closed(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            addButton.Focus();
            if(!CommStaticMethodForUI.CheckData(_commTemplateViewModel))
            {
                e.Cancel = true;
            }
            else
            {
                _commTemplateViewModel.TemplateViewModelToInfoModel(_commInfoModel);
            }
        }

        

        private void CommDataManageWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                //绑定数据
                //InputCommDataListView.ItemsSource = _commInfoModel.InputCommDataList;
                //OutputCommDataListView.ItemsSource = _commInfoModel.OutputCommDataList;
                //this.DataContext = _commTemplateViewModel;
                InputCommDataListView.ItemsSource = _commTemplateViewModel.CommTemplateInputData;
                OutputCommDataListView.ItemsSource = _commTemplateViewModel.CommTemplateOutputData;

                UpdateTaskNameList();
                for (int i = 0; i < _commTemplateViewModel.CommTemplateInputData.Count; i++)
                {
                    _commTemplateViewModel.CommTemplateInputData[i].TagID = i;
                }
                for (int i = 0; i < _commTemplateViewModel.CommTemplateOutputData.Count; i++)
                {
                    _commTemplateViewModel.CommTemplateOutputData[i].TagID = i;
                }
                if (Param.ScriptInputSwitch)
                {
                    foreach (var item in _commTemplateViewModel.CommTemplateInputData)
                    {
                        item.IsTargetValueEnable = false;
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); 
            }
        }

        private void UpdateTaskNameList(CommTemplateModel model=null,bool input=true)
        {
            if(model!=null)
            {
                var iotype = input ? CommDataIOType.Input : CommDataIOType.Output;
                model.TaskNameList = CommStaticMethod.GetTaskNameList(_commTemplateViewModel.TemplateCommType, model.CommDataType, iotype);
                return;
            }
            foreach (var item in _commTemplateViewModel.CommTemplateInputData)
            {
                item.TaskNameList = CommStaticMethod.GetTaskNameList(_commTemplateViewModel.TemplateCommType, item.CommDataType, CommDataIOType.Input);
            }

            foreach (var item in _commTemplateViewModel.CommTemplateOutputData)
            {
                item.TaskNameList = CommStaticMethod.GetTaskNameList(_commTemplateViewModel.TemplateCommType, item.CommDataType, CommDataIOType.Output);
            }
        }

        private void Button_Click_Add(object sender, RoutedEventArgs e)
        {
            CommDataAdd();
        }

        private void Button_Click_Del(object sender, RoutedEventArgs e)
        {
            try
            {
                if (CommDataTabControl.SelectedIndex == (int)CommDataIOType.Input)
                {
                    this.InputCommDataListView.SelectedItem = ((Button)sender).DataContext;
                    var commDataModel = this.InputCommDataListView.SelectedItem as CommTemplateModel;
                    _commTemplateViewModel?.CommTemplateInputData.Remove(commDataModel);
                    for (int i = 0; i < _commTemplateViewModel.CommTemplateInputData.Count; i++)
                    {
                        _commTemplateViewModel.CommTemplateInputData[i].TagID = i+1;
                    }
                }
                else if (CommDataTabControl.SelectedIndex == (int)CommDataIOType.Output)
                {
                    this.OutputCommDataListView.SelectedItem = ((Button)sender).DataContext;
                    var commDataModel = this.OutputCommDataListView.SelectedItem as CommTemplateModel;
                    _commTemplateViewModel?.CommTemplateOutputData.Remove(commDataModel);
                    for (int i = 0; i < _commTemplateViewModel.CommTemplateOutputData.Count; i++)
                    {
                        _commTemplateViewModel.CommTemplateOutputData[i].TagID = i+1;
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void CommDataAdd()
        {
            try
            {
                //if (_commInfoModel?.CommType == CommProtocolType.TcpClient.ToString()
                //    || _commInfoModel?.CommType == CommProtocolType.TcpServer.ToString())
                //{
                //    if (CommDataTabControl.SelectedIndex == (int)CommDataIOType.Input)
                //    {
                //        if (_commInfoModel.InputCommDataList.Count > 0)
                //        {
                //            MessageBox.Show("TcpClient或TcpServer通讯链路只需要配置一个输入数据项");
                //            return;
                //        }
                //    }
                //    else if (CommDataTabControl.SelectedIndex == (int)CommDataIOType.Output)
                //    {

                //        if (_commInfoModel.OutputCommDataList.Count > 0)
                //        {
                //            MessageBox.Show("TcpClient或TcpServer通讯链路只需要配置一个输出数据项");
                //            return;
                //        }
                //    }
                //}

                if (CommDataTabControl.SelectedIndex == (int)CommDataIOType.Input)
                {
                    int max = 0;
                    if (_commTemplateViewModel?.CommTemplateInputData.Count > 0)
                    {
                        max = _commTemplateViewModel.CommTemplateInputData.OrderBy(t => t.TagID).Max(t => t.TagID);

                    }
                    CommTemplateModel commDataModel = new CommTemplateModel()
                    {
                        TagID = max + 1,
                    };

                    if (_commTemplateViewModel?.TemplateCommType == CommProtocolType.TcpServer.ToString() || _commTemplateViewModel?.TemplateCommType == CommProtocolType.TcpClient.ToString())
                    {
                        commDataModel.CommDataType = CommDataType.CommString.ToString();
                    }
                    else
                    {
                        commDataModel.CommDataType = CommDataType.CommBool.ToString();
                    }

                    _commTemplateViewModel?.CommTemplateInputData.Add(commDataModel);
                }
                else if (CommDataTabControl.SelectedIndex == (int)CommDataIOType.Output)
                {
                    int max = 0;
                    if (_commTemplateViewModel?.CommTemplateOutputData.Count > 0)
                    {
                        max = _commTemplateViewModel.CommTemplateOutputData.OrderBy(t => t.TagID).Max(t => t.TagID);

                    }
                    CommTemplateModel commDataModel = new CommTemplateModel()
                    {
                        TagID = max + 1,
                    };

                    if (_commTemplateViewModel?.TemplateCommType == CommProtocolType.TcpServer.ToString() || _commTemplateViewModel.TemplateCommType == CommProtocolType.TcpClient.ToString())
                    {
                        commDataModel.CommDataType = CommDataType.CommString.ToString();
                    }
                    else
                    {
                        commDataModel.CommDataType = CommDataType.CommBool.ToString();
                    }

                    _commTemplateViewModel.CommTemplateOutputData.Add(commDataModel);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void ComboBox_SelectionChanged_CommDataType(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (CommDataTabControl.SelectedIndex == (int)CommDataIOType.Input)
                {
                    this.InputCommDataListView.SelectedItem = ((ComboBox)sender).DataContext;
                    var commDataModel = this.InputCommDataListView.SelectedItem as CommTemplateModel;
                    CommDataType commDataType = (CommDataType)Enum.Parse(typeof(CommDataType), commDataModel.CommDataType);

                    commDataModel.IsLengthEnable = false;
                    //commDataModel.Length = CommStaticMethod.GetCommDataLength(commDataType);

                    if (_commTemplateViewModel.TemplateCommType == CommProtocolType.TcpServer.ToString() || _commTemplateViewModel.TemplateCommType == CommProtocolType.TcpClient.ToString())
                    {
                        commDataModel.IsAddressEnable = commDataType == CommDataType.CommString ? false : true;
                        commDataModel.IsDataTypeEnable = commDataType == CommDataType.CommString ? false : true;
                    }
                    else
                    {
                        commDataModel.IsAddressEnable = true;
                        commDataModel.IsDataTypeEnable = true;
                        commDataModel.IsLengthEnable = commDataType == CommDataType.CommString ? true : false;
                    }
                    if (!commDataModel.IsLengthEnable)
                    {
                        commDataModel.LengthStr = CommStaticMethod.GetCommDataLength(commDataType).ToString();
                    }
                    UpdateTaskNameList(commDataModel, true);
                    commDataModel.IsTargetValueEnable = CommStaticMethod.GetIsTargetValueEditable<InputTaskType>(_commTemplateViewModel.TemplateCommType,null, commDataModel.CommDataType);
                    if(!commDataModel.IsTargetValueEnable)
                    {
                        commDataModel.TargetValue = "";
                    }
                }
                else if (CommDataTabControl.SelectedIndex == (int)CommDataIOType.Output)
                {
                    this.OutputCommDataListView.SelectedItem = ((ComboBox)sender).DataContext;
                    var commDataModel = this.OutputCommDataListView.SelectedItem as CommTemplateModel;
                    CommDataType commDataType = (CommDataType)Enum.Parse(typeof(CommDataType), commDataModel.CommDataType);
                    commDataModel.IsLengthEnable = false;
                    //commDataModel.Length = CommStaticMethod.GetCommDataLength(commDataType);

                    if (_commTemplateViewModel.TemplateCommType == CommProtocolType.TcpServer.ToString() || _commTemplateViewModel.TemplateCommType == CommProtocolType.TcpClient.ToString())
                    {
                        commDataModel.IsAddressEnable = commDataType == CommDataType.CommString ? false : true;
                        commDataModel.IsDataTypeEnable = commDataType == CommDataType.CommString ? false : true;
                    }
                    else
                    {
                        commDataModel.IsAddressEnable = true;
                        commDataModel.IsDataTypeEnable = true;
                        //commDataModel.IsLengthEnable = commDataType == CommDataType.CommString ? true : false; //输出长度不用编辑，根据字符长度而定
                    }
                    if (!commDataModel.IsLengthEnable)
                    {
                        commDataModel.LengthStr = CommStaticMethod.GetCommDataLength(commDataType).ToString();
                    }
                    UpdateTaskNameList(commDataModel,false);
                    commDataModel.IsTargetValueEnable = CommStaticMethod.GetIsTargetValueEditable<OutputTaskType>(_commTemplateViewModel.TemplateCommType,null, commDataModel.CommDataType);
                    if (!commDataModel.IsTargetValueEnable)
                    {
                        commDataModel.TargetValue = "";
                    }
                }
                
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }

        private void Button_Click_CalTargetValue(object sender, RoutedEventArgs e)
        {
            //this.InputCommDataListView.SelectedItem = 
            var commDataModel = ((Button)sender).DataContext as CommTemplateModel;
            //string targetvalue = commDataModel.TargetValue;
            CommTargetValueCalDialogWindow commTargetValueCalDialogWindow = new CommTargetValueCalDialogWindow(commDataModel);
            commTargetValueCalDialogWindow.ShowDialog();
        }
    }

    public class MultiCalTargetValueConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values[0] is bool boolValue && values[1] is string stringValue)
            {
                return boolValue && !string.IsNullOrEmpty(stringValue);
            }
            return false;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

}
