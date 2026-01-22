using CommunityToolkit.Mvvm.ComponentModel;
using IndustrialLocationSystem.Theme;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using TsLib;
using TsLib.ProcessControl.Communication;
using TsLib.ProcessControl.Setting;
using TsLib;
using static IndustrialLocationSystem.Model.CommViewModel;
using System.Reflection;
using ParamLib;

namespace IndustrialLocationSystem.Model
{
    public partial class CommViewModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject, IEquatable<CommViewModel>
    {
        public ObservableCollection<MenuItemViewModel> MenuListViewModel;

        [ObservableProperty]
        private ObservableCollection<CommInfoModel> commInfoList;

        public CommViewModel()
        {
            CommInfoList = new ObservableCollection<CommInfoModel>();
            foreach (var commInfo in CommInfoList)
            {
                commInfo.InputCommDataList = new ObservableCollection<CommDataModel>();
                commInfo.OutputCommDataList = new ObservableCollection<CommDataModel>();
            }
            MenuListViewModel = new ObservableCollection<MenuItemViewModel>
            {
                new MenuItemViewModel(ILSTheme.GetString("menu_commAdd") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("menu_commSave") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("menu_commImport") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("menu_commExport") ?? ""),
                new MenuItemViewModel(ILSTheme.GetString("CSharpScriptWindowName") ?? ""),
				new MenuItemViewModel(ILSTheme.GetString("menu_comm_template") ?? "")  //
            };
        }

        public void GetCommInfoList(string path="")
        {
            CommInfoList.Clear();

            List<CommInfoConfig> commInfoConfigs = SettingsHelper.GetCommSettings(path);

            foreach (var commInfo in commInfoConfigs)
            {
                CommInfoModel commInfoModel = new CommInfoModel();
                commInfoModel.TagID = commInfo.TagID;
                commInfoModel.CommType = commInfo.CommType.ToString();
                commInfoModel.IP = commInfo.IP;
                commInfoModel.Port = commInfo.Port.ToString();
                commInfoModel.IsHeartBeatOpen = commInfo.IsHeartBeatOpen;
                commInfoModel.HeartBeatAddress = commInfo.HeartBeatAddress;

                commInfoModel.InputCommDataList = new ObservableCollection<CommDataModel>();
                commInfoModel.OutputCommDataList = new ObservableCollection<CommDataModel>();
                foreach (var commData in commInfo.CommDatas)
                {
                    CommDataModel commDataModel = new CommDataModel();
                    commDataModel.TagID = commData.TagID;
                    commDataModel.CommDataType = commData.CommDataType.ToString();
                    commDataModel.Address = commData.Address;
                    commDataModel.Length = commData.Length;
                    commDataModel.Remark = commData.Remark;
                    if (commData.CommDataIOType == CommDataIOType.Input)
                    {
                        if (commInfoModel.CommType == CommProtocolType.TcpServer.ToString() || commInfoModel.CommType == CommProtocolType.TcpClient.ToString())
                        {
                            commDataModel.IsAddressEnable = commData.CommDataType == CommDataType.CommString ? false : true;
                            commDataModel.IsDataTypeEnable = commData.CommDataType == CommDataType.CommString ? false : true;
                        }
                        else
                        {
                            commDataModel.IsAddressEnable = true;
                            commDataModel.IsDataTypeEnable = true;
                        }

                        //commDataModel.IsLengthEnable = commData.CommDataType == CommDataType.CommString ? true : false;
                        commDataModel.IsLengthEnable = false;
                        commInfoModel.InputCommDataList.Add(commDataModel);
                    }
                    else
                    {
                        if (commInfoModel.CommType == CommProtocolType.TcpServer.ToString() || commInfoModel.CommType == CommProtocolType.TcpClient.ToString())
                        {
                            commDataModel.IsAddressEnable = commData.CommDataType == CommDataType.CommString ? false : true;
                            commDataModel.IsDataTypeEnable = commData.CommDataType == CommDataType.CommString ? false : true;
                        }
                        else
                        {
                            commDataModel.IsAddressEnable = true;
                            commDataModel.IsDataTypeEnable = true;
                        }

                        commDataModel.IsLengthEnable = false;
                        commInfoModel.OutputCommDataList.Add(commDataModel);
                    }
                }

                commInfoModel.InputCommTaskList = new ObservableCollection<CommTaskModel>();
                commInfoModel.OutputCommTaskList = new ObservableCollection<CommTaskModel>();
                foreach (var commTask in commInfo.CommTasks)
                {
                    CommTaskModel commTaskModel = new CommTaskModel();
                    commTaskModel.ID = commTask.ID;
                    commTaskModel.CommTagID = commTask.CommTagID;
                    commTaskModel.CommTagIDList = commInfoModel.GetCommTagIDList();
                    commTaskModel.CommDataTagID = commTask.CommDataTagID;
                    commTaskModel.CommDataTagIDList = commInfoModel.GetCommDataTagIDList(commTask.CommTagID, commTask.CommDataIOType);
                    CommDataType? commDataType = commInfoModel.GetCommDataType(commTask.CommTagID, commTask.CommDataIOType, commTask.CommDataTagID);
                    commTaskModel.CommDataType = commDataType == null ? String.Empty : commDataType.ToString();
                    commTaskModel.TaskName = commTask.TaskName;
                    commTaskModel.TaskNameList = commInfoModel.GetTaskNameList(commTask.CommTagID, commTask.CommDataIOType, commDataType);
                    commTaskModel.TargetValue = Convert.ToString(commTask.TargetValue);

                    if (commTask.CommDataIOType == CommDataIOType.Input)
                    {
                        commInfoModel.InputCommTaskList.Add(commTaskModel);
                    }
                    else
                    {
                        commInfoModel.OutputCommTaskList.Add(commTaskModel);
                    }
                }

                CommInfoList.Add(commInfoModel);
            }
        }

        public void SaveCommInfoList(string path="")
        {
            List<CommInfoConfig> commInfoConfigs = new List<CommInfoConfig>();
            foreach (var commInfo in CommInfoList)
            {
                CommInfoConfig commInfoConfig = new CommInfoConfig();
                commInfoConfig.TagID = commInfo.TagID;
                commInfoConfig.CommType = (CommProtocolType)Enum.Parse(typeof(CommProtocolType), commInfo.CommType);
                commInfoConfig.IP = commInfo.IP;
                commInfoConfig.Port = Convert.ToInt32(commInfo.Port);
                commInfoConfig.IsHeartBeatOpen = commInfo.IsHeartBeatOpen;
                commInfoConfig.HeartBeatAddress = commInfo.HeartBeatAddress;
                commInfoConfig.CommDatas = new List<CommDataConfig>();

                foreach (var commData in commInfo.InputCommDataList)
                {
                    CommDataConfig commDataConfig = new CommDataConfig();
                    commDataConfig.TagID = commData.TagID;
                    commDataConfig.CommDataIOType = CommDataIOType.Input;
                    commDataConfig.CommDataType = (CommDataType)Enum.Parse(typeof(CommDataType), commData.CommDataType);
                    commDataConfig.Address = commData.Address;
                    commDataConfig.Length = commData.Length;
                    commDataConfig.Remark = commData.Remark;
                    commInfoConfig.CommDatas.Add(commDataConfig);
                }

                foreach (var commData in commInfo.OutputCommDataList)
                {
                    CommDataConfig commDataConfig = new CommDataConfig();
                    commDataConfig.TagID = commData.TagID;
                    commDataConfig.CommDataIOType = CommDataIOType.Output;
                    commDataConfig.CommDataType = (CommDataType)Enum.Parse(typeof(CommDataType), commData.CommDataType);
                    commDataConfig.Address = commData.Address;
                    commDataConfig.Length = commData.Length;
                    commDataConfig.Remark = commData.Remark;
                    commInfoConfig.CommDatas.Add(commDataConfig);
                }

                foreach (var commTask in commInfo.InputCommTaskList)
                {
                    CommTaskConfig commTaskConfig = new CommTaskConfig();
                    commTaskConfig.ID = commTask.ID;
                    commTaskConfig.CommTagID = commTask.CommTagID;
                    commTaskConfig.CommDataTagID = commTask.CommDataTagID;
                    commTaskConfig.CommDataIOType = CommDataIOType.Input;
                    if(string.IsNullOrEmpty(commTask.TaskName))
                    {
                        commTaskConfig.TaskName = "";
                    }
                    else
                    {
                        commTaskConfig.TaskName = ((InputTaskType)Enum.Parse(typeof(InputTaskType), commTask.TaskName)).ToString();
                    }
                    commTaskConfig.TargetValue = CommStaticMethod.GetTargetValue(commTask.TargetValue, commTask.CommDataType);
                    commInfoConfig.CommTasks.Add(commTaskConfig);
                }

                foreach (var commTask in commInfo.OutputCommTaskList)
                {
                    CommTaskConfig commTaskConfig = new CommTaskConfig();
                    commTaskConfig.ID = commTask.ID;
                    commTaskConfig.CommTagID = commTask.CommTagID;
                    commTaskConfig.CommDataTagID = commTask.CommDataTagID;
                    commTaskConfig.CommDataIOType = CommDataIOType.Output;
                    commTaskConfig.TaskName = ((OutputTaskType)Enum.Parse(typeof(OutputTaskType), commTask.TaskName)).ToString();
                    commTaskConfig.TargetValue = CommStaticMethod.GetTargetValue(commTask.TargetValue, commTask.CommDataType);
                    commInfoConfig.CommTasks.Add(commTaskConfig);
                }

                commInfoConfigs.Add(commInfoConfig);
            }

            SettingsHelper.SetCommSettings(commInfoConfigs,path);
        }


        public bool Equals(CommViewModel? other)
        {
            if (other == null) return false;

            return CommInfoList.SequenceEqual(other.CommInfoList);
        }
    }

    public partial class CommInfoModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject, IEquatable<CommInfoModel>
    {
        [ObservableProperty]
        private int tagID;

        [ObservableProperty]
        private string? commType;

        [ObservableProperty]
        private string? iP;

        [ObservableProperty]
        private string port;

        [ObservableProperty]
        private bool isHeartBeatOpen;

        [ObservableProperty]
        private string? heartBeatAddress;

        [ObservableProperty]
        private ObservableCollection<CommDataModel>? inputCommDataList;

        [ObservableProperty]
        private ObservableCollection<CommDataModel>? outputCommDataList;

        [ObservableProperty]
        private ObservableCollection<CommTaskModel>? inputCommTaskList;

        [ObservableProperty]
        private ObservableCollection<CommTaskModel>? outputCommTaskList;

        public void UpdateCommTagID(CommTaskModel task, CommDataIOType commDataIOType)
        {
            task.CommDataTagIDList = GetCommDataTagIDList(task.CommTagID, commDataIOType);
            UpdateCommDataTagID(task, commDataIOType);
        }

        public void UpdateCommDataTagID(CommTaskModel task, CommDataIOType commDataIOType)
        {
            CommDataType? commDataType = GetCommDataType(task.CommTagID, commDataIOType, task.CommDataTagID);
            task.CommDataType = commDataType == null ? String.Empty : commDataType.ToString();
            task.TaskNameList = GetTaskNameList(task.CommTagID, commDataIOType, commDataType);
        }

        public ObservableCollection<int> GetCommTagIDList()
        {
            ObservableCollection<int> list = new ObservableCollection<int>();
            List<CommInfoConfig> commInfoConfigs = SettingsHelper.GetCommSettings();
            foreach (var commInfo in commInfoConfigs)
            {
                list.Add(commInfo.TagID);
            }

            return list;
        }

        public ObservableCollection<int> GetCommDataTagIDList(int commTagID, CommDataIOType commDataIOType)
        {
            ObservableCollection<int> list = new ObservableCollection<int>();
            List<CommInfoConfig> commInfoConfigs = SettingsHelper.GetCommSettings();

            CommInfoConfig? commInfo = commInfoConfigs.Where(t => t.TagID == commTagID).FirstOrDefault();
            if (commInfo != null)
            {
                foreach (var commData in commInfo.CommDatas)
                {
                    if (commData.CommDataIOType == commDataIOType)
                    {

                        list.Add(commData.TagID);
                    }
                }
            }

            return list;
        }

        /// <summary>
        /// 在当前数据中去找数据类型
        /// </summary>
        /// <param name="commTagID"></param>
        /// <param name="commDataIOType"></param>
        /// <param name="commDataTagID"></param>
        /// <returns></returns>
        public CommDataType? GetCommDataType(int commTagID, CommDataIOType commDataIOType, int commDataTagID)
        {
            List<CommInfoConfig> commInfoConfigs = SettingsHelper.GetCommSettings();
            CommInfoConfig? commInfo = commInfoConfigs.Where(t => t.TagID == commTagID).FirstOrDefault();
            if (commInfo != null)
            {
                CommDataConfig? commDataConfig = commInfo.CommDatas.Where(t => t.CommDataIOType == commDataIOType && t.TagID == commDataTagID).FirstOrDefault();
                if (commDataConfig != null)
                {
                    return commDataConfig.CommDataType;
                }
            }

            return null;
        }

        public ObservableCollection<string> GetTaskNameList(int commTagID, CommDataIOType commDataIOType, CommDataType? commDataType)
        {
            ObservableCollection<string> list = new ObservableCollection<string>();
            List<CommInfoConfig> commInfoConfigs = SettingsHelper.GetCommSettings();
            CommInfoConfig? commInfo = commInfoConfigs.Where(t => t.TagID == commTagID).FirstOrDefault();
            if (commInfo != null)
            {
                //if (commInfo.CommType == CommProtocolType.TcpServer || commInfo.CommType == CommProtocolType.TcpClient)
                //{
                //    if (commDataIOType == CommDataIOType.Input)
                //    {
                //        list.AddRange(Enum.GetNames(typeof(InputTaskType)).ToArray());
                //    }
                //    else if (commDataIOType == CommDataIOType.Output)
                //    {
                //        list.AddRange(Enum.GetNames(typeof(OutputTaskType)).ToArray());
                //    }
                //}
                //else
                //{
                //    if (commDataIOType == CommDataIOType.Input && commDataType != null)
                //    {
                //        list.AddRange(CommStaticMethod.GetEnumValuesByType<InputTaskType>(commDataType.ToString()));
                //    }
                //    else if (commDataIOType == CommDataIOType.Output && commDataType != null)
                //    {
                //        list.AddRange(CommStaticMethod.GetEnumValuesByType<OutputTaskType>(commDataType.ToString()));
                //    }
                //}
                list=CommStaticMethod.GetTaskNameList(commInfo.CommType.ToString(), commDataType.ToString(), commDataIOType);
            }

            return list;
        }

        public bool Equals(CommInfoModel? other)
        {
            if (other == null)
            {
                return false;
            }
            bool b1 = ((inputCommDataList == null || other.inputCommDataList == null) ? false : inputCommDataList.SequenceEqual(other.inputCommDataList));
            bool b2 = ((outputCommDataList == null || other.outputCommDataList == null) ? false : outputCommDataList.SequenceEqual(other.outputCommDataList));
            bool b3 = ((inputCommTaskList == null || other.inputCommTaskList == null) ? false :  inputCommTaskList.SequenceEqual(other.inputCommTaskList));
            bool b4 = ((outputCommTaskList == null || other.outputCommTaskList == null) ? false : outputCommTaskList.SequenceEqual(other.outputCommTaskList));
            return TagID == other.TagID && CommType == other.CommType && IP == other.IP
                   && Port == other.Port && IsHeartBeatOpen == other.IsHeartBeatOpen && HeartBeatAddress == other.HeartBeatAddress
                   &&b1
                   &&b2 
                   &&b3 
                   &&b4 ;

            //    return TagID == other.TagID && CommType == other.CommType && IP == other.IP
            //           && Port == other.Port && IsHeartBeatOpen == other.IsHeartBeatOpen && HeartBeatAddress == other.HeartBeatAddress
            //           && inputCommDataList.SequenceEqual(other.inputCommDataList) && outputCommDataList.SequenceEqual(other.outputCommDataList);
        }
    }

    public partial class CommDataModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject, IEquatable<CommDataModel>
    {
        [ObservableProperty]
        private int tagID;

        [ObservableProperty]
        private string? commDataType;

        [ObservableProperty]
        private string? address;

        [ObservableProperty]
        private int length;

        [ObservableProperty]
        private bool isLengthEnable;

        [ObservableProperty]
        private bool isDataTypeEnable;

        [ObservableProperty]
        private bool isAddressEnable;

        [ObservableProperty]
        private bool isTargetValueEnable;

        [ObservableProperty]
        private string? remark;

        public bool Equals(CommDataModel? other)
        {
            if (other == null)
                return false;

            return TagID == other.TagID && CommDataType == other.CommDataType && Address == other.Address && Length == other.Length && Remark == other.Remark;
        }

       
    }

    public partial class CommTaskModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject, IEquatable<CommTaskModel>
    {
        [ObservableProperty]
        private int iD;

        [ObservableProperty]
        private int commTagID;

        [ObservableProperty]
        private ObservableCollection<int>? commTagIDList;

        [ObservableProperty]
        private int commDataTagID;

        [ObservableProperty]
        private ObservableCollection<int>? commDataTagIDList;

        [ObservableProperty]
        private string? commDataType;

        [ObservableProperty]
        private string? taskName;

        [ObservableProperty]
        private ObservableCollection<string>? taskNameList;

        [ObservableProperty]
        private string? targetValue;

        public bool Equals(CommTaskModel? other)
        {
            if (other == null) return false;

            return CommTagID == other.CommTagID && CommDataTagID == other.CommDataTagID && TaskName == other.TaskName && TargetValue == other.TargetValue;
        }
    }
}
