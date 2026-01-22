using CommunityToolkit.Mvvm.Messaging;
using NPOI.SS.Formula.Functions;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TsLib.ProcessControl.Communication
{
    public class CommManager
    {
        public delegate void ConnectStateChangedHandler(CommInfo info, bool isConnected, string message = null);
        public event ConnectStateChangedHandler? ConnectStateChangedEvent;

        public delegate void SignalChangedEventHandler(CommInfo commInfo, CommData commData);
        public event SignalChangedEventHandler? SignalChangedEvent;

        private Dictionary<CommInfo, AbstractComm> dicComms { get; } = new Dictionary<CommInfo, AbstractComm>();
        public IReadOnlyDictionary<CommInfo, AbstractComm> DicComms => dicComms;

        public AbstractComm this[int index] => dicComms.ElementAt(index).Value;

        public AbstractComm GetCommByIndex(int index)
        {
            if (dicComms.Count < index + 1) return null;

            return dicComms.ElementAt(index).Value;
        }

        public AbstractComm GetCommByID(int id)
        {
           return dicComms.Where(s => s.Key.ID == id).FirstOrDefault().Value;
        }

        public void Initial(List<CommInfo> commInfos)
        {
            foreach (CommInfo commInfo in commInfos)
            {
                try
                {

                    AbstractComm comm = CommFactory.CreateComm(commInfo);

                    comm.ConnectStateChangedEvent += CommConnectStateChangedEvent;
                    comm.Connect();
                    dicComms.Add(commInfo, comm);
                }
                catch
                {
                    LogHelper.Event_LogShowComm($"通讯ID{commInfo.ID}创建失败，请检测通讯配置!", true, LogLevel.Error);
                }
            }
        }

        private void CommConnectStateChangedEvent(CommInfo info, bool isConnected, string message)
        {
            ConnectStateChangedEvent?.Invoke(info, isConnected, message);
        }

        //public void StartHeartBeatThreads(List<CommBool> signals, List<int> interval)
        //{
        //    for (int i = 0; i < signals.Count; i++)
        //    {
        //        dicComms.ElementAt(i).Value.StartHeartBeatThread(signals[i], interval[i]);
        //    }
        //}

        //public void StopHeartBeatThreads()
        //{
        //    foreach (var item in dicComms)
        //    {
        //        item.Value.StopHeartBeatThread();
        //    }
        //}

        public void StartSignalScanThreads(Dictionary<CommInfo, List<CommData>> signals)
        {
            foreach (var item in signals)
            {
                dicComms[item.Key].SignalChangedEvent += CommSignalChangedEvent;
                dicComms[item.Key].StartSignalScanThread(item.Value);
            }
        }

        public void StopSignalScanThreads()
        {
            foreach (var item in dicComms)
            {
                item.Value.SignalChangedEvent -= CommSignalChangedEvent;
                item.Value.StopSignalScanThread();
            }
        }

        public static object GetValue(CommData commData)
        {
            var commValueType = commData.GetType().GetInterface("ICommValue`1");
            if (commValueType != null)
            {
                var valueProperty = commValueType.GetProperty("Value");
                return valueProperty.GetValue(commData);
            }
            return null;
        }

        private void CommSignalChangedEvent(CommInfo commInfo, CommData commData)
        {
            SignalChangedEvent?.Invoke(commInfo, commData);
            //if (AddReceiveMessageEvent != null)
            {
                object value = GetValue(commData);
                if (commData.Address != null)
                {
                    WeakReferenceMessenger.Default.Send(  new ReceiveMessage(new CommShowData(commInfo.ID.ToString(), commData.Address.ToString(), value.ToString())));
                }
                else
                {
                    WeakReferenceMessenger.Default.Send(new ReceiveMessage(new CommShowData(commInfo.ID.ToString(), "null", value.ToString())));
                }
            }
        }

        public void UnInitial()
        {
            foreach (var item in dicComms)
            {
                item.Value.ConnectStateChangedEvent -= CommConnectStateChangedEvent;
                item.Value.DisConnect();
            }
            dicComms.Clear();
        }
    }
}
