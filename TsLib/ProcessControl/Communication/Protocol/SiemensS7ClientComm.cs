using HslCommunication;
using HslCommunication.Profinet.Siemens;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TsLib.ProcessControl.Communication.Protocol
{
    public class SiemensS7ClientComm : AbstractComm
    {

        private SiemensS7Net _siemensS7 = null;

        private bool _isConnected = false;

        public SiemensS7ClientComm(CommInfo info) : base(info)
        {
            _siemensS7 = new SiemensS7Net(SiemensPLCS.S1500)
            {
                IpAddress = info.IP,
                Port = info.Port,
                ConnectTimeOut = 3000,   
                ReceiveTimeOut = 1000
            };
        }

        public override event ConnectStateChangedEventHandler? ConnectStateChangedEvent;

        public override bool Connect()
        {
            OperateResult operateResult = _siemensS7.ConnectServer();
            if (operateResult.IsSuccess)
            {
                _isConnected = true;
            }
            else
            {
                _isConnected = false;
            }

            ConnectStateChangedEvent?.Invoke(Info, _isConnected, operateResult.Message);

            return _isConnected;
        }

        public override void DisConnect()
        {
            if (_isConnected)
            {
                _siemensS7.ConnectClose();
                _isConnected = false;
            }
        }

        public override bool GetConnected()
        {
            return _isConnected;
        }

        protected override void HeartBeat(string address, bool val)
        {
            base.HeartBeat(address, val);
            ReadBool(address);
            if(errorCode!=0)
                _isConnected = false;
            else
                _isConnected = true;
        }

        protected override bool ReadBool(string address)
        {
            OperateResult<bool> operateResult = _siemensS7.ReadBool(address);
            if (operateResult.IsSuccess)
            {
                errorCode = operateResult.ErrorCode;
                return operateResult.Content;
            }
            else
            {
                errorCode=operateResult.ErrorCode;
            }
            return false;
        }

        protected override double ReadDouble(string address)
        {
            OperateResult<double> operateResult = _siemensS7.ReadDouble(address);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content;
            }
            return 0.0;
        }

        protected override float ReadFloat(string address)
        {
            OperateResult<float> operateResult = _siemensS7.ReadFloat(address);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content;
            }
            return 0.0f;
        }

        protected override int ReadInt(string address)
        {
            OperateResult<int> operateResult = _siemensS7.ReadInt32(address);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content;
            }
            return 0;
        }

        protected override string ReadString(string address, int length)
        {
            OperateResult<string> operateResult = _siemensS7.ReadString(address, (ushort)length);
            if (operateResult.IsSuccess)
            {
                return operateResult.Content.TrimEnd('\0');
            }
            return string.Empty;
        }

        protected override void WriteBool(string address, bool val)
        {
            _siemensS7.Write(address, val);
        }

        protected override void WriteDouble(string address, double val)
        {
            _siemensS7.Write(address, val);
        }

        protected override void WriteFloat(string address, float val)
        {
            _siemensS7.Write(address, val);
        }

        protected override void WriteInt(string address, int val)
        {
            _siemensS7.Write(address, val);
        }

        protected override void WriteString(string address, string val, int length)
        {
            _siemensS7.Write(address, val);
        }
    }
}
