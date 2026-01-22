using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace TsLib.ProcessControl.Communication.Protocol
{
    public class TcpClientComm : AbstractComm
    {
        private TcpClient_NoProtocol _tcpClient_NoProtocol;

        public override event ConnectStateChangedEventHandler? ConnectStateChangedEvent;

        public TcpClientComm(CommInfo info) : base(info)
        {
            _tcpClient_NoProtocol = new TcpClient_NoProtocol();
        }

        public override bool GetConnected()
        {
            bool ret = false;
            if (_tcpClient_NoProtocol != null)
                ret = _tcpClient_NoProtocol.IsConnected;
            return ret;
        }

        public override bool Connect()
        {
            _tcpClient_NoProtocol.ConnectStateChangedEvent += _tcpClient_NoProtocol_ConnectStateChangedEvent;
            _tcpClient_NoProtocol.Initial(new IPEndPoint(IPAddress.Parse(Info.IP), Info.Port), 1000, 1000);
            return true;
        }

        private void _tcpClient_NoProtocol_ConnectStateChangedEvent(IPEndPoint iPEndPoint, string message, bool isConnected)
        {
            ConnectStateChangedEvent?.Invoke(Info, isConnected, message);
        }

        public override void DisConnect()
        {
            _tcpClient_NoProtocol.UnInitial();
        }

        protected override bool ReadBool(string address)
        {
            return false;
        }

        protected override double ReadDouble(string address)
        {
            return 0.0;
        }

        protected override float ReadFloat(string address)
        {
            return 0.0f;
        }

        protected override int ReadInt(string address)
        {
            return 0;
        }

        protected override string ReadString(string address, int length)
        {
            byte[] buffer = _tcpClient_NoProtocol.Read(address, length);

            return Encoding.ASCII.GetString(buffer).TrimEnd('\0');
        }

        protected override void WriteBool(string address, bool val)
        {
            byte[] buffer = Encoding.ASCII.GetBytes(val.ToString());
            _tcpClient_NoProtocol.Write(address, buffer);
        }

        protected override void WriteDouble(string address, double val)
        {

        }

        protected override void WriteFloat(string address, float val)
        {

        }

        protected override void WriteInt(string address, int val)
        {

        }

        protected override void WriteString(string address, string val, int length)
        {
            byte[] buffer = Encoding.ASCII.GetBytes(val);
            _tcpClient_NoProtocol.Write(address, buffer);
        }

    }


    public class TcpClient_NoProtocol : TcpClientEx
    {
        private List<byte> _dataStrage = new List<byte>();

        private object _dataStrageLock = new object();

        public void Write(string address, byte[] buffer)
        {
            _tcpClient?.Client?.Send(buffer);
        }

        public byte[] Read(string address, int length)
        {
            byte[] result;
            lock (_dataStrageLock)
            {
                if (_dataStrage.Count > 0)
                {
                    result = _dataStrage.ToArray();
                    _dataStrage.Clear();
                }
                else
                {
                    result = Encoding.ASCII.GetBytes(string.Empty);
                }
            }
            return result;
        }

        protected override void ReceiveBuffer(byte[] buffer)
        {
            lock (_dataStrageLock)
            {
                _dataStrage.Clear();
                _dataStrage.AddRange(buffer);
            }
        }
    }


    public abstract class TcpClientEx
    {
        protected TcpClient _tcpClient;

        protected IPEndPoint _iPEndPoint;

        private int _sendTimeout = 1000;

        private int _recvTimeout = 1000;

        public delegate void ConnectStateChangedEventHandler(IPEndPoint iPEndPoint, string message, bool isConnected);

        public virtual event ConnectStateChangedEventHandler ConnectStateChangedEvent;

        private Thread _thread = null;

        private bool _isMonitor = false;
        public bool IsConnected { get; private set; } = false;

        private class ReceiveResult
        {
            public TcpClient Client { get; private set; }

            public byte[] Buffer { get; private set; }

            public ReceiveResult(TcpClient client, byte[] buffer)
            {
                Client = client;
                Buffer = buffer;
            }
        }

        public void Initial(IPEndPoint iPEndPoint, int sendTimeout = 0, int recvTimeout = 0)
        {
            _iPEndPoint = iPEndPoint;
            _sendTimeout = sendTimeout;
            _recvTimeout = recvTimeout;

            _isMonitor = true;
            _thread = new Thread(ConnectMonitor);
            _thread.IsBackground = true;
            _thread.Start();
        }

        public void UnInitial()
        {
            _isMonitor = false;
            if (_thread != null && _thread.IsAlive)
                _thread?.Join(100);
            _tcpClient?.Close();
        }

        private void ConnectMonitor()
        {
            bool isEnterException = false;
            while (_isMonitor)
            {
                if (_tcpClient == null || !IsClientConnected(_tcpClient.Client))
                {
                    try
                    {
                        if (IsConnected)
                        {
                            IsConnected = false;
                            ConnectStateChangedEvent?.Invoke(_iPEndPoint, _iPEndPoint.ToString() + ":连接掉线，正在尝试重新连接...", IsConnected);
                        }
                        Connect();
                        IsConnected = true;
                        isEnterException = false;
                        ConnectStateChangedEvent?.Invoke(_iPEndPoint, _iPEndPoint.ToString() + ":连接成功", IsConnected);
                    }
                    catch (Exception ex)
                    {
                        _tcpClient = null;
                        IsConnected = false;
                        if (!isEnterException)
                        {
                            ConnectStateChangedEvent?.Invoke(_iPEndPoint, _iPEndPoint.ToString() + ":" + ex.Message, IsConnected);
                            isEnterException = true;
                        }
                    }
                }
                int heartbeatInterval = 20;
                while (_isMonitor && heartbeatInterval-- != 0)
                {
                    Thread.Sleep(50);
                }
            }
        }

        public virtual void Connect()
        {
            _tcpClient?.Client.Close();
            _tcpClient = null;
            _tcpClient = new TcpClient();
            _tcpClient.Client.IOControl(IOControlCode.KeepAliveValues, GetKeepAliveData(), null);
            _tcpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
            _tcpClient.SendTimeout = _sendTimeout;
            _tcpClient.ReceiveTimeout = _recvTimeout;
            _tcpClient.Connect(_iPEndPoint);
            byte[] buffer = new byte[1024];
            ReceiveResult receiveResult = new ReceiveResult(_tcpClient, buffer);
            _tcpClient.Client.BeginReceive(buffer, 0, buffer.Length, SocketFlags.None, new AsyncCallback(ReciveCallback), receiveResult);
        }

        void ReciveCallback(IAsyncResult ar)
        {
            ReceiveResult rr = (ReceiveResult)ar.AsyncState;
            int rCount = 0;
            try
            {
                if(rr != null&& rr.Client!=null&& rr.Client.Client!=null)
                rCount = rr.Client.Client.EndReceive(ar);
            }
            catch (Exception)
            {

            }
            if (rCount <= 0)
            {
                return;
            }
            ar.AsyncWaitHandle.Close();

            ReceiveBuffer(rr.Buffer.Take(rCount).ToArray());
            rr.Client.Client.BeginReceive(rr.Buffer, 0, rr.Buffer.Length, SocketFlags.None, ReciveCallback, rr);

        }

        protected abstract void ReceiveBuffer(byte[] buffer);

        private byte[] GetKeepAliveData()
        {
            uint dummy = 0;
            byte[] inOptionValues = new byte[Marshal.SizeOf(dummy) * 3];
            BitConverter.GetBytes((uint)1).CopyTo(inOptionValues, 0);
            BitConverter.GetBytes((uint)3000).CopyTo(inOptionValues, Marshal.SizeOf(dummy));//keep-alive间隔
            BitConverter.GetBytes((uint)2000).CopyTo(inOptionValues, Marshal.SizeOf(dummy) * 2);// 尝试间隔
            return inOptionValues;
        }

        public static bool IsClientConnected(Socket clientSocket)
        {
            IPGlobalProperties ipProperties = IPGlobalProperties.GetIPGlobalProperties();
            TcpConnectionInformation[] tcpConnections = ipProperties.GetActiveTcpConnections();
            foreach (TcpConnectionInformation c in tcpConnections)
            {
                TcpState stateOfConnection = c.State;
                //if (c.LocalEndPoint.Equals(clientSocket.LocalEndPoint) && c.RemoteEndPoint.Equals(clientSocket.RemoteEndPoint))
                //{
                //    if (stateOfConnection == TcpState.Established)
                //        return true;
                //    else
                //        return false;
                //}
                if (c.LocalEndPoint.Address.Equals(((IPEndPoint)clientSocket.LocalEndPoint).Address.MapToIPv4()) &&
        c.LocalEndPoint.Port == ((IPEndPoint)clientSocket.LocalEndPoint).Port)
                {
                    return c.State == TcpState.Established;
                }
            }

            return false;
        }
    }


}
