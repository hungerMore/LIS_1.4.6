using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IndustrialLocationSystem.Model;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using TsLib;
using TsLib.ProcessControl.Communication;

namespace IndustrialLocationSystem
{
    public partial class CommTemplateWindowViewModel : ObservableObject
    {
        private string commSelectedType;

        public string CommSelectedType
        {
            get
            {
                if (commSelectedType == null)
                {
                    Xml2TemplateViewModel();
                }

                return tempViewModel.TemplateCommType;
            }
            set
            {
                tempViewModel.TemplateCommType = value;
                Xml2TemplateViewModel();
                commSelectedType = value;
                commInfoList[0] = GetCommInfoModelSwithType();
                for (int i = 0; i < tempViewModel.CommTemplateInputData.Count; i++)
                {
                    tempViewModel.CommTemplateInputData[i].TagID = i;
                }
                for (int i = 0; i < tempViewModel.CommTemplateOutputData.Count; i++)
                {
                    tempViewModel.CommTemplateOutputData[i].TagID = i;
                }
            }
        }

        [ObservableProperty]
        private ObservableCollection<CommInfoModel> commInfoList;

        [ObservableProperty]
        private CommTemplateViewModel tempViewModel;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ApplyTemplateCommand))]
        private bool isFinish;

        [ObservableProperty]
        private bool isEditable;

        [ObservableProperty]
        private int triggerModeIndex;

        public Action ApplyTemplateAction { get; set; }

        private bool CanExecute() => isFinish;

        public CommTemplateWindowViewModel()
        {
            tempViewModel = new CommTemplateViewModel();
            isFinish = true;
            isEditable = false;
            TriggerModeIndex = 2;
            commInfoList = new ObservableCollection<CommInfoModel>();
            commInfoList.Add(GetCommInfoModelSwithType());
        }
        public CommViewModel CommViewModelTemplate { get; set; }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        public void ApplyTemplate()
        {
            if (MainWindowUIViewModel.Instance.CommViewModel?.CommInfoList?.Count > 0)
            {
                var res = MessageBox.Show("应用当前模板将会清空当前通讯配置，是否继续？", "提示", MessageBoxButton.YesNo);
                if (res == MessageBoxResult.No)
                {
                    return;
                }
            }

            IsFinish = false;
            CommViewModelTemplate = new CommViewModel();

            bool checkres = CheckData();
            if (!checkres)
            {
                IsFinish = true;
                return;
            }
            Param.Save();

            CommInfoModel commInfoModel = commInfoList[0];
            commInfoModel.InputCommDataList = new ObservableCollection<CommDataModel>();
            commInfoModel.OutputCommDataList = new ObservableCollection<CommDataModel>();

            commInfoModel.InputCommTaskList = new ObservableCollection<CommTaskModel>();
            commInfoModel.OutputCommTaskList = new ObservableCollection<CommTaskModel>();
            tempViewModel.TemplateViewModelToInfoModel(commInfoModel);

            CommViewModelTemplate.CommInfoList.Add(commInfoModel);

            CommViewModelTemplate.SaveCommInfoList();

            ApplyTemplateAction?.Invoke();

            IsFinish = true;
        }

        private CommInfoModel GetCommInfoModelSwithType()
        {
            CommInfoModel commInfoModel = new CommInfoModel();
            commInfoModel.TagID = 0;
            commInfoModel.CommType = tempViewModel.TemplateCommType;
            commInfoModel.IP = "127.0.0.1";
            commInfoModel.Port = "4000";
            commInfoModel.IsHeartBeatOpen = false;
            //commInfoModel.HeartBeatAddress = "DB10.0.0";
            tempViewModel.Type = (CommProtocolType)Enum.Parse(typeof(CommProtocolType), tempViewModel.TemplateCommType);
            switch (tempViewModel.Type)
            {
                case CommProtocolType.SiemensS7Client:
                    {
                        commInfoModel.HeartBeatAddress = "DB10.0.0";
                        break;
                    }
                case CommProtocolType.TcpServer:
                case CommProtocolType.TcpClient:
                    {
                        commInfoModel.HeartBeatAddress = "127.0.0.1";
                        break;
                    }
                case CommProtocolType.MelsecMCClient:
                    {
                        commInfoModel.HeartBeatAddress = "X10";
                        break;
                    }
                case CommProtocolType.ModbusTcpClient:
                    {
                        commInfoModel.HeartBeatAddress = "1";
                        break;
                    }
                case CommProtocolType.ModbusRtu:
                    {
                        commInfoModel.HeartBeatAddress = "1";
                        string[] portNames = System.IO.Ports.SerialPort.GetPortNames();

                        if (portNames.Length > 0)
                        {
                            commInfoModel.IP = portNames[0];
                        }
                        else
                        {
                            MessageBox.Show("本机不存在COM口");
                            IsFinish = false;
                        }

                        commInfoModel.Port = "9600";
                        break;
                    }
            }
            return commInfoModel;
        }

        partial void OnTriggerModeIndexChanged(int value)
        {
            string triggerModeStr = Param.TriggerModeList[value].ToString();

            Param.triggerMode = triggerModeStr;

            Param.GlobalVariableModifyListAdd("Param", "Mode", triggerModeStr);
        }

        public void Xml2TemplateViewModel()
        {
            IsFinish = false;
            string path = System.Environment.CurrentDirectory + $"\\commTemplates\\{tempViewModel.TemplateCommType}.xml";
            List<CommTemplateViewModel> list = tempViewModel.GetCommTemplateFromConfigs(path);
            tempViewModel.CommTemplateInputData = list[0].CommTemplateInputData;
            tempViewModel.CommTemplateOutputData = list[0].CommTemplateOutputData;
            bool canedit = (tempViewModel.TemplateCommType == CommProtocolType.TcpServer.ToString()
                || tempViewModel.TemplateCommType == CommProtocolType.TcpClient.ToString()) ? false : true;
            IsEditable = canedit;
            IsFinish = true;
        }

        private bool CheckData()
        {
            try
            {
                if (!CommStaticMethodForUI.CheckCommInfoData(this.commInfoList))
                {
                    return false;
                }



                if (!CommStaticMethodForUI.CheckData(this.tempViewModel))
                {
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("数据检查失败");
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);

                return false;
            }
        }

    }

    public partial class CommTemplateViewModel : ObservableObject
    {
        public CommProtocolType Type;

        [ObservableProperty]
        private string templateCommType;

        [ObservableProperty]
        private ObservableCollection<CommTemplateModel> commTemplateInputData;

        [ObservableProperty]
        private ObservableCollection<CommTemplateModel> commTemplateOutputData;

        public CommTemplateViewModel()
        {
            TemplateCommType = "SiemensS7Client";

            CommTemplateInputData = new ObservableCollection<CommTemplateModel>();
            CommTemplateOutputData = new ObservableCollection<CommTemplateModel>();
        }

        public string GetCommDataTypeFromTaskName(CommProtocolType commProtocolType, string taskName, bool input)
        {
            if (commProtocolType == CommProtocolType.TcpServer || Type == CommProtocolType.TcpClient)
            {
                return "CommString";
            }
            else if (input)
            {
                var type = CommStaticMethod.GetEnumTypeName<InputTaskType>(taskName);
                return type.ToString();
            }
            else
            {
                var type = CommStaticMethod.GetEnumTypeName<OutputTaskType>(taskName);
                return type.ToString();
            }
        }

        public void TemplateViewModelToInfoModel(CommInfoModel commInfoModel)
        {
            commInfoModel.InputCommDataList?.Clear();
            commInfoModel.OutputCommDataList?.Clear();
            commInfoModel.InputCommTaskList?.Clear();
            commInfoModel.OutputCommTaskList?.Clear();
            Type = (CommProtocolType)Enum.Parse(typeof(CommProtocolType), TemplateCommType);
            for (int i = 0; i < CommTemplateInputData.Count(); i++)
            {
                bool NULLTask = false;
                CommTaskModel commTaskModel = new CommTaskModel();
                commTaskModel.ID = i;
                if (commInfoModel.TagID == null)
                    commTaskModel.CommTagID = 0;
                else
                    commTaskModel.CommTagID = commInfoModel.TagID;
                CommDataModel commDataModel = new CommDataModel();
                var result = commInfoModel.InputCommDataList.Where(outer => outer.Address == CommTemplateInputData[i].Address).ToList();
                if (result.Count() == 0)
                {

                    commDataModel.TagID = commInfoModel.InputCommDataList.Count();
                    if (string.IsNullOrEmpty(CommTemplateInputData[i].TaskName))
                    {
                        commDataModel.CommDataType = CommTemplateInputData[i].CommDataType;
                        NULLTask = true;
                    }
                    else
                    {
                        commDataModel.CommDataType = GetCommDataTypeFromTaskName(Type, CommTemplateInputData[i].TaskName, true);
                    }
                    commDataModel.Address = CommTemplateInputData[i].Address;

                    commDataModel.Remark = "";//CommTemplateInputData[i].TaskName;

                    commTaskModel.CommDataTagID = commDataModel.TagID;

                    int? len = CommTemplateInputData[i].Length;
                    if (len != null && len != 0)
                    {
                        commDataModel.Length = (int)len;
                    }
                    else
                    {
                        commDataModel.Length = CommStaticMethod.GetCommDataLength((CommDataType)Enum.Parse(typeof(CommDataType), commDataModel.CommDataType));
                    }

                    //commDataModel.CommDataType = commTaskModel.CommDataType;
                    commInfoModel.InputCommDataList.Add(commDataModel);
                }
                else
                {
                    commTaskModel.CommDataTagID = result.FirstOrDefault().TagID;
                    commDataModel = result[0];
                }
                CommDataType? commDataType = (CommDataType)Enum.Parse(typeof(CommDataType), commDataModel.CommDataType);
                commTaskModel.CommDataType = commDataType == null ? String.Empty : commDataType.ToString();

                if (CommTemplateInputData[i].TaskName == null)
                    CommTemplateInputData[i].TaskName = "";
                commTaskModel.TaskName = CommTemplateInputData[i].TaskName;
                commTaskModel.TargetValue = Convert.ToString(CommTemplateInputData[i].TargetValue);

                commInfoModel.InputCommTaskList.Add(commTaskModel);
            }

            for (int i = 0; i < CommTemplateOutputData.Count(); i++)
            {
                CommTaskModel commTaskModel = new CommTaskModel();
                commTaskModel.ID = i;
                if (commInfoModel.TagID == null)
                    commTaskModel.CommTagID = 0;
                else
                    commTaskModel.CommTagID = commInfoModel.TagID;
                CommDataModel commDataModel = new CommDataModel();
                var result = commInfoModel.OutputCommDataList.Where(outer => outer.Address == CommTemplateOutputData[i].Address).ToList();
                if (result.Count() == 0)
                {

                    commDataModel.TagID = commInfoModel.OutputCommDataList.Count();
                    commDataModel.CommDataType = GetCommDataTypeFromTaskName(Type, CommTemplateOutputData[i].TaskName, false);
                    commDataModel.Address = CommTemplateOutputData[i].Address;

                    commDataModel.Remark = ""; //CommTemplateOutputData[i].TaskName
                    commTaskModel.CommDataTagID = commDataModel.TagID;


                    int? len = CommTemplateOutputData[i].Length;
                    if (len != null && len != 0)
                    {
                        commDataModel.Length = (int)len;
                    }
                    else
                        commDataModel.Length = CommStaticMethod.GetCommDataLength((CommDataType)Enum.Parse(typeof(CommDataType), commDataModel.CommDataType));
                    commInfoModel.OutputCommDataList.Add(commDataModel);
                }
                else
                {
                    commTaskModel.CommDataTagID = result.FirstOrDefault().TagID;
                    commDataModel = result[0];
                }
                CommDataType? commDataType = (CommDataType)Enum.Parse(typeof(CommDataType), commDataModel.CommDataType);
                commTaskModel.CommDataType = commDataType == null ? String.Empty : commDataType.ToString();
                commTaskModel.TaskName = CommTemplateOutputData[i].TaskName;
                commTaskModel.TargetValue = Convert.ToString(CommTemplateOutputData[i].TargetValue);

                commInfoModel.OutputCommTaskList.Add(commTaskModel);
            }
        }

        public List<CommTemplateViewModel> GetCommTemplateFromConfigs(string path)
        {
            //System.Environment.CurrentDirectory + "\\commTemplate\\1.xml"
            CommViewModel viewModel = new CommViewModel();
            viewModel.GetCommInfoList(path);
            List<CommTemplateViewModel> list = new List<CommTemplateViewModel>();
            foreach (var item in viewModel.CommInfoList)
            {
                //CommInfoModel item = item1;
                CommTemplateViewModel commTemplate = new CommTemplateViewModel();
                commTemplate.infoModelTOTemplateModel(item);
                list.Add(commTemplate);
            }
            return list;
        }

        public void infoModelTOTemplateModel(CommInfoModel item)
        {
            //CommTemplateViewModel commTemplate = new CommTemplateViewModel();
            TemplateCommType = item.CommType;
            Type = (CommProtocolType)Enum.Parse(typeof(CommProtocolType), item.CommType);
            this.CommTemplateInputData.Clear();
            this.CommTemplateOutputData.Clear();
            foreach (var task in item.InputCommTaskList)
            {
                CommTemplateModel commTemplateModel = new CommTemplateModel();
                CommStaticMethod.CopyParentPropertiesToChild<CommDataModel, CommTemplateModel>
                    (item.InputCommDataList.Where(x => x.TagID == task.CommDataTagID).FirstOrDefault(), commTemplateModel);
                commTemplateModel.TaskName = task.TaskName;
                commTemplateModel.Address = item.InputCommDataList.Where(x => x.TagID == task.CommDataTagID).FirstOrDefault().Address;
                commTemplateModel.TargetValue = task.TargetValue;
                if (string.IsNullOrEmpty(commTemplateModel.TaskName))
                {
                    commTemplateModel.IsTargetValueEnable = false;
                }
                else
                {
                    commTemplateModel.IsTargetValueEnable = CommStaticMethod.GetIsTargetValueEditable<InputTaskType>(TemplateCommType, commTemplateModel.TaskName);
                }
                commTemplateModel.LengthStr = item.InputCommDataList.Where(x => x.TagID == task.CommDataTagID).FirstOrDefault().Length.ToString();
                if (commTemplateModel.TaskName == "")
                    commTemplateModel.IsLengthEnable = CommStaticMethod.GetIsLenthEditable(item.CommType, commTemplateModel.CommDataType);
                else
                    commTemplateModel.IsLengthEnable = CommStaticMethod.GetIsLenthEditable<InputTaskType>(commTemplateModel.TaskName, TemplateCommType);
                this.CommTemplateInputData.Add(commTemplateModel);
            }
            foreach (var task in item.OutputCommTaskList)
            {
                CommTemplateModel commTemplateModel = new CommTemplateModel();
                CommStaticMethod.CopyParentPropertiesToChild<CommDataModel, CommTemplateModel>
                    (item.OutputCommDataList.Where(x => x.TagID == task.CommDataTagID).FirstOrDefault(), commTemplateModel);
                commTemplateModel.TaskName = task.TaskName;
                commTemplateModel.Address = item.OutputCommDataList.Where(x => x.TagID == task.CommDataTagID).FirstOrDefault().Address;
                commTemplateModel.TargetValue = task.TargetValue;
                commTemplateModel.IsTargetValueEnable = CommStaticMethod.GetIsTargetValueEditable<OutputTaskType>(TemplateCommType, commTemplateModel.TaskName);
                commTemplateModel.LengthStr = item.OutputCommDataList.Where(x => x.TagID == task.CommDataTagID).FirstOrDefault().Length.ToString();
                commTemplateModel.IsLengthEnable = false;
                this.CommTemplateOutputData.Add(commTemplateModel);
            }
            //return commTemplate;
        }
    }


    public partial class CommTemplateModel : CommDataModel
    {
        [ObservableProperty]
        private string taskName;

        [ObservableProperty]
        private string targetValue;

        [ObservableProperty]
        private string lengthStr;

        [ObservableProperty]
        private ObservableCollection<string> taskNameList;

        partial void OnLengthStrChanged(string value)
        {
            try
            {
                this.Length = Convert.ToInt32(value);
            }
            catch
            {

            }
        }

        public CommTemplateModel(string taskName, string address, string targetvalue, string length)
        {
            this.TaskName = taskName;
            this.Address = address;
            this.TargetValue = targetvalue;
            this.lengthStr = length;
        }

        public CommTemplateModel()
        {
        }

    }
}
