using IndustrialLocationSystem.Theme;
using Mihmerk.XmlConfig;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TsLib.ProcessControl.Communication;
using TsLib.ProcessControl.Setting;
using TsLib;
using System.IO;
using System.Net;

namespace IndustrialLocationSystem.Model
{
    public class TaskViewModel : ObservableObject, IEquatable<TaskViewModel>
    {
        public ObservableCollection<MenuItemViewModel> MenuListViewModel;

        private ObservableCollection<TaskModel> inputTaskList;
        public ObservableCollection<TaskModel> InputTaskList
        {
            get { return inputTaskList; }
            set
            {
                inputTaskList = value;
                OnPropertyChanged();
            }
        }

        private ObservableCollection<TaskModel> outputTaskList;
        public ObservableCollection<TaskModel> OutputTaskList
        {
            get { return outputTaskList; }
            set
            {
                outputTaskList = value;
                OnPropertyChanged();
            }
        }

        public TaskViewModel()
        {
            InputTaskList = new ObservableCollection<TaskModel>();
            OutputTaskList = new ObservableCollection<TaskModel>();

            MenuListViewModel = new ObservableCollection<MenuItemViewModel>();

            MenuListViewModel.Add(new MenuItemViewModel(ILSTheme.GetString("menu_taskAdd") ?? ""));
            MenuListViewModel.Add(new MenuItemViewModel(ILSTheme.GetString("menu_taskSave") ?? ""));
            MenuListViewModel.Add(new MenuItemViewModel(ILSTheme.GetString("CSharpScriptWindowName") ?? ""));
        }

        public void GetTaskList()
        {
            InputTaskList.Clear();
            OutputTaskList.Clear();


            List<TaskConfig> taskConfigs = SettingsHelper.GetTaskSettings();

            foreach (TaskConfig task in taskConfigs)
            {
                if (task.CommDataIOType == CommDataIOType.Input)
                {
                    TaskModel model = new TaskModel();
                    model.ID = task.ID;
                    model.CommTagID = task.CommTagID;
                    model.CommTagIDList = GetCommTagIDList();
                    model.CommDataTagID = task.CommDataTagID;
                    model.CommDataTagIDList = GetCommDataTagIDList(task.CommTagID, CommDataIOType.Input);
                    CommDataType? commDataType =GetCommDataType(task.CommTagID, CommDataIOType.Input, task.CommDataTagID);
                    model.CommDataType = commDataType==null?String.Empty:commDataType.ToString();
                    model.TaskName = task.TaskName;
                    model.TaskNameList = GetTaskNameList(task.CommTagID, CommDataIOType.Input, commDataType);
                    model.TargetValue = Convert.ToString(task.TargetValue);
                    InputTaskList.Add(model);
                }
                else if (task.CommDataIOType == CommDataIOType.Output)
                {
                    TaskModel model = new TaskModel();
                    model.ID = task.ID;
                    model.CommTagID = task.CommTagID;
                    model.CommTagIDList = GetCommTagIDList();
                    model.CommDataTagID = task.CommDataTagID;
                    model.CommDataTagIDList = GetCommDataTagIDList(task.CommTagID, CommDataIOType.Output);
                    CommDataType? commDataType = GetCommDataType(task.CommTagID, CommDataIOType.Output, task.CommDataTagID);
                    model.CommDataType = commDataType == null ? String.Empty : commDataType.ToString();
                    model.TaskName = task.TaskName;
                    model.TaskNameList = GetTaskNameList(task.CommTagID, CommDataIOType.Output, commDataType);
                    model.TargetValue = Convert.ToString(task.TargetValue);
                    OutputTaskList.Add(model);
                }
            }
        }

        public void SaveTaskList()
        {
            List<TaskConfig> taskConfigs = new List<TaskConfig>();

            foreach (var task in InputTaskList)
            {
                TaskConfig taskConfig = new TaskConfig();
                taskConfig.ID = task.ID;
                taskConfig.CommTagID = task.CommTagID;
                taskConfig.CommDataTagID = task.CommDataTagID;
                taskConfig.CommDataIOType = CommDataIOType.Input;
                taskConfig.TaskName = ((InputTaskType)Enum.Parse(typeof(InputTaskType), task.TaskName)).ToString() ;
                taskConfig.TargetValue = GetTargetValue(task.TargetValue,task.CommDataType);
                taskConfigs.Add(taskConfig);
            }

            foreach (var task in outputTaskList)
            {
                TaskConfig taskConfig = new TaskConfig();
                taskConfig.ID = task.ID;
                taskConfig.CommTagID = task.CommTagID;
                taskConfig.CommDataTagID = task.CommDataTagID;
                taskConfig.CommDataIOType = CommDataIOType.Output;
                taskConfig.TaskName = ((OutputTaskType)Enum.Parse(typeof(OutputTaskType), task.TaskName)).ToString();
                taskConfig.TargetValue = GetTargetValue(task.TargetValue, task.CommDataType);
                taskConfigs.Add(taskConfig);
            }
            SettingsHelper.SetTaskSettings(taskConfigs);
        }

        public void UpdateCommTagID(TaskModel task,CommDataIOType commDataIOType)
        {
            task.CommDataTagIDList = GetCommDataTagIDList(task.CommTagID, commDataIOType);
            UpdateCommDataTagID(task, commDataIOType);
        }

        public void UpdateCommDataTagID(TaskModel task, CommDataIOType commDataIOType)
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

        private ObservableCollection<int> GetCommDataTagIDList(int commTagID, CommDataIOType commDataIOType)
        {
            ObservableCollection<int> list = new ObservableCollection<int>();
            List<CommInfoConfig> commInfoConfigs = SettingsHelper.GetCommSettings();
            CommInfoConfig? commInfo = commInfoConfigs.Where(t => t.TagID == commTagID).FirstOrDefault();
            if (commInfo != null)
            {
                foreach (var commData in commInfo.CommDatas)
                {
                    if (commData.CommDataIOType == commDataIOType)
                        list.Add(commData.TagID);
                }
            }
            return list;
        }

        private CommDataType? GetCommDataType(int commTagID, CommDataIOType commDataIOType, int commDataTagID)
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

        private ObservableCollection<string> GetTaskNameList(int commTagID, CommDataIOType commDataIOType, CommDataType? commDataType)
        {
            ObservableCollection<string> list = new ObservableCollection<string>();
            List<CommInfoConfig> commInfoConfigs = SettingsHelper.GetCommSettings();
            CommInfoConfig? commInfo = commInfoConfigs.Where(t => t.TagID == commTagID).FirstOrDefault();
            if (commInfo != null)
            {
                if (commInfo.CommType == CommProtocolType.TcpServer || commInfo.CommType == CommProtocolType.TcpClient)
                {
                    if (commDataIOType == CommDataIOType.Input)
                        list.AddRange(Enum.GetNames(typeof(InputTaskType)).ToArray());
                    else if (commDataIOType == CommDataIOType.Output)
                        list.AddRange(Enum.GetNames(typeof(OutputTaskType)).ToArray());
                }
                else
                {
                    if (commDataIOType == CommDataIOType.Input && commDataType!=null)
                        list.AddRange(CommStaticMethod.GetEnumValuesByType<InputTaskType>(commDataType.ToString()));
                    else if (commDataIOType == CommDataIOType.Output && commDataType != null)
                        list.AddRange(CommStaticMethod.GetEnumValuesByType<OutputTaskType>(commDataType.ToString()));
                }
            }
            return list;
        }

        private object GetTargetValue(string value,string commDataTypeString)
        {
            try
            {
                CommDataType commDataType =(CommDataType)Enum.Parse(typeof(CommDataType), commDataTypeString);
                switch (commDataType)
                {
                    case CommDataType.CommBool:
                        return Convert.ToBoolean(value);
                    case CommDataType.CommInt:
                        return Convert.ToInt32(value);
                    case CommDataType.CommFloat:
                        return Convert.ToSingle(value);
                    case CommDataType.CommDouble:
                        return Convert.ToDouble(value);
                    case CommDataType.CommString:
                        return Convert.ToString(value);
                    default:
                        return null;
                }
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error);
                return null;
            }
        }

        public bool Equals(TaskViewModel? other)
        {
            if(other==null) return false;
            return inputTaskList.SequenceEqual(other.inputTaskList) && outputTaskList.SequenceEqual(other.outputTaskList);

        }
    }

    public class TaskModel : ObservableObject, IEquatable<TaskModel>
    {
        public int ID
        {
            get => GetProperty<int>();
            set => SetProperty(value);
        }

        public int CommTagID
        {
            get => GetProperty<int>();
            set => SetProperty(value);
        }

        private ObservableCollection<int> commTagIDList;
        public ObservableCollection<int> CommTagIDList
        {
            get { return commTagIDList; }
            set
            {
                commTagIDList = value;
                OnPropertyChanged();
            }
        }

        public int CommDataTagID
        {
            get => GetProperty<int>();
            set => SetProperty(value);
        }

        private ObservableCollection<int> commDataTagIDList;
        public ObservableCollection<int> CommDataTagIDList
        {
            get { return commDataTagIDList; }
            set
            {
                commDataTagIDList = value;
                OnPropertyChanged();
            }
        }

        public string CommDataType
        {
            get => GetProperty<string>();
            set => SetProperty(value);
        }

        public string TaskName
        {
            get => GetProperty<string>();
            set => SetProperty(value);
        }

        private ObservableCollection<string> taskNameList;
        public ObservableCollection<string> TaskNameList
        {
            get { return taskNameList; }
            set
            {
                taskNameList = value;
                OnPropertyChanged();
            }
        }

        public string TargetValue
        {
            get => GetProperty<string>();
            set => SetProperty(value);
        }

        public bool Equals(TaskModel? other)
        {
            if(other==null) return false;

            return CommTagID == other.CommTagID && CommDataTagID == other.CommDataTagID && TaskName == other.TaskName &&TargetValue == other.TargetValue;
        }
    }
}
