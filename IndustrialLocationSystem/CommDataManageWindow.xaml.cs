using IndustrialLocationSystem.Model;
using ParamLib;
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
using System.Windows.Shapes;
using TsLib;
using TsLib.ProcessControl.Communication;

namespace IndustrialLocationSystem
{
    /// <summary>
    /// CommDataManageWindow.xaml 的交互逻辑
    /// </summary>
    public partial class CommDataManageWindow : Window
    {
        CommInfoModel? _commInfoModel;
        public CommDataManageWindow(CommInfoModel model)
        {
            InitializeComponent();
            _commInfoModel = model;
            this.Loaded += CommDataManageWindow_Loaded;
        }

        private void CommDataManageWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                //绑定数据
                InputCommDataListView.ItemsSource = _commInfoModel.InputCommDataList;
                OutputCommDataListView.ItemsSource = _commInfoModel.OutputCommDataList;
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); 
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
                    var commDataModel = this.InputCommDataListView.SelectedItem as CommDataModel;
                    _commInfoModel?.InputCommDataList.Remove(commDataModel);
                }
                else if (CommDataTabControl.SelectedIndex == (int)CommDataIOType.Output)
                {
                    this.OutputCommDataListView.SelectedItem = ((Button)sender).DataContext;
                    var commDataModel = this.OutputCommDataListView.SelectedItem as CommDataModel;
                    _commInfoModel?.OutputCommDataList.Remove(commDataModel);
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
                if (_commInfoModel?.CommType == CommProtocolType.TcpClient.ToString()
                    || _commInfoModel?.CommType == CommProtocolType.TcpServer.ToString())
                {
                    if (CommDataTabControl.SelectedIndex == (int)CommDataIOType.Input)
                    {
                        if (_commInfoModel.InputCommDataList.Count > 0)
                        {
                            MessageBox.Show("TcpClient或TcpServer通讯链路只需要配置一个输入数据项");
                            return;
                        }
                    }
                    else if (CommDataTabControl.SelectedIndex == (int)CommDataIOType.Output)
                    {

                        if (_commInfoModel.OutputCommDataList.Count > 0)
                        {
                            MessageBox.Show("TcpClient或TcpServer通讯链路只需要配置一个输出数据项");
                            return;
                        }
                    }
                }

                if (CommDataTabControl.SelectedIndex == (int)CommDataIOType.Input)
                {
                    int max = -1;
                    if (_commInfoModel?.InputCommDataList.Count > 0)
                    {
                        max = _commInfoModel.InputCommDataList.OrderBy(t => t.TagID).Max(t => t.TagID);

                    }
                    CommDataModel commDataModel = new CommDataModel()
                    {
                        TagID = max + 1,
                    };

                    if (_commInfoModel?.CommType == CommProtocolType.TcpServer.ToString() || _commInfoModel?.CommType == CommProtocolType.TcpClient.ToString())
                    {
                        commDataModel.CommDataType = CommDataType.CommString.ToString();
                    }
                    else
                    {
                        commDataModel.CommDataType = CommDataType.CommBool.ToString();
                    }

                    _commInfoModel?.InputCommDataList.Add(commDataModel);
                }
                else if (CommDataTabControl.SelectedIndex == (int)CommDataIOType.Output)
                {
                    int max = -1;
                    if (_commInfoModel?.OutputCommDataList.Count > 0)
                    {
                        max = _commInfoModel.OutputCommDataList.OrderBy(t => t.TagID).Max(t => t.TagID);

                    }
                    CommDataModel commDataModel = new CommDataModel()
                    {
                        TagID = max + 1,
                    };

                    if (_commInfoModel?.CommType == CommProtocolType.TcpServer.ToString() || _commInfoModel.CommType == CommProtocolType.TcpClient.ToString())
                    {
                        commDataModel.CommDataType = CommDataType.CommString.ToString();
                    }
                    else
                    {
                        commDataModel.CommDataType = CommDataType.CommBool.ToString();
                    }

                    _commInfoModel.OutputCommDataList.Add(commDataModel);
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
                    var commDataModel = this.InputCommDataListView.SelectedItem as CommDataModel;
                    CommDataType commDataType = (CommDataType)Enum.Parse(typeof(CommDataType), commDataModel.CommDataType);

                    commDataModel.IsLengthEnable = false;
                    //commDataModel.Length = CommStaticMethod.GetCommDataLength(commDataType);

                    if (_commInfoModel.CommType == CommProtocolType.TcpServer.ToString() || _commInfoModel.CommType == CommProtocolType.TcpClient.ToString())
                    {
                        commDataModel.IsAddressEnable = commDataType == CommDataType.CommString ? false : true;
                        commDataModel.IsDataTypeEnable = commDataType == CommDataType.CommString ? false : true;
                    }
                    else
                    {
                        commDataModel.IsAddressEnable = true;
                        commDataModel.IsDataTypeEnable = true;
                        commDataModel.IsLengthEnable = commDataType==CommDataType.CommString ? true : false;
                    }
                    if(!commDataModel.IsLengthEnable)
                    {
                        commDataModel.Length = CommStaticMethod.GetCommDataLength(commDataType);
                    }
                }
                else if (CommDataTabControl.SelectedIndex == (int)CommDataIOType.Output)
                {
                    this.OutputCommDataListView.SelectedItem = ((ComboBox)sender).DataContext;
                    var commDataModel = this.OutputCommDataListView.SelectedItem as CommDataModel;
                    CommDataType commDataType = (CommDataType)Enum.Parse(typeof(CommDataType), commDataModel.CommDataType);
                    commDataModel.IsLengthEnable = false;
                    //commDataModel.Length = CommStaticMethod.GetCommDataLength(commDataType);

                    if (_commInfoModel.CommType == CommProtocolType.TcpServer.ToString() || _commInfoModel.CommType == CommProtocolType.TcpClient.ToString())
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
                        commDataModel.Length = CommStaticMethod.GetCommDataLength(commDataType);
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
            }
        }
    }
}
