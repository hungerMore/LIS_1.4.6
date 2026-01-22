using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using TsLib; //调用TsLib库，其中log功能不是必须的

namespace IndustrialLocationSystem.Model
{
    public class LogViewModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
    {
        public Action? LogViewScrollToEnd { get; set; }

        public void ClearLogList()
        {
            if (LogList.Count > 100)
            {
                LogList.Clear();
            }
        }

        public void Clear()
        {
            LogList.Clear();
        }

        public void Refresh()
        {
            var temp = LogList.ToList();
            LogList?.Clear();
            foreach (var item in temp)
            {
                logList.Add(item);
            }
        }

        public LogViewModel()
        {
            try
            {
                logList = new ObservableCollection<LogInfo>();

                LogHelper.UpdateLogAction = async (log, LogLevel, isHighLight) => //调用TsLib库
                {
                    await Task.Run(() =>
                    {
                        if (Application.Current == null)
                        {
                            return;
                        }
                        SynchronizationContext.SetSynchronizationContext(
                            new DispatcherSynchronizationContext(Application.Current.Dispatcher)
                        );

                        SynchronizationContext.Current?.Post(
                            p1 =>
                            {
                                //if (LogList.Count > 100)
                                //{
                                //    LogList.Clear();
                                //}
                                ClearLogList();

                                LogList.Add(
                                    new LogInfo()
                                    {
                                        Info = log,
                                        Level = LogLevel.ToString(),
                                        IsHighLight = isHighLight
                                    }
                                );
                                LogViewScrollToEnd?.Invoke();
                            },
                            null
                        );
                    });
                };
            }
            catch (Exception ex)
            {
                LogHelper.Event_LogShow(ex.ToString(), LogLevel.Error); //调用TsLib库
            }
        }

        private ObservableCollection<LogInfo> logList;

        public ObservableCollection<LogInfo> LogList
        {
            get => logList;
            set => SetProperty(ref logList, value);
        }
    }

    public partial class LogInfo : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
    {
        [ObservableProperty]
        private string? info;

        [ObservableProperty]
        private string? level;

        [ObservableProperty]
        private string? color;

        [ObservableProperty]
        private bool isHighLight;
    }
}
