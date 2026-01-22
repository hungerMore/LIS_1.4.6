using CommunityToolkit.Mvvm.Messaging;
using Emgu.CV;
using NLog;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TsLib.ProcessControl.Communication
{
    /// <summary>
    /// 抽象通讯类,定义通讯的标准事件和接口,所有通讯协议应继承自此类
    /// </summary>
    public abstract class AbstractComm
    {
        public delegate void ConnectStateChangedEventHandler(CommInfo info, bool isConnected, string message = null);
        public abstract event ConnectStateChangedEventHandler? ConnectStateChangedEvent;

        public delegate void SignalChangedEventHandler(CommInfo commInfo, CommData commData);
        public event SignalChangedEventHandler? SignalChangedEvent;

        public CommInfo Info { get; set; } = null;

        public AbstractComm(CommInfo info)
        {
            Info = info;
        }

        public bool IsConnected { get => GetConnected(); }

        protected int errorCode;

        public int ErrorCode
        {
            get { return errorCode; }
            set { errorCode = value; }
        }

        public abstract bool GetConnected();

        //心跳线程
        private Thread _heartBeatThread = null;
        private bool _isHeartBeatThreadRun = false;
        private int _heartBeatInterval = 500;

        //信号扫描线程
        private Thread _signalScanThread = null;
        private bool _isSignalScanThreadRun = false;

        public void StartHeartBeatThread(CommBool signal, int interval)
        {
            if (_heartBeatThread == null)
            {
                _heartBeatInterval = interval;
                _heartBeatThread = new Thread(new ParameterizedThreadStart(HeartBeatThreadFunc));
                _isHeartBeatThreadRun = true;
                _heartBeatThread.Start(signal);
                LogHelper.Event_LogShowComm($"通信ID:{Info.ID},IP:{Info.IP},Port:{Info.Port},Type:{Info.CommType.ToString()},状态:启动心跳线程");
            }
        }

        private void HeartBeatThreadFunc(object obj)
        {
            CommBool commData = obj as CommBool;
            while (_isHeartBeatThreadRun)
            {
                try
                {
                    commData.Value = !commData.Value;
                    HeartBeat(commData.Address,commData.Value);
                    //if (this.IsConnected)
                    //WriteValue(commData);
                }
                catch (Exception ex)
                {
                    LogHelper.Event_LogShowComm($"通信ID:{Info.ID},IP:{Info.IP},Port:{Info.Port},Type:{Info.CommType.ToString()},状态:写心跳数据失败,{ex.ToString()}", LogLevel.Error);
                }

                try
                {
                    int n = _heartBeatInterval / 50;
                    while (n-- != 0)
                    {
                        Thread.Sleep(50);
                    }
                }
                catch(Exception ex)
                {
                    LogHelper.Event_LogShowComm(ex.ToString(), LogLevel.Error);
                }
            }
        }

        public void StopHeartBeatThread()
        {
            if (_heartBeatThread != null)
            {
                _isHeartBeatThreadRun = false;
                //if (_heartBeatThread.IsAlive)
                //    _heartBeatThread.Interrupt();
                _heartBeatThread.Join(2010);
                _heartBeatThread = null;
                LogHelper.Event_LogShowComm($"通信ID:{Info.ID},IP:{Info.IP},Port:{Info.Port},Type:{Info.CommType.ToString()},状态:停止心跳线程");
            }
        }

        public void StartSignalScanThread(List<CommData> signals)
        {
            if (_signalScanThread == null)
            {
                _signalScanThread = new Thread(new ParameterizedThreadStart(SignalScanThreadFunc));
                _isSignalScanThreadRun = true;
                _signalScanThread.Start(signals);

                LogHelper.Event_LogShowComm($"通信ID:{Info.ID},IP:{Info.IP},Port:{Info.Port},Type:{Info.CommType.ToString()},状态:启动信号扫描线程");
            }
        }

        private void SignalScanThreadFunc(object obj)
        {
            List<CommData> commDatas = obj as List<CommData>;

            while (_isSignalScanThreadRun)
            {
                foreach (var data in commDatas)
                {
                    try
                    {
                        ReadValue(data);

                        if (data is CommBool commBool)
                        {
                            if (commBool.OldValue != commBool.Value)
                                SignalChangedEvent?.Invoke(Info, commBool);
                        }
                        else if (data is CommInt commInt)
                        {
                            if (commInt.OldValue != commInt.Value)
                                SignalChangedEvent?.Invoke(Info, commInt);
                        }
                        else if (data is CommFloat commFloat)
                        {
                            if (commFloat.OldValue != commFloat.Value)
                                SignalChangedEvent?.Invoke(Info, commFloat);
                        }
                        else if (data is CommDouble commDouble)
                        {
                            if (commDouble.OldValue != commDouble.Value)
                                SignalChangedEvent?.Invoke(Info, commDouble);
                        }
                        else if (data is CommString commString)
                        {
                            if (!commString.Value.Equals("") && (commString.OldValue != commString.Value))
                            {
                                SignalChangedEvent?.Invoke(Info, commString);
                            }     
                        }
                    }
                    catch (Exception ex)
                    {
                        LogHelper.Event_LogShowComm($"通信ID:{Info.ID},IP:{Info.IP},Port:{Info.Port},Type:{Info.CommType.ToString()},状态:读取{data.Address}地址数据失败,{ex.ToString()}", LogLevel.Error);
                    }
                }

                Thread.Sleep(1);
            }

        }

        public void StopSignalScanThread()
        {
            if (_signalScanThread != null)
            {
                _isSignalScanThreadRun = false;
                _signalScanThread.Join(100);
                _signalScanThread = null;
                LogHelper.Event_LogShowComm($"通信ID:{Info.ID},IP:{Info.IP},Port:{Info.Port},Type:{Info.CommType.ToString()},状态:停止信号扫描线程");
            }
        }

        /// <summary>
        /// 建立连接
        /// </summary>
        public abstract bool Connect();

        /// <summary>
        /// 断开链接
        /// </summary>
        public abstract void DisConnect();


        public void ReadValue(CommData data)
        {
            try
            {
                if (data == null) return;

                if (data is CommBool commBool)
                {
                    commBool.OldValue = commBool.Value;
                    commBool.Value = ReadBool(commBool.Address);
                }
                else if (data is CommInt commInt)
                {
                    commInt.OldValue = commInt.Value;
                    commInt.Value = ReadInt(commInt.Address);
                }
                else if (data is CommFloat commFloat)
                {
                    commFloat.OldValue = commFloat.Value;
                    commFloat.Value = ReadFloat(commFloat.Address);
                }
                else if (data is CommDouble commDouble)
                {
                    commDouble.OldValue = commDouble.Value;
                    commDouble.Value = ReadDouble(commDouble.Address);
                }
                else if (data is CommString commString)
                {
                    commString.OldValue = commString.Value;
                    commString.Value = ReadString(commString.Address, commString.Length);
                }
            }
            catch (Exception ex)
            {

                LogHelper.Event_LogShowComm(ex.ToString(),LogLevel.Error);
            }
        }

        public void WriteValue(CommData data)
        {
            try
            {
                if (data == null) return;
                if (data is CommBool commBool)
                {
                    WriteBool(commBool.Address, commBool.Value);
                }
                else if (data is CommInt commInt)
                {
                    WriteInt(commInt.Address, commInt.Value);
                }
                else if (data is CommFloat commFloat)
                {
                    WriteFloat(commFloat.Address, commFloat.Value);
                }
                else if (data is CommDouble commDouble)
                {
                    WriteDouble(commDouble.Address, commDouble.Value);
                }
                else if (data is CommString commString)
                {
                    WriteString(commString.Address, commString.Value, commString.Length);
                }
                //if (CommManager.AddSendMessageEvent != null)
                {
                    object value = CommManager.GetValue(data);
                    if (data.Address != null)
                    {
                        WeakReferenceMessenger.Default.Send(new SendMessage(new CommShowData(this.Info.ID.ToString(), data.Address.ToString(), value.ToString())));
                    }
                    else
                    {
                        WeakReferenceMessenger.Default.Send(new SendMessage(new CommShowData(this.Info.ID.ToString(), "null", value.ToString())));
                    }
                }
            }
            catch (Exception ex)
            {

                LogHelper.Event_LogShowComm(ex.ToString(),LogLevel.Error);
            }
        }

        protected virtual void HeartBeat(string address, bool val)
        {
            if (this.IsConnected)
                WriteBool(address, val);
        }

        protected abstract bool ReadBool(string address);

        protected abstract void WriteBool(string address, bool val);

        protected abstract int ReadInt(string address);

        protected abstract void WriteInt(string address, int val);

        protected abstract float ReadFloat(string address);

        protected abstract void WriteFloat(string address, float val);

        protected abstract double ReadDouble(string address);

        protected abstract void WriteDouble(string address, double val);

        protected abstract string ReadString(string address, int length);

        protected abstract void WriteString(string address, string val, int length);
    }
}
