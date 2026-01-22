using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace TsLib.ProcessControl.Communication.Protocol
{
    public class TcpServerComm : AbstractComm
    {
        private TcpServer_NoProtocol _tcpServer_NoProtocol;

        public override event ConnectStateChangedEventHandler? ConnectStateChangedEvent;

        public TcpServerComm(CommInfo info) : base(info)
        {
            _tcpServer_NoProtocol = new TcpServer_NoProtocol();
        }

        public override bool GetConnected()
        {
            bool ret = false;
            if (_tcpServer_NoProtocol != null)
                ret = _tcpServer_NoProtocol.CurrentClientNum > 0;
            return ret;
        }

        public override bool Connect()
        {
            _tcpServer_NoProtocol.ConnectStateChangedEvent += _tcpServer_NoProtocol_ConnectStateChangedEvent;
            _tcpServer_NoProtocol.Initial(new IPEndPoint(IPAddress.Parse(Info.IP), Info.Port), 1);
            return true;
        }

        private void _tcpServer_NoProtocol_ConnectStateChangedEvent(TcpClient tcpClient, string message, bool isConnected)
        {
            ConnectStateChangedEvent?.Invoke(Info, isConnected, tcpClient.Client.RemoteEndPoint.ToString() + message);
        }

        public override void DisConnect()
        {
            _tcpServer_NoProtocol.UnInitial();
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
            byte[] buffer = _tcpServer_NoProtocol.Read(address, length);
            return Encoding.ASCII.GetString(buffer).TrimEnd('\0');
        }

        protected override void WriteBool(string address, bool val)
        {
            byte[] buffer = Encoding.ASCII.GetBytes(val.ToString());
            _tcpServer_NoProtocol.Write(address, buffer);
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
            _tcpServer_NoProtocol.Write(address, buffer);
        }
    }

    public class TcpServer_NoProtocol : TcpServerEx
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

        protected override void ReceiveBuffer(TcpClient tcpClient, byte[] buffer)
        {
            lock (_dataStrageLock)
            {
                _dataStrage.Clear();
                _dataStrage.AddRange(buffer);
            }
        }
    }

    public abstract class TcpServerEx
    {
        protected TcpListener Listener { get; private set; } = null;

        public delegate void ConnectStateChangedHandler(TcpClient tcpClient, string message, bool isConnected);

        public event ConnectStateChangedHandler ConnectStateChangedEvent;

        protected TcpClient _tcpClient = null;

        private IPEndPoint _endPoint = null;

        private bool _isListenning = false;

        public int MaxClientNum { get; private set; } = 100000;

        public int CurrentClientNum { get; private set; } = 0;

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

        public void Initial(IPEndPoint endPoint, int maxClient = 100000)
        {
            _endPoint = endPoint;
            MaxClientNum = maxClient;
            CurrentClientNum = 0;
            Listener = new TcpListener(_endPoint);
            Listener.Start();
            _isListenning = true;
            Listener.BeginAcceptTcpClient(new AsyncCallback(AcceptCallback), Listener);
        }

        public void UnInitial()
        {
            _isListenning = false;
            Listener.Stop();
            CurrentClientNum = 0;
        }

        private void AcceptCallback(IAsyncResult ar)
        {
            TcpListener ts = (TcpListener)ar.AsyncState;
            if (!_isListenning)
                return;
            TcpClient client = ts.EndAcceptTcpClient(ar);
            if (CurrentClientNum >= MaxClientNum)
            {
                client.Close();
                client.Dispose();
                ts.BeginAcceptTcpClient(AcceptCallback, ts);
                return;
            }
            ar.AsyncWaitHandle.Close();
            ClientReceived(client);
            byte[] buffer = new byte[1024];
            ReceiveResult receive = new ReceiveResult(client, buffer);
            client.Client.BeginReceive(buffer, 0, buffer.Length, SocketFlags.None, new AsyncCallback(ReciveCallback), receive);
            CurrentClientNum++;
            ts.BeginAcceptTcpClient(AcceptCallback, ts);
        }

        void ReciveCallback(IAsyncResult ar)
        {
            ReceiveResult rr = (ReceiveResult)ar.AsyncState;
            int rCount = 0;
            string message = "";
            try
            {
                rCount = rr.Client.Client.EndReceive(ar);
            }
            catch (Exception ex)
            {
                message = ex.Message;
            }
            if (rCount <= 0)
            {
                CurrentClientNum--;
                ClientDisconnected(rr.Client, message);
                return;
            }

            ar.AsyncWaitHandle.Close();
            ReceiveBuffer(rr.Client, rr.Buffer.Take(rCount).ToArray());
            rr.Client.Client.BeginReceive(rr.Buffer, 0, rr.Buffer.Length, SocketFlags.None, ReciveCallback, rr);
        }

        protected abstract void ReceiveBuffer(TcpClient tcpClient, byte[] buffer);

        protected virtual void ClientReceived(TcpClient tcpClient)
        {
            _tcpClient = tcpClient;
            ConnectStateChangedEvent?.Invoke(tcpClient, "已连接", true);
        }

        protected virtual void ClientDisconnected(TcpClient tcpClient, string message)
        {
            _tcpClient = null;
            ConnectStateChangedEvent?.Invoke(tcpClient, "已掉线", false);
        }
    }
}
